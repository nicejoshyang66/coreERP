/* ============================================================
   coreERP - P_PURC_ITEM.CLASS_ID (物件分類)                   2026-12-24 16:00 added
   Safe to run many times.
   Run with: sqlcmd ... -f 65001 -i 31_purc_item_class.sql  (file is UTF-8)

   The purchase page now chooses 分類 first, then 物件 (of this class).
   One object can be in many classes (_O_OBJCLS),
   so the item keeps the class it was chosen with.

   1. Add P_PURC_ITEM.CLASS_ID  (NVARCHAR(12), same as _P_OBJCLS.CLASS_ID)
   2. Old items: CLASS_ID = first class of the object in _O_OBJCLS
   ============================================================ */
USE JSERP;
GO

/* ---------- Step 1: add CLASS_ID ---------- */
IF COL_LENGTH('dbo.P_PURC_ITEM', 'CLASS_ID') IS NULL
BEGIN
    ALTER TABLE dbo.P_PURC_ITEM ADD CLASS_ID NVARCHAR(12) NULL;
END
GO

-- column Chinese name
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties
               WHERE name = 'MS_Description'
                 AND major_id = OBJECT_ID('dbo.P_PURC_ITEM')
                 AND minor_id = COLUMNPROPERTY(OBJECT_ID('dbo.P_PURC_ITEM'), 'CLASS_ID', 'ColumnId'))
BEGIN
    EXEC sp_addextendedproperty
        @name = N'MS_Description', @value = N'物件分類',
        @level0type = N'SCHEMA', @level0name = N'dbo',
        @level1type = N'TABLE',  @level1name = N'P_PURC_ITEM',
        @level2type = N'COLUMN', @level2name = N'CLASS_ID';
END
GO

/* ---------- Step 2: old items without class ---------- */
UPDATE I
SET I.CLASS_ID = (SELECT MIN(L.CLASS_ID) FROM dbo._O_OBJCLS L WHERE L.OBJECT_ID = I.OBJECT_ID)
FROM dbo.P_PURC_ITEM I
WHERE I.CLASS_ID IS NULL;
GO

/* ---------- Check ---------- */
-- items per class
SELECT I.CLASS_ID, P.CLASS_NAME, COUNT(*) AS ITEMS
FROM dbo.P_PURC_ITEM I
LEFT JOIN dbo._P_OBJCLS P ON P.CLASS_ID = I.CLASS_ID
GROUP BY I.CLASS_ID, P.CLASS_NAME
ORDER BY I.CLASS_ID;

-- should be 0: items whose object is not in this class
SELECT COUNT(*) AS NOT_IN_CLASS
FROM dbo.P_PURC_ITEM I
WHERE NOT EXISTS (SELECT 1 FROM dbo._O_OBJCLS L
                  WHERE L.OBJECT_ID = I.OBJECT_ID AND L.CLASS_ID = I.CLASS_ID);
GO
