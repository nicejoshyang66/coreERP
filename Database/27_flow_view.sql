/* ============================================================
   coreERP - 簽核 VIEWs (all documents that use flow)          2026-12-22 17:00 added
   Safe to run many times (CREATE OR ALTER).

   The flow pages (待我簽核 list / 簽核 page) only read these views,
   so they do not need to know the table of each program.

   A new program that needs flow:
     1. add one UNION ALL block to V_FLOW_HEAD and V_FLOW_ITEM (IDENT = SYS_PROGRAM.FORM_ID)
     2. set the levels in 簽核設定 (BSSP001)
     3. the 送簽 button calls FlowRepository.Send(...)
   A column the program does not have -> NULL (e.g. a document without DEBIT_ID)

   Now: MASP001 採購申請 (P_PURC_*), MASP002 出貨申請 (B_SALE_*)
   ============================================================ */
USE JSERP;
GO

/* ---------- V_FLOW_HEAD: heads ---------- */
CREATE OR ALTER VIEW dbo.V_FLOW_HEAD
AS
-- MASP001 採購申請
SELECT 'MASP001'     AS IDENT,
       DNO, COMPANY_ID, DNO_DATE, STAFF_ID, DEBIT_ID, CONTACT,
       N'供應商'      AS DEBIT_LABEL,   -- label of DEBIT_ID on the page
       CAST(NULL AS NVARCHAR(10)) AS CLASS_NAME,   -- no class
       TOTAL, DISCOUNT, TAX, AMOUNT,
       CAST(REMARK AS NVARCHAR(MAX)) AS REMARK
FROM dbo.P_PURC_HEAD

UNION ALL

-- MASP002 出貨申請 (CLASS 1 = 出貨, 0 = 退貨; money is always positive)
SELECT 'MASP002',
       DNO, COMPANY_ID, DNO_DATE, STAFF_ID, DEBIT_ID, CONTACT,
       N'客戶',
       CASE WHEN CLASS = 0 THEN N'退貨' ELSE N'出貨' END,
       TOTAL, DISCOUNT, TAX, AMOUNT,
       CAST(REMARK AS NVARCHAR(MAX))
FROM dbo.B_SALE_HEAD;
GO

/* ---------- V_FLOW_ITEM: items ---------- */
CREATE OR ALTER VIEW dbo.V_FLOW_ITEM
AS
-- MASP001 採購申請
SELECT 'MASP001' AS IDENT,
       DNO, COMPANY_ID, SEQ, OBJECT_ID, NUM, PRICE,
       CAST(REMARK AS NVARCHAR(MAX)) AS REMARK
FROM dbo.P_PURC_ITEM

UNION ALL

-- MASP002 出貨申請
SELECT 'MASP002',
       DNO, COMPANY_ID, SEQ, OBJECT_ID, NUM, PRICE,
       CAST(REMARK AS NVARCHAR(MAX))
FROM dbo.B_SALE_ITEM;
GO

/* ---------- Check ---------- */
SELECT IDENT, COUNT(*) AS HEADS FROM dbo.V_FLOW_HEAD GROUP BY IDENT;
SELECT IDENT, COUNT(*) AS ITEMS FROM dbo.V_FLOW_ITEM GROUP BY IDENT;
GO
