// 2026-10-28 15:00 added (jsERP): 角色資料維護, one page with tabs Users / Roles
// 2026-12-04 15:40 rewritten (coreERP): Inertia
//   GET  /ZSYSRole/List : users + roles (ClientApp/Pages/ZSYSRole/List.vue)
//   POST /ZSYSRole/UserCreate, UserUpdate, UserPassword, UserDelete?userId=JOSH
//   POST /ZSYSRole/RoleCreate, RoleUpdate, RoleDelete?roleId=MIS00
//   Every POST goes back to the List page (Back / BackWithError / BackWithSuccess)
using coreERP.Services;
using InertiaCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace coreERP.Controllers
{
    [Authorize]
    public class ZSYSRoleController : AppController
    {
        private readonly RoleRepository _repository;

        public ZSYSRoleController(RoleRepository repository)
        {
            _repository = repository;
        }

        // GET /ZSYSRole/List : the page with all users and all roles
        public async Task<IActionResult> List()
        {
            return Inertia.Render("ZSYSRole/List", new
            {
                userList = await _repository.UserList(),   // Users tab (also the options of the 使用者 select)
                roleList = await _repository.RoleList()    // Roles tab
            });
        }

        // ==================== Users tab ====================

        // POST /ZSYSRole/UserCreate
        [HttpPost]
        public async Task<IActionResult> UserCreate([FromBody] UserRow user)
        {
            string message = CheckUser(user);
            if (message != "")
            {
                return BackWithError(message);
            }

            if (await _repository.UserExists(user.UserId))
            {
                return BackWithError("帳號 " + user.UserId + " 已經存在。");
            }

            await _repository.UserInsert(user);
            return Back();
        }

        // POST /ZSYSRole/UserUpdate
        [HttpPost]
        public async Task<IActionResult> UserUpdate([FromBody] UserRow user)
        {
            string message = CheckUser(user);
            if (message != "")
            {
                return BackWithError(message);
            }

            bool ok = await _repository.UserUpdate(user);
            if (!ok)
            {
                return BackWithError("修改失敗，找不到這筆資料。");
            }
            return Back();
        }

        // POST /ZSYSRole/UserPassword : change password (lock button)
        [HttpPost]
        public async Task<IActionResult> UserPassword([FromBody] PasswordForm form)
        {
            if (form == null)
            {
                return BackWithError("資料格式錯誤。");
            }

            string newPassword = (form.NewPassword ?? "").Trim();
            string confirmPassword = (form.ConfirmPassword ?? "").Trim();

            if (newPassword == "")
            {
                return BackWithError("請輸入新的密碼。");
            }
            if (newPassword.Length > 50)
            {
                return BackWithError("密碼最多 50 個字。");
            }
            if (newPassword != confirmPassword)
            {
                return BackWithError("兩次輸入的密碼不一樣。");
            }

            bool ok = await _repository.UserChangePassword(form.UserId ?? "", newPassword);
            if (!ok)
            {
                return BackWithError("修改失敗，找不到這筆資料。");
            }
            return BackWithSuccess("密碼已變更。");
        }

        // POST /ZSYSRole/UserDelete?userId=JOSH
        [HttpPost]
        public async Task<IActionResult> UserDelete(string? userId) // 2026-12-04 17:30 modified: string? = optional (not required by model binding)
        {
            userId = userId ?? "";

            // A user who still has roles can not be deleted
            int roleCount = await _repository.UserRoleCount(userId);
            if (roleCount > 0)
            {
                return BackWithError("帳號 " + userId + " 還有 " + roleCount + " 個角色，請先到 Roles 分頁刪除角色。");
            }

            bool ok = await _repository.UserDelete(userId);
            if (!ok)
            {
                return BackWithError("刪除失敗，找不到這筆資料。");
            }
            return Back();
        }

        // Trim text and check required fields. Return "" when OK.
        private string CheckUser(UserRow? user)
        {
            if (user == null)
            {
                return "資料格式錯誤。";
            }

            user.UserId = (user.UserId ?? "").Trim().ToUpper();
            user.UserName = (user.UserName ?? "").Trim();
            user.Email = (user.Email ?? "").Trim();
            user.IsActive = user.IsActive == 0 ? 0 : 1;  // only 0 or 1
            user.Description = (user.Description ?? "").Trim();
            user.Tel = (user.Tel ?? "").Trim();
            user.Mobile = (user.Mobile ?? "").Trim();

            if (user.UserId == "")
            {
                return "請輸入帳號。";
            }
            if (user.UserName == "")
            {
                return "請輸入姓名。";
            }
            return "";
        }

        // ==================== Roles tab ====================

        // POST /ZSYSRole/RoleCreate
        [HttpPost]
        public async Task<IActionResult> RoleCreate([FromBody] RoleRow role)
        {
            string message = await CheckRole(role);
            if (message != "")
            {
                return BackWithError(message);
            }

            if (await _repository.RoleExists(role.RoleId))
            {
                return BackWithError("角色 " + role.RoleId + " 已經存在。");
            }

            await _repository.RoleInsert(role);
            return Back();
        }

        // POST /ZSYSRole/RoleUpdate
        [HttpPost]
        public async Task<IActionResult> RoleUpdate([FromBody] RoleRow role)
        {
            string message = await CheckRole(role);
            if (message != "")
            {
                return BackWithError(message);
            }

            bool ok = await _repository.RoleUpdate(role);
            if (!ok)
            {
                return BackWithError("修改失敗，找不到這筆資料。");
            }
            return Back();
        }

        // POST /ZSYSRole/RoleDelete?roleId=MIS00 (also removes it from all role groups)
        [HttpPost]
        public async Task<IActionResult> RoleDelete(string? roleId) // 2026-12-04 17:30 modified: string? = optional (not required by model binding)
        {
            bool ok = await _repository.RoleDelete(roleId ?? "");
            if (!ok)
            {
                return BackWithError("刪除失敗，找不到這筆資料。");
            }
            return Back();
        }

        // Trim text and check required fields. Return "" when OK.
        private async Task<string> CheckRole(RoleRow? role)
        {
            if (role == null)
            {
                return "資料格式錯誤。";
            }

            role.RoleId = (role.RoleId ?? "").Trim().ToUpper();
            role.RoleDesc = (role.RoleDesc ?? "").Trim();
            role.UserId = (role.UserId ?? "").Trim();

            if (role.RoleId == "")
            {
                return "請輸入角色代號。";
            }
            if (role.UserId == "")
            {
                return "請選擇使用者。";
            }
            if (!await _repository.UserExists(role.UserId))
            {
                return "找不到使用者 " + role.UserId + "。";
            }
            return "";
        }
    }
}
