// 2026-12-24 18:00 added: 表單物件分類設定 (BSSP005, table _P_FORMCLS)
//   GET  /BSSFormClass/List?keyword=xx : the page + rows (ClientApp/Pages/BSSFormClass/List.vue)
//   POST /BSSFormClass/Save   body = { formId, classes }  (empty classes = the form can use all classes)
//   2026-12-29 10:10 modified: every class + 傳票類型, classes = [{ classId, funId, funIdBack }]
//   SYS_PROGRAM BSSP005 has no ROUTE_NAME (Database/33_form_class.sql)
using coreERP.Filters;
using coreERP.Services;
using InertiaCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace coreERP.Controllers
{
    [Authorize]
    public class BSSFormClassController : AppController
    {
        private readonly FormClassRepository _repository;

        public BSSFormClassController(FormClassRepository repository)
        {
            _repository = repository;
        }

        // GET /BSSFormClass/List?keyword=xxx
        // (the 檢視 right is checked by InertiaShareFilter)
        public async Task<IActionResult> List(string? keyword)
        {
            keyword = (keyword ?? "").Trim();

            return Inertia.Render("BSSFormClass/List", new
            {
                keyword = keyword,
                rows = await _repository.List(keyword),
                classOptions = await _repository.AllClasses(),
                funOptions = await _repository.AllFuns()   // 2026-12-29 10:10 added: 傳票類型
            });
        }

        // POST /BSSFormClass/Save
        // (one setting row per form already exists in SYS_PROGRAM, so saving = 修改)
        [HttpPost]
        [ProgramRight("EDIT")]
        public async Task<IActionResult> Save([FromBody] FormClassSaveModel model)
        {
            if (model == null)
            {
                return BackWithError("資料格式錯誤。");
            }

            string formId = (model.FormId ?? "").Trim();
            if (!await _repository.FormExists(formId))
            {
                return BackWithError("找不到表單 " + formId + "。");
            }

            // trim, remove empty and repeated ids
            // 2026-12-29 10:10 modified: + 傳票類型 (empty = not set, else it must be in A_FUNCTION_IDEN and enabled)
            List<FunOption> funs = await _repository.AllFuns();
            List<string> classIds = new List<string>();
            List<FormClassItem> classes = new List<FormClassItem>();
            foreach (FormClassItem item in model.Classes ?? new List<FormClassItem>())
            {
                item.ClassId = (item.ClassId ?? "").Trim();
                item.FunId = (item.FunId ?? "").Trim();
                item.FunIdBack = (item.FunIdBack ?? "").Trim();

                if (item.ClassId == "" || classIds.Contains(item.ClassId))
                {
                    continue;
                }
                if (item.FunId != "" && !funs.Any(fun => fun.FunId == item.FunId && fun.IsEnable))
                {
                    return BackWithError("分類 " + item.ClassId + " 的傳票類型 " + item.FunId + " 不存在或已停用。");
                }
                if (item.FunIdBack != "" && !funs.Any(fun => fun.FunId == item.FunIdBack && fun.IsEnable))
                {
                    return BackWithError("分類 " + item.ClassId + " 的退貨傳票類型 " + item.FunIdBack + " 不存在或已停用。");
                }
                classIds.Add(item.ClassId);
                classes.Add(item);
            }

            // every class must be in _P_OBJCLS
            if (classIds.Count > 0 && await _repository.CountClasses(classIds) != classIds.Count)
            {
                return BackWithError("物件分類不在物件分類 (_P_OBJCLS) 中。");
            }

            await _repository.Save(formId, classes);   // 2026-12-29 10:10 modified
            return Back();
        }
    }
}
