// 2026-12-04 15:25 added: base class of the coreERP controllers
//
// How a save works with Inertia (instead of fetch + JSON in jsERP):
//   1. Vue:        router.post('/ZSYSRole/UserCreate', form, { onSuccess, onError })
//   2. Controller: check the data and save it
//        OK    -> return Back();                       (or BackWithSuccess("..."))
//        Error -> return BackWithError("請輸入帳號。");
//   3. Inertia loads the same page again (GET) with the new data (props).
//        errors.message is not empty -> Vue onError(errors)   (see Filters/InertiaShareFilter.cs)
//        otherwise                   -> Vue onSuccess()
using Microsoft.AspNetCore.Mvc;

namespace coreERP.Controllers
{
    public class AppController : Controller
    {
        // Go back to the page that sent the request (the "Referer" header), e.g. /BASComPay/List?classId=A
        [NonAction]
        public IActionResult Back()
        {
            string url = "/";
            string referer = Request.Headers.Referer.ToString();
            //only use the path+query string, so we never redirect to another web site
            if (Uri.TryCreate(referer, UriKind.Absolute, out Uri? refererUri))
            {
                url = refererUri.PathAndQuery;
            }
            return LocalRedirect(url);
        }

        // Go back and show an error message (Vue: onError -> errors.message)
        [NonAction]
        public IActionResult BackWithError(string message)
        {
            TempData["ErrorMessage"] = message;
            return Back();
        }

        // Go back and show a success message (Vue: $page.props.successMessage, shown by AppLayout)
        [NonAction]
        public IActionResult BackWithSuccess(string message)
        {
            TempData["SuccessMessage"] = message;
            return Back();
        }
    }
}
