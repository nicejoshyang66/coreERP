// 2026-12-18 10:00 added: 客戶基本資料 (BASP001), split from BASComPayController
//   table _T_COMPAY (shared with 供應商), _T_CPYCLS CLASS_ID = 'A' (客戶)
//   GET  /BASCustomer/List?keyword=xx : the page + rows (ClientApp/Pages/BASCustomer/List.vue)
//   POST /BASCustomer/Create, Update, Delete?debitId=xx
//   SYS_PROGRAM BASP001: CONTROLLER_NAME = 'BASCustomer', no ROUTE_NAME (Database/13_split_customer_supplier.sql)
using coreERP.Filters;
using coreERP.Services;
using InertiaCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace coreERP.Controllers
{
    [Authorize]
    public class BASCustomerController : AppController
    {
        // this controller is always 客戶 (CLASS_ID = 'A')
        private const string ClassId = "A";

        private readonly ComPayRepository _repository;

        public BASCustomerController(ComPayRepository repository)
        {
            _repository = repository;
        }

        // GET /BASCustomer/List?keyword=xxx
        // (the 檢視 right is checked by InertiaShareFilter)
        public async Task<IActionResult> List(string? keyword)
        {
            keyword = (keyword ?? "").Trim();

            return Inertia.Render("BASCustomer/List", new
            {
                keyword = keyword,
                rows = await _repository.List(ClassId, keyword)
            });
        }

        // POST /BASCustomer/Create
        [HttpPost]
        [ProgramRight("ADD")]
        public async Task<IActionResult> Create([FromBody] ComPayRow row)
        {
            string message = CheckRow(row);
            if (message != "")
            {
                return BackWithError(message);
            }

            if (await _repository.CompanyExists(row.DebitId))
            {
                if (await _repository.ClassExists(row.DebitId, ClassId))
                {
                    return BackWithError("代號 " + row.DebitId + " 已經存在。");
                }

                // The company is already a 供應商: only add it as 客戶
                await _repository.InsertClass(row.DebitId, ClassId);
                return BackWithSuccess("代號:" + row.DebitId + " 已是供應商，已加入客戶 (公司資料不變)。");
            }

            await _repository.Insert(row, ClassId);
            return Back();
        }

        // POST /BASCustomer/Update
        [HttpPost]
        [ProgramRight("EDIT")]
        public async Task<IActionResult> Update([FromBody] ComPayRow row)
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

        // POST /BASCustomer/Delete?debitId=xxx
        // delete _T_COMPAY and all its rows in _T_CPYCLS
        [HttpPost]
        [ProgramRight("DELETE")]
        public async Task<IActionResult> Delete(string? debitId)
        {
            bool success = await _repository.Delete((debitId ?? "").Trim());
            if (!success)
            {
                return BackWithError("刪除失敗，找不到這筆資料。");
            }
            return Back();
        }

        // Trim text and check required fields. Return "" when OK.
        private string CheckRow(ComPayRow? row)
        {
            if (row == null)
            {
                return "資料格式錯誤。";
            }

            row.DebitId = (row.DebitId ?? "").Trim();
            if (row.DebitId == "")
            {
                return "請輸入代號。";
            }
            if (string.IsNullOrWhiteSpace(row.DebitNick))
            {
                return "請輸入簡稱。";
            }
            return "";
        }
    }
}
