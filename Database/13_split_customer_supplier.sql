/* ============================================================
   coreERP - split BASComPay into BASCustomer / BASSupplier   2026-12-18 10:00 added
   Safe to run many times.

   Before: both menus use BASComPay, ROUTE_NAME tells the class
     BASP001 客戶   -> /BASComPay/List?CLASSID=A
     BASP002 供應商 -> /BASComPay/List?CLASSID=B
   After: one controller each, no ROUTE_NAME needed
     BASP001 客戶   -> /BASCustomer/List
     BASP002 供應商 -> /BASSupplier/List
   Rights (SYS_PROGRAM_D) use FORM_ID, so they do not change.
   ============================================================ */
USE JSERP;
GO

/* ---------- Step 1: 客戶 ---------- */
UPDATE dbo.SYS_PROGRAM SET
    CONTROLLER_NAME = 'BASCustomer',
    ACTION_NAME     = 'List',
    ROUTE_NAME      = NULL
WHERE FORM_ID = 'BASP001';
GO

/* ---------- Step 2: 供應商 ---------- */
UPDATE dbo.SYS_PROGRAM SET
    CONTROLLER_NAME = 'BASSupplier',
    ACTION_NAME     = 'List',
    ROUTE_NAME      = NULL
WHERE FORM_ID = 'BASP002';
GO

/* ---------- Check ---------- */
SELECT FORM_ID, FORM_CAPTION, CONTROLLER_NAME, ACTION_NAME, ROUTE_NAME
FROM dbo.SYS_PROGRAM
WHERE FORM_ID IN ('BASP001', 'BASP002');
GO
