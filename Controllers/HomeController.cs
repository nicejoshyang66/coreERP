// 2026-12-04 15:30 rewritten from jsERP: home page + error page (Inertia)
// 2026-12-18 16:00 modified: the home page also shows 待我簽核 (FlowRepository.PendingList)
using System.Diagnostics;
using System.Security.Claims;
using coreERP.Services;
using InertiaCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace coreERP.Controllers
{
    // must login first
    [Authorize]
    public class HomeController : AppController
    {
        private readonly FlowRepository _flowRepository;   // 2026-12-18 16:00 added

        public HomeController(FlowRepository flowRepository)   // 2026-12-18 16:00 added
        {
            _flowRepository = flowRepository;
        }

        // GET /Home/Index : ClientApp/Pages/Home/Index.vue
        // 2026-12-18 16:00 modified: + pendingRows (documents waiting for the login user)
        public async Task<IActionResult> Index()
        {
            string userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            return Inertia.Render("Home/Index", new
            {
                pendingRows = await _flowRepository.PendingList(userId)
            });
        }

        // Shown by UseExceptionHandler (not Development) : ClientApp/Pages/Shared/Error.vue
        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            string requestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
            return Inertia.Render("Shared/Error", new { requestId = requestId });
        }
    }
}
