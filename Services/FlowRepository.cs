// 2026-12-18 15:30 added: 簽核 (Flow) - Dapper SQL, shared by every program that needs flow
//
// Tables (Database/17_flow.sql)
//   _P_FLOW_DOC    : programs that need flow (IDENT = SYS_PROGRAM.FORM_ID, e.g. MASP001)   // 2026-12-21 11:30 modified
//   _P_FLOW_STAFF  : approvers by level (ITEM), approver = SYS_ROLES.ROLE_ID
//   F_FLOW_DOC     : flow status of one document
//   F_FLOW_OPINION : one row per level of one document
//
// Rules
//   送簽 : NUMBER_FLOW = (levels with CONDITION_OVER_AMOUNT < amount) + 1, max = number of levels
//          e.g. 10000 / 100000 : amount <= 10000 -> 1 level, amount > 10000 -> 2 levels
//   簽核 : the current level = NUMBER_AGREE + 1
//          the login user can sign when this level's ROLE_ID is one of his roles
//          (one user may have many roles: ROLE_ID IN (SELECT ROLE_ID FROM SYS_ROLES WHERE USER_ID = @userId))
//          同意   -> NUMBER_AGREE + 1, last level -> IS_END = 1 (核准)
//          不同意 -> NUMBER_NOAGR + 1, IS_END = 1, the document is 作廢
//          (2026-12-22 17:00 modified: 作廢 = NUMBER_NOAGR > 0 in F_FLOW_DOC, no VOID column any more)
//   Sent documents can not be taken back.
//
// 2026-12-22 17:00 added: the documents of every program are read from the views
//   V_FLOW_HEAD / V_FLOW_ITEM (Database/27_flow_view.sql), so this file does not
//   need to know the table of each program (MASP001 採購申請, MASP002 出貨申請 ...).
using Dapper;
using Microsoft.Data.SqlClient;

namespace coreERP.Services
{
    public class FlowRepository
    {
        // all documents are company A for now (CLAUDE.md rule 16)   2026-12-22 17:00 added
        public const string CompanyId = "A";

        private readonly IConfiguration _configuration;

        public FlowRepository(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private SqlConnection Connect()
        {
            string? connectionString = _configuration.GetConnectionString("jserp");
            if (connectionString == null)
            {
                throw new InvalidOperationException("Missing ConnectionStrings:jserp.");
            }
            return new SqlConnection(connectionString);
        }

        // ---------- 送簽 ----------

        // Send one document. Return "" when OK, or the error message.
        public async Task<string> Send(string ident, string dno, string companyId, int amount)
        {
            using SqlConnection connection = Connect();
            await connection.OpenAsync();
            using SqlTransaction transaction = connection.BeginTransaction();

            // 1. the program must need flow (_P_FLOW_DOC, not stopped)
            string sqlSetting = """
            SELECT SEND_CLOSURE AS SendClosure, AFTER_CLOSURE AS AfterClosure
            FROM _P_FLOW_DOC
            WHERE IDENT = @ident AND COMPANY_ID = @companyId AND IS_STOP = 0
            """;
            FlowSetting? setting = await connection.QueryFirstOrDefaultAsync<FlowSetting>(sqlSetting,
                new { ident = ident, companyId = companyId }, transaction);
            if (setting == null)
            {
                return "此程式沒有設定簽核流程。";
            }

            // 2. not sent yet (UPDLOCK: two clicks at the same time can not both send)
            string sqlSent = """
            SELECT COUNT(*) FROM F_FLOW_DOC WITH (UPDLOCK, HOLDLOCK)
            WHERE IDENT = @ident AND DNO = @dno AND COMPANY_ID = @companyId
            """;
            int sent = await connection.ExecuteScalarAsync<int>(sqlSent,
                new { ident = ident, dno = dno, companyId = companyId }, transaction);
            if (sent > 0)
            {
                return "單號 " + dno + " 已經送簽過了。";
            }

            // 3. the levels (approvers)
            string sqlLevels = """
            SELECT ITEM AS Item, ROLE_ID AS RoleId, CONDITION_OVER_AMOUNT AS ConditionOverAmount
            FROM _P_FLOW_STAFF
            WHERE IDENT = @ident AND COMPANY_ID = @companyId AND IS_STOP = 0
            ORDER BY ITEM
            """;
            List<FlowLevel> levels = (await connection.QueryAsync<FlowLevel>(sqlLevels,
                new { ident = ident, companyId = companyId }, transaction)).ToList();
            if (levels.Count == 0)
            {
                return "此程式沒有設定簽核人員。";
            }

            // 4. how many levels: every level whose top amount is smaller than the amount adds one more level
            int numberFlow = 1;
            foreach (FlowLevel level in levels)
            {
                if (level.ConditionOverAmount < amount)
                {
                    numberFlow++;
                }
            }
            if (numberFlow > levels.Count)
            {
                numberFlow = levels.Count;
            }

            // 5. F_FLOW_DOC
            string sqlDoc = """
            INSERT INTO F_FLOW_DOC (IDENT, DNO, COMPANY_ID, SEND_CLOSURE, AFTER_CLOSURE,
                                    NUMBER_FLOW, NUMBER_AGREE, NUMBER_NOAGR, IS_FLOW, IS_END)
            VALUES (@ident, @dno, @companyId, @sendClosure, @afterClosure,
                    @numberFlow, 0, 0, 1, 0)
            """;
            await connection.ExecuteAsync(sqlDoc, new
            {
                ident = ident,
                dno = dno,
                companyId = companyId,
                sendClosure = setting.SendClosure,
                afterClosure = setting.AfterClosure,
                numberFlow = numberFlow
            }, transaction);

            // 6. F_FLOW_OPINION: one row per level, ITEM = 1, 2, 3 ...
            string sqlOpinion = """
            INSERT INTO F_FLOW_OPINION (IDENT, DNO, COMPANY_ID, ITEM, ROLE_ID, IS_AGREE, NO_AGREE)
            VALUES (@ident, @dno, @companyId, @item, @roleId, 0, 0)
            """;
            for (int i = 0; i < numberFlow; i++)
            {
                await connection.ExecuteAsync(sqlOpinion, new
                {
                    ident = ident,
                    dno = dno,
                    companyId = companyId,
                    item = i + 1,
                    roleId = levels[i].RoleId
                }, transaction);
            }

            transaction.Commit();
            return "";
        }

        // ---------- 簽核 ----------

        // Sign the current level. agree = true 同意 / false 不同意.
        // Return "" when OK, or the error message.
        public async Task<string> Sign(string ident, string dno, string companyId,
            string userId, bool agree, string? instructions)
        {
            using SqlConnection connection = Connect();
            await connection.OpenAsync();
            using SqlTransaction transaction = connection.BeginTransaction();

            // 1. the document (UPDLOCK: two people can not sign the same level at the same time)
            string sqlDoc = """
            SELECT NUMBER_FLOW AS NumberFlow, NUMBER_AGREE AS NumberAgree, NUMBER_NOAGR AS NumberNoAgree,
                   IS_FLOW AS IsFlow, IS_END AS IsEnd
            FROM F_FLOW_DOC WITH (UPDLOCK, HOLDLOCK)
            WHERE IDENT = @ident AND DNO = @dno AND COMPANY_ID = @companyId
            """;
            FlowDocRow? doc = await connection.QueryFirstOrDefaultAsync<FlowDocRow>(sqlDoc,
                new { ident = ident, dno = dno, companyId = companyId }, transaction);
            if (doc == null || !doc.IsFlow)
            {
                return "單號 " + dno + " 尚未送簽。";
            }
            if (doc.IsEnd)
            {
                return "單號 " + dno + " 已經簽核結束。";
            }

            // 2. the current level must be one of the login user's roles
            int level = doc.NumberAgree + 1;
            string sqlCheck = """
            SELECT COUNT(*) FROM F_FLOW_OPINION
            WHERE IDENT = @ident AND DNO = @dno AND COMPANY_ID = @companyId AND ITEM = @level
              AND ROLE_ID IN (SELECT ROLE_ID FROM SYS_ROLES WHERE USER_ID = @userId)
            """;
            int canSign = await connection.ExecuteScalarAsync<int>(sqlCheck,
                new { ident = ident, dno = dno, companyId = companyId, level = level, userId = userId }, transaction);
            if (canSign == 0)
            {
                return "目前這一關不是由您簽核。";
            }

            // 3. this level's opinion
            string sqlOpinion = """
            UPDATE F_FLOW_OPINION SET
                IS_AGREE = @isAgree, NO_AGREE = @noAgree, INSTRUCTIONS = @instructions,
                SIGN_USER_ID = @userId, SIGN_DATE = GETDATE()
            WHERE IDENT = @ident AND DNO = @dno AND COMPANY_ID = @companyId AND ITEM = @level
            """;
            await connection.ExecuteAsync(sqlOpinion, new
            {
                isAgree = agree,
                noAgree = !agree,
                instructions = instructions,
                userId = userId,
                ident = ident,
                dno = dno,
                companyId = companyId,
                level = level
            }, transaction);

            // 4. the document status
            int numberAgree = doc.NumberAgree;
            int numberNoAgree = doc.NumberNoAgree;
            bool isEnd;
            if (agree)
            {
                numberAgree++;
                isEnd = numberAgree >= doc.NumberFlow;   // last level signed = 核准
            }
            else
            {
                numberNoAgree++;
                isEnd = true;                            // 不同意 = end at once
            }

            string sqlUpdateDoc = """
            UPDATE F_FLOW_DOC SET
                NUMBER_AGREE = @numberAgree, NUMBER_NOAGR = @numberNoAgree, IS_END = @isEnd,
                LAST_FLOW_DATE = GETDATE(), LAST_FLOW_ID = @userId
            WHERE IDENT = @ident AND DNO = @dno AND COMPANY_ID = @companyId
            """;
            await connection.ExecuteAsync(sqlUpdateDoc, new
            {
                numberAgree = numberAgree,
                numberNoAgree = numberNoAgree,
                isEnd = isEnd,
                userId = userId,
                ident = ident,
                dno = dno,
                companyId = companyId
            }, transaction);

            // 2026-12-22 17:00 removed: step 5 "UPDATE P_PURC_HEAD SET VOID = 1"
            //   作廢 is NUMBER_NOAGR > 0 (saved above), the head table is not changed

            transaction.Commit();
            return "";
        }

        // Can the login user sign this document now? (used to show the 同意 / 不同意 buttons)
        public async Task<bool> CanSign(string ident, string dno, string companyId, string userId)
        {
            using SqlConnection connection = Connect();
            string sql = """
            SELECT COUNT(*)
            FROM F_FLOW_DOC AS D
            JOIN F_FLOW_OPINION AS O
              ON O.IDENT = D.IDENT AND O.DNO = D.DNO AND O.COMPANY_ID = D.COMPANY_ID
             AND O.ITEM = D.NUMBER_AGREE + 1
            WHERE D.IDENT = @ident AND D.DNO = @dno AND D.COMPANY_ID = @companyId
              AND D.IS_FLOW = 1 AND D.IS_END = 0
              AND O.ROLE_ID IN (SELECT ROLE_ID FROM SYS_ROLES WHERE USER_ID = @userId)
            """;
            int count = await connection.ExecuteScalarAsync<int>(sql,
                new { ident = ident, dno = dno, companyId = companyId, userId = userId });
            return count > 0;
        }

        // ---------- 查詢 ----------

        // 待我簽核: documents whose current level is one of the login user's roles
        public async Task<List<PendingRow>> PendingList(string userId)
        {
            using SqlConnection connection = Connect();
            string sql = """
            SELECT D.IDENT AS Ident, P.FORM_CAPTION AS FormCaption, D.DNO AS Dno,
                   O.ITEM AS Level, D.NUMBER_FLOW AS NumberFlow,
                   O.ROLE_ID AS RoleId, R.ROLE_DESC AS RoleDesc,
                   CONVERT(CHAR(10), H.DNO_DATE, 23) AS DnoDate,
                   C.DEBIT_NICK AS DebitNick, H.AMOUNT AS Amount, U.USERNAME AS StaffName,
                   H.DEBIT_LABEL AS DebitLabel, H.CLASS_NAME AS ClassName   -- 2026-12-22 17:00 added
            FROM F_FLOW_DOC AS D
            JOIN F_FLOW_OPINION AS O
              ON O.IDENT = D.IDENT AND O.DNO = D.DNO AND O.COMPANY_ID = D.COMPANY_ID
             AND O.ITEM = D.NUMBER_AGREE + 1
            LEFT JOIN SYS_ROLES AS R ON R.ROLE_ID = O.ROLE_ID
            LEFT JOIN SYS_PROGRAM AS P ON P.FORM_ID = D.IDENT
            -- document data of every program (2026-12-22 17:00 modified: P_PURC_HEAD -> V_FLOW_HEAD)
            LEFT JOIN V_FLOW_HEAD AS H ON H.IDENT = D.IDENT AND H.DNO = D.DNO AND H.COMPANY_ID = D.COMPANY_ID
            LEFT JOIN _T_COMPAY AS C ON C.DEBIT_ID = H.DEBIT_ID
            LEFT JOIN USERS AS U ON U.USERID = H.STAFF_ID
            WHERE D.IS_FLOW = 1 AND D.IS_END = 0
              AND O.ROLE_ID IN (SELECT ROLE_ID FROM SYS_ROLES WHERE USER_ID = @userId)
            ORDER BY D.DNO
            """;
            IEnumerable<PendingRow> rows = await connection.QueryAsync<PendingRow>(sql, new { userId = userId });
            return rows.ToList();
        }

        // 2026-12-22 17:00 added: one document head of any program (V_FLOW_HEAD) + flow status
        // null when not found
        public async Task<FlowDocHead?> GetDocHead(string ident, string dno, string companyId)
        {
            using SqlConnection connection = Connect();
            string sql = """
            SELECT H.IDENT AS Ident, P.FORM_CAPTION AS FormCaption,
                   H.DNO AS Dno, CONVERT(CHAR(10), H.DNO_DATE, 23) AS DnoDate,
                   H.STAFF_ID AS StaffId, U.USERNAME AS StaffName,
                   H.DEBIT_ID AS DebitId, C.DEBIT_NICK AS DebitNick, H.CONTACT AS Contact,
                   H.DEBIT_LABEL AS DebitLabel, H.CLASS_NAME AS ClassName,
                   ISNULL(H.TOTAL, 0) AS Total, ISNULL(H.DISCOUNT, 0) AS Discount,
                   ISNULL(H.TAX, 0) AS Tax, ISNULL(H.AMOUNT, 0) AS Amount,
                   H.REMARK AS Remark,
                   ISNULL(F.IS_FLOW, 0) AS IsFlow, ISNULL(F.IS_END, 0) AS FlowEnd,
                   ISNULL(F.NUMBER_FLOW, 0) AS NumberFlow, ISNULL(F.NUMBER_AGREE, 0) AS NumberAgree,
                   ISNULL(F.NUMBER_NOAGR, 0) AS NumberNoAgree
            FROM V_FLOW_HEAD AS H
            LEFT JOIN SYS_PROGRAM AS P ON P.FORM_ID = H.IDENT
            LEFT JOIN _T_COMPAY AS C ON C.DEBIT_ID = H.DEBIT_ID
            LEFT JOIN USERS AS U ON U.USERID = H.STAFF_ID
            LEFT JOIN F_FLOW_DOC AS F ON F.IDENT = H.IDENT AND F.DNO = H.DNO AND F.COMPANY_ID = H.COMPANY_ID
            WHERE H.IDENT = @ident AND H.DNO = @dno AND H.COMPANY_ID = @companyId
            """;
            return await connection.QueryFirstOrDefaultAsync<FlowDocHead>(sql,
                new { ident = ident, dno = dno, companyId = companyId });
        }

        // 2026-12-22 17:00 added: items of one document of any program (V_FLOW_ITEM)
        // object name + unit come from _O_OBJECT, unit name from 共用選單設定
        public async Task<List<FlowDocItem>> GetDocItems(string ident, string dno, string companyId)
        {
            using SqlConnection connection = Connect();
            string sql = """
            SELECT I.SEQ AS Seq, I.OBJECT_ID AS ObjectId, O.OBJECT_NAME AS ObjectName,
                   O.UNIT AS Unit, CI.CODE_NAME AS UnitName,
                   ISNULL(I.NUM, 0) AS Num, ISNULL(I.PRICE, 0) AS Price,
                   CAST(ROUND(ISNULL(I.NUM, 0) * ISNULL(I.PRICE, 0), 0) AS INT) AS Subtotal,
                   I.REMARK AS Remark
            FROM V_FLOW_ITEM AS I
            LEFT JOIN _O_OBJECT AS O ON O.OBJECT_ID = I.OBJECT_ID
            LEFT JOIN _C_CODE_ITEM AS CI ON CI.COMPANY_ID = I.COMPANY_ID AND CI.TYPE_ID = 'UNIT' AND CI.CODE_ID = O.UNIT
            WHERE I.IDENT = @ident AND I.DNO = @dno AND I.COMPANY_ID = @companyId
            ORDER BY I.SEQ
            """;
            IEnumerable<FlowDocItem> rows = await connection.QueryAsync<FlowDocItem>(sql,
                new { ident = ident, dno = dno, companyId = companyId });
            return rows.ToList();
        }

        // Every level of one document: who must sign, who signed, result
        public async Task<List<OpinionRow>> Opinions(string ident, string dno, string companyId)
        {
            using SqlConnection connection = Connect();
            string sql = """
            SELECT O.ITEM AS Item, O.ROLE_ID AS RoleId, R.ROLE_DESC AS RoleDesc,
                   RU.USERNAME AS RoleUserName,
                   O.IS_AGREE AS IsAgree, O.NO_AGREE AS NoAgree,
                   CAST(O.INSTRUCTIONS AS NVARCHAR(MAX)) AS Instructions,
                   O.SIGN_USER_ID AS SignUserId, SU.USERNAME AS SignUserName,
                   CONVERT(VARCHAR(16), O.SIGN_DATE, 120) AS SignDate
            FROM F_FLOW_OPINION AS O
            LEFT JOIN SYS_ROLES AS R ON R.ROLE_ID = O.ROLE_ID
            LEFT JOIN USERS AS RU ON RU.USERID = R.USER_ID
            LEFT JOIN USERS AS SU ON SU.USERID = O.SIGN_USER_ID
            WHERE O.IDENT = @ident AND O.DNO = @dno AND O.COMPANY_ID = @companyId
            ORDER BY O.ITEM
            """;
            IEnumerable<OpinionRow> rows = await connection.QueryAsync<OpinionRow>(sql,
                new { ident = ident, dno = dno, companyId = companyId });
            return rows.ToList();
        }
    }

    // _P_FLOW_DOC setting of one program
    public class FlowSetting
    {
        public bool SendClosure { get; set; }
        public bool AfterClosure { get; set; }
    }

    // One level of _P_FLOW_STAFF
    public class FlowLevel
    {
        public int Item { get; set; }
        public string RoleId { get; set; } = "";
        public int ConditionOverAmount { get; set; }   // top amount of this level
    }

    // Status of one document (F_FLOW_DOC)
    public class FlowDocRow
    {
        public int NumberFlow { get; set; }
        public int NumberAgree { get; set; }
        public int NumberNoAgree { get; set; }
        public bool IsFlow { get; set; }
        public bool IsEnd { get; set; }
    }

    // One row of 待我簽核
    public class PendingRow
    {
        public string Ident { get; set; } = "";
        public string? FormCaption { get; set; }   // 採購申請
        public string Dno { get; set; } = "";
        public int Level { get; set; }             // current level
        public int NumberFlow { get; set; }        // all levels
        public string? RoleId { get; set; }
        public string? RoleDesc { get; set; }
        public string? DnoDate { get; set; }
        public string? DebitNick { get; set; }
        public int? Amount { get; set; }
        public string? StaffName { get; set; }
        public string? DebitLabel { get; set; }    // 供應商 / 客戶 (2026-12-22 17:00 added)
        public string? ClassName { get; set; }     // 出貨 / 退貨, null = no class (2026-12-22 17:00 added)
    }

    // 2026-12-22 17:00 added: one document head of any program (V_FLOW_HEAD) + flow status
    public class FlowDocHead
    {
        public string Ident { get; set; } = "";     // MASP001, MASP002 ...
        public string? FormCaption { get; set; }    // 採購申請, 出貨申請 ...
        public string Dno { get; set; } = "";
        public string? DnoDate { get; set; }
        public string? StaffId { get; set; }
        public string? StaffName { get; set; }
        public string? DebitId { get; set; }
        public string? DebitNick { get; set; }
        public string? Contact { get; set; }
        public string? DebitLabel { get; set; }     // 供應商 / 客戶
        public string? ClassName { get; set; }      // 出貨 / 退貨, null = no class
        public int Total { get; set; }
        public int Discount { get; set; }
        public int Tax { get; set; }
        public int Amount { get; set; }
        public string? Remark { get; set; }
        // flow status (F_FLOW_DOC), same names as PurchaseHeadRow -> FlowBadge.vue works
        public bool IsFlow { get; set; }
        public bool FlowEnd { get; set; }
        public int NumberFlow { get; set; }
        public int NumberAgree { get; set; }
        public int NumberNoAgree { get; set; }
    }

    // 2026-12-22 17:00 added: one item of any program (V_FLOW_ITEM)
    public class FlowDocItem
    {
        public int Seq { get; set; }
        public string? ObjectId { get; set; }
        public string? ObjectName { get; set; }
        public string? Unit { get; set; }
        public string? UnitName { get; set; }
        public double Num { get; set; }
        public double Price { get; set; }
        public int Subtotal { get; set; }
        public string? Remark { get; set; }
    }

    // One level of F_FLOW_OPINION (簽核紀錄)
    public class OpinionRow
    {
        public int Item { get; set; }
        public string? RoleId { get; set; }
        public string? RoleDesc { get; set; }
        public string? RoleUserName { get; set; }  // who has this role now
        public bool IsAgree { get; set; }
        public bool NoAgree { get; set; }
        public string? Instructions { get; set; }
        public string? SignUserId { get; set; }
        public string? SignUserName { get; set; }  // who really signed
        public string? SignDate { get; set; }
    }
}
