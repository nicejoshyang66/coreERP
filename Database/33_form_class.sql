/* ============================================================
   coreERP - 表單物件分類設定 (_P_FORMCLS)                    2026-12-24 18:00 added
   Run with:  sqlcmd ... -f 65001   (UTF-8, or the Chinese text is broken)
   Safe to run many times.

   Which 物件分類 (_P_OBJCLS) a form (SYS_PROGRAM.FORM_ID) can use.
     SYS_PROGRAM.FORM_ID  1 --- N  _P_FORMCLS.FORM_ID
     _P_OBJCLS.CLASS_ID   1 --- N  _P_FORMCLS.CLASS_ID
   A form with no rows here can use ALL classes.
   No COMPANY_ID (same as _P_OBJCLS / _O_OBJCLS).

   1. Create _P_FORMCLS + MS_Description
   2. Demo data: MASP001 採購申請 = G1, M1, M2, M6
   3. Menu BSSP005 表單物件分類設定 under 基礎設定 (BSS)
      (TR_SYS_PROGRAM adds the SYS_PROGRAM_D rows)
   ============================================================ */
USE JSERP;
GO

/* ---------- Step 1: create _P_FORMCLS ---------- */
IF OBJECT_ID('dbo._P_FORMCLS', 'U') IS NULL
BEGIN
    CREATE TABLE dbo._P_FORMCLS (
        FORM_ID   VARCHAR(30)   NOT NULL,   -- 表單代號 (SYS_PROGRAM.FORM_ID)
        CLASS_ID  NVARCHAR(12)  NOT NULL,   -- 分類代號 (_P_OBJCLS.CLASS_ID)
        IS_STOP   BIT           NULL,       -- 是否停用
        REMARK    NTEXT         NULL,       -- 備註
        CONSTRAINT PK__P_FORMCLS PRIMARY KEY (FORM_ID, CLASS_ID)
    );
END
GO

/* column descriptions: add when missing, else update */
DECLARE @list TABLE (TableName SYSNAME, ColumnName SYSNAME, Caption NVARCHAR(100));
INSERT INTO @list VALUES
    ('_P_FORMCLS', 'FORM_ID',  N'表單代號'),
    ('_P_FORMCLS', 'CLASS_ID', N'分類代號'),
    ('_P_FORMCLS', 'IS_STOP',  N'是否停用'),
    ('_P_FORMCLS', 'REMARK',   N'備註');

DECLARE @t SYSNAME, @c SYSNAME, @caption NVARCHAR(100);
DECLARE cur CURSOR LOCAL FAST_FORWARD FOR SELECT TableName, ColumnName, Caption FROM @list;
OPEN cur;
FETCH NEXT FROM cur INTO @t, @c, @caption;
WHILE @@FETCH_STATUS = 0
BEGIN
    IF EXISTS (SELECT 1 FROM sys.extended_properties
               WHERE major_id = OBJECT_ID('dbo.' + @t) AND name = 'MS_Description'
                 AND minor_id = COLUMNPROPERTY(OBJECT_ID('dbo.' + @t), @c, 'ColumnId'))
        EXEC sys.sp_updateextendedproperty @name = N'MS_Description', @value = @caption,
             @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = @t,
             @level2type = N'COLUMN', @level2name = @c;
    ELSE
        EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = @caption,
             @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = @t,
             @level2type = N'COLUMN', @level2name = @c;
    FETCH NEXT FROM cur INTO @t, @c, @caption;
END
CLOSE cur;
DEALLOCATE cur;
GO

/* ---------- Step 2: demo data, 採購申請 can use G1, M1, M2, M6 ---------- */
INSERT INTO dbo._P_FORMCLS (FORM_ID, CLASS_ID, IS_STOP, REMARK)
SELECT 'MASP001', P.CLASS_ID, 0, NULL
FROM dbo._P_OBJCLS P
WHERE P.CLASS_ID IN ('G1', 'M1', 'M2', 'M6')
  AND NOT EXISTS (SELECT 1 FROM dbo._P_FORMCLS X WHERE X.FORM_ID = 'MASP001' AND X.CLASS_ID = P.CLASS_ID);
GO

/* ---------- Step 3: menu, after 銀行基本設定 (07) ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.SYS_PROGRAM WHERE FORM_ID = 'BSSP005')
BEGIN
    INSERT INTO dbo.SYS_PROGRAM
        (FORM_ID, FORM_CAPTION, PARENT_ID, SORT_NO, CONTROLLER_NAME, ACTION_NAME, ROUTE_NAME, IS_ENABLED, REMARK)
    VALUES
        ('BSSP005', N'表單物件分類設定', 'BSS', '08', 'BSSFormClass', 'List', NULL, 1, NULL);
END
GO

/* ---------- Check ---------- */
SELECT F.FORM_ID, S.FORM_CAPTION, F.CLASS_ID, P.CLASS_NAME
FROM dbo._P_FORMCLS F
LEFT JOIN dbo.SYS_PROGRAM S ON S.FORM_ID = F.FORM_ID
LEFT JOIN dbo._P_OBJCLS P ON P.CLASS_ID = F.CLASS_ID
ORDER BY F.FORM_ID, F.CLASS_ID;

SELECT FORM_ID, FORM_CAPTION, SORT_NO, CONTROLLER_NAME FROM dbo.SYS_PROGRAM WHERE PARENT_ID = 'BSS' ORDER BY SORT_NO;
SELECT COUNT(*) AS RIGHT_ROWS FROM dbo.SYS_PROGRAM_D WHERE FORM_ID = 'BSSP005';
GO
