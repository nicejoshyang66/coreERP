/* ============================================================
   coreERP - P_PURC_ITEM change                              2026-12-22 09:36 added
   Safe to run many times.

   1. Rename column ITEM -> SEQ (項次). The primary key follows the column.
   2. Drop column SUBTOTAL. The program calculates it:
      SUBTOTAL = ROUND(NUM * PRICE, 0) (round to integer)
   Run with: sqlcmd ... -f 65001 -i 22_purc_item_seq.sql
   ============================================================ */
USE JSERP;
GO

/* ---------- Step 1: ITEM -> SEQ ---------- */
IF COL_LENGTH('dbo.P_PURC_ITEM', 'ITEM') IS NOT NULL
   AND COL_LENGTH('dbo.P_PURC_ITEM', 'SEQ') IS NULL
BEGIN
    EXEC sp_rename 'dbo.P_PURC_ITEM.ITEM', 'SEQ', 'COLUMN';
END
GO

/* ---------- Step 2: drop SUBTOTAL ---------- */
IF COL_LENGTH('dbo.P_PURC_ITEM', 'SUBTOTAL') IS NOT NULL
BEGIN
    ALTER TABLE dbo.P_PURC_ITEM DROP COLUMN SUBTOTAL;
END
GO

/* ---------- Check ---------- */
SELECT COLUMN_NAME, DATA_TYPE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'P_PURC_ITEM'
ORDER BY ORDINAL_POSITION;

SELECT TOP 5 DNO, COMPANY_ID, SEQ, OBJECT_ID, NUM, PRICE,
       CAST(ROUND(NUM * PRICE, 0) AS INT) AS SUBTOTAL
FROM dbo.P_PURC_ITEM
ORDER BY DNO DESC, SEQ;
GO
