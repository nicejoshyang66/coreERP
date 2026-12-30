// 2026-12-21 10:15 added: 簽核設定 (BSSP001) - Dapper SQL for BSSFlowSettingController
//   Left  (主檔) : _P_FLOW_DOC   = programs that need flow
//   Right (明細) : _P_FLOW_STAFF = approvers of the selected program, by level (ITEM)
//   COMPANY_ID is always 'A' for now (CLAUDE.md rule 16)
//   Page labels come from MS_Description of the columns (CLAUDE.md rule 17)
using Dapper;
using Microsoft.Data.SqlClient;

namespace coreERP.Services
{
    public class FlowSettingRepository
    {
        public const string CompanyId = "A";

        private readonly IConfiguration _configuration;

        public FlowSettingRepository(IConfiguration configuration)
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

        // Column name + its MS_Description, e.g. { ColumnName = "IS_STOP", Label = "停用" }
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

        // ---------- options of the select boxes ----------

        // Programs of the menu (not the module titles): SYS_PROGRAM with a PARENT_ID
        public async Task<List<ProgramOption>> ProgramOptions()
        {
            using SqlConnection connection = Connect();
            string sql = """
            SELECT FORM_ID AS FormId, FORM_CAPTION AS FormCaption
            FROM SYS_PROGRAM
            WHERE ISNULL(PARENT_ID, '') <> ''
            ORDER BY PARENT_ID, SORT_NO, FORM_ID
            """;
            IEnumerable<ProgramOption> rows = await connection.QueryAsync<ProgramOption>(sql);
            return rows.ToList();
        }

        // All roles (+ the user who has the role)
        public async Task<List<RoleOption>> RoleOptions()
        {
            using SqlConnection connection = Connect();
            string sql = """
            SELECT R.ROLE_ID AS RoleId, R.ROLE_DESC AS RoleDesc, U.USERNAME AS UserName
            FROM SYS_ROLES AS R
            LEFT JOIN USERS AS U ON U.USERID = R.USER_ID
            ORDER BY R.ROLE_ID
            """;
            IEnumerable<RoleOption> rows = await connection.QueryAsync<RoleOption>(sql);
            return rows.ToList();
        }

        // ==================== Left: _P_FLOW_DOC ====================

        public async Task<List<FlowSettingDocRow>> DocList()
        {
            using SqlConnection connection = Connect();
            string sql = """
            SELECT D.IDENT AS Ident, P.FORM_CAPTION AS FormCaption,
                   D.IS_STOP AS IsStop, D.REMARK AS Remark,
                   (SELECT COUNT(*) FROM _P_FLOW_STAFF AS S
                    WHERE S.IDENT = D.IDENT AND S.COMPANY_ID = D.COMPANY_ID) AS LevelCount
            FROM _P_FLOW_DOC AS D
            LEFT JOIN SYS_PROGRAM AS P ON P.FORM_ID = D.IDENT
            WHERE D.COMPANY_ID = @companyId
            ORDER BY D.IDENT
            """;
            IEnumerable<FlowSettingDocRow> rows = await connection.QueryAsync<FlowSettingDocRow>(sql,
                new { companyId = CompanyId });
            return rows.ToList();
        }

        public async Task<bool> DocExists(string ident)
        {
            using SqlConnection connection = Connect();
            string sql = "SELECT COUNT(*) FROM _P_FLOW_DOC WHERE IDENT = @ident AND COMPANY_ID = @companyId";
            int count = await connection.ExecuteScalarAsync<int>(sql, new { ident = ident, companyId = CompanyId });
            return count > 0;
        }

        // SEND_CLOSURE / AFTER_CLOSURE / NOTICE are not on the page: the defaults of the table are used
        public async Task DocInsert(FlowSettingDocRow row)
        {
            using SqlConnection connection = Connect();
            string sql = """
            INSERT INTO _P_FLOW_DOC (IDENT, COMPANY_ID, IS_STOP, REMARK)
            VALUES (@Ident, @CompanyId, @IsStop, @Remark)
            """;
            await connection.ExecuteAsync(sql, new { row.Ident, CompanyId = CompanyId, row.IsStop, row.Remark });
        }

        // IDENT does not change
        public async Task<bool> DocUpdate(FlowSettingDocRow row)
        {
            using SqlConnection connection = Connect();
            string sql = """
            UPDATE _P_FLOW_DOC SET IS_STOP = @IsStop, REMARK = @Remark
            WHERE IDENT = @Ident AND COMPANY_ID = @CompanyId
            """;
            int affected = await connection.ExecuteAsync(sql,
                new { row.Ident, CompanyId = CompanyId, row.IsStop, row.Remark });
            return affected > 0;
        }

        // Delete the program and all its levels
        public async Task<bool> DocDelete(string ident)
        {
            using SqlConnection connection = Connect();
            string sql = """
            DELETE FROM _P_FLOW_STAFF WHERE IDENT = @ident AND COMPANY_ID = @companyId;
            DELETE FROM _P_FLOW_DOC   WHERE IDENT = @ident AND COMPANY_ID = @companyId;
            """;
            int affected = await connection.ExecuteAsync(sql, new { ident = ident, companyId = CompanyId });
            return affected > 0;
        }

        // ==================== Right: _P_FLOW_STAFF ====================

        public async Task<List<FlowSettingStaffRow>> StaffList(string ident)
        {
            using SqlConnection connection = Connect();
            string sql = """
            SELECT S.ITEM AS Item, S.ROLE_ID AS RoleId, R.ROLE_DESC AS RoleDesc, U.USERNAME AS UserName,
                   S.CONDITION_OVER_AMOUNT AS ConditionOverAmount, S.IS_STOP AS IsStop
            FROM _P_FLOW_STAFF AS S
            LEFT JOIN SYS_ROLES AS R ON R.ROLE_ID = S.ROLE_ID
            LEFT JOIN USERS AS U ON U.USERID = R.USER_ID
            WHERE S.IDENT = @ident AND S.COMPANY_ID = @companyId
            ORDER BY S.ITEM
            """;
            IEnumerable<FlowSettingStaffRow> rows = await connection.QueryAsync<FlowSettingStaffRow>(sql,
                new { ident = ident, companyId = CompanyId });
            return rows.ToList();
        }

        public async Task<bool> RoleExists(string roleId)
        {
            using SqlConnection connection = Connect();
            string sql = "SELECT COUNT(*) FROM SYS_ROLES WHERE ROLE_ID = @roleId";
            int count = await connection.ExecuteScalarAsync<int>(sql, new { roleId = roleId });
            return count > 0;
        }

        // NOTICE is not on the page: the default of the table is used
        public async Task StaffInsert(FlowStaffForm form)
        {
            using SqlConnection connection = Connect();
            string sql = """
            INSERT INTO _P_FLOW_STAFF (IDENT, COMPANY_ID, ITEM, ROLE_ID, CONDITION_OVER_AMOUNT, IS_STOP)
            VALUES (@Ident, @CompanyId, @Item, @RoleId, @ConditionOverAmount, @IsStop)
            """;
            await connection.ExecuteAsync(sql, new
            {
                form.Ident,
                CompanyId = CompanyId,
                form.Item,
                form.RoleId,
                form.ConditionOverAmount,
                form.IsStop
            });
        }

        // ITEM may change, so the row is found by OldItem
        public async Task<bool> StaffUpdate(FlowStaffForm form)
        {
            using SqlConnection connection = Connect();
            string sql = """
            UPDATE _P_FLOW_STAFF SET
                ITEM = @Item, ROLE_ID = @RoleId,
                CONDITION_OVER_AMOUNT = @ConditionOverAmount, IS_STOP = @IsStop
            WHERE IDENT = @Ident AND COMPANY_ID = @CompanyId AND ITEM = @OldItem
            """;
            int affected = await connection.ExecuteAsync(sql, new
            {
                form.Ident,
                CompanyId = CompanyId,
                form.Item,
                form.OldItem,
                form.RoleId,
                form.ConditionOverAmount,
                form.IsStop
            });
            return affected > 0;
        }

        public async Task<bool> StaffDelete(string ident, int item)
        {
            using SqlConnection connection = Connect();
            string sql = "DELETE FROM _P_FLOW_STAFF WHERE IDENT = @ident AND COMPANY_ID = @companyId AND ITEM = @item";
            int affected = await connection.ExecuteAsync(sql, new { ident = ident, companyId = CompanyId, item = item });
            return affected > 0;
        }
    }

    // Column name + MS_Description
    public class ColumnLabel
    {
        public string ColumnName { get; set; } = "";
        public string? Label { get; set; }
    }

    public class ProgramOption
    {
        public string FormId { get; set; } = "";
        public string? FormCaption { get; set; }
    }

    public class RoleOption
    {
        public string RoleId { get; set; } = "";
        public string? RoleDesc { get; set; }
        public string? UserName { get; set; }
    }

    // One row of _P_FLOW_DOC (+ program name, number of levels)
    public class FlowSettingDocRow
    {
        public string Ident { get; set; } = "";       // 類別 (SYS_PROGRAM.FORM_ID)
        public string? FormCaption { get; set; }      // 程式名稱
        public bool IsStop { get; set; }              // 停用
        public string? Remark { get; set; }           // 備註
        public int LevelCount { get; set; }           // how many levels
    }

    // One row of _P_FLOW_STAFF (+ role description, user name)
    public class FlowSettingStaffRow
    {
        public int Item { get; set; }                 // 順序
        public string? RoleId { get; set; }           // 角色
        public string? RoleDesc { get; set; }
        public string? UserName { get; set; }
        public int ConditionOverAmount { get; set; }  // 金額級別
        public bool IsStop { get; set; }              // 停用
    }

    // What the Vue page sends for one level (OldItem = ITEM before editing, 0 when new)
    public class FlowStaffForm
    {
        public string Ident { get; set; } = "";
        public int OldItem { get; set; }
        public int Item { get; set; }
        public string? RoleId { get; set; }
        public int ConditionOverAmount { get; set; }
        public bool IsStop { get; set; }
    }
}
