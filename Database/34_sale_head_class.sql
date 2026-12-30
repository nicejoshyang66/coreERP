/* ============================================================
   coreERP - 出貨申請 物件分類 (B_SALE_HEAD.CLASS_ID)          2026-12-24 18:30 added
   Safe to run many times (also after 28_sale.sql makes the demo data again).
   Run with: sqlcmd ... -f 65001 -i 34_sale_head_class.sql  (file is UTF-8)

   Same as 採購申請 (32_purc_head_class.sql):
   one sale document = one class, all items are objects of this class.
   NOTE: B_SALE_HEAD.CLASS (1 = 出貨, 0 = 退貨) is another column, not changed.

   1. Add B_SALE_HEAD.CLASS_ID (NVARCHAR(12), same as _P_OBJCLS.CLASS_ID)
   2. Old heads: CLASS_ID = a class that has ALL objects of the items
   ============================================================ */
USE JSERP;
GO

/* ---------- Step 1: add B_SALE_HEAD.CLASS_ID ---------- */
IF COL_LENGTH('dbo.B_SALE_HEAD', 'CLASS_ID') IS NULL
BEGIN
    ALTER TABLE dbo.B_SALE_HEAD ADD CLASS_ID NVARCHAR(12) NULL;
END
GO

-- column Chinese name
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties
               WHERE name = 'MS_Description'
                 AND major_id = OBJECT_ID('dbo.B_SALE_HEAD')
                 AND minor_id = COLUMNPROPERTY(OBJECT_ID('dbo.B_SALE_HEAD'), 'CLASS_ID', 'ColumnId'))
BEGIN
    EXEC sp_addextendedproperty
        @name = N'MS_Description', @value = N'物件分類',
        @level0type = N'SCHEMA', @level0name = N'dbo',
        @level1type = N'TABLE',  @level1name = N'B_SALE_HEAD',
        @level2type = N'COLUMN', @level2name = N'CLASS_ID';
END
GO

/* ---------- Step 2: old heads take a class that has all their objects ---------- */
-- (an object can be in many classes -> take the smallest class id that has every object)
UPDATE H
SET H.CLASS_ID = (SELECT MIN(L.CLASS_ID)
                  FROM dbo._O_OBJCLS L
                  WHERE NOT EXISTS (SELECT 1 FROM dbo.B_SALE_ITEM I
                                    WHERE I.DNO = H.DNO AND I.COMPANY_ID = H.COMPANY_ID
                                      AND NOT EXISTS (SELECT 1 FROM dbo._O_OBJCLS X
                                                      WHERE X.OBJECT_ID = I.OBJECT_ID
                                                        AND X.CLASS_ID = L.CLASS_ID)))
FROM dbo.B_SALE_HEAD H
WHERE H.CLASS_ID IS NULL;
GO

/* ---------- Check ---------- */
-- heads per class
SELECT H.CLASS_ID, P.CLASS_NAME, COUNT(*) AS HEADS
FROM dbo.B_SALE_HEAD H
LEFT JOIN dbo._P_OBJCLS P ON P.CLASS_ID = H.CLASS_ID
GROUP BY H.CLASS_ID, P.CLASS_NAME
ORDER BY H.CLASS_ID;

-- should be 0: items whose object is not in the class of the head
SELECT COUNT(*) AS NOT_IN_CLASS
FROM dbo.B_SALE_ITEM I
JOIN dbo.B_SALE_HEAD H ON H.DNO = I.DNO AND H.COMPANY_ID = I.COMPANY_ID
WHERE NOT EXISTS (SELECT 1 FROM dbo._O_OBJCLS L
                  WHERE L.OBJECT_ID = I.OBJECT_ID AND L.CLASS_ID = H.CLASS_ID);
GO
