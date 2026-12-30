// 2026-10-30 19:32 added (jsERP): 角色群組設定
//   Left  : SYS_ROLEGROUPS add / edit / delete
//   Right : click a group -> roles in this group (SYS_ROLEGROUPS_D) add / edit / delete
// 2026-12-04 15:45 rewritten (coreERP): Inertia
//   GET /ZSYSRoleGroup/List?groupId=ACC : the selected group is in the URL (ClientApp/Pages/ZSYSRoleGroup/List.vue)
using coreERP.Services;
using InertiaCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace coreERP.Controllers
{
    [Authorize]
    public class ZSYSRoleGroupController : AppController
    {
        private readonly RoleGroupRepository _repository;

        public ZSYSRoleGroupController(RoleGroupRepository repository)
        {
            _repository = repository;
        }

        // GET /ZSYSRoleGroup/List?groupId=ACC
        public async Task<IActionResult> List(string? groupId) // 2026-12-04 17:30 modified: string? = optional (not required by model binding)
        {
            groupId = (groupId ?? "").Trim();

            List<GroupRow> groupList = await _repository.GroupList();

            // The selected group does not exist (e.g. just deleted) -> nothing selected
            bool found = false;
            foreach (GroupRow group in groupList)
            {
                if (group.GroupId == groupId)
                {
                    found = true;
                }
            }
            if (!found)
            {
                groupId = "";
            }

            // Right side: roles of the selected group
            List<GroupRoleRow> roleList = new List<GroupRoleRow>();
            if (groupId != "")
            {
                roleList = await _repository.GroupRoleList(groupId);
            }

            return Inertia.Render("ZSYSRoleGroup/List", new
            {
                groupList = groupList,
                selectedGroupId = groupId,
                roleList = roleList,
                allRoleList = await _repository.AllRoleList()   // options of the ROLE_ID select (Vue picks the free roles)
            });
        }

        // ==================== Left: role groups ====================

        // POST /ZSYSRoleGroup/GroupCreate
        [HttpPost]
        public async Task<IActionResult> GroupCreate([FromBody] GroupRow group)
        {
            string message = CheckGroup(group);
            if (message != "")
            {
                return BackWithError(message);
            }

            if (await _repository.GroupExists(group.GroupId))
            {
                return BackWithError("群組 " + group.GroupId + " 已經存在。");
            }

            await _repository.GroupInsert(group);
            return Back();
        }

        // POST /ZSYSRoleGroup/GroupUpdate
        [HttpPost]
        public async Task<IActionResult> GroupUpdate([FromBody] GroupRow group)
        {
            string message = CheckGroup(group);
            if (message != "")
            {
                return BackWithError(message);
            }

            bool ok = await _repository.GroupUpdate(group);
            if (!ok)
            {
                return BackWithError("修改失敗，找不到這筆資料。");
            }
            return Back();
        }

        // POST /ZSYSRoleGroup/GroupDelete?groupId=QC
        [HttpPost]
        public async Task<IActionResult> GroupDelete(string? groupId) // 2026-12-04 17:30 modified: string? = optional (not required by model binding)
        {
            bool ok = await _repository.GroupDelete(groupId ?? "");
            if (!ok)
            {
                return BackWithError("刪除失敗，找不到這筆資料。");
            }
            return Back();
        }

        // Trim text and check required fields. Return "" when OK.
        private string CheckGroup(GroupRow? group)
        {
            if (group == null)
            {
                return "資料格式錯誤。";
            }

            group.GroupId = (group.GroupId ?? "").Trim().ToUpper();
            group.GroupDesc = (group.GroupDesc ?? "").Trim();

            if (group.GroupId == "")
            {
                return "請輸入群組代號。";
            }
            return "";
        }

        // ==================== Right: roles in one group ====================

        // POST /ZSYSRoleGroup/GroupRoleCreate
        [HttpPost]
        public async Task<IActionResult> GroupRoleCreate([FromBody] GroupRoleForm form)
        {
            string message = await CheckGroupRole(form);
            if (message != "")
            {
                return BackWithError(message);
            }

            await _repository.GroupRoleInsert(form);
            return Back();
        }

        // POST /ZSYSRoleGroup/GroupRoleUpdate
        [HttpPost]
        public async Task<IActionResult> GroupRoleUpdate([FromBody] GroupRoleForm form)
        {
            string message = await CheckGroupRole(form);
            if (message != "")
            {
                return BackWithError(message);
            }

            bool ok = await _repository.GroupRoleUpdate(form);
            if (!ok)
            {
                return BackWithError("修改失敗，找不到這筆資料。");
            }
            return Back();
        }

        // POST /ZSYSRoleGroup/GroupRoleDelete?groupId=ACC&roleId=ACC01
        [HttpPost]
        public async Task<IActionResult> GroupRoleDelete(string? groupId, string? roleId) // 2026-12-04 17:30 modified: string? = optional (not required by model binding)
        {
            bool ok = await _repository.GroupRoleDelete(groupId ?? "", roleId ?? "");
            if (!ok)
            {
                return BackWithError("刪除失敗，找不到這筆資料。");
            }
            return Back();
        }

        // Check the form of the right side. Return "" when OK.
        private async Task<string> CheckGroupRole(GroupRoleForm? form)
        {
            if (form == null)
            {
                return "資料格式錯誤。";
            }

            form.GroupId = (form.GroupId ?? "").Trim();
            form.OldRoleId = (form.OldRoleId ?? "").Trim();
            form.RoleId = (form.RoleId ?? "").Trim();

            if (!await _repository.GroupExists(form.GroupId))
            {
                return "找不到群組 " + form.GroupId + "。";
            }
            if (form.RoleId == "")
            {
                return "請選擇角色。";
            }
            if (!await _repository.RoleExists(form.RoleId))
            {
                return "找不到角色 " + form.RoleId + "。";
            }

            // One role can only be in one group (editing and not changing the role is OK)
            string? groupOfRole = await _repository.GroupOfRole(form.RoleId);
            if (groupOfRole != null && form.RoleId != form.OldRoleId)
            {
                return "角色 " + form.RoleId + " 已經在群組 " + groupOfRole + " 裡了。";
            }
            return "";
        }
    }
}
