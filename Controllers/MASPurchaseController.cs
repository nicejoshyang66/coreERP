// 2026-12-18 16:00 added: 採購申請 (MASP001, was P_PURC until 2026-12-21) - master / detail + 送簽
//   tables P_PURC_HEAD (單頭) / P_PURC_ITEM (單身), flow F_FLOW_DOC / F_FLOW_OPINION
//   GET  /MASPurchase/List?keyword=xx  : list of heads   (ClientApp/Pages/MASPurchase/List.vue)
//   GET  /MASPurchase/Edit?dno=xx      : one document    (ClientApp/Pages/MASPurchase/Edit.vue), no dno = new
//   POST /MASPurchase/Create, Update   : save head + items
//   POST /MASPurchase/Delete?dno=xx
//   POST /MASPurchase/Send?dno=xx      : 送簽 (can not be taken back)
//   2026-12-24 16:00 modified: items choose 分類 (_P_OBJCLS) first, then 物件 of this class (_O_OBJCLS)
//   2026-12-24 17:00 modified: 分類 moved to the head (P_PURC_HEAD.CLASS_ID), one document = one class
//   2026-12-24 18:00 modified: 物件分類 dropdown = classes set for MASP001 in _P_FORMCLS (no setting = all)
//   A sent document can not be changed or deleted.
//   SYS_PROGRAM MASP001: CONTROLLER_NAME = 'MASPurchase' (Database/18_purchase_demo.sql)
using System.Security.Claims;
using coreERP.Filters;
using coreERP.Services;
using InertiaCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace coreERP.Controllers
{
    [Authorize]
    public class MASPurchaseController : AppController
    {
        // flow IDENT of this program (_P_FLOW_DOC.IDENT = SYS_PROGRAM.FORM_ID)
        private const string Ident = "MASP001";   // 2026-12-21 11:30 modified: P_PURC -> MASP001

        private readonly PurchaseRepository _repository;
        private readonly FlowRepository _flowRepository;
        private readonly FormClassRepository _formClassRepository;   // 2026-12-24 18:00 added: 表單物件分類設定

        // 2026-12-24 18:00 modified: + FormClassRepository
        public MASPurchaseController(PurchaseRepository repository, FlowRepository flowRepository,
            FormClassRepository formClassRepository)
        {
            _repository = repository;
            _flowRepository = flowRepository;
            _formClassRepository = formClassRepository;
        }

        // GET /MASPurchase/List?keyword=xxx
        public async Task<IActionResult> List(string? keyword)
        {
            keyword = (keyword ?? "").Trim();

            return Inertia.Render("MASPurchase/List", new
            {
                keyword = keyword,
                rows = await _repository.List(keyword)
            });
        }

        // GET /MASPurchase/Edit?dno=xxx   (no dno = new document, view=1 = read only)
        public async Task<IActionResult> Edit(string? dno, int? view)
        {
            dno = (dno ?? "").Trim();

            PurchaseHeadRow? head;
            List<PurchaseItemRow> items = new List<PurchaseItemRow>();
            List<OpinionRow> opinions = new List<OpinionRow>();

            if (dno == "")
            {
                // new document: today, staff = login user
                head = new PurchaseHeadRow
                {
                    DnoDate = DateTime.Today.ToString("yyyy-MM-dd"),
                    StaffId = LoginUserId(),   // 2026-12-22 17:00 modified: DeptId removed
                    StaffName = User.Identity?.Name
                };
            }
            else
            {
                head = await _repository.GetHead(dno);
                if (head == null)
                {
                    TempData["ErrorMessage"] = "找不到單號 " + dno + "。";
                    return Redirect("/MASPurchase/List");
                }
                items = await _repository.GetItems(dno);
                opinions = await _flowRepository.Opinions(Ident, dno, PurchaseRepository.CompanyId);
            }

            return Inertia.Render("MASPurchase/Edit", new
            {
                viewOnly = view == 1,
                head = head,
                items = items,
                opinions = opinions,
                suppliers = await _repository.SupplierOptions(),
                // 2026-12-24 18:00 modified: only the classes set for MASP001 (_P_FORMCLS, no setting = all)
                //   + the class of this document, so an old document still shows it
                classes = await _formClassRepository.ClassOptions(Ident, head.ClassId),
                objects = await _repository.ObjectOptions()   // 2026-12-24 16:00 modified: one row per object + class
            });
        }

        // POST /MASPurchase/Create   body = { head, items }
        [HttpPost]
        [ProgramRight("ADD")]
        public async Task<IActionResult> Create([FromBody] PurchaseSaveModel model)
        {
            string message = await CheckAndCalculate(model);   // 2026-12-24 16:00 modified: await
            if (message != "")
            {
                return BackWithError(message);
            }

            model.Head.StaffId = LoginUserId();
            string dno = await _repository.Insert(model.Head, model.Items);

            // open the new document (now it has a DNO)
            TempData["SuccessMessage"] = "已新增採購單 " + dno + "。";
            return Redirect("/MASPurchase/Edit?dno=" + dno);
        }

        // POST /MASPurchase/Update   body = { head, items }
        [HttpPost]
        [ProgramRight("EDIT")]
        public async Task<IActionResult> Update([FromBody] PurchaseSaveModel model)
        {
            string message = await CheckAndCalculate(model);   // 2026-12-24 16:00 modified: await
            if (message != "")
            {
                return BackWithError(message);
            }

            message = await CheckNotSent(model.Head.Dno);
            if (message != "")
            {
                return BackWithError(message);
            }

            bool success = await _repository.Update(model.Head, model.Items);
            if (!success)
            {
                return BackWithError("修改失敗，找不到這筆資料。");
            }
            return BackWithSuccess("已儲存採購單 " + model.Head.Dno + "。");
        }

        // POST /MASPurchase/Delete?dno=xxx
        [HttpPost]
        [ProgramRight("DELETE")]
        public async Task<IActionResult> Delete(string? dno)
        {
            dno = (dno ?? "").Trim();

            string message = await CheckNotSent(dno);
            if (message != "")
            {
                return BackWithError(message);
            }

            bool success = await _repository.Delete(dno);
            if (!success)
            {
                return BackWithError("刪除失敗，找不到這筆資料。");
            }
            return Back();
        }

        // POST /MASPurchase/Send?dno=xxx   送簽
        [HttpPost]
        [ProgramRight("EDIT")]
        public async Task<IActionResult> Send(string? dno)
        {
            dno = (dno ?? "").Trim();

            PurchaseHeadRow? head = await _repository.GetHead(dno);
            if (head == null)
            {
                return BackWithError("找不到單號 " + dno + "。");
            }

            List<PurchaseItemRow> items = await _repository.GetItems(dno);
            if (items.Count == 0)
            {
                return BackWithError("單號 " + dno + " 沒有明細，不能送簽。");
            }

            string message = await _flowRepository.Send(Ident, dno, PurchaseRepository.CompanyId, head.Amount);
            if (message != "")
            {
                return BackWithError(message);
            }
            return BackWithSuccess("單號 " + dno + " 已送簽。");
        }

        // ---------- helpers ----------

        private string LoginUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        }

        // A sent document can not be changed / deleted. Return "" when OK.
        private async Task<string> CheckNotSent(string dno)
        {
            PurchaseHeadRow? head = await _repository.GetHead(dno);
            if (head == null)
            {
                return "找不到單號 " + dno + "。";
            }
            if (head.IsFlow)
            {
                return "單號 " + dno + " 已送簽，不能修改或刪除。";
            }
            return "";
        }

        // Check the data and calculate the money again on the server (do not trust the browser).
        // Return "" when OK.
        // 2026-12-24 16:00 modified: async, every item must have a class and the object must be in it
        private async Task<string> CheckAndCalculate(PurchaseSaveModel? model)
        {
            if (model == null || model.Head == null)
            {
                return "資料格式錯誤。";
            }

            PurchaseHeadRow head = model.Head;
            head.Dno = (head.Dno ?? "").Trim();

            if (string.IsNullOrWhiteSpace(head.DnoDate))
            {
                return "請輸入單據日期。";
            }
            if (string.IsNullOrWhiteSpace(head.DebitId))
            {
                return "請選擇供應商。";
            }
            // 2026-12-24 17:00 added: 物件分類 is on the head (one document = one class)
            head.ClassId = (head.ClassId ?? "").Trim();
            if (head.ClassId == "")
            {
                return "請選擇物件分類。";
            }
            // 2026-12-24 18:00 added: the class must be set for 採購申請 (表單物件分類設定, _P_FORMCLS)
            if (!await _formClassRepository.ClassAllowed(Ident, head.ClassId))
            {
                return "物件分類 " + head.ClassId + " 不能用在採購申請，或已停用（請看 表單物件分類設定）。";
            }

            // remove empty rows (no object)
            model.Items = model.Items.Where(item => !string.IsNullOrWhiteSpace(item.ObjectId)).ToList();
            if (model.Items.Count == 0)
            {
                return "請至少輸入一筆明細。";
            }

            int total = 0;
            foreach (PurchaseItemRow item in model.Items)
            {
                // 2026-12-24 16:00 added: the object must be in the class
                // 2026-12-24 17:00 modified: the class of the head
                item.ObjectId = (item.ObjectId ?? "").Trim();
                if (!await _repository.ObjectInClass(item.ObjectId, head.ClassId))
                {
                    return "物件 " + item.ObjectId + " 不屬於物件分類 " + head.ClassId + "，或已停用。";
                }

                if (item.Num <= 0)
                {
                    return "物件 " + item.ObjectId + " 的數量必須大於 0。";
                }
                if (item.Price < 0)
                {
                    return "物件 " + item.ObjectId + " 的單價不能小於 0。";
                }
                item.Subtotal = (int)Math.Round(item.Num * item.Price, MidpointRounding.AwayFromZero);
                total += item.Subtotal;
            }

            if (head.Discount < 0 || head.Discount > total)
            {
                return "折扣必須在 0 到小計之間。";
            }

            // TAX = 5% of (TOTAL - DISCOUNT), AMOUNT = TOTAL - DISCOUNT + TAX
            head.Total = total;
            head.Tax = (int)Math.Round((total - head.Discount) * 0.05, MidpointRounding.AwayFromZero);
            head.Amount = total - head.Discount + head.Tax;
            return "";
        }
    }
}
