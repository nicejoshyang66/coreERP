/* ============================================================
   coreERP - _O_OBJECT.UNIT: Chinese name -> English code      2026-12-22 15:40 added
   Safe to run many times.

   Run 23_code.sql first (_C_CODE_ITEM, TYPE_ID = 'UNIT').
   e.g. 個 -> PC, 台 -> SET  (matched by _C_CODE_ITEM.CODE_NAME)
   P_PURC_ITEM / B_SALE_ITEM are NOT changed here (later).
   ============================================================ */
USE JSERP;
GO

/* ---------- Step 1: Chinese name -> code ---------- */
UPDATE o
SET o.UNIT = c.CODE_ID
FROM dbo._O_OBJECT o
JOIN dbo._C_CODE_ITEM c
  ON c.COMPANY_ID = 'A' AND c.TYPE_ID = 'UNIT' AND c.CODE_NAME = o.UNIT;
GO

/* ---------- Check ---------- */
-- units now used by _O_OBJECT
SELECT o.UNIT, c.CODE_NAME, COUNT(*) AS CNT
FROM dbo._O_OBJECT o
LEFT JOIN dbo._C_CODE_ITEM c
  ON c.COMPANY_ID = 'A' AND c.TYPE_ID = 'UNIT' AND c.CODE_ID = o.UNIT
GROUP BY o.UNIT, c.CODE_NAME
ORDER BY o.UNIT;

-- units not in the code table (should be 0 rows)
SELECT OBJECT_ID, OBJECT_NAME, UNIT
FROM dbo._O_OBJECT
WHERE ISNULL(UNIT, '') <> ''
  AND NOT EXISTS (SELECT 1 FROM dbo._C_CODE_ITEM c
                  WHERE c.COMPANY_ID = 'A' AND c.TYPE_ID = 'UNIT' AND c.CODE_ID = UNIT);
GO
