/* ============================================================
   coreERP - 代碼檔 (_C_CODE_HEAD / _C_CODE_ITEM)              2026-12-22 14:30 added
   Safe to run many times.

   1. Create _C_CODE_HEAD (代碼類別, master)  e.g. UNIT, SEX
   2. Create _C_CODE_ITEM (代碼內容, detail)  e.g. UNIT -> KG, BOX, PC
      No IS_STOP, no FK (as requested)
   3. Column descriptions (MS_Description)
   4. Test data (only rows not in the table yet)
   ============================================================ */
USE JSERP;
GO

/* ---------- Step 1: create _C_CODE_HEAD ---------- */
IF OBJECT_ID('dbo._C_CODE_HEAD', 'U') IS NULL
BEGIN
    CREATE TABLE dbo._C_CODE_HEAD (
        COMPANY_ID  NVARCHAR(8)   NOT NULL,   -- 公司別 ('A')
        TYPE_ID     NVARCHAR(20)  NOT NULL,   -- 類別代號 (UNIT, SEX ...)
        TYPE_NAME   NVARCHAR(50)  NULL,       -- 類別名稱 (單位, 性別 ...)
        REMARK      NVARCHAR(200) NULL,       -- 備註
        CONSTRAINT PK__C_CODE_HEAD PRIMARY KEY (COMPANY_ID, TYPE_ID)
    );
END
GO

/* ---------- Step 2: create _C_CODE_ITEM ---------- */
IF OBJECT_ID('dbo._C_CODE_ITEM', 'U') IS NULL
BEGIN
    CREATE TABLE dbo._C_CODE_ITEM (
        COMPANY_ID  NVARCHAR(8)   NOT NULL,   -- 公司別 ('A')
        TYPE_ID     NVARCHAR(20)  NOT NULL,   -- 類別代號 (_C_CODE_HEAD.TYPE_ID)
        CODE_ID     NVARCHAR(10)  NOT NULL,   -- 代碼 (KG, PC, 304, M ...)
        CODE_NAME   NVARCHAR(50)  NULL,       -- 代碼名稱 (公斤, 個, 男 ...)
        SORT_NO     SMALLINT      NULL,       -- 排序 (dropdown order)
        NUM_VALUE   FLOAT         NULL,       -- 數值 (e.g. tax rate 0.05)
        REMARK      NVARCHAR(200) NULL,       -- 備註
        CONSTRAINT PK__C_CODE_ITEM PRIMARY KEY (COMPANY_ID, TYPE_ID, CODE_ID)
    );
END
GO

/* ---------- Step 3: MS_Description (only when the column has none) ---------- */
DECLARE @list TABLE (TBL SYSNAME, COL SYSNAME, DESCR NVARCHAR(100));
INSERT INTO @list (TBL, COL, DESCR) VALUES
    ('_C_CODE_HEAD', 'COMPANY_ID', N'公司別'),
    ('_C_CODE_HEAD', 'TYPE_ID',    N'類別代號'),
    ('_C_CODE_HEAD', 'TYPE_NAME',  N'類別名稱'),
    ('_C_CODE_HEAD', 'REMARK',     N'備註'),
    ('_C_CODE_ITEM', 'COMPANY_ID', N'公司別'),
    ('_C_CODE_ITEM', 'TYPE_ID',    N'類別代號'),
    ('_C_CODE_ITEM', 'CODE_ID',    N'代碼'),
    ('_C_CODE_ITEM', 'CODE_NAME',  N'代碼名稱'),
    ('_C_CODE_ITEM', 'SORT_NO',    N'排序'),
    ('_C_CODE_ITEM', 'NUM_VALUE',  N'數值'),
    ('_C_CODE_ITEM', 'REMARK',     N'備註');

DECLARE @tbl SYSNAME, @col SYSNAME, @descr NVARCHAR(100);
DECLARE list_cursor CURSOR LOCAL FAST_FORWARD FOR SELECT TBL, COL, DESCR FROM @list;
OPEN list_cursor;
FETCH NEXT FROM list_cursor INTO @tbl, @col, @descr;
WHILE @@FETCH_STATUS = 0
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.extended_properties
                   WHERE major_id = OBJECT_ID('dbo.' + @tbl)
                     AND minor_id = COLUMNPROPERTY(OBJECT_ID('dbo.' + @tbl), @col, 'ColumnId')
                     AND name = 'MS_Description')
    BEGIN
        EXEC sys.sp_addextendedproperty
            @name = N'MS_Description', @value = @descr,
            @level0type = N'SCHEMA', @level0name = N'dbo',
            @level1type = N'TABLE',  @level1name = @tbl,
            @level2type = N'COLUMN', @level2name = @col;
    END
    FETCH NEXT FROM list_cursor INTO @tbl, @col, @descr;
END
CLOSE list_cursor;
DEALLOCATE list_cursor;
GO

/* ---------- Step 4: test data ---------- */
-- Master
DECLARE @head TABLE (TYPE_ID NVARCHAR(20), TYPE_NAME NVARCHAR(50), REMARK NVARCHAR(200));
INSERT INTO @head VALUES
    ('UNIT',      N'單位',   N'物件 / 採購 / 銷貨單位'),
    ('SEX',       N'性別',   NULL),
    ('CLOSE_DAY', N'結帳日', N'客戶 / 供應商月結日'),
    ('TAX_TYPE',  N'稅別',   N'NUM_VALUE = 稅率'),
    ('MATERIAL',  N'材質',   NULL);

INSERT INTO dbo._C_CODE_HEAD (COMPANY_ID, TYPE_ID, TYPE_NAME, REMARK)
SELECT 'A', h.TYPE_ID, h.TYPE_NAME, h.REMARK
FROM @head h
WHERE NOT EXISTS (SELECT 1 FROM dbo._C_CODE_HEAD x
                  WHERE x.COMPANY_ID = 'A' AND x.TYPE_ID = h.TYPE_ID);

-- Detail
DECLARE @item TABLE (TYPE_ID NVARCHAR(20), CODE_ID NVARCHAR(10), CODE_NAME NVARCHAR(50),
                     SORT_NO SMALLINT, NUM_VALUE FLOAT);
INSERT INTO @item VALUES
    -- UNIT (code in English)
    ('UNIT', 'PC',   N'個',   1,  NULL),
    ('UNIT', 'SET',  N'台',   2,  NULL),
    ('UNIT', 'PKG',  N'包',   3,  NULL),
    ('UNIT', 'BOX',  N'盒',   4,  NULL),
    ('UNIT', 'CTN',  N'箱',   5,  NULL),
    ('UNIT', 'STK',  N'支',   6,  NULL),
    ('UNIT', 'DOZ',  N'打',   7,  NULL),
    ('UNIT', 'SHT',  N'張',   8,  NULL),
    ('UNIT', 'ROL',  N'捲',   9,  NULL),
    ('UNIT', 'BAR',  N'條',   10, NULL),
    ('UNIT', 'BTL',  N'瓶',   11, NULL),
    ('UNIT', 'PR',   N'雙',   12, NULL),
    ('UNIT', 'EA',   N'頂',   13, NULL),
    ('UNIT', 'KG',   N'公斤', 14, NULL),
    ('UNIT', 'TON',  N'公噸', 15, NULL),
    ('UNIT', 'DAY',  N'天',   16, NULL),
    ('UNIT', 'AREA', N'區',   17, NULL),
    -- SEX
    ('SEX', 'M', N'男', 1, NULL),
    ('SEX', 'F', N'女', 2, NULL),
    -- CLOSE_DAY
    ('CLOSE_DAY', '25', N'每月 25 日', 1, NULL),
    ('CLOSE_DAY', '30', N'每月 30 日', 2, NULL),
    ('CLOSE_DAY', '31', N'月底',       3, NULL),
    -- TAX_TYPE (NUM_VALUE = tax rate)
    ('TAX_TYPE', '1', N'應稅外加', 1, 0.05),
    ('TAX_TYPE', '2', N'應稅內含', 2, 0.05),
    ('TAX_TYPE', '3', N'零稅率',   3, 0),
    ('TAX_TYPE', '4', N'免稅',     4, 0),
    -- MATERIAL
    ('MATERIAL', '302', N'不鏽鋼 302', 1, NULL),
    ('MATERIAL', '304', N'不鏽鋼 304', 2, NULL),
    ('MATERIAL', '316', N'不鏽鋼 316', 3, NULL);

INSERT INTO dbo._C_CODE_ITEM (COMPANY_ID, TYPE_ID, CODE_ID, CODE_NAME, SORT_NO, NUM_VALUE)
SELECT 'A', i.TYPE_ID, i.CODE_ID, i.CODE_NAME, i.SORT_NO, i.NUM_VALUE
FROM @item i
WHERE NOT EXISTS (SELECT 1 FROM dbo._C_CODE_ITEM x
                  WHERE x.COMPANY_ID = 'A' AND x.TYPE_ID = i.TYPE_ID AND x.CODE_ID = i.CODE_ID);
GO

/* ---------- Check ---------- */
SELECT h.TYPE_ID, h.TYPE_NAME, COUNT(i.CODE_ID) AS CNT
FROM dbo._C_CODE_HEAD h
LEFT JOIN dbo._C_CODE_ITEM i ON i.COMPANY_ID = h.COMPANY_ID AND i.TYPE_ID = h.TYPE_ID
GROUP BY h.TYPE_ID, h.TYPE_NAME
ORDER BY h.TYPE_ID;

-- items without a head (should be 0)
SELECT i.TYPE_ID, i.CODE_ID
FROM dbo._C_CODE_ITEM i
WHERE NOT EXISTS (SELECT 1 FROM dbo._C_CODE_HEAD h
                  WHERE h.COMPANY_ID = i.COMPANY_ID AND h.TYPE_ID = i.TYPE_ID);
GO
