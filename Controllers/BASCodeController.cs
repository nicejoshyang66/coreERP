// 2026-12-22 15:00 added: 共用選單設定 (BSSP002) - same layout as BSSFlowSetting
//   Left  (主檔) : _C_CODE_HEAD  code types, e.g. UNIT 單位        add / edit / delete
//   Right (明細) : _C_CODE_ITEM  codes of the selected type         add / edit / delete
//   GET /BASCode/List?typeId=UNIT : the selected type is in the URL (ClientApp/Pages/BASCode/List.vue)
//   SYS_PROGRAM BSSP002: CONTROLLER_NAME = 'BASCode' (Database/24_code_menu.sql)
using System.Text.RegularExpressions;
using coreERP.Filters;
using coreERP.Services;
using InertiaCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace coreERP.Controllers
{
    [Authorize]
    public class BASCodeController : AppController
    {
        private readonly CodeRepository _repository;

        public BASCodeController(CodeRepository repository)
        {
            _repository = repository;
        }

        // GET /BASCode/List?typeId=UNIT
        public async Task<IActionResult> List(string? typeId)
        {
            typeId = (typeId ?? "").Trim();

            List<CodeHeadRow> headList = await _repository.HeadList();

            // The selected type does not exist (e.g. just deleted) -> nothing selected
            bool found = false;
            foreach (CodeHeadRow head in headList)
            {
                if (head.TypeId == typeId)
                {
                    found = true;
                }
            }
            if (!found)
            {
                typeId = "";
            }

            // Right side: codes of the selected type
            List<CodeItemRow> itemList = new List<CodeItemRow>();
            if (typeId != "")
            {
                itemList = await _repository.ItemList(typeId);
            }

            return Inertia.Render("BASCode/List", new
            {
                headList = headList,
                selectedTypeId = typeId,
                itemList = itemList,
                headLabels = await _repository.ColumnLabels("_C_CODE_HEAD"),   // MS_Description
                itemLabels = await _repository.ColumnLabels("_C_CODE_ITEM")
            });
        }

        // ==================== Left: _C_CODE_HEAD ====================

        // POST /BASCode/HeadCreate
        [HttpPost]
        [ProgramRight("ADD")]
        public async Task<IActionResult> HeadCreate([FromBody] CodeHeadRow row)
        {
            string message = CheckHead(row);
            if (message != "")
            {
                return BackWithError(message);
            }

            if (await _repository.HeadExists(row.TypeId))
            {
                return BackWithError("類別代號 " + row.TypeId + " 已經存在。");
            }

            await _repository.HeadInsert(row);
            // show the new type on the right, so the codes can be added at once
            return Redirect("/BASCode/List?typeId=" + Uri.EscapeDataString(row.TypeId));
        }

        // POST /BASCode/HeadUpdate
        [HttpPost]
        [ProgramRight("EDIT")]
        public async Task<IActionResult> HeadUpdate([FromBody] CodeHeadRow row)
        {
            string message = CheckHead(row);
            if (message != "")
            {
                return BackWithError(message);
            }

            bool ok = await _repository.HeadUpdate(row);
            if (!ok)
            {
                return BackWithError("修改失敗，找不到這筆資料。");
            }
            return Back();
        }

        // POST /BASCode/HeadDelete?typeId=UNIT   (its codes are deleted too)
        [HttpPost]
        [ProgramRight("DELETE")]
        public async Task<IActionResult> HeadDelete(string? typeId)
        {
            bool ok = await _repository.HeadDelete((typeId ?? "").Trim());
            if (!ok)
            {
                return BackWithError("刪除失敗，找不到這筆資料。");
            }
            return Back();
        }

        // ==================== Right: _C_CODE_ITEM ====================

        // POST /BASCode/ItemCreate
        [HttpPost]
        [ProgramRight("ADD")]
        public async Task<IActionResult> ItemCreate([FromBody] CodeItemRow row)
        {
            string message = await CheckItem(row);
            if (message != "")
            {
                return BackWithError(message);
            }

            if (await _repository.IsValid(row.TypeId, row.CodeId))
            {
                return BackWithError("代碼 " + row.CodeId + " 已經存在。");
            }

            await _repository.ItemInsert(row);
            return Back();
        }

        // POST /BASCode/ItemUpdate
        [HttpPost]
        [ProgramRight("EDIT")]
        public async Task<IActionResult> ItemUpdate([FromBody] CodeItemRow row)
        {
            string message = await CheckItem(row);
            if (message != "")
            {
                return BackWithError(message);
            }

            bool ok = await _repository.ItemUpdate(row);
            if (!ok)
            {
                return BackWithError("修改失敗，找不到這筆資料。");
            }
            return Back();
        }

        // POST /BASCode/ItemDelete?typeId=UNIT&codeId=KG
        [HttpPost]
        [ProgramRight("DELETE")]
        public async Task<IActionResult> ItemDelete(string? typeId, string? codeId)
        {
            bool ok = await _repository.ItemDelete((typeId ?? "").Trim(), (codeId ?? "").Trim());
            if (!ok)
            {
                return BackWithError("刪除失敗，找不到這筆資料。");
            }
            return Back();
        }

        // ==================== Checks ====================

        // Only A-Z, 0-9, _ and - (no space, no Chinese), e.g. UNIT, CLOSE_DAY, KG, 304
        private static bool IsCodeText(string text)
        {
            return Regex.IsMatch(text, "^[A-Z0-9_-]+$");
        }

        // Trim text and check one type. Return "" when OK.
        private string CheckHead(CodeHeadRow? row)
        {
            if (row == null)
            {
                return "資料格式錯誤。";
            }

            row.TypeId = (row.TypeId ?? "").Trim().ToUpper();   // always upper case
            row.TypeName = (row.TypeName ?? "").Trim();
            row.Remark = (row.Remark ?? "").Trim();

            if (row.TypeId == "")
            {
                return "請輸入類別代號。";
            }
            if (!IsCodeText(row.TypeId))
            {
                return "類別代號只能用英文、數字、_ 或 -。";
            }
            if (row.TypeName == "")
            {
                return "請輸入類別名稱。";
            }

            // same lengths as the table columns
            if (row.TypeId.Length > 20)
            {
                return "類別代號最多 20 個字。";
            }
            if (row.TypeName.Length > 50)
            {
                return "類別名稱最多 50 個字。";
            }
            if (row.Remark.Length > 200)
            {
                return "備註最多 200 個字。";
            }
            return "";
        }

        // Trim text and check one code. Return "" when OK.
        private async Task<string> CheckItem(CodeItemRow? row)
        {
            if (row == null)
            {
                return "資料格式錯誤。";
            }

            row.TypeId = (row.TypeId ?? "").Trim();
            row.CodeId = (row.CodeId ?? "").Trim().ToUpper();   // always upper case, e.g. kg -> KG
            row.CodeName = (row.CodeName ?? "").Trim();
            row.Remark = (row.Remark ?? "").Trim();

            if (!await _repository.HeadExists(row.TypeId))
            {
                return "找不到類別 " + row.TypeId + "。";
            }
            if (row.CodeId == "")
            {
                return "請輸入代碼。";
            }
            if (!IsCodeText(row.CodeId))
            {
                return "代碼只能用英文、數字、_ 或 -。";
            }
            if (row.CodeName == "")
            {
                return "請輸入代碼名稱。";
            }
            if (row.SortNo != null && row.SortNo < 0)
            {
                return "排序不能小於 0。";
            }

            // same lengths as the table columns
            if (row.CodeId.Length > 10)
            {
                return "代碼最多 10 個字。";
            }
            if (row.CodeName.Length > 50)
            {
                return "代碼名稱最多 50 個字。";
            }
            if (row.Remark.Length > 200)
            {
                return "備註最多 200 個字。";
            }
            return "";
        }
    }
}
