// 2026-10-30 11:13 added (jsERP): 群組權限資料維護
//   List : role group select on top, rights of the programs below
//   存檔 : save all rows of the group,  複製群組程式 : copy the rights of another group
// 2026-12-04 15:50 rewritten (coreERP): Inertia
//   GET /ZSYSGroupSecurity/List?groupId=ACC : the selected group is in the URL (ClientApp/Pages/ZSYSGroupSecurity/List.vue)
using coreERP.Services;
using InertiaCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace coreERP.Controllers
{
    [Authorize]
    public class ZSYSGroupSecurityController : AppController
    {
        private readonly GroupSecurityRepository _repository;

        public ZSYSGroupSecurityController(GroupSecurityRepository repository)
        {
            _repository = repository;
        }

        // GET /ZSYSGroupSecurity/List?groupId=ACC  (no groupId = the first group)
        public async Task<IActionResult> List(string? groupId) // 2026-12-04 17:30 modified: string? = optional (not required by model binding)
        {
            groupId = (groupId ?? "").Trim();

            List<SecurityGroupRow> groupList = await _repository.GroupList();
            if (groupId == "" && groupList.Count > 0)
            {
                groupId = groupList[0].GroupId;
            }

            List<SecurityRow> programList = new List<SecurityRow>();
            if (groupId != "")
            {
                programList = await _repository.ProgramList(groupId);
            }

            return Inertia.Render("ZSYSGroupSecurity/List", new
            {
                groupList = groupList,
                groupId = groupId,
                programList = programList
            });
        }

        // POST /ZSYSGroupSecurity/Save
        [HttpPost]
        public async Task<IActionResult> Save([FromBody] SecuritySaveForm form)
        {
            if (form == null)
            {
                return BackWithError("資料格式錯誤。");
            }

            form.GroupId = (form.GroupId ?? "").Trim();
            if (form.GroupId == "")
            {
                return BackWithError("沒有選擇群組，無法存檔。");
            }
            if (!await _repository.GroupExists(form.GroupId))
            {
                return BackWithError("找不到群組 " + form.GroupId + "。");
            }

            if (form.Rows == null)
            {
                form.Rows = new List<SecurityRow>();
            }

            foreach (SecurityRow row in form.Rows)
            {
                // Rights can only be 0 or 1
                row.IsView = row.IsView == 1 ? 1 : 0;
                row.IsAdd = row.IsAdd == 1 ? 1 : 0;
                row.IsEdit = row.IsEdit == 1 ? 1 : 0;
                row.IsDelete = row.IsDelete == 1 ? 1 : 0;
                row.IsPrint = row.IsPrint == 1 ? 1 : 0;
                row.IsSign = row.IsSign == 1 ? 1 : 0;
                row.Remark = (row.Remark ?? "").Trim();

                // REMARK is varchar(30): 1 Chinese word = 2 bytes
                if (TextBytes(row.Remark) > 30)
                {
                    return BackWithError("程式 " + row.FormId + " 的備註太長（最多 15 個中文字或 30 個英數字）。");
                }
            }

            await _repository.Save(form.GroupId, form.Rows);
            return BackWithSuccess("權限資料已存檔。");
        }

        // POST /ZSYSGroupSecurity/Copy : copy the rights of SourceId to TargetId
        [HttpPost]
        public async Task<IActionResult> Copy([FromBody] SecurityCopyForm form)
        {
            if (form == null)
            {
                return BackWithError("資料格式錯誤。");
            }

            string targetId = (form.TargetId ?? "").Trim();
            string sourceId = (form.SourceId ?? "").Trim();

            if (targetId == "")
            {
                return BackWithError("沒有目前群組，無法複製。");
            }
            if (sourceId == "")
            {
                return BackWithError("請選擇來源群組。");
            }
            if (targetId == sourceId)
            {
                return BackWithError("來源群組不可與目前群組相同。");
            }
            if (!await _repository.GroupExists(targetId) || !await _repository.GroupExists(sourceId))
            {
                return BackWithError("找不到群組。");
            }

            int count = await _repository.Copy(targetId, sourceId);
            return BackWithSuccess("已將 " + sourceId + " 的權限複製到 " + targetId + "（" + count + " 筆）。");
        }

        // Bytes of the text in varchar: English / number = 1, Chinese = 2
        private int TextBytes(string text)
        {
            int bytes = 0;
            foreach (char c in text)
            {
                if (c > 127)
                {
                    bytes += 2;
                }
                else
                {
                    bytes += 1;
                }
            }
            return bytes;
        }
    }
}
