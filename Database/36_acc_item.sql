/* ============================================================
   coreERP - 會計科目 (A_ACC_ITEM)                            2026-12-28 15:29 added
   Safe to run many times.
   Run with: sqlcmd ... -f 65001 -i 36_acc_item.sql  (file is UTF-8)

   1. Create A_ACC_ITEM  會計科目 (structure copied from zzzJWERP)
      - No COMPANY_ID (same as zzzJWERP, shared by all companies)
      - CRATE_DATE, CRATE_TIME, CRATE_ID, MODIFY_DATE, MODIFY_TIME, MODIFY_ID are not copied
      - PRIMARY KEY added (zzzJWERP has none)
   2. Copy the rows from zzzJWERP (only rows not in JSERP yet)

   Relation:
      A_ACC_ITEM.ITEM_ID 1 --- N A_FUNCTION_SETUP.D_ID / C_ID
   ============================================================ */
USE JSERP;
GO

/* ---------- Step 1: create A_ACC_ITEM ---------- */
IF OBJECT_ID('dbo.A_ACC_ITEM', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.A_ACC_ITEM (
        ITEM_ID    NVARCHAR(8)   NOT NULL,   -- 科目代號
        ITEM_NAME  NVARCHAR(50)  NULL,       -- 科目名稱
        [LEVEL]    SMALLINT      NULL,       -- 科目階層
        IS_DOC     BIT           NULL,       -- 可否開傳票
        DorC       NVARCHAR(1)   NULL,       -- 借貸別 (D = 借, C = 貸)
        IS_STOP    BIT           NULL,       -- 是否停用
        REMARK     NTEXT         NULL,       -- 備註
        CONSTRAINT PK_A_ACC_ITEM PRIMARY KEY (ITEM_ID)
    );
END
GO

/* ---------- Step 1-1: column Chinese names (MS_Description) ---------- */
DECLARE @list TABLE (COL SYSNAME, DESCR NVARCHAR(50));
INSERT INTO @list VALUES
    ('ITEM_ID',   N'科目代號'),
    ('ITEM_NAME', N'科目名稱'),
    ('LEVEL',     N'科目階層'),
    ('IS_DOC',    N'可否開傳票'),
    ('DorC',      N'借貸別'),
    ('IS_STOP',   N'是否停用'),
    ('REMARK',    N'備註');

DECLARE @col SYSNAME, @descr NVARCHAR(50);
DECLARE cur CURSOR LOCAL FOR SELECT COL, DESCR FROM @list;
OPEN cur;
FETCH NEXT FROM cur INTO @col, @descr;
WHILE @@FETCH_STATUS = 0
BEGIN
    -- add only when missing
    IF NOT EXISTS (SELECT 1 FROM sys.extended_properties
                   WHERE name = 'MS_Description'
                     AND major_id = OBJECT_ID('dbo.A_ACC_ITEM')
                     AND minor_id = COLUMNPROPERTY(OBJECT_ID('dbo.A_ACC_ITEM'), @col, 'ColumnId'))
    BEGIN
        EXEC sp_addextendedproperty
            @name = N'MS_Description', @value = @descr,
            @level0type = N'SCHEMA', @level0name = N'dbo',
            @level1type = N'TABLE',  @level1name = N'A_ACC_ITEM',
            @level2type = N'COLUMN', @level2name = @col;
    END
    FETCH NEXT FROM cur INTO @col, @descr;
END
CLOSE cur;
DEALLOCATE cur;
GO

/* ---------- Step 2: copy rows from zzzJWERP ---------- */
INSERT INTO dbo.A_ACC_ITEM (ITEM_ID, ITEM_NAME, [LEVEL], IS_DOC, DorC, IS_STOP, REMARK)
SELECT A.ITEM_ID, A.ITEM_NAME, A.[LEVEL], A.IS_DOC, A.DorC, A.IS_STOP, A.REMARK
FROM zzzJWERP.dbo.A_ACC_ITEM A
WHERE NOT EXISTS (SELECT 1 FROM dbo.A_ACC_ITEM X WHERE X.ITEM_ID = A.ITEM_ID);
GO

/* ---------- Step 3: fill the missing DorC ---------- */
-- 2026-12-28 15:35 added: 1245 暫估原料, 126203 預付費用-薪資 are assets = D (empty in zzzJWERP)
UPDATE dbo.A_ACC_ITEM
SET DorC = 'D'
WHERE ITEM_ID IN ('1245', '126203')
  AND ISNULL(DorC, '') = '';
GO

/* ---------- Check (first run: 583) ---------- */
SELECT COUNT(*) AS ACC_COUNT FROM dbo.A_ACC_ITEM;
GO
