// 2026-12-21 10:30 added: 簽核設定 (BSSP001) - same layout as ZSYSRoleGroup
//   Left  (主檔) : _P_FLOW_DOC   programs that need flow           add / edit / delete
//   Right (明細) : _P_FLOW_STAFF levels of the selected program    add / edit / delete
//   GET /BSSFlowSetting/List?ident=MASP001 : the selected program is in the URL (ClientApp/Pages/BSSFlowSetting/List.vue)
//   SYS_PROGRAM BSSP001: CONTROLLER_NAME = 'BSSFlowSetting' (Database/19_flow_setting.sql)
//   Changing the setting does not change documents already sent (F_FLOW_OPINION keeps their roles).
using coreERP.Filters;
using coreERP.Services;
using InertiaCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace coreERP.Controllers
{
    [Authorize]
    public class BSSFlowSettingController : AppController
    {
        private readonly FlowSettingRepository _repository;

        public BSSFlowSettingController(FlowSettingRepository repository)
        {
            _repository = repository;
        }

        // GET /BSSFlowSetting/List?ident=MASP001
        public async Task<IActionResult> List(string? ident)
        {
            ident = (ident ?? "").Trim();

            List<FlowSettingDocRow> docList = await _repository.DocList();

            // The selected program does not exist (e.g. just deleted) -> nothing selected
            bool found = false;
            foreach (FlowSettingDocRow doc in docList)
            {
                if (doc.Ident == ident)
                {
                    found = true;
                }
            }
            if (!found)
            {
                ident = "";
            }

            // Right side: levels of the selected program
            List<FlowSettingStaffRow> staffList = new List<FlowSettingStaffRow>();
            if (ident != "")
            {
                staffList = await _repository.StaffList(ident);
            }

            return Inertia.Render("BSSFlowSetting/List", new
            {
                docList = docList,
                selectedIdent = ident,
                staffList = staffList,
                programOptions = await _repository.ProgramOptions(),
                roleOptions = await _repository.RoleOptions(),
                docLabels = await _repository.ColumnLabels("_P_FLOW_DOC"),     // MS_Description
                staffLabels = await _repository.ColumnLabels("_P_FLOW_STAFF")
            });
        }

        // ==================== Left: _P_FLOW_DOC ====================

        // POST /BSSFlowSetting/DocCreate
        [HttpPost]
        [ProgramRight("ADD")]
        public async Task<IActionResult> DocCreate([FromBody] FlowSettingDocRow row)
        {
            if (row == null)
            {
                return BackWithError("資料格式錯誤。");
            }
            row.Ident = (row.Ident ?? "").Trim();

            if (row.Ident == "")
            {
                return BackWithError("請選擇類別。");
            }

            // must be a program of the menu
            List<ProgramOption> programs = await _repository.ProgramOptions();
            if (!programs.Any(p => p.FormId == row.Ident))
            {
                return BackWithError("找不到程式 " + row.Ident + "。");
            }

            if (await _repository.DocExists(row.Ident))
            {
                return BackWithError("類別 " + row.Ident + " 已經設定過了。");
            }

            await _repository.DocInsert(row);
            // show the new program on the right, so the levels can be added at once
            return Redirect("/BSSFlowSetting/List?ident=" + Uri.EscapeDataString(row.Ident));
        }

        // POST /BSSFlowSetting/DocUpdate
        [HttpPost]
        [ProgramRight("EDIT")]
        public async Task<IActionResult> DocUpdate([FromBody] FlowSettingDocRow row)
        {
            if (row == null)
            {
                return BackWithError("資料格式錯誤。");
            }

            bool ok = await _repository.DocUpdate(row);
            if (!ok)
            {
                return BackWithError("修改失敗，找不到這筆資料。");
            }
            return Back();
        }

        // POST /BSSFlowSetting/DocDelete?ident=MASP001   (its levels are deleted too)
        [HttpPost]
        [ProgramRight("DELETE")]
        public async Task<IActionResult> DocDelete(string? ident)
        {
            bool ok = await _repository.DocDelete((ident ?? "").Trim());
            if (!ok)
            {
                return BackWithError("刪除失敗，找不到這筆資料。");
            }
            return Back();
        }

        // ==================== Right: _P_FLOW_STAFF ====================

        // POST /BSSFlowSetting/StaffCreate
        [HttpPost]
        [ProgramRight("ADD")]
        public async Task<IActionResult> StaffCreate([FromBody] FlowStaffForm form)
        {
            string message = await CheckStaff(form, true);
            if (message != "")
            {
                return BackWithError(message);
            }

            await _repository.StaffInsert(form);
            return Back();
        }

        // POST /BSSFlowSetting/StaffUpdate
        [HttpPost]
        [ProgramRight("EDIT")]
        public async Task<IActionResult> StaffUpdate([FromBody] FlowStaffForm form)
        {
            string message = await CheckStaff(form, false);
            if (message != "")
            {
                return BackWithError(message);
            }

            bool ok = await _repository.StaffUpdate(form);
            if (!ok)
            {
                return BackWithError("修改失敗，找不到這筆資料。");
            }
            return Back();
        }

        // POST /BSSFlowSetting/StaffDelete?ident=MASP001&item=2
        [HttpPost]
        [ProgramRight("DELETE")]
        public async Task<IActionResult> StaffDelete(string? ident, int item)
        {
            bool ok = await _repository.StaffDelete((ident ?? "").Trim(), item);
            if (!ok)
            {
                return BackWithError("刪除失敗，找不到這筆資料。");
            }
            return Back();
        }

        // Check one level. Return "" when OK.
        //   1. 角色 must be chosen (and exist)
        //   2. 順序 can not be used twice in the same program
        //   3. 金額級別 must get bigger when 順序 gets bigger
        private async Task<string> CheckStaff(FlowStaffForm? form, bool isNew)
        {
            if (form == null)
            {
                return "資料格式錯誤。";
            }

            form.Ident = (form.Ident ?? "").Trim();
            form.RoleId = (form.RoleId ?? "").Trim();

            if (!await _repository.DocExists(form.Ident))
            {
                return "找不到類別 " + form.Ident + "。";
            }
            if (form.Item <= 0)
            {
                return "順序必須大於 0。";
            }
            if (form.RoleId == "")
            {
                return "請選擇角色。";
            }
            if (!await _repository.RoleExists(form.RoleId))
            {
                return "找不到角色 " + form.RoleId + "。";
            }
            if (form.ConditionOverAmount < 0)
            {
                return "金額級別不能小於 0。";
            }

            // the other levels of this program (the one being edited is left out)
            List<FlowSettingStaffRow> others = await _repository.StaffList(form.Ident);
            if (!isNew)
            {
                others = others.Where(s => s.Item != form.OldItem).ToList();
            }

            foreach (FlowSettingStaffRow other in others)
            {
                // 2. same 順序
                if (other.Item == form.Item)
                {
                    return "順序 " + form.Item + " 已經存在。";
                }
                // 3. a smaller 順序 must have a smaller 金額級別, a bigger 順序 a bigger one
                if (other.Item < form.Item && other.ConditionOverAmount >= form.ConditionOverAmount)
                {
                    return "金額級別必須大於順序 " + other.Item + " 的 " + other.ConditionOverAmount.ToString("N0") + "。";
                }
                if (other.Item > form.Item && other.ConditionOverAmount <= form.ConditionOverAmount)
                {
                    return "金額級別必須小於順序 " + other.Item + " 的 " + other.ConditionOverAmount.ToString("N0") + "。";
                }
            }
            return "";
        }
    }
}
