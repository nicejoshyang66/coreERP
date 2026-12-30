/* ============================================================
   coreERP - 表單物件分類 -> 傳票類型 (FUN_ID)                2026-12-29 10:10 added
   Run with:  sqlcmd ... -f 65001   (UTF-8, or the Chinese text is broken)
   Safe to run many times (Step 3 sets A11 / B11 / A51 / B51 again).
   Needs: 33_form_class.sql, 35_function_setup.sql

   One row of _P_FORMCLS (form + 物件分類) knows its 2 voucher types (A_FUNCTION_IDEN.FUN_ID):
     FUN_ID      = 出貨 / 進貨
     FUN_ID_BACK = 退貨
   Example: MASP002 出貨申請 + M6 = A11 / B11

   1. _P_FORMCLS: + FUN_ID, FUN_ID_BACK
   2. MASP002 + M6 = A11 / B11
   3. A_FUNCTION_IDEN {DEFAULT}: A11, B11 on, A51, B51 off
   4. B_SALE_HEAD: fill the empty FUN_ID
   ============================================================ */
USE JSERP;
GO

/* ---------- Step 1: new columns ---------- */
IF COL_LENGTH('dbo._P_FORMCLS', 'FUN_ID') IS NULL
BEGIN
    ALTER TABLE dbo._P_FORMCLS ADD FUN_ID NVARCHAR(8) NULL;        -- 傳票類型 (出貨/進貨)
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'傳票類型',
         @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'_P_FORMCLS',
         @level2type = N'COLUMN', @level2name = N'FUN_ID';
END
GO

IF COL_LENGTH('dbo._P_FORMCLS', 'FUN_ID_BACK') IS NULL
BEGIN
    ALTER TABLE dbo._P_FORMCLS ADD FUN_ID_BACK NVARCHAR(8) NULL;   -- 傳票類型 (退貨)
    EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'傳票類型(退貨)',
         @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'_P_FORMCLS',
         @level2type = N'COLUMN', @level2name = N'FUN_ID_BACK';
END
GO

/* ---------- Step 2: 出貨申請 + M6 = A11 / B11 (only when empty) ---------- */
UPDATE dbo._P_FORMCLS
SET FUN_ID = 'A11', FUN_ID_BACK = 'B11'
WHERE FORM_ID = 'MASP002' AND CLASS_ID = 'M6'
  AND FUN_ID IS NULL AND FUN_ID_BACK IS NULL;
GO

/* ---------- Step 3: use A11 / B11, stop A51 / B51 ---------- */
UPDATE dbo.A_FUNCTION_IDEN SET IS_ENABLE = 1
WHERE COMPANY_ID = 'A' AND CYCLE_ID = '{DEFAULT}' AND FUN_ID IN ('A11', 'B11');

UPDATE dbo.A_FUNCTION_IDEN SET IS_ENABLE = 0
WHERE COMPANY_ID = 'A' AND CYCLE_ID = '{DEFAULT}' AND FUN_ID IN ('A51', 'B51');
GO

/* ---------- Step 4: old documents, CLASS 1 = 出貨, 0 = 退貨 ---------- */
UPDATE H
SET FUN_ID = CASE WHEN ISNULL(H.CLASS, 1) = 1 THEN F.FUN_ID ELSE F.FUN_ID_BACK END
FROM dbo.B_SALE_HEAD H
JOIN dbo._P_FORMCLS F ON F.FORM_ID = 'MASP002' AND F.CLASS_ID = H.CLASS_ID
WHERE H.FUN_ID IS NULL;
GO

/* ---------- Check ---------- */
SELECT FORM_ID, CLASS_ID, FUN_ID, FUN_ID_BACK FROM dbo._P_FORMCLS ORDER BY FORM_ID, CLASS_ID;
SELECT FUN_ID, NAME, IS_ENABLE FROM dbo.A_FUNCTION_IDEN WHERE FUN_ID IN ('A11', 'A51', 'B11', 'B51') ORDER BY FUN_ID;
SELECT CLASS, FUN_ID, COUNT(*) AS CNT FROM dbo.B_SALE_HEAD GROUP BY CLASS, FUN_ID;
GO
