// 2026-12-22 17:00 added: 出貨申請 (MASP002) - master / detail + 送簽, same as MASPurchaseController
//   tables B_SALE_HEAD (單頭) / B_SALE_ITEM (單身), flow F_FLOW_DOC / F_FLOW_OPINION
//   CLASS: 1 = 出貨, 0 = 退貨. Money is saved positive (V_B_SALE_HEAD has it with sign).
//   GET  /MASSale/List?keyword=xx  : list of heads   (ClientApp/Pages/MASSale/List.vue)
//   GET  /MASSale/Edit?dno=xx      : one document    (ClientApp/Pages/MASSale/Edit.vue), no dno = new
//   POST /MASSale/Create, Update   : save head + items
//   POST /MASSale/Delete?dno=xx
//   POST /MASSale/Send?dno=xx      : 送簽 (can not be taken back)
//   2026-12-24 18:30 modified: 物件分類 on the head (B_SALE_HEAD.CLASS_ID), same as 採購申請,
//     dropdown = classes set for MASP002 in _P_FORMCLS (no setting = all)
//   A sent document can not be changed or deleted.
//   SYS_PROGRAM MASP002: CONTROLLER_NAME = 'MASSale' (Database/28_sale.sql)
using System.Security.Claims;
using coreERP.Filters;
using coreERP.Services;
using InertiaCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace coreERP.Controllers
{
    [Authorize]
    public class MASSaleController : AppController
    {
        // flow IDENT of this program (_P_FLOW_DOC.IDENT = SYS_PROGRAM.FORM_ID, V_FLOW_HEAD.IDENT)
        private const string Ident = "MASP002";

        private readonly SaleRepository _repository;
        private readonly FlowRepository _flowRepository;
        private readonly FormClassRepository _formClassRepository;   // 2026-12-24 18:30 added: 表單物件分類設定

        // 2026-12-24 18:30 modified: + FormClassRepository
        public MASSaleController(SaleRepository repository, FlowRepository flowRepository,
            FormClassRepository formClassRepository)
        {
            _repository = repository;
            _flowRepository = flowRepository;
            _formClassRepository = formClassRepository;
        }

        // GET /MASSale/List?keyword=xxx
        public async Task<IActionResult> List(string? keyword)
        {
            keyword = (keyword ?? "").Trim();

            return Inertia.Render("MASSale/List", new
            {
                keyword = keyword,
                rows = await _repository.List(keyword)
            });
        }

        // GET /MASSale/Edit?dno=xxx   (no dno = new document, view=1 = read only)
        public async Task<IActionResult> Edit(string? dno, int? view)
        {
            dno = (dno ?? "").Trim();

            SaleHeadRow? head;
            List<SaleItemRow> items = new List<SaleItemRow>();
            List<OpinionRow> opinions = new List<OpinionRow>();

            if (dno == "")
            {
                // new document: today, 出貨, staff = login user
                head = new SaleHeadRow
                {
                    DnoDate = DateTime.Today.ToString("yyyy-MM-dd"),
                    Class = 1,
                    StaffId = LoginUserId(),
                    StaffName = User.Identity?.Name
                };
            }
            else
            {
                head = await _repository.GetHead(dno);
                if (head == null)
                {
                    TempData["ErrorMessage"] = "找不到單號 " + dno + "。";
                    return Redirect("/MASSale/List");
                }
                items = await _repository.GetItems(dno);
                opinions = await _flowRepository.Opinions(Ident, dno, SaleRepository.CompanyId);
            }

            return Inertia.Render("MASSale/Edit", new
            {
                viewOnly = view == 1,
                head = head,
                items = items,
                opinions = opinions,
                customers = await _repository.CustomerOptions(),
                // 2026-12-24 18:30 added: 物件分類 dropdown = classes set for MASP002 (_P_FORMCLS, no setting = all)
                //   + the class of this document, so an old document still shows it
                classes = await _formClassRepository.ClassOptions(Ident, head.ClassId),
                objects = await _repository.ObjectOptions()   // 2026-12-24 18:30 modified: one row per object + class
            });
        }

        // POST /MASSale/Create   body = { head, items }
        [HttpPost]
        [ProgramRight("ADD")]
        public async Task<IActionResult> Create([FromBody] SaleSaveModel model)
        {
            string message = await CheckAndCalculate(model);   // 2026-12-24 18:30 modified: await
            if (message != "")
            {
                return BackWithError(message);
            }

            model.Head.StaffId = LoginUserId();
            string dno = await _repository.Insert(model.Head, model.Items);

            // open the new document (now it has a DNO)
            TempData["SuccessMessage"] = "已新增出貨單 " + dno + "。";
            return Redirect("/MASSale/Edit?dno=" + dno);
        }

        // POST /MASSale/Update   body = { head, items }
        [HttpPost]
        [ProgramRight("EDIT")]
        public async Task<IActionResult> Update([FromBody] SaleSaveModel model)
        {
            string message = await CheckAndCalculate(model);   // 2026-12-24 18:30 modified: await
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
            return BackWithSuccess("已儲存出貨單 " + model.Head.Dno + "。");
        }

        // POST /MASSale/Delete?dno=xxx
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

        // POST /MASSale/Send?dno=xxx   送簽
        [HttpPost]
        [ProgramRight("EDIT")]
        public async Task<IActionResult> Send(string? dno)
        {
            dno = (dno ?? "").Trim();

            SaleHeadRow? head = await _repository.GetHead(dno);
            if (head == null)
            {
                return BackWithError("找不到單號 " + dno + "。");
            }

            List<SaleItemRow> items = await _repository.GetItems(dno);
            if (items.Count == 0)
            {
                return BackWithError("單號 " + dno + " 沒有明細，不能送簽。");
            }

            // the levels use the positive amount (退貨 too)
            string message = await _flowRepository.Send(Ident, dno, SaleRepository.CompanyId, head.Amount);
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
            SaleHeadRow? head = await _repository.GetHead(dno);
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
        // 2026-12-24 18:30 modified: async, + 物件分類 on the head, every object must be in it
        private async Task<string> CheckAndCalculate(SaleSaveModel? model)
        {
            if (model == null || model.Head == null)
            {
                return "資料格式錯誤。";
            }

            SaleHeadRow head = model.Head;
            head.Dno = (head.Dno ?? "").Trim();

            if (string.IsNullOrWhiteSpace(head.DnoDate))
            {
                return "請輸入單據日期。";
            }
            // 類別 must be 1 (出貨) or 0 (退貨)
            if (head.Class != 0 && head.Class != 1)
            {
                return "請選擇類別（出貨 / 退貨）。";
            }
            if (string.IsNullOrWhiteSpace(head.DebitId))
            {
                return "請選擇客戶。";
            }
            // 2026-12-24 18:30 added: 物件分類 is on the head (one document = one class)
            head.ClassId = (head.ClassId ?? "").Trim();
            if (head.ClassId == "")
            {
                return "請選擇物件分類。";
            }
            // the class must be set for 出貨申請 (表單物件分類設定, _P_FORMCLS, no setting = all)
            if (!await _formClassRepository.ClassAllowed(Ident, head.ClassId))
            {
                return "物件分類 " + head.ClassId + " 不能用在出貨申請，或已停用（請看 表單物件分類設定）。";
            }

            // 2026-12-29 10:10 added: 傳票類型 from 表單物件分類設定 (出貨 = FUN_ID, 退貨 = FUN_ID_BACK).
            //   Always read it again here: the user may change 出貨 <-> 退貨.
            head.FunId = await _formClassRepository.GetFunId(Ident, head.ClassId, head.Class == 0);
            if (head.FunId == "")
            {
                string className = head.Class == 0 ? "退貨" : "出貨";
                return "物件分類 " + head.ClassId + " 沒有設定" + className + "的傳票類型，或傳票類型已停用（請看 基礎設定 → 表單物件分類設定）。";
            }

            // remove empty rows (no object)
            model.Items = model.Items.Where(item => !string.IsNullOrWhiteSpace(item.ObjectId)).ToList();
            if (model.Items.Count == 0)
            {
                return "請至少輸入一筆明細。";
            }

            // all numbers are positive, also for 退貨 (the views give the sign)
            int total = 0;
            foreach (SaleItemRow item in model.Items)
            {
                // 2026-12-24 18:30 added: the object must be in the class of the head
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
