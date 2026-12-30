# 專案撰寫規則

1. 本專案以簡單易懂的教學程式碼為主。
2. 新增或修改 HTML、Vue 程式碼時，不加入任何 `aria-*` 屬性。
3. 不需另外解釋或提醒省略 `aria-*` 的影響。
4. 除非我主動要求，否則不要補回這些屬性。
5. 註解<!----> 用英文  
6. 使用 .net core mvc 架構
7. 使用 Dapper
8. 使用 https://inertiacore.net/ 的架構
9. 全部用 Vue, conposition API 的架構
10. 需要 RWD, 請使用 bootstrap 5
11. 盡量用初學者能看懂理解的語法
12. 如果有新增或修改, 都在新增或修改的程式碼旁加註修改日期+時間
13. 如果有拷貝舊資料庫(zzzJWERP) 的 TABLE, 欄位: CRATE_DATE,CRATE_TIME,CRATE_ID,MIDIFY_DATE,
    MODIFT_TIME, MODIFY_ID  一律不要
14. 樣式: 包含顏色,字型, 排版等等, 參考 controller: BASCustomer 的方式  
15. 同意 claude 直接 CREATE,UPDATE,DELETE 資料庫
16. 所有 TABLE 的 COMPANY_ID 欄位直接填 A (暫時, 因為 PK 不可空白)
17. 中文名稱: 抓 ms_description