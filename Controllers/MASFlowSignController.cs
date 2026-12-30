// 2026-12-18 16:00 added: 待我簽核 (FLOW001)
//   GET  /MASFlowSign/List                    : documents waiting for the login user (ClientApp/Pages/MASFlowSign/List.vue)
//   GET  /MASFlowSign/Sign?ident=xx&dno=xx    : one document + 同意 / 不同意 (ClientApp/Pages/MASFlowSign/Sign.vue)
//   POST /MASFlowSign/Sign                    : body = { ident, dno, agree, instructions }
//   The approver is a ROLE_ID; a user with many roles sees the documents of all his roles (FlowRepository).
//   SYS_PROGRAM FLOW001: CONTROLLER_NAME = 'MASFlowSign' (Database/18_purchase_demo.sql)
//   2026-12-22 17:00 modified: works for every program in V_FLOW_HEAD / V_FLOW_ITEM
//     (MASP001 採購申請, MASP002 出貨申請 ...), no PurchaseRepository any more
using System.Security.Claims;
using coreERP.Filters;
using coreERP.Services;
using InertiaCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace coreERP.Controllers
{
    [Authorize]
    public class MASFlowSignController : AppController
    {
        private readonly FlowRepository _flowRepository;

        // 2026-12-22 17:00 modified: PurchaseRepository removed
        public MASFlowSignController(FlowRepository flowRepository)
        {
            _flowRepository = flowRepository;
        }

        // GET /MASFlowSign/List
        public async Task<IActionResult> List()
        {
            return Inertia.Render("MASFlowSign/List", new
            {
                rows = await _flowRepository.PendingList(LoginUserId())
            });
        }

        // GET /MASFlowSign/Sign?ident=MASP001&dno=xxx
        public async Task<IActionResult> Sign(string? ident, string? dno)
        {
            ident = (ident ?? "").Trim();
            dno = (dno ?? "").Trim();
            string companyId = FlowRepository.CompanyId;

            // 2026-12-22 17:00 modified: any program in V_FLOW_HEAD (was: only MASP001)
            FlowDocHead? head = await _flowRepository.GetDocHead(ident, dno, companyId);
            if (head == null)
            {
                TempData["ErrorMessage"] = "找不到單據 " + ident + " " + dno + "。";
                return Redirect("/MASFlowSign/List");
            }

            return Inertia.Render("MASFlowSign/Sign", new
            {
                ident = ident,
                head = head,
                items = await _flowRepository.GetDocItems(ident, dno, companyId),
                opinions = await _flowRepository.Opinions(ident, dno, companyId),
                canSign = await _flowRepository.CanSign(ident, dno, companyId, LoginUserId())
            });
        }

        // POST /MASFlowSign/Sign   body = { ident, dno, agree, instructions }
        [HttpPost]
        [ActionName("Sign")]
        [ProgramRight("SIGN")]
        public async Task<IActionResult> SignPost([FromBody] SignModel model)
        {
            if (model == null)
            {
                return BackWithError("資料格式錯誤。");
            }

            // 不同意 must have a reason
            if (!model.Agree && string.IsNullOrWhiteSpace(model.Instructions))
            {
                return BackWithError("不同意時請輸入簽核意見。");
            }

            string message = await _flowRepository.Sign(model.Ident, model.Dno, FlowRepository.CompanyId,   // 2026-12-22 17:00 modified
                LoginUserId(), model.Agree, model.Instructions);
            if (message != "")
            {
                return BackWithError(message);
            }

            // back to the list (this document is not mine any more)
            string result = model.Agree ? "同意" : "不同意 (單據已作廢)";
            TempData["SuccessMessage"] = "單號 " + model.Dno + " 已簽核：" + result + "。";
            return Redirect("/MASFlowSign/List");
        }

        private string LoginUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        }
    }

    // What Sign.vue sends
    public class SignModel
    {
        public string Ident { get; set; } = "";
        public string Dno { get; set; } = "";
        public bool Agree { get; set; }              // true 同意 / false 不同意
        public string? Instructions { get; set; }    // 簽核意見
    }
}
