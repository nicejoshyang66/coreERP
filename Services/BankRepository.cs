// 2026-12-18 11:00 added: 銀行基本設定 (_P_BANK) - Dapper SQL for BASBankController
using Dapper;
using Microsoft.Data.SqlClient;

namespace coreERP.Services
{
    public class BankRepository
    {
        private readonly IConfiguration _configuration;

        public BankRepository(IConfiguration configuration)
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

        // All banks, or only the ones that match the keyword (代碼 / 名稱)
        public async Task<List<BankRow>> List(string keyword)
        {
            using SqlConnection connection = Connect();
            string sql = """
            SELECT BANK_ID AS BankId, BANK_NAME AS BankName,
            ISNULL(IS_STOP, 0) AS IsStop, REMARK AS Remark
            FROM _P_BANK
            WHERE (@keyword = ''
                    OR BANK_ID   LIKE '%' + @keyword + '%'
                    OR BANK_NAME LIKE '%' + @keyword + '%')
            ORDER BY BANK_ID
            """;
            IEnumerable<BankRow> rows = await connection.QueryAsync<BankRow>(sql,
                new { keyword = keyword }
            );
            return rows.ToList();
        }

        public async Task<bool> Exists(string bankId)
        {
            using SqlConnection connection = Connect();
            string sql = "SELECT COUNT(*) FROM _P_BANK WHERE BANK_ID = @bankId";
            int count = await connection.ExecuteScalarAsync<int>(sql,
                new { bankId = bankId }
            );
            return count > 0;
        }

        public async Task Insert(BankRow row)
        {
            using SqlConnection connection = Connect();
            string sql = """
            INSERT INTO _P_BANK
            (BANK_ID, BANK_NAME, IS_STOP, REMARK)
            VALUES
            (@BankId, @BankName, @IsStop, @Remark)
            """;
            await connection.ExecuteAsync(sql, row);
        }

        // update one bank (BANK_ID does not change)
        public async Task<bool> Update(BankRow row)
        {
            using SqlConnection connection = Connect();
            string sql = """
            UPDATE _P_BANK SET
            BANK_NAME = @BankName,
            IS_STOP = @IsStop,
            REMARK = @Remark
            WHERE BANK_ID = @BankId
            """;
            int affected = await connection.ExecuteAsync(sql, row);
            return affected > 0;
        }

        public async Task<bool> Delete(string bankId)
        {
            using SqlConnection connection = Connect();
            string sql = "DELETE FROM _P_BANK WHERE BANK_ID = @bankId";
            int affected = await connection.ExecuteAsync(sql, new { bankId = bankId });
            return affected > 0;
        }
    }

    // One row of _P_BANK (also used by the Vue form)
    public class BankRow
    {
        public string BankId { get; set; } = "";   // 銀行代碼
        public string? BankName { get; set; }      // 銀行名稱
        public bool IsStop { get; set; }           // 停用
        public string? Remark { get; set; }        // 備註
    }
}
