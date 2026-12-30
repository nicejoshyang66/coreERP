/* ============================================================
   coreERP - 傳票類型 / 分錄設定 (A_FUNCTION_IDEN, A_FUNCTION_SETUP)   2026-12-28 15:25 added
   Safe to run many times.
   Run with: sqlcmd ... -f 65001 -i 35_function_setup.sql  (file is UTF-8)

   1. Create A_FUNCTION_IDEN   傳票類型 (structure copied from zzzJWERP)
   2. Create A_FUNCTION_SETUP  分錄設定 (structure copied from zzzJWERP)
      - CRATE_DATE, CRATE_TIME, CRATE_ID, MODIFY_DATE, MODIFY_TIME, MODIFY_ID are not copied
      - PRIMARY KEY added (zzzJWERP has none)
   3. Copy the rows from zzzJWERP, only CYCLE_ID = '{DEFAULT}' (only rows not in JSERP yet)

   Relation:
      A_FUNCTION_IDEN (IDENT, COMPANY_ID, CYCLE_ID, FUN_ID) 1 --- N A_FUNCTION_SETUP
   ============================================================ */
USE JSERP;
GO

/* ---------- Step 1: create A_FUNCTION_IDEN ---------- */
IF OBJECT_ID('dbo.A_FUNCTION_IDEN', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.A_FUNCTION_IDEN (
        IDENT         NVARCHAR(15)  NOT NULL,   -- 單據識別
        COMPANY_ID    NVARCHAR(8)   NOT NULL,   -- 公司代號
        CYCLE_ID      NVARCHAR(10)  NOT NULL,   -- 會計週期
        FUN_ID        NVARCHAR(8)   NOT NULL,   -- 傳票類型代號
        NAME          NVARCHAR(20)  NULL,       -- 傳票類型名稱
        PAYT_or_PAYF  BIT           NULL,       -- 收款或付款
        IS_ENABLE     BIT           NULL,       -- 是否啟用
        REMARK        NTEXT         NULL,       -- 備註
        CONSTRAINT PK_A_FUNCTION_IDEN PRIMARY KEY (IDENT, COMPANY_ID, CYCLE_ID, FUN_ID)
    );
END
GO

/* ---------- Step 2: create A_FUNCTION_SETUP ---------- */
IF OBJECT_ID('dbo.A_FUNCTION_SETUP', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.A_FUNCTION_SETUP (
        IDENT         NVARCHAR(15)  NOT NULL,   -- 單據識別
        COMPANY_ID    NVARCHAR(8)   NOT NULL,   -- 公司代號
        CYCLE_ID      NVARCHAR(10)  NOT NULL,   -- 會計週期
        FUN_ID        NVARCHAR(8)   NOT NULL,   -- 傳票類型代號
        ITEM          SMALLINT      NOT NULL,   -- 項次
        D_ID          NVARCHAR(8)   NULL,       -- 借方科目
        C_ID          NVARCHAR(8)   NULL,       -- 貸方科目
        FUN_SET       NTEXT         NULL,       -- 金額公式
        CONDITION     NTEXT         NULL,       -- 條件
        SUMMARY       NVARCHAR(30)  NULL,       -- 摘要
        REMARK        NTEXT         NULL,       -- 備註
        CONSTRAINT PK_A_FUNCTION_SETUP PRIMARY KEY (IDENT, COMPANY_ID, CYCLE_ID, FUN_ID, ITEM)
    );
END
GO

/* ---------- Step 2-1: column Chinese names (MS_Description) ---------- */
DECLARE @list TABLE (TBL SYSNAME, COL SYSNAME, DESCR NVARCHAR(50));
INSERT INTO @list VALUES
    ('A_FUNCTION_IDEN',  'IDENT',        N'單據識別'),
    ('A_FUNCTION_IDEN',  'COMPANY_ID',   N'公司代號'),
    ('A_FUNCTION_IDEN',  'CYCLE_ID',     N'會計週期'),
    ('A_FUNCTION_IDEN',  'FUN_ID',       N'傳票類型代號'),
    ('A_FUNCTION_IDEN',  'NAME',         N'傳票類型名稱'),
    ('A_FUNCTION_IDEN',  'PAYT_or_PAYF', N'收款或付款'),
    ('A_FUNCTION_IDEN',  'IS_ENABLE',    N'是否啟用'),
    ('A_FUNCTION_IDEN',  'REMARK',       N'備註'),
    ('A_FUNCTION_SETUP', 'IDENT',        N'單據識別'),
    ('A_FUNCTION_SETUP', 'COMPANY_ID',   N'公司代號'),
    ('A_FUNCTION_SETUP', 'CYCLE_ID',     N'會計週期'),
    ('A_FUNCTION_SETUP', 'FUN_ID',       N'傳票類型代號'),
    ('A_FUNCTION_SETUP', 'ITEM',         N'項次'),
    ('A_FUNCTION_SETUP', 'D_ID',         N'借方科目'),
    ('A_FUNCTION_SETUP', 'C_ID',         N'貸方科目'),
    ('A_FUNCTION_SETUP', 'FUN_SET',      N'金額公式'),
    ('A_FUNCTION_SETUP', 'CONDITION',    N'條件'),
    ('A_FUNCTION_SETUP', 'SUMMARY',      N'摘要'),
    ('A_FUNCTION_SETUP', 'REMARK',       N'備註');

DECLARE @tbl SYSNAME, @col SYSNAME, @descr NVARCHAR(50);
DECLARE cur CURSOR LOCAL FOR SELECT TBL, COL, DESCR FROM @list;
OPEN cur;
FETCH NEXT FROM cur INTO @tbl, @col, @descr;
WHILE @@FETCH_STATUS = 0
BEGIN
    -- add only when missing
    IF NOT EXISTS (SELECT 1 FROM sys.extended_properties
                   WHERE name = 'MS_Description'
                     AND major_id = OBJECT_ID('dbo.' + @tbl)
                     AND minor_id = COLUMNPROPERTY(OBJECT_ID('dbo.' + @tbl), @col, 'ColumnId'))
    BEGIN
        EXEC sp_addextendedproperty
            @name = N'MS_Description', @value = @descr,
            @level0type = N'SCHEMA', @level0name = N'dbo',
            @level1type = N'TABLE',  @level1name = @tbl,
            @level2type = N'COLUMN', @level2name = @col;
    END
    FETCH NEXT FROM cur INTO @tbl, @col, @descr;
END
CLOSE cur;
DEALLOCATE cur;
GO

/* ---------- Step 3: copy rows from zzzJWERP (only {DEFAULT}) ---------- */
INSERT INTO dbo.A_FUNCTION_IDEN
      (IDENT, COMPANY_ID, CYCLE_ID, FUN_ID, NAME, PAYT_or_PAYF, IS_ENABLE, REMARK)
SELECT F.IDENT, 'A', F.CYCLE_ID, F.FUN_ID, F.NAME, F.PAYT_or_PAYF, F.IS_ENABLE, F.REMARK
FROM zzzJWERP.dbo.A_FUNCTION_IDEN F
WHERE F.CYCLE_ID = '{DEFAULT}'
  AND NOT EXISTS (SELECT 1 FROM dbo.A_FUNCTION_IDEN X
                  WHERE X.IDENT = F.IDENT AND X.COMPANY_ID = 'A'
                    AND X.CYCLE_ID = F.CYCLE_ID AND X.FUN_ID = F.FUN_ID);
GO

INSERT INTO dbo.A_FUNCTION_SETUP
      (IDENT, COMPANY_ID, CYCLE_ID, FUN_ID, ITEM, D_ID, C_ID, FUN_SET, CONDITION, SUMMARY, REMARK)
SELECT S.IDENT, 'A', S.CYCLE_ID, S.FUN_ID, S.ITEM, S.D_ID, S.C_ID, S.FUN_SET, S.CONDITION, S.SUMMARY, S.REMARK
FROM zzzJWERP.dbo.A_FUNCTION_SETUP S
WHERE S.CYCLE_ID = '{DEFAULT}'
  AND NOT EXISTS (SELECT 1 FROM dbo.A_FUNCTION_SETUP X
                  WHERE X.IDENT = S.IDENT AND X.COMPANY_ID = 'A'
                    AND X.CYCLE_ID = S.CYCLE_ID AND X.FUN_ID = S.FUN_ID AND X.ITEM = S.ITEM);
GO

/* ---------- Check (first run: 70 / 319) ---------- */
SELECT (SELECT COUNT(*) FROM dbo.A_FUNCTION_IDEN)  AS IDEN_COUNT,
       (SELECT COUNT(*) FROM dbo.A_FUNCTION_SETUP) AS SETUP_COUNT;
GO
