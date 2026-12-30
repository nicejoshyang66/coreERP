/* ============================================================
   coreERP - 銷貨單 (B_SALE_HEAD / B_SALE_ITEM)                2026-12-22 10:00 added
   Safe to run many times.

   1. Create B_SALE_HEAD (單頭)  structure copied from zzzJWERP
   2. Create B_SALE_ITEM (單身)  structure copied from zzzJWERP
      rowid (identity), CRATE_DATE, CRATE_TIME, CRATE_ID,
      MODIFY_DATE, MODIFY_TIME, MODIFY_ID are not copied
   3. Copy the rows from zzzJWERP (only rows not in JSERP yet)
   Note: END is a SQL keyword, so it is written as [END]
   ============================================================ */
USE JSERP;
GO

/* ---------- Step 1: create B_SALE_HEAD ---------- */
IF OBJECT_ID('dbo.B_SALE_HEAD', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.B_SALE_HEAD (
        DNO         NVARCHAR(10)  NOT NULL,   -- 銷貨單號 (e.g. 2025040001)
        COMPANY_ID  NVARCHAR(8)   NOT NULL,   -- 公司別
        DEPT_ID     NVARCHAR(8)   NULL,       -- 部門
        DNO_DATE    DATE          NULL,       -- 單據日期
        CLASS       BIT           NULL,       -- 類別
        STAFF_ID    NVARCHAR(8)   NULL,       -- 業務人員
        DEBIT_ID    NVARCHAR(25)  NULL,       -- 客戶 (_T_COMPAY.DEBIT_ID)
        CONTACT     NVARCHAR(20)  NULL,       -- 聯絡人
        TEL         NVARCHAR(50)  NULL,       -- 電話
        FAX         NVARCHAR(50)  NULL,       -- 傳真
        EMAIL       NVARCHAR(50)  NULL,       -- Email
        TOTAL       INT           NULL,       -- 小計
        COST        INT           NULL,       -- 成本
        DISCOUNT    INT           NULL,       -- 折扣
        TAX         INT           NULL,       -- 稅額
        AMOUNT      INT           NULL,       -- 總計
        DATE_REC    DATETIME      NULL,       -- 收款日期
        IS_REC      BIT           NULL,       -- 已收款
        FUN_ID      NVARCHAR(8)   NULL,       -- 程式代號
        REMARK      NTEXT         NULL,       -- 備註
        [END]       BIT           NULL,       -- 結案
        VOID        BIT           NULL,       -- 作廢
        CONSTRAINT PK_B_SALE_HEAD PRIMARY KEY (DNO, COMPANY_ID)
    );
END
GO

/* ---------- Step 2: create B_SALE_ITEM ---------- */
IF OBJECT_ID('dbo.B_SALE_ITEM', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.B_SALE_ITEM (
        DNO         NVARCHAR(10)  NOT NULL,   -- 銷貨單號 (B_SALE_HEAD.DNO)
        COMPANY_ID  NVARCHAR(8)   NOT NULL,   -- 公司別
        ITEM        SMALLINT      NOT NULL,   -- 項次
        CLASS_ID    NVARCHAR(6)   NULL,       -- 物件分類
        OBJECT_ID   NVARCHAR(10)  NULL,       -- 物件編號 (_O_OBJECT.OBJECT_ID)
        NUM         FLOAT         NULL,       -- 數量
        UNIT        NVARCHAR(6)   NULL,       -- 單位
        PRICE       FLOAT         NULL,       -- 單價
        SUBTOTAL    INT           NULL,       -- 小計
        COST        FLOAT         NULL,       -- 成本單價
        SUBCOST     INT           NULL,       -- 成本小計
        REMARK      NTEXT         NULL,       -- 備註
        CONSTRAINT PK_B_SALE_ITEM PRIMARY KEY (DNO, COMPANY_ID, ITEM)
    );
END
GO

/* ---------- Step 3: copy rows from zzzJWERP ---------- */
INSERT INTO dbo.B_SALE_HEAD
    (DNO, COMPANY_ID, DEPT_ID, DNO_DATE, CLASS, STAFF_ID, DEBIT_ID, CONTACT, TEL, FAX, EMAIL,
     TOTAL, COST, DISCOUNT, TAX, AMOUNT, DATE_REC, IS_REC, FUN_ID, REMARK, [END], VOID)
SELECT H.DNO, 'A', H.DEPT_ID, H.DNO_DATE, H.CLASS, H.STAFF_ID, H.DEBIT_ID, H.CONTACT, H.TEL, H.FAX, H.EMAIL,
       H.TOTAL, H.COST, H.DISCOUNT, H.TAX, H.AMOUNT, H.DATE_REC, H.IS_REC, H.FUN_ID, H.REMARK, H.[END], H.VOID
FROM zzzJWERP.dbo.B_SALE_HEAD H
WHERE H.DNO IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.B_SALE_HEAD X
                  WHERE X.DNO = H.DNO AND X.COMPANY_ID = 'A');
GO

INSERT INTO dbo.B_SALE_ITEM
    (DNO, COMPANY_ID, ITEM, CLASS_ID, OBJECT_ID, NUM, UNIT, PRICE, SUBTOTAL, COST, SUBCOST, REMARK)
SELECT I.DNO, 'A', I.ITEM, I.CLASS_ID, I.OBJECT_ID, I.NUM, I.UNIT, I.PRICE, I.SUBTOTAL, I.COST, I.SUBCOST, I.REMARK
FROM zzzJWERP.dbo.B_SALE_ITEM I
WHERE I.DNO IS NOT NULL AND I.ITEM IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.B_SALE_ITEM X
                  WHERE X.DNO = I.DNO AND X.COMPANY_ID = 'A' AND X.ITEM = I.ITEM);
GO

/* ---------- Check ---------- */
SELECT 'B_SALE_HEAD' AS TBL, COUNT(*) AS CNT FROM dbo.B_SALE_HEAD
UNION ALL
SELECT 'B_SALE_ITEM', COUNT(*) FROM dbo.B_SALE_ITEM;

-- items without a head (should be 0 if the old data is clean)
SELECT I.DNO, I.COMPANY_ID, I.ITEM
FROM dbo.B_SALE_ITEM I
WHERE NOT EXISTS (SELECT 1 FROM dbo.B_SALE_HEAD H
                  WHERE H.DNO = I.DNO AND H.COMPANY_ID = I.COMPANY_ID);
GO
