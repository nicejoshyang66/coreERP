/* ============================================================
   coreERP - 物件分類 (_P_OBJCLS, _O_OBJCLS)                  2026-12-24 10:00 added
   Safe to run many times.
   Run with: sqlcmd ... -f 65001 -i 29_object_class.sql  (file is UTF-8)
   NOTE (2026-12-24 11:00): _P_OBJCLS was cleaned by hand after the first run,
        running Step 3 again will copy the deleted classes back.

   1. Create _P_OBJCLS  物件分類主檔 (structure copied from zzzJWERP)
   2. Create _O_OBJCLS  物件 <-> 分類 對應表 (one object can be in many classes)
      - No COMPANY_ID (shared by all companies)
      - CRATE_DATE, CRATE_TIME, CRATE_ID, MODIFY_DATE, MODIFY_TIME, MODIFY_ID are not copied
      - TPM_TYPE is not copied (only 1 row used it in zzzJWERP)
   3. Copy the rows from zzzJWERP (only rows not in JSERP yet)
   4. OBJECT_ID length 10 -> 20 (same as zzzJWERP)
      _O_OBJECT, P_PURC_ITEM, B_SALE_ITEM

   Relation:
      _P_OBJCLS.CLASS_ID  1 --- N  _O_OBJCLS.CLASS_ID
      _O_OBJECT.OBJECT_ID 1 --- N  _O_OBJCLS.OBJECT_ID
   ============================================================ */
USE JSERP;
GO

/* ---------- Step 1: create _P_OBJCLS ---------- */
IF OBJECT_ID('dbo._P_OBJCLS', 'U') IS NULL
BEGIN
    CREATE TABLE dbo._P_OBJCLS (
        CLASS_ID    NVARCHAR(12)  NOT NULL,   -- 分類代號
        CLASS_NAME  NVARCHAR(20)  NULL,       -- 分類名稱
        IS_STOP     BIT           NULL,       -- 是否停用
        REMARK      NTEXT         NULL,       -- 備註
        CONSTRAINT PK__P_OBJCLS PRIMARY KEY (CLASS_ID)
    );
END
GO

/* ---------- Step 2: create _O_OBJCLS ---------- */
IF OBJECT_ID('dbo._O_OBJCLS', 'U') IS NULL
BEGIN
    CREATE TABLE dbo._O_OBJCLS (
        OBJECT_ID   NVARCHAR(20)  NOT NULL,   -- 物件編號 (_O_OBJECT.OBJECT_ID)
        CLASS_ID    NVARCHAR(12)  NOT NULL,   -- 分類代號 (_P_OBJCLS.CLASS_ID)
        IS_STOP     BIT           NULL,       -- 是否停用 (only in this class)
        REMARK      NTEXT         NULL,       -- 備註
        CONSTRAINT PK__O_OBJCLS PRIMARY KEY (OBJECT_ID, CLASS_ID)
    );
END
GO

/* ---------- Step 2-1: column Chinese names (MS_Description) ---------- */
DECLARE @list TABLE (TBL SYSNAME, COL SYSNAME, DESCR NVARCHAR(50));
INSERT INTO @list VALUES
    ('_P_OBJCLS', 'CLASS_ID',   N'分類代號'),
    ('_P_OBJCLS', 'CLASS_NAME', N'分類名稱'),
    ('_P_OBJCLS', 'IS_STOP',    N'是否停用'),
    ('_P_OBJCLS', 'REMARK',     N'備註'),
    ('_O_OBJCLS', 'OBJECT_ID',  N'物件編號'),
    ('_O_OBJCLS', 'CLASS_ID',   N'分類代號'),
    ('_O_OBJCLS', 'IS_STOP',    N'是否停用'),
    ('_O_OBJCLS', 'REMARK',     N'備註');

DECLARE @tbl SYSNAME, @col SYSNAME, @descr NVARCHAR(50);
DECLARE cur CURSOR LOCAL FOR SELECT TBL, COL, DESCR FROM @list;
OPEN cur;
FETCH NEXT FROM cur INTO @tbl, @col, @descr;
WHILE @@FETCH_STATUS = 0
BEGIN
    -- 2026-12-24 11:00 modified: add when missing, otherwise update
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
    ELSE
    BEGIN
        EXEC sp_updateextendedproperty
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

/* ---------- Step 3: copy rows from zzzJWERP ---------- */
INSERT INTO dbo._P_OBJCLS (CLASS_ID, CLASS_NAME, IS_STOP, REMARK)
SELECT P.CLASS_ID, P.CLASS_NAME, P.IS_STOP, P.REMARK
FROM zzzJWERP.dbo._P_OBJCLS P
WHERE NOT EXISTS (SELECT 1 FROM dbo._P_OBJCLS X
                  WHERE X.CLASS_ID = P.CLASS_ID COLLATE DATABASE_DEFAULT);
GO

INSERT INTO dbo._O_OBJCLS (OBJECT_ID, CLASS_ID, IS_STOP, REMARK)
SELECT L.OBJECT_ID, L.CLASS_ID, L.IS_STOP, L.REMARK
FROM zzzJWERP.dbo._O_OBJCLS L
WHERE NOT EXISTS (SELECT 1 FROM dbo._O_OBJCLS X
                  WHERE X.OBJECT_ID = L.OBJECT_ID COLLATE DATABASE_DEFAULT
                    AND X.CLASS_ID  = L.CLASS_ID  COLLATE DATABASE_DEFAULT);
GO

/* ---------- Step 4: OBJECT_ID length 10 -> 20 ---------- */
-- _O_OBJECT: indexes on OBJECT_ID must be dropped first, then created again
IF COL_LENGTH('dbo._O_OBJECT', 'OBJECT_ID') < 40   -- 40 bytes = NVARCHAR(20)
BEGIN
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo._O_OBJECT') AND name = 'OBJECT_ID')
        DROP INDEX [OBJECT_ID] ON dbo._O_OBJECT;
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo._O_OBJECT') AND name = 'UNIT_OBJECT')
        DROP INDEX [UNIT_OBJECT] ON dbo._O_OBJECT;

    ALTER TABLE dbo._O_OBJECT ALTER COLUMN OBJECT_ID NVARCHAR(20) NULL;

    CREATE UNIQUE NONCLUSTERED INDEX [OBJECT_ID] ON dbo._O_OBJECT (OBJECT_ID);
    CREATE NONCLUSTERED INDEX [UNIT_OBJECT] ON dbo._O_OBJECT (UNIT, OBJECT_ID);
END
GO

IF COL_LENGTH('dbo.P_PURC_ITEM', 'OBJECT_ID') < 40
    ALTER TABLE dbo.P_PURC_ITEM ALTER COLUMN OBJECT_ID NVARCHAR(20) NULL;
GO

IF COL_LENGTH('dbo.B_SALE_ITEM', 'OBJECT_ID') < 40
    ALTER TABLE dbo.B_SALE_ITEM ALTER COLUMN OBJECT_ID NVARCHAR(20) NULL;
GO

-- views that use these columns: refresh so they see the new length
IF OBJECT_ID('dbo.V_B_SALE_ITEM', 'V') IS NOT NULL EXEC sp_refreshview 'dbo.V_B_SALE_ITEM';
IF OBJECT_ID('dbo.V_FLOW_ITEM', 'V') IS NOT NULL EXEC sp_refreshview 'dbo.V_FLOW_ITEM';
GO

/* ---------- Check ---------- */
SELECT (SELECT COUNT(*) FROM dbo._P_OBJCLS) AS CLASS_COUNT,
       (SELECT COUNT(*) FROM dbo._O_OBJCLS) AS OBJCLS_COUNT;

-- rows per class
SELECT P.CLASS_ID, P.CLASS_NAME, COUNT(L.OBJECT_ID) AS OBJECT_COUNT
FROM dbo._P_OBJCLS P
LEFT JOIN dbo._O_OBJCLS L ON L.CLASS_ID = P.CLASS_ID
GROUP BY P.CLASS_ID, P.CLASS_NAME
ORDER BY P.CLASS_ID;

-- _O_OBJCLS rows whose object is not in _O_OBJECT yet
SELECT COUNT(*) AS OBJECT_NOT_FOUND
FROM dbo._O_OBJCLS L
WHERE NOT EXISTS (SELECT 1 FROM dbo._O_OBJECT O WHERE O.OBJECT_ID = L.OBJECT_ID);

-- new OBJECT_ID length (should be 20)
SELECT TABLE_NAME, COLUMN_NAME, CHARACTER_MAXIMUM_LENGTH
FROM INFORMATION_SCHEMA.COLUMNS
WHERE COLUMN_NAME = 'OBJECT_ID' AND TABLE_NAME IN ('_O_OBJECT', 'P_PURC_ITEM', 'B_SALE_ITEM', '_O_OBJCLS');
GO
