/* ============================================================
   coreERP - 簽核設定 (BSSP001)                               2026-12-21 10:00 added
   Safe to run many times.

   1. Column descriptions (MS_Description) of _P_FLOW_DOC / _P_FLOW_STAFF
      (the page labels come from them). Only columns without a description are filled.
   2. Menu BSSP001 -> controller BSSFlowSetting, action List
   ============================================================ */
USE JSERP;
GO

/* ---------- Step 1: MS_Description (only when the column has none) ---------- */
DECLARE @list TABLE (TBL SYSNAME, COL SYSNAME, DESCR NVARCHAR(100));
INSERT INTO @list (TBL, COL, DESCR) VALUES
    ('_P_FLOW_DOC',   'IDENT',         N'類別'),
    ('_P_FLOW_DOC',   'COMPANY_ID',    N'公司別'),
    ('_P_FLOW_DOC',   'SEND_CLOSURE',  N'送簽結案'),
    ('_P_FLOW_DOC',   'AFTER_CLOSURE', N'簽核後結案'),
    ('_P_FLOW_DOC',   'NOTICE',        N'通知'),
    ('_P_FLOW_DOC',   'IS_STOP',       N'停用'),
    ('_P_FLOW_DOC',   'REMARK',        N'備註'),
    ('_P_FLOW_STAFF', 'NOTICE',        N'通知');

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

/* ---------- Step 2: menu BSSP001 -> BSSFlowSetting/List ---------- */
UPDATE dbo.SYS_PROGRAM
SET CONTROLLER_NAME = 'BSSFlowSetting', ACTION_NAME = 'List'
WHERE FORM_ID = 'BSSP001';
GO

/* ---------- Check ---------- */
SELECT t.name AS TBL, c.name AS COL, CAST(ep.value AS NVARCHAR(100)) AS DESCR
FROM sys.tables t
JOIN sys.columns c ON c.object_id = t.object_id
LEFT JOIN sys.extended_properties ep
  ON ep.major_id = c.object_id AND ep.minor_id = c.column_id AND ep.name = 'MS_Description'
WHERE t.name IN ('_P_FLOW_DOC', '_P_FLOW_STAFF')
ORDER BY t.name, c.column_id;

SELECT FORM_ID, FORM_CAPTION, CONTROLLER_NAME, ACTION_NAME FROM dbo.SYS_PROGRAM WHERE FORM_ID = 'BSSP001';
GO
