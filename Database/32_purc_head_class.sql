/* ============================================================
   coreERP - 物件分類: P_PURC_ITEM -> P_PURC_HEAD              2026-12-24 17:00 added
   Safe to run many times.
   Run with: sqlcmd ... -f 65001 -i 32_purc_head_class.sql  (file is UTF-8)

   One purchase document = one class, all items are objects of this class.
   (31_purc_item_class.sql put CLASS_ID on the items, now it moves to the head)

   1. Add P_PURC_HEAD.CLASS_ID (NVARCHAR(12), same as _P_OBJCLS.CLASS_ID)
   2. Old heads: CLASS_ID = class of their items
   3. Remove P_PURC_ITEM.CLASS_ID
   ============================================================ */
USE JSERP;
GO

/* ---------- Step 1: add P_PURC_HEAD.CLASS_ID ---------- */
IF COL_LENGTH('dbo.P_PURC_HEAD', 'CLASS_ID') IS NULL
BEGIN
    ALTER TABLE dbo.P_PURC_HEAD ADD CLASS_ID NVARCHAR(12) NULL;
END
GO

-- column Chinese name
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties
               WHERE name = 'MS_Description'
                 AND major_id = OBJECT_ID('dbo.P_PURC_HEAD')
                 AND minor_id = COLUMNPROPERTY(OBJECT_ID('dbo.P_PURC_HEAD'), 'CLASS_ID', 'ColumnId'))
BEGIN
    EXEC sp_addextendedproperty
        @name = N'MS_Description', @value = N'物件分類',
        @level0type = N'SCHEMA', @level0name = N'dbo',
        @level1type = N'TABLE',  @level1name = N'P_PURC_HEAD',
        @level2type = N'COLUMN', @level2name = N'CLASS_ID';
END
GO

/* ---------- Step 2: old heads take the class of their items ---------- */
-- (dynamic SQL: P_PURC_ITEM.CLASS_ID is gone when this file runs the 2nd time)
IF COL_LENGTH('dbo.P_PURC_ITEM', 'CLASS_ID') IS NOT NULL
BEGIN
    EXEC ('
    UPDATE H
    SET H.CLASS_ID = (SELECT MIN(I.CLASS_ID) FROM dbo.P_PURC_ITEM I
                      WHERE I.DNO = H.DNO AND I.COMPANY_ID = H.COMPANY_ID)
    FROM dbo.P_PURC_HEAD H
    WHERE H.CLASS_ID IS NULL;
    ');
END
GO

/* ---------- Step 3: remove P_PURC_ITEM.CLASS_ID ---------- */
IF COL_LENGTH('dbo.P_PURC_ITEM', 'CLASS_ID') IS NOT NULL
BEGIN
    ALTER TABLE dbo.P_PURC_ITEM DROP COLUMN CLASS_ID;
END
GO

/* ---------- Check ---------- */
-- heads per class
SELECT H.CLASS_ID, P.CLASS_NAME, COUNT(*) AS HEADS
FROM dbo.P_PURC_HEAD H
LEFT JOIN dbo._P_OBJCLS P ON P.CLASS_ID = H.CLASS_ID
GROUP BY H.CLASS_ID, P.CLASS_NAME
ORDER BY H.CLASS_ID;

-- should be 0: items whose object is not in the class of the head
SELECT COUNT(*) AS NOT_IN_CLASS
FROM dbo.P_PURC_ITEM I
JOIN dbo.P_PURC_HEAD H ON H.DNO = I.DNO AND H.COMPANY_ID = I.COMPANY_ID
WHERE NOT EXISTS (SELECT 1 FROM dbo._O_OBJCLS L
                  WHERE L.OBJECT_ID = I.OBJECT_ID AND L.CLASS_ID = H.CLASS_ID);
GO
