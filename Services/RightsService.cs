// 2026-12-04 15:00 copied from jsERP (namespace coreERP.Services), SQL not changed
// 2026-11-30 10:00 added: shared program rights (新增 / 修改 / 刪除 ...) of the login user
// Rights come from: USERS -> SYS_ROLES -> SYS_ROLEGROUPS_D -> SYS_PROGRAM_D (same path as SP_MENU).
// A user may be in many role groups: if one group has the right, the user has it (MAX).
//
// Which program is this request?  SYS_PROGRAM.CONTROLLER_NAME = controller of the request,
// and every "key=value" in SYS_PROGRAM.ROUTE_NAME must be in the query string.
//   e.g. /BASCustomer/List                  -> BASP001 (客戶基本資料)     2026-12-18 10:00 modified
//        /BASSupplier/Update                -> BASP002 (供應商基本資料)
//   ROUTE_NAME is only needed when many programs share one controller
using System.Security.Claims;
using Dapper;
using Microsoft.Data.SqlClient;

namespace coreERP.Services
{
    public class RightsService
    {
        private readonly IConfiguration _configuration;

        public RightsService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // Create a connection; Dapper opens it when the query runs.
        private SqlConnection Connect()
        {
            string? connectionString = _configuration.GetConnectionString("jserp");
            if (connectionString == null)
            {
                throw new InvalidOperationException("Missing ConnectionStrings:jserp.");
            }
            return new SqlConnection(connectionString);
        }

        // Rights of the login user for this request.
        // Return null when this controller is not a program in SYS_PROGRAM (e.g. Home) = no control.
        public async Task<PageRights?> GetRights(HttpContext httpContext)
        {
            string controllerName = httpContext.GetRouteValue("controller")?.ToString() ?? "";
            string userId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

            string? formId = await FindFormId(controllerName, httpContext.Request.Query);
            if (formId == null)
            {
                return null;
            }

            // 2026-11-30 11:00 added: super user always has every right
            if (IsSuperUser(userId))
            {
                PageRights allRights = PageRights.AllowAll();
                allRights.FormId = formId;
                return allRights;
            }

            using SqlConnection connection = Connect();

            // 2026-12-01 09:01 modified: SQL -> stored procedure SP_PAGE_RIGHTS (Database/11_sp_page_rights.sql)
            // USERS -> SYS_ROLES -> SYS_ROLEGROUPS_D -> SYS_PROGRAM_D (same path as SP_MENU)
            var parameters = new { USER_ID = userId, FORM_ID = formId };

            PageRights rights = await connection.QueryFirstAsync<PageRights>(
                "dbo.SP_PAGE_RIGHTS",
                parameters,
                commandType: System.Data.CommandType.StoredProcedure);
            rights.FormId = formId;
            return rights;
        }

        // 2026-11-30 11:00 added: is this user in appsettings.json "SuperUsers"? (not case sensitive)
        // Super user = every program, every right, even if the role groups are set wrong.
        public bool IsSuperUser(string userId)
        {
            string[] superUsers = _configuration.GetSection("SuperUsers").Get<string[]>() ?? new string[0];
            foreach (string superUser in superUsers)
            {
                if (string.Equals(superUser, userId, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        // Find the FORM_ID of this controller + query string. Return null when not found.
        // When many programs match, the one with more ROUTE_NAME items wins (more exact).
        private async Task<string?> FindFormId(string controllerName, IQueryCollection query)
        {
            if (controllerName == "")
            {
                return null;
            }




            using SqlConnection connection = Connect();

            string sql = """
                SELECT FORM_ID, ROUTE_NAME
                FROM SYS_PROGRAM
                WHERE CONTROLLER_NAME = @controllerName
                  AND ISNULL(PARENT_ID, '') <> ''
                ORDER BY SORT_NO, FORM_ID
                """;

            IEnumerable<ProgramRouteRow> programs = await connection.QueryAsync<ProgramRouteRow>(sql,
                new { controllerName = controllerName });

            string? bestFormId = null;
            int bestCount = -1;

            foreach (ProgramRouteRow program in programs)
            {
                int count = RouteMatchCount(program.ROUTE_NAME, query);
                if (count > bestCount)
                {
                    bestCount = count;
                    bestFormId = program.FORM_ID;
                }
            }

            return bestFormId;
        }

        // ROUTE_NAME "CLASSID=A&X=1": every item must be in the query string (not case sensitive).
        // Return how many items matched, or -1 when one item is missing / different.
        private int RouteMatchCount(string? routeName, IQueryCollection query)
        {
            string route = (routeName ?? "").Trim().TrimStart('?');
            if (route == "")
            {
                return 0; // no route = matches every request of this controller
            }

            int count = 0;
            foreach (string item in route.Split('&'))
            {
                string[] parts = item.Split('=');
                string key = parts[0].Trim();
                string value = parts.Length > 1 ? parts[1].Trim() : "";

                // query keys are not case sensitive; remove quotes like CLASSID='A'
                string queryValue = query[key].ToString().Replace("'", "").Trim();
                if (!string.Equals(queryValue, value.Replace("'", ""), StringComparison.OrdinalIgnoreCase))
                {
                    return -1;
                }
                count++;
            }
            return count;
        }
    }

    // Rights of one program (sent to every Vue page as the shared prop "rights")   2026-12-04 15:00 modified
    public class PageRights
    {
        public string FormId { get; set; } = "";
        public bool CanView { get; set; }     // 檢視
        public bool CanAdd { get; set; }      // 新增
        public bool CanEdit { get; set; }     // 修改
        public bool CanDelete { get; set; }   // 刪除
        public bool CanPrint { get; set; }    // 列印
        public bool CanSign { get; set; }     // 簽核

        // Page not in SYS_PROGRAM (e.g. Home): everything is allowed
        public static PageRights AllowAll()
        {
            return new PageRights
            {
                CanView = true,
                CanAdd = true,
                CanEdit = true,
                CanDelete = true,
                CanPrint = true,
                CanSign = true
            };
        }
    }

    // FORM_ID + ROUTE_NAME of SYS_PROGRAM (used to find the program of a request)
    public class ProgramRouteRow
    {
        public string? FORM_ID { get; set; }
        public string? ROUTE_NAME { get; set; }
    }
}
