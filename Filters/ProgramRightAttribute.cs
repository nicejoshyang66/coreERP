// 2026-11-30 10:00 added (jsERP): check one right before an action runs (server side, can not be skipped by F12)
// 2026-12-04 15:20 modified (coreERP): no right -> go back to the page with an error message (Inertia style)
// Usage on a controller action:
//     [ProgramRight("VIEW")]   [ProgramRight("ADD")]   [ProgramRight("EDIT")]
//     [ProgramRight("DELETE")] [ProgramRight("PRINT")] [ProgramRight("SIGN")]
// The program is found by controller + query string (see RightsService),
// so the request URL must have the ROUTE_NAME items (if the program has any), e.g. /BASCustomer/Update   2026-12-18 10:00 modified
// No right (or program not found) -> back to the page, Vue shows "您沒有修改權限。" (errors.message)
using coreERP.Controllers;
using coreERP.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace coreERP.Filters
{
    // The attribute only keeps the right name; the real work is in ProgramRightFilter
    public class ProgramRightAttribute : TypeFilterAttribute
    {
        public ProgramRightAttribute(string right) : base(typeof(ProgramRightFilter))
        {
            Arguments = new object[] { right };
        }
    }

    public class ProgramRightFilter : IAsyncActionFilter
    {
        private readonly RightsService _rightsService;
        private readonly string _right;

        public ProgramRightFilter(RightsService rightsService, string right)
        {
            _rightsService = rightsService;
            _right = right.ToUpper();
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            PageRights? rights = await _rightsService.GetRights(context.HttpContext);

            bool allowed = false;
            string rightName = "";

            // rights == null: program not found -> not allowed (safer)
            if (rights != null)
            {
                if (_right == "VIEW") { allowed = rights.CanView; rightName = "檢視"; }
                if (_right == "ADD") { allowed = rights.CanAdd; rightName = "新增"; }
                if (_right == "EDIT") { allowed = rights.CanEdit; rightName = "修改"; }
                if (_right == "DELETE") { allowed = rights.CanDelete; rightName = "刪除"; }
                if (_right == "PRINT") { allowed = rights.CanPrint; rightName = "列印"; }
                if (_right == "SIGN") { allowed = rights.CanSign; rightName = "簽核"; }
            }

            if (!allowed)
            {
                // 2026-12-04 15:20 modified: same as AppController.BackWithError (the action does not run)
                AppController? controller = context.Controller as AppController;
                if (controller != null)
                {
                    context.Result = controller.BackWithError("您沒有" + rightName + "權限。");
                }
                else
                {
                    context.Result = new StatusCodeResult(StatusCodes.Status403Forbidden);
                }
                return;
            }

            await next();
        }
    }
}
