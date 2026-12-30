/* ============================================================
   coreERP - 共用選單設定 menu (BASCode)                       2026-12-22 15:00 added
   Safe to run many times.

   Run 23_code.sql first (creates _C_CODE_HEAD / _C_CODE_ITEM).
   1. Menu BSSP002 (already there) -> controller BASCode, action List
   ============================================================ */
USE JSERP;
GO

/* ---------- Step 1: menu BSSP002 -> BASCode/List ---------- */
UPDATE dbo.SYS_PROGRAM
SET CONTROLLER_NAME = 'BASCode', ACTION_NAME = 'List'
WHERE FORM_ID = 'BSSP002';
GO

/* ---------- Check ---------- */
SELECT FORM_ID, FORM_CAPTION, PARENT_ID, SORT_NO, CONTROLLER_NAME, ACTION_NAME
FROM dbo.SYS_PROGRAM
WHERE PARENT_ID = 'BSS'
ORDER BY SORT_NO;
GO
