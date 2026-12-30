/* ============================================================
   coreERP - 銀行基本設定 menu (BASBank)                       2026-12-18 11:00 added
   Safe to run many times.

   Run 14_bank.sql first (creates _P_BANK).
   TR_SYS_PROGRAM adds the SYS_PROGRAM_D rows (rights of every role group).

   1. Menu BSSP004 under 基礎設定 (BSS), after BSSP002 (05)
   ============================================================ */
USE JSERP;
GO

/* ---------- Step 1: add the menu ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.SYS_PROGRAM WHERE FORM_ID = 'BSSP004')
BEGIN
    INSERT INTO dbo.SYS_PROGRAM
        (FORM_ID, FORM_CAPTION, PARENT_ID, SORT_NO, CONTROLLER_NAME, ACTION_NAME, ROUTE_NAME, IS_ENABLED, REMARK)
    VALUES
        ('BSSP004', N'銀行基本設定', 'BSS', '07', 'BASBank', 'List', NULL, 1, NULL);
END
GO

/* ---------- Check ---------- */
SELECT FORM_ID, FORM_CAPTION, PARENT_ID, SORT_NO, CONTROLLER_NAME, ACTION_NAME
FROM dbo.SYS_PROGRAM
WHERE PARENT_ID = 'BSS'
ORDER BY SORT_NO;

SELECT ROLEGROUP_ID, IS_VIEW
FROM dbo.SYS_PROGRAM_D
WHERE FORM_ID = 'BSSP004'
ORDER BY ROLEGROUP_ID;
GO
