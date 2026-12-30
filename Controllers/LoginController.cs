// 2026-12-04 15:30 rewritten from jsERP: login page + login / logout (Inertia)
//   GET  /Login        : Vue page ClientApp/Pages/Login/Index.vue
//   POST /Login        : check USERID + PWD2, sign in, go to the home page
//   POST /Login/Logout : sign out, go to the login page

using System.Security.Claims;
using coreERP.Services;
using InertiaCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace coreERP.Controllers
{
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class LoginController : AppController
    {
        private readonly ErpRepository _repository;
        private readonly ILogger<LoginController> _logger;
        public LoginController(ErpRepository repository, ILogger<LoginController> logger)
        {
            _repository = repository;
            _logger = logger;
        }
        //get/login
        [HttpGet]
        public IActionResult Index()
        {
            //already logged in->go to home page
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }
            return Inertia.Render("Login/Index");
        }

        //post/login
        [HttpPost]
        public async Task<IActionResult> Index([FromBody] LoginRequest request)
        {
            //1. check input
            if (request == null || string.IsNullOrWhiteSpace(request.UserId) || string.IsNullOrWhiteSpace(request.Password))
            {
                return BackWithError("請輸入帳號與密碼");
            }
            //2.check userid + pwd2 in database
            LoginUser? user;
            try
            {
                user = await _repository.Login(request.UserId.Trim(), request.Password);
            }
            catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException or InvalidOperationException)
            {
                _logger.LogError(ex, "Login database unavailable");
                return BackWithError("登入服務暫時無法使用，請確認資料庫連線設定");
            }
            if (user == null)
            {
                return BackWithError("帳號或密碼錯誤");
            }

            //3 save user info in the login cookie
            var Claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier,user.UserId),
                new Claim(ClaimTypes.Name,user.UserName??"")
            };

            var Identity = new ClaimsIdentity(Claims, "ErpCookie");
            var principal = new ClaimsPrincipal(Identity);
            var properties = new AuthenticationProperties
            {
                IsPersistent = request.RememberMe
            };
            await HttpContext.SignInAsync("ErpCookie", principal, properties);
            //4. interia follows the redirect and show the home page
            return RedirectToAction("Index", "Home");
        }

        //post/login/logout
        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("ErpCookie");
            return RedirectToAction("Index", "Login");
        }



    }
    //data sent from the login form
    public record LoginRequest(string? UserId, string? Password, bool RememberMe);

}


