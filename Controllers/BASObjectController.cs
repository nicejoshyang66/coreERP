// 2026-12-15 14:30 added: 物件基本資料 (BASP003, table _O_OBJECT)
//   GET  /BASObject/List?keyword=xx&classId=xx : the page + rows (ClientApp/Pages/BASObject/List.vue)
//   2026-12-24 11:20 modified: 物件分類 (_P_OBJCLS) filter, one object can be in many classes (_O_OBJCLS)
//   POST /BASObject/Create, /BASObject/Update, /BASObject/Delete?objectId=xx
//   SYS_PROGRAM BASP003 has no ROUTE_NAME, so no extra query string is needed for the rights
using coreERP.Filters;
using coreERP.Services;
using InertiaCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace coreERP.Controllers
{
    [Authorize]
    public class BASObjectController : AppController
    {
        private readonly ObjectRepository _repository;
        private readonly CodeRepository _codeRepository;   // 2026-12-22 15:40 added: UNIT from _C_CODE_ITEM

        public BASObjectController(ObjectRepository repository, CodeRepository codeRepository)   // 2026-12-22 15:40 modified
        {
            _repository = repository;
            _codeRepository = codeRepository;   // 2026-12-22 15:40 added
        }

        // GET /BASObject/List?keyword=xxx&classId=M6
        // (the 檢視 right is checked by InertiaShareFilter)
        // 2026-12-24 11:20 modified: classId = 分類篩選 ('' = all classes)
        public async Task<IActionResult> List(string? keyword, string? classId)
        {
            keyword = (keyword ?? "").Trim();
            classId = (classId ?? "").Trim();   // 2026-12-24 11:20 added

            return Inertia.Render("BASObject/List", new
            {
                keyword = keyword,
                classId = classId,                                       // 2026-12-24 11:20 added
                rows = await _repository.List(classId, keyword),         // 2026-12-24 11:20 modified
                unitOptions = await _codeRepository.Options("UNIT"),     // 2026-12-22 15:40 added: 單位 dropdown
                classOptions = await _repository.ClassOptions()          // 2026-12-24 11:20 added: _P_OBJCLS
            });
        }

        // POST /BASObject/Create
        [HttpPost]
        [ProgramRight("ADD")]
        public async Task<IActionResult> Create([FromBody] ObjectRow row)
        {
            string message = await CheckRow(row);   // 2026-12-22 15:40 modified: await
            if (message != "")
            {
                return BackWithError(message);
            }

            if (await _repository.Exists(row.ObjectId))
            {
                return BackWithError("物件編號 " + row.ObjectId + " 已經存在。");
            }

            await _repository.Insert(row);
            return Back();
        }

        // POST /BASObject/Update
        [HttpPost]
        [ProgramRight("EDIT")]
        public async Task<IActionResult> Update([FromBody] ObjectRow row)
        {
            string message = await CheckRow(row);   // 2026-12-22 15:40 modified: await
            if (message != "")
            {
                return BackWithError(message);
            }

            bool success = await _repository.Update(row);
            if (!success)
            {
                return BackWithError("修改失敗，找不到這筆資料。");
            }
            return Back();
        }

        // POST /BASObject/Delete?objectId=xxx
        [HttpPost]
        [ProgramRight("DELETE")]
        public async Task<IActionResult> Delete(string? objectId)
        {
            bool success = await _repository.Delete((objectId ?? "").Trim());
            if (!success)
            {
                return BackWithError("刪除失敗，找不到這筆資料。");
            }
            return Back();
        }

        // Trim text and check required fields / lengths. Return "" when OK.
        // 2026-12-22 15:40 modified: async, 單位 must be a code of UNIT (_C_CODE_ITEM)
        private async Task<string> CheckRow(ObjectRow? row)
        {
            if (row == null)
            {
                return "資料格式錯誤。";
            }

            row.ObjectId = (row.ObjectId ?? "").Trim();
            row.ObjectName = (row.ObjectName ?? "").Trim();
            row.Unit = (row.Unit ?? "").Trim().ToUpper();   // 2026-12-22 15:40 modified: codes are upper case

            if (row.ObjectId == "")
            {
                return "請輸入物件編號。";
            }
            if (row.ObjectName == "")
            {
                return "請輸入物件名稱。";
            }
            // 2026-12-22 16:10 added: 單位 can not be empty (_O_OBJECT.UNIT is NOT NULL)
            if (row.Unit == "")
            {
                return "請選擇單位。";
            }

            // same lengths as the table columns
            // 2026-12-24 11:20 modified: 10 -> 20 (_O_OBJECT.OBJECT_ID is NVARCHAR(20) now)
            if (row.ObjectId.Length > 20)
            {
                return "物件編號最多 20 個字。";
            }
            if (row.ObjectName.Length > 60)
            {
                return "物件名稱最多 60 個字。";
            }
            if (row.Unit.Length > 6)
            {
                return "單位最多 6 個字。";
            }
            // 2026-12-22 15:40 added: 單位 must be in 共用選單設定 (UNIT)
            if (!await _codeRepository.IsValid("UNIT", row.Unit))   // 2026-12-22 16:10 modified: not empty any more
            {
                return "單位 " + row.Unit + " 不在共用選單設定 (UNIT) 中。";
            }
            if ((row.Describe ?? "").Length > 100)
            {
                return "物件規格最多 100 個字。";
            }
            if ((row.Remark ?? "").Length > 100)
            {
                return "備註最多 100 個字。";
            }

            // 2026-12-24 11:20 added: 所屬分類, at least one, every one must be in _P_OBJCLS
            List<string> classIds = new List<string>();
            if (row.ClassIds != null)
            {
                foreach (string id in row.ClassIds)
                {
                    string classId = (id ?? "").Trim();
                    if (classId != "" && !classIds.Contains(classId))
                    {
                        classIds.Add(classId);
                    }
                }
            }
            row.ClassIds = classIds;

            if (classIds.Count == 0)
            {
                return "請至少勾選一個所屬分類。";
            }
            if (await _repository.CountClasses(classIds) != classIds.Count)
            {
                return "所屬分類不在物件分類 (_P_OBJCLS) 中。";
            }
            return "";
        }
    }
}
