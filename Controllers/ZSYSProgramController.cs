// 2026-10-28 09:40 added (jsERP): 系統程式資料維護 (SYS_PROGRAM master / detail)
// 2026-12-04 15:35 rewritten (coreERP): Inertia
//   GET  /ZSYSProgram/List                 : master list  (ClientApp/Pages/ZSYSProgram/List.vue)
//   GET  /ZSYSProgram/ListDet?parentId=S01 : one master + its details (ClientApp/Pages/ZSYSProgram/ListDet.vue)
//   POST /ZSYSProgram/Create, Update, Delete?rowId=5 : save, then go back to the page
using coreERP.Services;
using InertiaCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace coreERP.Controllers
{
    [Authorize]
    public class ZSYSProgramController : AppController
    {
        private readonly ErpRepository _repository;

        public ZSYSProgramController(ErpRepository repository)
        {
            _repository = repository;
        }

        // GET /ZSYSProgram/List : top menus (PARENT_ID is empty)
        public async Task<IActionResult> List()
        {
            List<ProgramRow> rows = await _repository.ProgramMasterList();

            return Inertia.Render("ZSYSProgram/List", new
            {
                masterList = ToJsonList(rows)
            });
        }

        // GET /ZSYSProgram/ListDet?parentId=S01 : one master + its children
        public async Task<IActionResult> ListDet(string? parentId) // 2026-12-04 17:30 modified: string? = optional (not required by model binding)
        {
            parentId = parentId ?? "";

            ProgramRow? masterRow = await _repository.ProgramMasterOne(parentId);
            object? master = null;
            if (masterRow != null)
            {
                master = ToJson(masterRow);
            }

            List<ProgramRow> rows = await _repository.ProgramDetailList(parentId);

            return Inertia.Render("ZSYSProgram/ListDet", new
            {
                parentId = parentId,
                master = master,               // null = master not found
                detailList = ToJsonList(rows)
            });
        }

        // POST /ZSYSProgram/Create
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ProgramForm form)
        {
            string message = CheckForm(form);
            if (message != "")
            {
                return BackWithError(message);
            }

            // detail must belong to an existing master
            if (form.ParentId != "" && await _repository.ProgramMasterOne(form.ParentId) == null)
            {
                return BackWithError("找不到主選單 " + form.ParentId + "。");
            }

            if (await _repository.ProgramExists(form.FormId))
            {
                return BackWithError("代號 " + form.FormId + " 已經存在。");
            }

            bool ok = await _repository.ProgramInsert(form);
            if (!ok)
            {
                return BackWithError("新增失敗。");
            }
            return Back();
        }

        // POST /ZSYSProgram/Update
        [HttpPost]
        public async Task<IActionResult> Update([FromBody] ProgramForm form)
        {
            string message = CheckForm(form);
            if (message != "")
            {
                return BackWithError(message);
            }

            bool ok = await _repository.ProgramUpdate(form);
            if (!ok)
            {
                return BackWithError("修改失敗，找不到這筆資料。");
            }
            return Back();
        }

        // POST /ZSYSProgram/Delete?rowId=5
        [HttpPost]
        public async Task<IActionResult> Delete(int rowId)
        {
            bool ok = await _repository.ProgramDelete(rowId);
            if (!ok)
            {
                return BackWithError("刪除失敗，找不到這筆資料。");
            }
            return Back();
        }

        // Trim text and check required fields. Return "" when OK.
        private string CheckForm(ProgramForm? form)
        {
            if (form == null)
            {
                return "資料格式錯誤。";
            }

            form.FormId = (form.FormId ?? "").Trim().ToUpper();
            form.FormCaption = (form.FormCaption ?? "").Trim();
            form.ParentId = (form.ParentId ?? "").Trim();
            form.SortNo = (form.SortNo ?? "").Trim();
            form.ControllerName = (form.ControllerName ?? "").Trim();
            form.ActionName = (form.ActionName ?? "").Trim();
            form.RouteName = (form.RouteName ?? "").Trim();
            form.Remark = (form.Remark ?? "").Trim();

            if (form.FormId == "")
            {
                return "請輸入代號。";
            }
            if (form.FormCaption == "")
            {
                return "請輸入名稱。";
            }
            return "";
        }

        // Use simple names for Vue (rowId, formId ...)
        private List<object> ToJsonList(List<ProgramRow> rows)
        {
            List<object> list = new List<object>();
            foreach (ProgramRow row in rows)
            {
                list.Add(ToJson(row));
            }
            return list;
        }

        private object ToJson(ProgramRow row)
        {
            return new
            {
                rowId = row.ROW_ID,
                formId = row.FORM_ID ?? "",
                formCaption = row.FORM_CAPTION ?? "",
                sortNo = row.SORT_NO ?? "",
                controllerName = row.CONTROLLER_NAME ?? "",
                actionName = row.ACTION_NAME ?? "",
                routeName = row.ROUTE_NAME ?? "",
                remark = row.REMARK ?? "",
                isEnabled = row.IS_ENABLED
            };
        }
    }
}
