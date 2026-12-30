// 2026-12-18 15:30 added: 採購申請 (P_PURC_HEAD 單頭 / P_PURC_ITEM 單身) - Dapper SQL for MASPurchaseController
//   The flow status of each document comes from F_FLOW_DOC (see FlowRepository)
using Dapper;
using Microsoft.Data.SqlClient;

namespace coreERP.Services
{
    public class PurchaseRepository
    {
        // all purchase documents are company A for now
        public const string CompanyId = "A";

        private readonly IConfiguration _configuration;

        public PurchaseRepository(IConfiguration configuration)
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

        // ---------- list ----------

        // All heads (or the ones that match the keyword) + flow status
        public async Task<List<PurchaseHeadRow>> List(string keyword)
        {
            using SqlConnection connection = Connect();
            string sql = """
            -- 2026-12-22 17:00 modified: DEPT_ID, [END], VOID removed from P_PURC_HEAD
            --   作廢 = 不同意, comes from F_FLOW_DOC (NUMBER_NOAGR > 0)
            SELECT H.DNO AS Dno, CONVERT(CHAR(10), H.DNO_DATE, 23) AS DnoDate,
                   H.STAFF_ID AS StaffId, U.USERNAME AS StaffName,
                   H.DEBIT_ID AS DebitId, C.DEBIT_NICK AS DebitNick, H.CONTACT AS Contact,
                   H.CLASS_ID AS ClassId, P.CLASS_NAME AS ClassName,   -- 2026-12-24 17:00 added: 物件分類
                   H.TOTAL AS Total, H.DISCOUNT AS Discount, H.TAX AS Tax, H.AMOUNT AS Amount,
                   CAST(H.REMARK AS NVARCHAR(MAX)) AS Remark,
                   ISNULL(F.IS_FLOW, 0) AS IsFlow, ISNULL(F.IS_END, 0) AS FlowEnd,
                   ISNULL(F.NUMBER_FLOW, 0) AS NumberFlow, ISNULL(F.NUMBER_AGREE, 0) AS NumberAgree,
                   ISNULL(F.NUMBER_NOAGR, 0) AS NumberNoAgree
            FROM P_PURC_HEAD AS H
            LEFT JOIN _T_COMPAY AS C ON C.DEBIT_ID = H.DEBIT_ID
            LEFT JOIN USERS AS U ON U.USERID = H.STAFF_ID
            LEFT JOIN _P_OBJCLS AS P ON P.CLASS_ID = H.CLASS_ID   -- 2026-12-24 17:00 added
            -- 2026-12-21 11:30 modified: P_PURC -> MASP001
            LEFT JOIN F_FLOW_DOC AS F ON F.IDENT = 'MASP001' AND F.DNO = H.DNO AND F.COMPANY_ID = H.COMPANY_ID
            WHERE H.COMPANY_ID = @companyId
              AND (@keyword = ''
                    OR H.DNO        LIKE '%' + @keyword + '%'
                    OR H.DEBIT_ID   LIKE '%' + @keyword + '%'
                    OR C.DEBIT_NICK LIKE '%' + @keyword + '%'
                    OR H.CONTACT    LIKE '%' + @keyword + '%')
            ORDER BY H.DNO DESC
            """;
            IEnumerable<PurchaseHeadRow> rows = await connection.QueryAsync<PurchaseHeadRow>(sql,
                new { companyId = CompanyId, keyword = keyword }
            );
            return rows.ToList();
        }

        // ---------- one document ----------

        // One head, null when not found
        public async Task<PurchaseHeadRow?> GetHead(string dno)
        {
            List<PurchaseHeadRow> rows = await List("");
            return rows.FirstOrDefault(row => row.Dno == dno);
        }

        // Items of one document (object name comes from _O_OBJECT)
        public async Task<List<PurchaseItemRow>> GetItems(string dno)
        {
            using SqlConnection connection = Connect();
            string sql = """
            -- 2026-12-22 09:36 modified: ITEM -> SEQ, SUBTOTAL column removed = ROUND(NUM * PRICE, 0)
            -- 2026-12-22 16:10 modified: P_PURC_ITEM has no UNIT, unit comes from _O_OBJECT (+ name from 共用選單設定)
            -- 2026-12-24 17:00 modified: CLASS_ID moved to P_PURC_HEAD
            SELECT I.SEQ AS Seq, I.OBJECT_ID AS ObjectId, O.OBJECT_NAME AS ObjectName,
                   I.NUM AS Num, O.UNIT AS Unit, C.CODE_NAME AS UnitName, I.PRICE AS Price,
                   CAST(ROUND(I.NUM * I.PRICE, 0) AS INT) AS Subtotal,
                   CAST(I.REMARK AS NVARCHAR(MAX)) AS Remark
            FROM P_PURC_ITEM AS I
            LEFT JOIN _O_OBJECT AS O ON O.OBJECT_ID = I.OBJECT_ID
            LEFT JOIN _C_CODE_ITEM AS C ON C.COMPANY_ID = @companyId AND C.TYPE_ID = 'UNIT' AND C.CODE_ID = O.UNIT
            WHERE I.DNO = @dno AND I.COMPANY_ID = @companyId
            ORDER BY I.SEQ
            """;
            IEnumerable<PurchaseItemRow> rows = await connection.QueryAsync<PurchaseItemRow>(sql,
                new { dno = dno, companyId = CompanyId }
            );
            return rows.ToList();
        }

        // ---------- options of the select boxes ----------

        // Suppliers (_T_CPYCLS CLASS_ID = 'B')
        public async Task<List<SupplierOption>> SupplierOptions()
        {
            using SqlConnection connection = Connect();
            string sql = """
            SELECT C.DEBIT_ID AS DebitId, C.DEBIT_NICK AS DebitNick, C.CONTACT AS Contact
            FROM _T_COMPAY AS C
            JOIN _T_CPYCLS AS L ON L.DEBIT_ID = C.DEBIT_ID
            WHERE L.CLASS_ID = 'B' AND ISNULL(C.IS_STOP, 0) = 0
            ORDER BY C.DEBIT_ID
            """;
            IEnumerable<SupplierOption> rows = await connection.QueryAsync<SupplierOption>(sql);
            return rows.ToList();
        }

        // 2026-12-24 18:00 removed: ClassOptions() -> FormClassRepository.ClassOptions(formId, keepClassId)
        //   (only the classes set for the form in 表單物件分類設定)

        // Objects that are not stopped
        // 2026-12-24 16:00 modified: one row for each object + class (_O_OBJCLS),
        //   the page shows only the objects of the chosen class
        public async Task<List<ObjectOption>> ObjectOptions()
        {
            using SqlConnection connection = Connect();
            string sql = """
            -- 2026-12-22 16:10 modified: + unit name from 共用選單設定 (_C_CODE_ITEM)
            SELECT L.CLASS_ID AS ClassId,
                   O.OBJECT_ID AS ObjectId, O.OBJECT_NAME AS ObjectName, O.UNIT AS Unit, C.CODE_NAME AS UnitName
            FROM _O_OBJCLS AS L
            JOIN _O_OBJECT AS O ON O.OBJECT_ID = L.OBJECT_ID
            LEFT JOIN _C_CODE_ITEM AS C ON C.COMPANY_ID = @companyId AND C.TYPE_ID = 'UNIT' AND C.CODE_ID = O.UNIT
            WHERE ISNULL(O.IS_STOP, 0) = 0
              AND ISNULL(L.IS_STOP, 0) = 0
            ORDER BY L.CLASS_ID, O.OBJECT_ID
            """;
            IEnumerable<ObjectOption> rows = await connection.QueryAsync<ObjectOption>(sql,
                new { companyId = CompanyId });   // 2026-12-22 16:10 modified
            return rows.ToList();
        }

        // 2026-12-24 16:00 added: is this object in this class (_O_OBJCLS, both not stopped)
        public async Task<bool> ObjectInClass(string objectId, string classId)
        {
            using SqlConnection connection = Connect();
            string sql = """
            SELECT COUNT(*)
            FROM _O_OBJCLS AS L
            JOIN _O_OBJECT AS O ON O.OBJECT_ID = L.OBJECT_ID
            JOIN _P_OBJCLS AS P ON P.CLASS_ID = L.CLASS_ID
            WHERE L.OBJECT_ID = @objectId AND L.CLASS_ID = @classId
              AND ISNULL(O.IS_STOP, 0) = 0
              AND ISNULL(L.IS_STOP, 0) = 0
              AND ISNULL(P.IS_STOP, 0) = 0
            """;
            int count = await connection.ExecuteScalarAsync<int>(sql,
                new { objectId = objectId, classId = classId });
            return count > 0;
        }

        // ---------- save ----------

        // New document: get a new DNO (yyyyMM + 4 digits), save head + items in one transaction.
        // Return the new DNO.
        public async Task<string> Insert(PurchaseHeadRow head, List<PurchaseItemRow> items)
        {
            using SqlConnection connection = Connect();
            await connection.OpenAsync();
            using SqlTransaction transaction = connection.BeginTransaction();

            // next number of this month, e.g. 2026120011
            // UPDLOCK + HOLDLOCK: two users saving at the same time do not get the same number
            string prefix = DateTime.Today.ToString("yyyyMM");
            string sqlMax = """
            SELECT MAX(DNO) FROM P_PURC_HEAD WITH (UPDLOCK, HOLDLOCK)
            WHERE COMPANY_ID = @companyId AND DNO LIKE @prefix + '%'
            """;
            string? maxDno = await connection.ExecuteScalarAsync<string?>(sqlMax,
                new { companyId = CompanyId, prefix = prefix }, transaction);

            int seq = 1;
            if (maxDno != null)
            {
                seq = int.Parse(maxDno.Substring(6)) + 1;
            }
            head.Dno = prefix + seq.ToString("0000");

            string sqlHead = """
            -- 2026-12-22 17:00 modified: DEPT_ID, [END], VOID removed; FUN_ID stays NULL for now
            -- 2026-12-24 17:00 modified: + CLASS_ID
            INSERT INTO P_PURC_HEAD (DNO, COMPANY_ID, DNO_DATE, STAFF_ID, DEBIT_ID, CONTACT, CLASS_ID,
                                     TOTAL, DISCOUNT, TAX, AMOUNT, REMARK)
            VALUES (@Dno, @CompanyId, @DnoDate, @StaffId, @DebitId, @Contact, @ClassId,
                    @Total, @Discount, @Tax, @Amount, @Remark)
            """;
            await connection.ExecuteAsync(sqlHead, HeadParameters(head), transaction);

            await InsertItems(connection, transaction, head.Dno, items);

            transaction.Commit();
            return head.Dno;
        }

        // Change a document: update head, delete old items, insert new items (one transaction)
        public async Task<bool> Update(PurchaseHeadRow head, List<PurchaseItemRow> items)
        {
            using SqlConnection connection = Connect();
            await connection.OpenAsync();
            using SqlTransaction transaction = connection.BeginTransaction();

            string sqlHead = """
            UPDATE P_PURC_HEAD SET
                DNO_DATE = @DnoDate, DEBIT_ID = @DebitId, CONTACT = @Contact,   -- 2026-12-22 17:00 modified: DEPT_ID removed
                CLASS_ID = @ClassId,   -- 2026-12-24 17:00 added
                TOTAL = @Total, DISCOUNT = @Discount, TAX = @Tax, AMOUNT = @Amount, REMARK = @Remark
            WHERE DNO = @Dno AND COMPANY_ID = @CompanyId
            """;
            int affected = await connection.ExecuteAsync(sqlHead, HeadParameters(head), transaction);
            if (affected == 0)
            {
                transaction.Rollback();
                return false;
            }

            await connection.ExecuteAsync(
                "DELETE FROM P_PURC_ITEM WHERE DNO = @dno AND COMPANY_ID = @companyId",
                new { dno = head.Dno, companyId = CompanyId }, transaction);

            await InsertItems(connection, transaction, head.Dno, items);

            transaction.Commit();
            return true;
        }

        // Delete head + items
        public async Task<bool> Delete(string dno)
        {
            using SqlConnection connection = Connect();
            string sql = """
            DELETE FROM P_PURC_ITEM WHERE DNO = @dno AND COMPANY_ID = @companyId;
            DELETE FROM P_PURC_HEAD WHERE DNO = @dno AND COMPANY_ID = @companyId;
            """;
            int affected = await connection.ExecuteAsync(sql, new { dno = dno, companyId = CompanyId });
            return affected > 0;
        }

        // Items are numbered again 1, 2, 3 ... (rows may be removed on the page)
        private async Task InsertItems(SqlConnection connection, SqlTransaction transaction,
            string dno, List<PurchaseItemRow> items)
        {
            // 2026-12-22 09:36 modified: ITEM -> SEQ, SUBTOTAL is not saved any more
            string sql = """
            -- 2026-12-22 16:10 modified: UNIT is not saved (P_PURC_ITEM has no UNIT, it comes from _O_OBJECT)
            -- 2026-12-24 17:00 modified: CLASS_ID moved to P_PURC_HEAD
            INSERT INTO P_PURC_ITEM (DNO, COMPANY_ID, SEQ, OBJECT_ID, NUM, PRICE, REMARK)
            VALUES (@Dno, @CompanyId, @Seq, @ObjectId, @Num, @Price, @Remark)
            """;

            int seqNo = 1;
            foreach (PurchaseItemRow item in items)
            {
                await connection.ExecuteAsync(sql, new
                {
                    Dno = dno,
                    CompanyId = CompanyId,
                    Seq = seqNo,
                    item.ObjectId,
                    item.Num,
                    item.Price,   // 2026-12-22 16:10 modified: item.Unit removed
                    item.Remark
                }, transaction);
                seqNo++;
            }
        }

        // the head values used by INSERT / UPDATE
        private object HeadParameters(PurchaseHeadRow head)
        {
            return new
            {
                head.Dno,
                CompanyId = CompanyId,
                head.DnoDate,   // 2026-12-22 17:00 modified: head.DeptId removed
                head.StaffId,
                head.DebitId,
                head.Contact,
                head.ClassId,   // 2026-12-24 17:00 added
                head.Total,
                head.Discount,
                head.Tax,
                head.Amount,
                head.Remark
            };
        }
    }

    // One head of P_PURC_HEAD (+ supplier name, staff name, flow status)
    public class PurchaseHeadRow
    {
        public string Dno { get; set; } = "";       // 採購單號 (new = "")
        public string? DnoDate { get; set; }        // 單據日期 yyyy-MM-dd
        // 2026-12-22 17:00 modified: DeptId removed (P_PURC_HEAD has no DEPT_ID)
        public string? StaffId { get; set; }        // 採購人員 (USERS.USERID)
        public string? StaffName { get; set; }
        public string? DebitId { get; set; }        // 供應商
        public string? DebitNick { get; set; }
        public string? Contact { get; set; }        // 聯絡人
        public string? ClassId { get; set; }        // 物件分類 (2026-12-24 17:00 added: all items are objects of this class)
        public string? ClassName { get; set; }      // 分類名稱 (2026-12-24 17:00 added: _P_OBJCLS.CLASS_NAME)
        public int Total { get; set; }              // 小計
        public int Discount { get; set; }           // 折扣
        public int Tax { get; set; }                // 稅額
        public int Amount { get; set; }             // 總計 (used by the flow)
        public string? Remark { get; set; }
        // 2026-12-22 17:00 modified: IsEnd / IsVoid removed, 作廢 = NumberNoAgree > 0 (F_FLOW_DOC)
        // flow status (F_FLOW_DOC)
        public bool IsFlow { get; set; }            // 已送簽
        public bool FlowEnd { get; set; }           // 簽核結束
        public int NumberFlow { get; set; }
        public int NumberAgree { get; set; }
        public int NumberNoAgree { get; set; }
    }

    // One row of P_PURC_ITEM
    public class PurchaseItemRow
    {
        public int Seq { get; set; }                // 項次 (2026-12-22 09:36 modified: Item -> Seq)
        public string? ObjectId { get; set; }       // 物件編號
        public string? ObjectName { get; set; }
        public double Num { get; set; }             // 數量
        public string? Unit { get; set; }           // 單位 (2026-12-22 16:10 modified: from _O_OBJECT.UNIT, not saved)
        public string? UnitName { get; set; }       // 單位名稱 (2026-12-22 16:10 added: _C_CODE_ITEM.CODE_NAME)
        public double Price { get; set; }           // 單價
        public int Subtotal { get; set; }           // 小計 = ROUND(Num * Price), not a column (2026-12-22 09:36 modified)
        public string? Remark { get; set; }
    }

    // What the Vue page sends when saving (head + items)
    public class PurchaseSaveModel
    {
        public PurchaseHeadRow Head { get; set; } = new PurchaseHeadRow();
        public List<PurchaseItemRow> Items { get; set; } = new List<PurchaseItemRow>();
    }

    public class SupplierOption
    {
        public string DebitId { get; set; } = "";
        public string? DebitNick { get; set; }
        public string? Contact { get; set; }
    }

    public class ObjectOption
    {
        public string? ClassId { get; set; }        // 2026-12-24 16:00 added: 物件分類 (_O_OBJCLS)
        public string ObjectId { get; set; } = "";
        public string? ObjectName { get; set; }
        public string? Unit { get; set; }
        public string? UnitName { get; set; }       // 2026-12-22 16:10 added
    }
}
