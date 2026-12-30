// 2026-12-22 17:00 added: 出貨申請 (B_SALE_HEAD 單頭 / B_SALE_ITEM 單身) - Dapper SQL for MASSaleController
//   Same as PurchaseRepository, plus CLASS (1 = 出貨, 0 = 退貨).
//   The money in the tables is ALWAYS positive; the list reads V_B_SALE_HEAD
//   to get SIGN_AMOUNT (退貨 = negative). See Database/28_sale.sql.
//   Unit is not saved, it comes from _O_OBJECT.UNIT.
//   The flow status of each document comes from F_FLOW_DOC (see FlowRepository)
using Dapper;
using Microsoft.Data.SqlClient;

namespace coreERP.Services
{
    public class SaleRepository
    {
        // all sale documents are company A for now
        public const string CompanyId = "A";

        private readonly IConfiguration _configuration;

        public SaleRepository(IConfiguration configuration)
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
        // 作廢 = 不同意 = NumberNoAgree > 0 (F_FLOW_DOC)
        public async Task<List<SaleHeadRow>> List(string keyword)
        {
            using SqlConnection connection = Connect();
            string sql = """
            SELECT H.DNO AS Dno, CONVERT(CHAR(10), H.DNO_DATE, 23) AS DnoDate,
                   CAST(ISNULL(H.CLASS, 1) AS INT) AS Class, H.CLASS_NAME AS ClassName,
                   H.STAFF_ID AS StaffId, U.USERNAME AS StaffName,
                   H.DEBIT_ID AS DebitId, C.DEBIT_NICK AS DebitNick, H.CONTACT AS Contact,
                   ISNULL(H.TOTAL, 0) AS Total, ISNULL(H.DISCOUNT, 0) AS Discount,
                   ISNULL(H.TAX, 0) AS Tax, ISNULL(H.AMOUNT, 0) AS Amount,
                   ISNULL(H.SIGN_AMOUNT, 0) AS SignAmount,
                   B.CLASS_ID AS ClassId, P.CLASS_NAME AS ObjClassName,   -- 2026-12-24 18:30 added: 物件分類
                   H.REMARK AS Remark,
                   ISNULL(F.IS_FLOW, 0) AS IsFlow, ISNULL(F.IS_END, 0) AS FlowEnd,
                   ISNULL(F.NUMBER_FLOW, 0) AS NumberFlow, ISNULL(F.NUMBER_AGREE, 0) AS NumberAgree,
                   ISNULL(F.NUMBER_NOAGR, 0) AS NumberNoAgree
            FROM V_B_SALE_HEAD AS H
            LEFT JOIN _T_COMPAY AS C ON C.DEBIT_ID = H.DEBIT_ID
            LEFT JOIN USERS AS U ON U.USERID = H.STAFF_ID
            -- 2026-12-24 18:30 added: CLASS_ID is not in V_B_SALE_HEAD -> read it from the table
            LEFT JOIN B_SALE_HEAD AS B ON B.DNO = H.DNO AND B.COMPANY_ID = H.COMPANY_ID
            LEFT JOIN _P_OBJCLS AS P ON P.CLASS_ID = B.CLASS_ID
            LEFT JOIN F_FLOW_DOC AS F ON F.IDENT = 'MASP002' AND F.DNO = H.DNO AND F.COMPANY_ID = H.COMPANY_ID
            WHERE H.COMPANY_ID = @companyId
              AND (@keyword = ''
                    OR H.DNO        LIKE '%' + @keyword + '%'
                    OR H.DEBIT_ID   LIKE '%' + @keyword + '%'
                    OR C.DEBIT_NICK LIKE '%' + @keyword + '%'
                    OR H.CONTACT    LIKE '%' + @keyword + '%')
            ORDER BY H.DNO DESC
            """;
            IEnumerable<SaleHeadRow> rows = await connection.QueryAsync<SaleHeadRow>(sql,
                new { companyId = CompanyId, keyword = keyword }
            );
            return rows.ToList();
        }

        // ---------- one document ----------

        // One head, null when not found
        public async Task<SaleHeadRow?> GetHead(string dno)
        {
            List<SaleHeadRow> rows = await List("");
            return rows.FirstOrDefault(row => row.Dno == dno);
        }

        // Items of one document (object name + unit from _O_OBJECT, unit name from 共用選單設定)
        public async Task<List<SaleItemRow>> GetItems(string dno)
        {
            using SqlConnection connection = Connect();
            string sql = """
            SELECT I.SEQ AS Seq, I.OBJECT_ID AS ObjectId, O.OBJECT_NAME AS ObjectName,
                   I.NUM AS Num, O.UNIT AS Unit, C.CODE_NAME AS UnitName, I.PRICE AS Price,
                   CAST(ROUND(I.NUM * I.PRICE, 0) AS INT) AS Subtotal,
                   CAST(I.REMARK AS NVARCHAR(MAX)) AS Remark
            FROM B_SALE_ITEM AS I
            LEFT JOIN _O_OBJECT AS O ON O.OBJECT_ID = I.OBJECT_ID
            LEFT JOIN _C_CODE_ITEM AS C ON C.COMPANY_ID = @companyId AND C.TYPE_ID = 'UNIT' AND C.CODE_ID = O.UNIT
            WHERE I.DNO = @dno AND I.COMPANY_ID = @companyId
            ORDER BY I.SEQ
            """;
            IEnumerable<SaleItemRow> rows = await connection.QueryAsync<SaleItemRow>(sql,
                new { dno = dno, companyId = CompanyId }
            );
            return rows.ToList();
        }

        // ---------- options of the select boxes ----------

        // Customers (_T_CPYCLS CLASS_ID = 'A')
        public async Task<List<CustomerOption>> CustomerOptions()
        {
            using SqlConnection connection = Connect();
            string sql = """
            SELECT C.DEBIT_ID AS DebitId, C.DEBIT_NICK AS DebitNick, C.CONTACT AS Contact
            FROM _T_COMPAY AS C
            JOIN _T_CPYCLS AS L ON L.DEBIT_ID = C.DEBIT_ID
            WHERE L.CLASS_ID = 'A' AND ISNULL(C.IS_STOP, 0) = 0
            ORDER BY C.DEBIT_ID
            """;
            IEnumerable<CustomerOption> rows = await connection.QueryAsync<CustomerOption>(sql);
            return rows.ToList();
        }

        // Objects that are not stopped (+ unit name from 共用選單設定)
        // 2026-12-24 18:30 modified: one row for each object + class (_O_OBJCLS), same as 採購申請,
        //   the page shows only the objects of the class on the head
        public async Task<List<ObjectOption>> ObjectOptions()
        {
            using SqlConnection connection = Connect();
            string sql = """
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
                new { companyId = CompanyId });
            return rows.ToList();
        }

        // 2026-12-24 18:30 added: is this object in this class (_O_OBJCLS, all not stopped)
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
        public async Task<string> Insert(SaleHeadRow head, List<SaleItemRow> items)
        {
            using SqlConnection connection = Connect();
            await connection.OpenAsync();
            using SqlTransaction transaction = connection.BeginTransaction();

            // next number of this month, e.g. 2026120011
            // UPDLOCK + HOLDLOCK: two users saving at the same time do not get the same number
            string prefix = DateTime.Today.ToString("yyyyMM");
            string sqlMax = """
            SELECT MAX(DNO) FROM B_SALE_HEAD WITH (UPDLOCK, HOLDLOCK)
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
            -- 2026-12-24 18:30 modified: + CLASS_ID (物件分類)
            -- 2026-12-29 10:10 modified: + FUN_ID (傳票類型)
            INSERT INTO B_SALE_HEAD (DNO, COMPANY_ID, DNO_DATE, STAFF_ID, CLASS, CLASS_ID, FUN_ID, DEBIT_ID, CONTACT,
                                     TOTAL, DISCOUNT, TAX, AMOUNT, REMARK)
            VALUES (@Dno, @CompanyId, @DnoDate, @StaffId, @Class, @ClassId, @FunId, @DebitId, @Contact,
                    @Total, @Discount, @Tax, @Amount, @Remark)
            """;
            await connection.ExecuteAsync(sqlHead, HeadParameters(head), transaction);

            await InsertItems(connection, transaction, head.Dno, items);

            transaction.Commit();
            return head.Dno;
        }

        // Change a document: update head, delete old items, insert new items (one transaction)
        public async Task<bool> Update(SaleHeadRow head, List<SaleItemRow> items)
        {
            using SqlConnection connection = Connect();
            await connection.OpenAsync();
            using SqlTransaction transaction = connection.BeginTransaction();

            string sqlHead = """
            UPDATE B_SALE_HEAD SET
                DNO_DATE = @DnoDate, CLASS = @Class, CLASS_ID = @ClassId,   -- 2026-12-24 18:30 modified: + CLASS_ID
                FUN_ID = @FunId,   -- 2026-12-29 10:10 added: 傳票類型 (出貨 <-> 退貨 may change)
                DEBIT_ID = @DebitId, CONTACT = @Contact,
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
                "DELETE FROM B_SALE_ITEM WHERE DNO = @dno AND COMPANY_ID = @companyId",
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
            DELETE FROM B_SALE_ITEM WHERE DNO = @dno AND COMPANY_ID = @companyId;
            DELETE FROM B_SALE_HEAD WHERE DNO = @dno AND COMPANY_ID = @companyId;
            """;
            int affected = await connection.ExecuteAsync(sql, new { dno = dno, companyId = CompanyId });
            return affected > 0;
        }

        // Items are numbered again 1, 2, 3 ... (rows may be removed on the page)
        // UNIT is not saved (it comes from _O_OBJECT), SUBTOTAL is not saved (= ROUND(NUM * PRICE, 0))
        private async Task InsertItems(SqlConnection connection, SqlTransaction transaction,
            string dno, List<SaleItemRow> items)
        {
            string sql = """
            INSERT INTO B_SALE_ITEM (DNO, COMPANY_ID, SEQ, OBJECT_ID, NUM, PRICE, REMARK)
            VALUES (@Dno, @CompanyId, @Seq, @ObjectId, @Num, @Price, @Remark)
            """;

            int seqNo = 1;
            foreach (SaleItemRow item in items)
            {
                await connection.ExecuteAsync(sql, new
                {
                    Dno = dno,
                    CompanyId = CompanyId,
                    Seq = seqNo,
                    item.ObjectId,
                    item.Num,
                    item.Price,
                    item.Remark
                }, transaction);
                seqNo++;
            }
        }

        // the head values used by INSERT / UPDATE
        private object HeadParameters(SaleHeadRow head)
        {
            return new
            {
                head.Dno,
                CompanyId = CompanyId,
                head.DnoDate,
                head.StaffId,
                head.Class,
                head.ClassId,   // 2026-12-24 18:30 added
                head.FunId,     // 2026-12-29 10:10 added
                head.DebitId,
                head.Contact,
                head.Total,
                head.Discount,
                head.Tax,
                head.Amount,
                head.Remark
            };
        }
    }

    // One head of B_SALE_HEAD (+ customer name, staff name, flow status)
    public class SaleHeadRow
    {
        public string Dno { get; set; } = "";       // 出貨單號 (new = "")
        public string? DnoDate { get; set; }        // 單據日期 yyyy-MM-dd
        public int Class { get; set; } = 1;         // 類別: 1 = 出貨, 0 = 退貨
        public string? ClassName { get; set; }      // 出貨 / 退貨 (list only)
        public string? ClassId { get; set; }        // 2026-12-24 18:30 added: 物件分類 (_P_OBJCLS.CLASS_ID)
        public string? ObjClassName { get; set; }   // 2026-12-24 18:30 added: 物件分類名稱 (ClassName is 出貨 / 退貨)
        public string? FunId { get; set; }          // 2026-12-29 10:10 added: 傳票類型 (set by the server when saving)
        public string? StaffId { get; set; }        // 業務人員 (USERS.USERID)
        public string? StaffName { get; set; }
        public string? DebitId { get; set; }        // 客戶
        public string? DebitNick { get; set; }
        public string? Contact { get; set; }        // 聯絡人
        public int Total { get; set; }              // 小計 (always positive)
        public int Discount { get; set; }           // 折扣
        public int Tax { get; set; }                // 稅額
        public int Amount { get; set; }             // 總計 (used by the flow)
        public int SignAmount { get; set; }         // 總計 with sign, 退貨 = negative (list only, V_B_SALE_HEAD)
        public string? Remark { get; set; }
        // flow status (F_FLOW_DOC)
        public bool IsFlow { get; set; }            // 已送簽
        public bool FlowEnd { get; set; }           // 簽核結束
        public int NumberFlow { get; set; }
        public int NumberAgree { get; set; }
        public int NumberNoAgree { get; set; }      // > 0 = 不同意 = 作廢
    }

    // One row of B_SALE_ITEM
    public class SaleItemRow
    {
        public int Seq { get; set; }                // 項次
        public string? ObjectId { get; set; }       // 物件編號
        public string? ObjectName { get; set; }
        public double Num { get; set; }             // 數量 (always positive)
        public string? Unit { get; set; }           // 單位 (from _O_OBJECT.UNIT, not saved)
        public string? UnitName { get; set; }       // 單位名稱 (_C_CODE_ITEM.CODE_NAME)
        public double Price { get; set; }           // 單價
        public int Subtotal { get; set; }           // 小計 = ROUND(Num * Price), not a column
        public string? Remark { get; set; }
    }

    // What the Vue page sends when saving (head + items)
    public class SaleSaveModel
    {
        public SaleHeadRow Head { get; set; } = new SaleHeadRow();
        public List<SaleItemRow> Items { get; set; } = new List<SaleItemRow>();
    }

    public class CustomerOption
    {
        public string DebitId { get; set; } = "";
        public string? DebitNick { get; set; }
        public string? Contact { get; set; }
    }
}
