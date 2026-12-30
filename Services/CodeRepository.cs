// 2026-12-22 15:00 added: 共用選單設定 (BSSP002) - Dapper SQL for BASCodeController
//   Master (主檔) : _C_CODE_HEAD = code types, e.g. UNIT 單位, SEX 性別
//   Detail (明細) : _C_CODE_ITEM = codes of one type, e.g. UNIT -> KG, BOX, PC
//   COMPANY_ID is always 'A' for now (CLAUDE.md rule 16)
//   Page labels come from MS_Description of the columns (CLAUDE.md rule 17)
//   Options() / IsValid() are for the other programs (dropdown + check before saving)
using Dapper;
using Microsoft.Data.SqlClient;

namespace coreERP.Services
{
    public class CodeRepository
    {
        public const string CompanyId = "A";

        private readonly IConfiguration _configuration;

        public CodeRepository(IConfiguration configuration)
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

        // ---------- labels (MS_Description) ----------

        // Column name + its MS_Description, e.g. { ColumnName = "TYPE_ID", Label = "類別代號" }
        public async Task<List<ColumnLabel>> ColumnLabels(string tableName)
        {
            using SqlConnection connection = Connect();
            string sql = """
            SELECT c.name AS ColumnName, CAST(ep.value AS NVARCHAR(200)) AS Label
            FROM sys.columns AS c
            JOIN sys.extended_properties AS ep
              ON ep.major_id = c.object_id AND ep.minor_id = c.column_id AND ep.name = 'MS_Description'
            WHERE c.object_id = OBJECT_ID(@tableName)
            """;
            IEnumerable<ColumnLabel> rows = await connection.QueryAsync<ColumnLabel>(sql,
                new { tableName = "dbo." + tableName });
            return rows.ToList();
        }

        // ==================== Master: _C_CODE_HEAD ====================

        // All code types + how many codes each one has
        public async Task<List<CodeHeadRow>> HeadList()
        {
            using SqlConnection connection = Connect();
            string sql = """
            SELECT h.TYPE_ID AS TypeId, h.TYPE_NAME AS TypeName, h.REMARK AS Remark,
                   (SELECT COUNT(*) FROM _C_CODE_ITEM i
                    WHERE i.COMPANY_ID = h.COMPANY_ID AND i.TYPE_ID = h.TYPE_ID) AS ItemCount
            FROM _C_CODE_HEAD h
            WHERE h.COMPANY_ID = @companyId
            ORDER BY h.TYPE_ID
            """;
            IEnumerable<CodeHeadRow> rows = await connection.QueryAsync<CodeHeadRow>(sql,
                new { companyId = CompanyId });
            return rows.ToList();
        }

        public async Task<bool> HeadExists(string typeId)
        {
            using SqlConnection connection = Connect();
            string sql = "SELECT COUNT(*) FROM _C_CODE_HEAD WHERE COMPANY_ID = @companyId AND TYPE_ID = @typeId";
            int count = await connection.ExecuteScalarAsync<int>(sql,
                new { companyId = CompanyId, typeId = typeId });
            return count > 0;
        }

        public async Task HeadInsert(CodeHeadRow row)
        {
            using SqlConnection connection = Connect();
            string sql = """
            INSERT INTO _C_CODE_HEAD (COMPANY_ID, TYPE_ID, TYPE_NAME, REMARK)
            VALUES (@companyId, @typeId, @typeName, @remark)
            """;
            await connection.ExecuteAsync(sql, new
            {
                companyId = CompanyId,
                typeId = row.TypeId,
                typeName = row.TypeName,
                remark = row.Remark
            });
        }

        // TYPE_ID does not change
        public async Task<bool> HeadUpdate(CodeHeadRow row)
        {
            using SqlConnection connection = Connect();
            string sql = """
            UPDATE _C_CODE_HEAD SET
            TYPE_NAME = @typeName,
            REMARK = @remark
            WHERE COMPANY_ID = @companyId AND TYPE_ID = @typeId
            """;
            int affected = await connection.ExecuteAsync(sql, new
            {
                companyId = CompanyId,
                typeId = row.TypeId,
                typeName = row.TypeName,
                remark = row.Remark
            });
            return affected > 0;
        }

        // Delete one type and all its codes (in one transaction)
        public async Task<bool> HeadDelete(string typeId)
        {
            using SqlConnection connection = Connect();
            await connection.OpenAsync();
            using SqlTransaction transaction = connection.BeginTransaction();

            object param = new { companyId = CompanyId, typeId = typeId };

            await connection.ExecuteAsync(
                "DELETE FROM _C_CODE_ITEM WHERE COMPANY_ID = @companyId AND TYPE_ID = @typeId",
                param, transaction);
            int affected = await connection.ExecuteAsync(
                "DELETE FROM _C_CODE_HEAD WHERE COMPANY_ID = @companyId AND TYPE_ID = @typeId",
                param, transaction);

            transaction.Commit();
            return affected > 0;
        }

        // ==================== Detail: _C_CODE_ITEM ====================

        // Codes of one type, by SORT_NO
        public async Task<List<CodeItemRow>> ItemList(string typeId)
        {
            using SqlConnection connection = Connect();
            string sql = """
            SELECT TYPE_ID AS TypeId, CODE_ID AS CodeId, CODE_NAME AS CodeName,
                   SORT_NO AS SortNo, NUM_VALUE AS NumValue, REMARK AS Remark
            FROM _C_CODE_ITEM
            WHERE COMPANY_ID = @companyId AND TYPE_ID = @typeId
            ORDER BY ISNULL(SORT_NO, 9999), CODE_ID
            """;
            IEnumerable<CodeItemRow> rows = await connection.QueryAsync<CodeItemRow>(sql,
                new { companyId = CompanyId, typeId = typeId });
            return rows.ToList();
        }

        // Is this code in this type?  e.g. IsValid("UNIT", "KG")
        // (also used by other programs before saving)
        public async Task<bool> IsValid(string typeId, string codeId)
        {
            using SqlConnection connection = Connect();
            string sql = """
            SELECT COUNT(*) FROM _C_CODE_ITEM
            WHERE COMPANY_ID = @companyId AND TYPE_ID = @typeId AND CODE_ID = @codeId
            """;
            int count = await connection.ExecuteScalarAsync<int>(sql,
                new { companyId = CompanyId, typeId = typeId, codeId = codeId });
            return count > 0;
        }

        // Codes of one type for a dropdown, e.g. Options("UNIT")
        // (same as ItemList, a short name for the other programs)
        public async Task<List<CodeItemRow>> Options(string typeId)
        {
            return await ItemList(typeId);
        }

        public async Task ItemInsert(CodeItemRow row)
        {
            using SqlConnection connection = Connect();
            string sql = """
            INSERT INTO _C_CODE_ITEM (COMPANY_ID, TYPE_ID, CODE_ID, CODE_NAME, SORT_NO, NUM_VALUE, REMARK)
            VALUES (@companyId, @typeId, @codeId, @codeName, @sortNo, @numValue, @remark)
            """;
            await connection.ExecuteAsync(sql, new
            {
                companyId = CompanyId,
                typeId = row.TypeId,
                codeId = row.CodeId,
                codeName = row.CodeName,
                sortNo = row.SortNo,
                numValue = row.NumValue,
                remark = row.Remark
            });
        }

        // CODE_ID does not change
        public async Task<bool> ItemUpdate(CodeItemRow row)
        {
            using SqlConnection connection = Connect();
            string sql = """
            UPDATE _C_CODE_ITEM SET
            CODE_NAME = @codeName,
            SORT_NO = @sortNo,
            NUM_VALUE = @numValue,
            REMARK = @remark
            WHERE COMPANY_ID = @companyId AND TYPE_ID = @typeId AND CODE_ID = @codeId
            """;
            int affected = await connection.ExecuteAsync(sql, new
            {
                companyId = CompanyId,
                typeId = row.TypeId,
                codeId = row.CodeId,
                codeName = row.CodeName,
                sortNo = row.SortNo,
                numValue = row.NumValue,
                remark = row.Remark
            });
            return affected > 0;
        }

        public async Task<bool> ItemDelete(string typeId, string codeId)
        {
            using SqlConnection connection = Connect();
            string sql = """
            DELETE FROM _C_CODE_ITEM
            WHERE COMPANY_ID = @companyId AND TYPE_ID = @typeId AND CODE_ID = @codeId
            """;
            int affected = await connection.ExecuteAsync(sql,
                new { companyId = CompanyId, typeId = typeId, codeId = codeId });
            return affected > 0;
        }
    }

    // One row of _C_CODE_HEAD (also used by the Vue form)
    public class CodeHeadRow
    {
        public string TypeId { get; set; } = "";   // 類別代號
        public string? TypeName { get; set; }      // 類別名稱
        public string? Remark { get; set; }        // 備註
        public int ItemCount { get; set; }         // 代碼筆數 (list only)
    }

    // One row of _C_CODE_ITEM (also used by the Vue form)
    public class CodeItemRow
    {
        public string TypeId { get; set; } = "";   // 類別代號
        public string CodeId { get; set; } = "";   // 代碼
        public string? CodeName { get; set; }      // 代碼名稱
        public short? SortNo { get; set; }         // 排序
        public double? NumValue { get; set; }      // 數值
        public string? Remark { get; set; }        // 備註
    }
}
