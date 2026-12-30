/* ============================================================
   coreERP - 出貨申請 (MASP002, B_SALE_HEAD / B_SALE_ITEM)       2026-12-22 17:00 added
   Safe to run many times (demo data is cleared every time).

   Run 27_flow_view.sql first.
   CLASS: 1 = 出貨, 0 = 退貨. The money in the tables is ALWAYS positive.
   1. V_B_SALE_HEAD / V_B_SALE_ITEM : same columns + money with sign (退貨 = negative)
      -> use these views for reports / totals
   2. Menu MASP002 -> controller MASSale, action List
   3. Flow setting of MASP002 = a copy of MASP001 (change it in 簽核設定)
   4. Demo data: clear old rows, 10 heads + 30 items
      customer = _T_CPYCLS.CLASS_ID 'A', STAFF_ID = 007 (吳建國, 業務), FUN_ID = NULL
   ============================================================ */
USE JSERP;
GO

/* ---------- Step 1: views with sign ---------- */
-- SIGN_xxx = xxx for 出貨, -xxx for 退貨
CREATE OR ALTER VIEW dbo.V_B_SALE_HEAD
AS
SELECT H.DNO, H.COMPANY_ID, H.DNO_DATE, H.STAFF_ID, H.CLASS,
       CASE WHEN H.CLASS = 0 THEN N'退貨' ELSE N'出貨' END AS CLASS_NAME,
       CASE WHEN H.CLASS = 0 THEN -1 ELSE 1 END            AS SIGN,
       H.DEBIT_ID, H.CONTACT,
       H.TOTAL, H.DISCOUNT, H.TAX, H.AMOUNT,                -- as saved (positive)
       CASE WHEN H.CLASS = 0 THEN -H.TOTAL    ELSE H.TOTAL    END AS SIGN_TOTAL,
       CASE WHEN H.CLASS = 0 THEN -H.DISCOUNT ELSE H.DISCOUNT END AS SIGN_DISCOUNT,
       CASE WHEN H.CLASS = 0 THEN -H.TAX      ELSE H.TAX      END AS SIGN_TAX,
       CASE WHEN H.CLASS = 0 THEN -H.AMOUNT   ELSE H.AMOUNT   END AS SIGN_AMOUNT,
       H.FUN_ID, CAST(H.REMARK AS NVARCHAR(MAX)) AS REMARK
FROM dbo.B_SALE_HEAD AS H;
GO

CREATE OR ALTER VIEW dbo.V_B_SALE_ITEM
AS
SELECT I.DNO, I.COMPANY_ID, I.SEQ, H.CLASS,
       I.OBJECT_ID, I.NUM, I.PRICE,
       CAST(ROUND(I.NUM * I.PRICE, 0) AS INT) AS SUBTOTAL,           -- as saved (positive)
       CASE WHEN H.CLASS = 0 THEN -I.NUM ELSE I.NUM END AS SIGN_NUM,
       CASE WHEN H.CLASS = 0 THEN -1 ELSE 1 END
         * CAST(ROUND(I.NUM * I.PRICE, 0) AS INT)     AS SIGN_SUBTOTAL,
       CAST(I.REMARK AS NVARCHAR(MAX)) AS REMARK
FROM dbo.B_SALE_ITEM AS I
JOIN dbo.B_SALE_HEAD AS H ON H.DNO = I.DNO AND H.COMPANY_ID = I.COMPANY_ID;
GO

/* ---------- Step 2: menu MASP002 -> MASSale/List ---------- */
UPDATE dbo.SYS_PROGRAM
SET CONTROLLER_NAME = 'MASSale', ACTION_NAME = 'List'
WHERE FORM_ID = 'MASP002';
GO

/* ---------- Step 3: flow setting = copy of MASP001 ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo._P_FLOW_DOC WHERE IDENT = 'MASP002' AND COMPANY_ID = 'A')
BEGIN
    INSERT INTO dbo._P_FLOW_DOC (IDENT, COMPANY_ID, SEND_CLOSURE, AFTER_CLOSURE, NOTICE, IS_STOP, REMARK)
    SELECT 'MASP002', COMPANY_ID, SEND_CLOSURE, AFTER_CLOSURE, NOTICE, IS_STOP, REMARK
    FROM dbo._P_FLOW_DOC WHERE IDENT = 'MASP001' AND COMPANY_ID = 'A';
END

IF NOT EXISTS (SELECT 1 FROM dbo._P_FLOW_STAFF WHERE IDENT = 'MASP002' AND COMPANY_ID = 'A')
BEGIN
    INSERT INTO dbo._P_FLOW_STAFF (IDENT, COMPANY_ID, ITEM, ROLE_ID, CONDITION_OVER_AMOUNT, IS_STOP, NOTICE)
    SELECT 'MASP002', COMPANY_ID, ITEM, ROLE_ID, CONDITION_OVER_AMOUNT, IS_STOP, NOTICE
    FROM dbo._P_FLOW_STAFF WHERE IDENT = 'MASP001' AND COMPANY_ID = 'A';
END
GO

/* ---------- Step 4: demo data ---------- */
DELETE FROM dbo.F_FLOW_OPINION WHERE IDENT = 'MASP002';
DELETE FROM dbo.F_FLOW_DOC     WHERE IDENT = 'MASP002';
DELETE FROM dbo.B_SALE_ITEM;
DELETE FROM dbo.B_SALE_HEAD;

-- 4-1 heads: the first 10 customers (CLASS_ID 'A', not stopped), contact from _T_COMPAY
--     CLASS 0 (退貨): 2026120004, 2026120008
INSERT INTO dbo.B_SALE_HEAD (DNO, COMPANY_ID, DNO_DATE, STAFF_ID, CLASS, DEBIT_ID, CONTACT,
                             TOTAL, DISCOUNT, TAX, AMOUNT, FUN_ID, REMARK)
SELECT H.DNO, 'A', H.DNO_DATE, '007', H.CLASS, C.DEBIT_ID, C.CONTACT, 0, 0, 0, 0, NULL, H.REMARK
FROM (VALUES
    ('2026120001', '2026-12-01', 1, 1, N'年底備貨'),
    ('2026120002', '2026-12-02', 1, 2, N'辦公用品'),
    ('2026120003', '2026-12-03', 1, 3, N'電腦設備'),
    ('2026120004', '2026-12-04', 0, 1, N'退貨：規格不符'),
    ('2026120005', '2026-12-05', 1, 4, N'網路材料'),
    ('2026120006', '2026-12-08', 1, 5, N'廠務五金'),
    ('2026120007', '2026-12-09', 1, 6, N'包裝材料'),
    ('2026120008', '2026-12-10', 0, 3, N'退貨：外箱破損'),
    ('2026120009', '2026-12-11', 1, 7, N'辦公室設備'),
    ('2026120010', '2026-12-12', 1, 8, N'茶水間用品')
) AS H (DNO, DNO_DATE, CLASS, CUST_NO, REMARK)
JOIN (SELECT ROW_NUMBER() OVER (ORDER BY C.DEBIT_ID) AS CUST_NO, C.DEBIT_ID, C.CONTACT
      FROM dbo._T_COMPAY AS C
      JOIN dbo._T_CPYCLS AS L ON L.DEBIT_ID = C.DEBIT_ID
      WHERE L.CLASS_ID = 'A' AND ISNULL(C.IS_STOP, 0) = 0) AS C
  ON C.CUST_NO = H.CUST_NO;

-- 4-2 items (30), objects from _O_OBJECT, price = sale price
INSERT INTO dbo.B_SALE_ITEM (DNO, COMPANY_ID, SEQ, OBJECT_ID, NUM, PRICE, REMARK)
SELECT I.DNO, 'A', I.SEQ, I.OBJECT_ID, I.NUM, I.PRICE, NULL
FROM (VALUES
    ('2026120001', 1, 'OBJ-0001',  20,   780),
    ('2026120001', 2, 'OBJ-0002',  10,   150),
    ('2026120001', 3, 'OBJ-0005',  30,    60),
    ('2026120002', 1, 'OBJ-0003',  10,   120),
    ('2026120002', 2, 'OBJ-0004',  10,    80),
    ('2026120002', 3, 'OBJ-0022',  40,    40),
    ('2026120003', 1, 'OBJ-0011',   3, 32000),   -- > 10000: 2 levels
    ('2026120003', 2, 'OBJ-0010',   3,  5200),
    ('2026120003', 3, 'OBJ-0008',   6,   550),
    ('2026120004', 1, 'OBJ-0001',   2,   780),   -- 退貨
    ('2026120004', 2, 'OBJ-0002',   1,   150),
    ('2026120005', 1, 'OBJ-0014',  50,   120),
    ('2026120005', 2, 'OBJ-0015',   2,  1900),
    ('2026120005', 3, 'OBJ-0013',   1,  2800),
    ('2026120006', 1, 'OBJ-0017',  10,   190),
    ('2026120006', 2, 'OBJ-0018',  10,   150),
    ('2026120006', 3, 'OBJ-0020',  50,    45),
    ('2026120006', 4, 'OBJ-0021',   5,   450),
    ('2026120007', 1, 'OBJ-0023', 200,    70),
    ('2026120007', 2, 'OBJ-0022', 100,    40),
    ('2026120007', 3, 'OBJ-0024',  10,  1000),
    ('2026120008', 1, 'OBJ-0010',   1,  5200),   -- 退貨
    ('2026120008', 2, 'OBJ-0008',   2,   550),
    ('2026120009', 1, 'OBJ-0030',  10,  4200),
    ('2026120009', 2, 'OBJ-0016',   1,  8200),
    ('2026120009', 3, 'OBJ-0009',  10,   690),
    ('2026120010', 1, 'OBJ-0025',  12,   120),
    ('2026120010', 2, 'OBJ-0026',  20,   110),
    ('2026120010', 3, 'OBJ-0028',   5,   560),
    ('2026120010', 4, 'OBJ-0029',  10,   200)
) AS I (DNO, SEQ, OBJECT_ID, NUM, PRICE);

-- 4-3 head money: TOTAL = sum of items, TAX = 5%, AMOUNT = TOTAL - DISCOUNT + TAX (all positive)
UPDATE H SET
    TOTAL  = S.TOTAL,
    TAX    = ROUND(S.TOTAL * 0.05, 0),
    AMOUNT = S.TOTAL + ROUND(S.TOTAL * 0.05, 0)
FROM dbo.B_SALE_HEAD AS H
JOIN (SELECT DNO, COMPANY_ID, SUM(CAST(ROUND(NUM * PRICE, 0) AS INT)) AS TOTAL
      FROM dbo.B_SALE_ITEM
      GROUP BY DNO, COMPANY_ID) AS S
  ON S.DNO = H.DNO AND S.COMPANY_ID = H.COMPANY_ID;
GO

/* ---------- Check ---------- */
SELECT DNO, CLASS_NAME, DEBIT_ID, AMOUNT, SIGN_AMOUNT FROM dbo.V_B_SALE_HEAD ORDER BY DNO;
SELECT COUNT(*) AS ITEMS FROM dbo.B_SALE_ITEM;
SELECT SUM(SIGN_AMOUNT) AS NET_AMOUNT FROM dbo.V_B_SALE_HEAD;   -- 出貨 - 退貨
SELECT IDENT, ITEM, ROLE_ID, CONDITION_OVER_AMOUNT FROM dbo._P_FLOW_STAFF WHERE IDENT = 'MASP002';
SELECT FORM_ID, FORM_CAPTION, CONTROLLER_NAME, ACTION_NAME FROM dbo.SYS_PROGRAM WHERE FORM_ID = 'MASP002';
GO
