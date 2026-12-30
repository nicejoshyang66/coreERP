// 2026-12-18 11:00 added: 銀行基本設定 (BSSP004, table _P_BANK)
//   GET  /BASBank/List?keyword=xx : the page + rows (ClientApp/Pages/BASBank/List.vue)
//   POST /BASBank/Create, /BASBank/Update, /BASBank/Delete?bankId=xx
//   SYS_PROGRAM BSSP004 has no ROUTE_NAME (Database/15_bank_menu.sql)
using coreERP.Filters;
using coreERP.Services;
using InertiaCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace coreERP.Controllers
{
    [Authorize]
    public class BASBankController : AppController
    {
        private readonly BankRepository _repository;

        public BASBankController(BankRepository repository)
        {
            _repository = repository;
        }

        // GET /BASBank/List?keyword=xxx
        // (the 檢視 right is checked by InertiaShareFilter)
        public async Task<IActionResult> List(string? keyword)
        {
            keyword = (keyword ?? "").Trim();

            return Inertia.Render("BASBank/List", new
            {
                keyword = keyword,
                rows = await _repository.List(keyword)
            });
        }

        // POST /BASBank/Create
        [HttpPost]
        [ProgramRight("ADD")]
        public async Task<IActionResult> Create([FromBody] BankRow row)
        {
            string message = CheckRow(row);
            if (message != "")
            {
                return BackWithError(message);
            }

            if (await _repository.Exists(row.BankId))
            {
                return BackWithError("銀行代碼 " + row.BankId + " 已經存在。");
            }

            await _repository.Insert(row);
            return Back();
        }

        // POST /BASBank/Update
        [HttpPost]
        [ProgramRight("EDIT")]
        public async Task<IActionResult> Update([FromBody] BankRow row)
        {
            string message = CheckRow(row);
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

        // POST /BASBank/Delete?bankId=xxx
        [HttpPost]
        [ProgramRight("DELETE")]
        public async Task<IActionResult> Delete(string? bankId)
        {
            bool success = await _repository.Delete((bankId ?? "").Trim());
            if (!success)
            {
                return BackWithError("刪除失敗，找不到這筆資料。");
            }
            return Back();
        }

        // Trim text and check required fields / lengths. Return "" when OK.
        private string CheckRow(BankRow? row)
        {
            if (row == null)
            {
                return "資料格式錯誤。";
            }

            row.BankId = (row.BankId ?? "").Trim();
            row.BankName = (row.BankName ?? "").Trim();

            if (row.BankId == "")
            {
                return "請輸入銀行代碼。";
            }
            if (row.BankName == "")
            {
                return "請輸入銀行名稱。";
            }

            // same lengths as the table columns
            if (row.BankId.Length > 3)
            {
                return "銀行代碼最多 3 個字。";
            }
            if (row.BankName.Length > 25)
            {
                return "銀行名稱最多 25 個字。";
            }
            return "";
        }
    }
}
