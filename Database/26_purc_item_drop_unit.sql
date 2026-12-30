/* ============================================================
   coreERP - 單位 only in _O_OBJECT                            2026-12-22 16:10 added
   Safe to run many times.

   Run 25_object_unit_code.sql first (_O_OBJECT.UNIT = English code).
   1. _O_OBJECT.UNIT  -> NOT NULL (單位 can not be empty)
   2. P_PURC_ITEM.UNIT -> removed (the page shows the unit of _O_OBJECT)
   B_SALE_ITEM is not changed (later).
   ============================================================ */
USE JSERP;
GO

/* ---------- Step 1: _O_OBJECT.UNIT NOT NULL ---------- */
-- stop when some objects still have no unit (fix them first)
IF EXISTS (SELECT 1 FROM dbo._O_OBJECT WHERE ISNULL(UNIT, '') = '')
BEGIN
    PRINT N'有物件沒有單位，請先補上：';
    SELECT OBJECT_ID, OBJECT_NAME FROM dbo._O_OBJECT WHERE ISNULL(UNIT, '') = '';
END
ELSE IF COLUMNPROPERTY(OBJECT_ID('dbo._O_OBJECT'), 'UNIT', 'AllowsNull') = 1
BEGIN
    -- index UNIT_OBJECT (UNIT, OBJECT_ID) uses the column: drop it, change the column, make it again
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo._O_OBJECT') AND name = 'UNIT_OBJECT')
        DROP INDEX UNIT_OBJECT ON dbo._O_OBJECT;

    ALTER TABLE dbo._O_OBJECT ALTER COLUMN UNIT NVARCHAR(6) NOT NULL;

    CREATE NONCLUSTERED INDEX UNIT_OBJECT ON dbo._O_OBJECT (UNIT, OBJECT_ID);
    PRINT N'_O_OBJECT.UNIT 已改為 NOT NULL。';
END
GO

/* ---------- Step 2: remove P_PURC_ITEM.UNIT ---------- */
IF COL_LENGTH('dbo.P_PURC_ITEM', 'UNIT') IS NOT NULL
BEGIN
    ALTER TABLE dbo.P_PURC_ITEM DROP COLUMN UNIT;
    PRINT N'P_PURC_ITEM.UNIT 已刪除。';
END
GO

/* ---------- Check ---------- */
SELECT 'UNIT allows null (0 = NOT NULL)' AS CHK,
       COLUMNPROPERTY(OBJECT_ID('dbo._O_OBJECT'), 'UNIT', 'AllowsNull') AS VAL
UNION ALL
SELECT 'P_PURC_ITEM has UNIT (0 = removed)',
       CASE WHEN COL_LENGTH('dbo.P_PURC_ITEM', 'UNIT') IS NULL THEN 0 ELSE 1 END;
GO
