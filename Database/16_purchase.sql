/* ============================================================
   coreERP - 採購單 (P_PURC_HEAD / P_PURC_ITEM)                2026-12-18 11:30 added
   Safe to run many times.

   1. Create P_PURC_HEAD (單頭)  structure copied from zzzJWERP
   2. Create P_PURC_ITEM (單身)  structure copied from zzzJWERP
      CRATE_DATE, CRATE_TIME, CRATE_ID, MODIFY_DATE, MODIFY_TIME, MODIFY_ID are not copied
   3. Copy the rows from zzzJWERP (only rows not in JSERP yet)
   Note: END is a SQL keyword, so it is written as [END]
   ============================================================ */
USE JSERP;
GO

/* ---------- Step 1: create P_PURC_HEAD ---------- */
IF OBJECT_ID('dbo.P_PURC_HEAD', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.P_PURC_HEAD (
        -- 2026-12-22 17:00 modified: same as the live table
        --   DEPT_ID, TEL, FAX, EMAIL, [END], VOID removed (作廢 = 不同意 in F_FLOW_DOC), FUN_ID added
        DNO         NVARCHAR(10)  NOT NULL,   -- 採購單號 (e.g. 2024050001)
        COMPANY_ID  NVARCHAR(8)   NOT NULL,   -- 公司別
        DNO_DATE    DATE          NULL,       -- 單據日期
        STAFF_ID    NVARCHAR(8)   NULL,       -- 採購人員
        DEBIT_ID    NVARCHAR(25)  NULL,       -- 供應商 (_T_COMPAY.DEBIT_ID)
        CONTACT     NVARCHAR(20)  NULL,       -- 聯絡人
        TOTAL       INT           NULL,       -- 小計
        DISCOUNT    INT           NULL,       -- 折扣
        TAX         INT           NULL,       -- 稅額
        AMOUNT      INT           NULL,       -- 總計
        FUN_ID      NVARCHAR(8)   NULL,       -- 程式代號 (empty for now)
        REMARK      NTEXT         NULL,       -- 備註
        CONSTRAINT PK_P_PURC_HEAD PRIMARY KEY (DNO, COMPANY_ID)
    );
END
GO

/* ---------- Step 2: create P_PURC_ITEM ---------- */
IF OBJECT_ID('dbo.P_PURC_ITEM', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.P_PURC_ITEM (
        DNO         NVARCHAR(10)  NOT NULL,   -- 採購單號 (P_PURC_HEAD.DNO)
        COMPANY_ID  NVARCHAR(8)   NOT NULL,   -- 公司別
        SEQ         SMALLINT      NOT NULL,   -- 項次 (2026-12-22 09:36 modified: ITEM -> SEQ)
        CLASS_ID    NVARCHAR(6)   NULL,       -- 物件分類
        OBJECT_ID   NVARCHAR(10)  NULL,       -- 物件編號 (_O_OBJECT.OBJECT_ID)
        NUM         FLOAT         NULL,       -- 數量
        -- 2026-12-22 16:10 modified: UNIT removed, the unit comes from _O_OBJECT.UNIT
        PRICE       FLOAT         NULL,       -- 單價
        -- 2026-12-22 09:36 modified: SUBTOTAL removed, = ROUND(NUM * PRICE, 0)
        REMARK      NTEXT         NULL,       -- 備註
        CONSTRAINT PK_P_PURC_ITEM PRIMARY KEY (DNO, COMPANY_ID, SEQ)
    );
END
GO

/* ---------- Step 3: copy rows from zzzJWERP ---------- */
-- 2026-12-22 17:00 modified: DEPT_ID, TEL, FAX, EMAIL, [END], VOID not copied
INSERT INTO dbo.P_PURC_HEAD
    (DNO, COMPANY_ID, DNO_DATE, STAFF_ID, DEBIT_ID, CONTACT,
     TOTAL, DISCOUNT, TAX, AMOUNT, REMARK)
SELECT H.DNO, H.COMPANY_ID, H.DNO_DATE, H.STAFF_ID, H.DEBIT_ID, H.CONTACT,
       H.TOTAL, H.DISCOUNT, H.TAX, H.AMOUNT, H.REMARK
FROM zzzJWERP.dbo.P_PURC_HEAD H
WHERE NOT EXISTS (SELECT 1 FROM dbo.P_PURC_HEAD X
                  WHERE X.DNO = H.DNO AND X.COMPANY_ID = H.COMPANY_ID);
GO

-- 2026-12-22 09:36 modified: old ITEM -> new SEQ, SUBTOTAL not copied
-- 2026-12-22 16:10 modified: UNIT not copied
INSERT INTO dbo.P_PURC_ITEM
    (DNO, COMPANY_ID, SEQ, CLASS_ID, OBJECT_ID, NUM, PRICE, REMARK)
SELECT I.DNO, I.COMPANY_ID, I.ITEM, I.CLASS_ID, I.OBJECT_ID, I.NUM, I.PRICE, I.REMARK
FROM zzzJWERP.dbo.P_PURC_ITEM I
WHERE NOT EXISTS (SELECT 1 FROM dbo.P_PURC_ITEM X
                  WHERE X.DNO = I.DNO AND X.COMPANY_ID = I.COMPANY_ID AND X.SEQ = I.ITEM);
GO

/* ---------- Check ---------- */
SELECT 'P_PURC_HEAD' AS TBL, COUNT(*) AS CNT FROM dbo.P_PURC_HEAD
UNION ALL
SELECT 'P_PURC_ITEM', COUNT(*) FROM dbo.P_PURC_ITEM;

-- items without a head (should be 0)
SELECT I.DNO, I.COMPANY_ID, I.SEQ   -- 2026-12-22 09:36 modified: ITEM -> SEQ
FROM dbo.P_PURC_ITEM I
WHERE NOT EXISTS (SELECT 1 FROM dbo.P_PURC_HEAD H
                  WHERE H.DNO = I.DNO AND H.COMPANY_ID = I.COMPANY_ID);
GO
