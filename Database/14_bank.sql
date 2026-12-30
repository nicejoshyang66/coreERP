/* ============================================================
   coreERP - 銀行資料 (_P_BANK)                                2026-12-18 10:30 added
   Safe to run many times.

   1. Create _P_BANK  (structure copied from zzzJWERP)
      CRATE_DATE, CRATE_TIME, CRATE_ID, MODIFY_DATE, MODIFY_TIME, MODIFY_ID are not copied
   2. Copy the rows from zzzJWERP (only banks not in JSERP yet)
   ============================================================ */
USE JSERP;
GO

/* ---------- Step 1: create _P_BANK ---------- */
IF OBJECT_ID('dbo._P_BANK', 'U') IS NULL
BEGIN
    CREATE TABLE dbo._P_BANK (
        BANK_ID    NVARCHAR(3)   NOT NULL,   -- 銀行代碼 (e.g. 004)
        BANK_NAME  NVARCHAR(25)  NULL,       -- 銀行名稱
        IS_STOP    BIT           NULL,       -- 停用
        REMARK     NTEXT         NULL,       -- 備註
        CONSTRAINT PK__P_BANK PRIMARY KEY (BANK_ID)
    );
END
GO

/* ---------- Step 2: copy rows from zzzJWERP ---------- */
INSERT INTO dbo._P_BANK (BANK_ID, BANK_NAME, IS_STOP, REMARK)
SELECT B.BANK_ID, B.BANK_NAME, B.IS_STOP, B.REMARK
FROM zzzJWERP.dbo._P_BANK B
WHERE NOT EXISTS (SELECT 1 FROM dbo._P_BANK X WHERE X.BANK_ID = B.BANK_ID);
GO

/* ---------- Check ---------- */
SELECT COUNT(*) AS BANK_COUNT FROM dbo._P_BANK;

SELECT TOP 5 BANK_ID, BANK_NAME, IS_STOP, REMARK
FROM dbo._P_BANK
ORDER BY BANK_ID;
GO
