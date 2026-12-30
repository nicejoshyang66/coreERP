// 2026-12-04 15:15 added: shared props for every Inertia page (registered once in Program.cs)
// Replaces jsERP PageTitleFilter + PageRightsFilter + MenuController (/api/menu).
//
// Before an Inertia page (Inertia.Render) is sent to the browser, add these props.
// Every Vue page can read them with usePage().props.xxx (or $page.props.xxx in the template):
//   auth           : { userId, userName } of the login user
//   menu           : left menu (MenuService)
//   menuError      : message when the menu can not be loaded
//   pageTitle      : SYS_PROGRAM.FORM_CAPTION of this page (null = use the page's own default)
//   rights         : { canView, canAdd, canEdit, canDelete, canPrint, canSign } of this page
//   successMessage : one-time message after a save (TempData["SuccessMessage"])
// And:
//   TempData["ErrorMessage"] -> errors.message (Inertia calls onError in Vue)
//   no 檢視 right            -> show the page Shared/NoRight instead
using System.Security.Claims;
using coreERP.Services;
using InertiaCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Data.SqlClient;

namespace coreERP.Filters
{
    public class InertiaShareFilter : IAsyncResultFilter
    {
        private readonly ErpRepository _repository;
        private readonly RightsService _rightsService;
        private readonly MenuService _menuService;
        private readonly ILogger<InertiaShareFilter> _logger;

        public InertiaShareFilter(ErpRepository repository, RightsService rightsService,
            MenuService menuService, ILogger<InertiaShareFilter> logger)
        {
            _repository = repository;
            _rightsService = rightsService;
            _menuService = menuService;
            _logger = logger;
        }

        public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
        {
            // Only for Inertia pages, not for Redirect / Json ...
            if (context.Result is not InertiaCore.Response)
            {
                await next();
                return;
            }

            // ---------- 1. One-time messages (set by AppController.BackWithError / BackWithSuccess) ----------
            // InertiaCore sends ModelState errors as the prop "errors" (Vue: onError).
            // 2026-12-04 17:30 modified: clear it first, so only our message is an error
            // (not the model binding of the page's own query values, e.g. groupId / keyword)
            context.ModelState.Clear();

            Controller? controller = context.Controller as Controller;
            if (controller != null)
            {
                string? errorMessage = controller.TempData["ErrorMessage"] as string;
                if (!string.IsNullOrEmpty(errorMessage))
                {
                    context.ModelState.AddModelError("message", errorMessage);   // -> errors.message
                }

                Inertia.Share("successMessage", controller.TempData["SuccessMessage"] as string);
            }

            // ---------- 2. Not logged in (login page): nothing more ----------
            bool isLogin = context.HttpContext.User.Identity?.IsAuthenticated == true;
            if (!isLogin)
            {
                await next();
                return;
            }

            string userId = context.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            string userName = context.HttpContext.User.Identity?.Name ?? "";

            Inertia.Share("auth", new { userId = userId, userName = userName });

            // ---------- 3. Left menu ----------
            try
            {
                bool isSuper = _rightsService.IsSuperUser(userId);
                List<MenuItem> menu = await _menuService.BuildMenu(userId, isSuper);
                Inertia.Share("menu", menu);
                Inertia.Share("menuError", null);
            }
            catch (Exception ex) when (ex is SqlException or InvalidOperationException)
            {
                _logger.LogError(ex, "Menu database unavailable");
                Inertia.Share("menu", new List<MenuItem>());
                Inertia.Share("menuError", "選單載入失敗，請稍後重試。");
            }

            // ---------- 4. Rights of this page ----------
            PageRights? rights = await _rightsService.GetRights(context.HttpContext);

            // ---------- 5. Page title = menu caption ----------
            string? pageTitle;
            if (rights != null && rights.FormId != "")
            {
                // The program was found by controller + query string (e.g. BASSupplier -> 供應商基本資料)   2026-12-18 10:00 modified
                pageTitle = await _repository.FormCaption(rights.FormId);
            }
            else
            {
                string controllerName = context.RouteData.Values["controller"]?.ToString() ?? "";
                string actionName = context.RouteData.Values["action"]?.ToString() ?? "";
                string routeName = (context.HttpContext.Request.QueryString.Value ?? "").TrimStart('?');
                pageTitle = await _repository.PageTitle(controllerName, actionName, routeName);
            }
            Inertia.Share("pageTitle", pageTitle);

            if (rights == null)
            {
                // Not a program in SYS_PROGRAM (e.g. Home): no control
                rights = PageRights.AllowAll();
            }
            Inertia.Share("rights", rights);

            if (!rights.CanView)
            {
                // No 檢視 right: show the "no right" page instead (even if the URL is typed)
                context.Result = Inertia.Render("Shared/NoRight");
            }

            await next();
        }
    }
}



