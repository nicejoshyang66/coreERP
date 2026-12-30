/* ============================================================
   coreERP - 採購申請 demo data + menu                         2026-12-18 15:00 added
   Safe to run many times (old rows are cleared every time).

   1. _O_OBJECT                 : clear, add 30 fake objects (OBJ-0001 ~ OBJ-0030)
   2. P_PURC_HEAD / P_PURC_ITEM : clear, add 10 heads + 30 items
      (also clear F_FLOW_DOC / F_FLOW_OPINION of MASP001: all documents start "未送簽")   -- 2026-12-21 11:30 modified
      Supplier = _T_COMPAY with _T_CPYCLS.CLASS_ID = 'B'
      AMOUNT is mixed on purpose, to test the flow levels:
        <= 10000 : 1 level     > 10000 : 2 levels
   3. Program MASP001 (採購申請): CONTROLLER_NAME Poin -> MASPurchase   -- 2026-12-21 11:30 modified: was P_PURC
   4. New menu FLOW001 待我簽核 (MASFlowSign) under 日常作業 (MAS)
   ============================================================ */
USE JSERP;
GO

/* ---------- Step 1: _O_OBJECT, 30 fake rows ---------- */
DELETE FROM dbo._O_OBJECT;

INSERT INTO dbo._O_OBJECT (OBJECT_ID, OBJECT_NAME, UNIT, DESCRIBE, IS_STORE, IS_COST, IS_STOP, REMARK)
VALUES
('OBJ-0001', N'A4 影印紙',     N'箱', N'80磅, 500張 x 5包',     1, 1, 0, NULL),
('OBJ-0002', N'原子筆(藍)',    N'盒', N'0.5mm, 12支',          1, 1, 0, NULL),
('OBJ-0003', N'釘書機',        N'個', N'10號',                 1, 1, 0, NULL),
('OBJ-0004', N'L型資料夾',     N'打', N'A4, 12個',             1, 1, 0, NULL),
('OBJ-0005', N'便利貼',        N'包', N'3x3吋',                1, 1, 0, NULL),
('OBJ-0006', N'碳粉匣',        N'支', N'HP 85A',               1, 1, 0, NULL),
('OBJ-0007', N'墨水匣(黑)',    N'支', N'Epson T950',           1, 1, 0, NULL),
('OBJ-0008', N'無線滑鼠',      N'個', N'2.4G',                 1, 1, 0, NULL),
('OBJ-0009', N'鍵盤',          N'個', N'USB 有線',             1, 1, 0, NULL),
('OBJ-0010', N'24吋螢幕',      N'台', N'IPS FHD',              1, 1, 0, NULL),
('OBJ-0011', N'筆記型電腦',    N'台', N'i5 / 16G / 512G SSD',  1, 1, 0, NULL),
('OBJ-0012', N'USB 隨身碟',    N'個', N'64GB',                 1, 1, 0, NULL),
('OBJ-0013', N'外接硬碟',      N'個', N'2TB',                  1, 1, 0, NULL),
('OBJ-0014', N'網路線',        N'條', N'Cat6, 3M',             1, 1, 0, NULL),
('OBJ-0015', N'網路交換器',    N'台', N'8埠 Gigabit',          1, 1, 0, NULL),
('OBJ-0016', N'雷射印表機',    N'台', N'黑白, A4',             1, 1, 0, NULL),
('OBJ-0017', N'螺絲',          N'盒', N'M4x10, 100入',         1, 1, 0, NULL),
('OBJ-0018', N'螺帽',          N'盒', N'M4, 100入',            1, 1, 0, NULL),
('OBJ-0019', N'充電式電鑽',    N'台', N'18V',                  1, 1, 0, NULL),
('OBJ-0020', N'工作手套',      N'雙', N'棉紗',                 1, 1, 0, NULL),
('OBJ-0021', N'安全帽',        N'頂', N'ABS',                  1, 1, 0, NULL),
('OBJ-0022', N'OPP 膠帶',      N'捲', N'48mm',                 1, 1, 0, NULL),
('OBJ-0023', N'紙箱',          N'個', N'60x40x40cm',           1, 1, 0, NULL),
('OBJ-0024', N'塑膠棧板',      N'個', N'1100x1100mm',          1, 1, 0, NULL),
('OBJ-0025', N'清潔劑',        N'瓶', N'1000ml',               1, 1, 0, NULL),
('OBJ-0026', N'垃圾袋',        N'包', N'大, 30入',             1, 1, 0, NULL),
('OBJ-0027', N'抽取式衛生紙',  N'箱', N'48包',                 1, 1, 0, NULL),
('OBJ-0028', N'咖啡豆',        N'包', N'1磅',                  1, 1, 0, NULL),
('OBJ-0029', N'礦泉水',        N'箱', N'600ml x 24瓶',         1, 1, 0, NULL),
('OBJ-0030', N'人體工學椅',    N'張', N'網背, 可調扶手',       1, 1, 0, NULL);

-- 2026-12-22 16:10 added: Chinese unit -> English code of 共用選單設定 (e.g. 個 -> PC)
UPDATE o
SET o.UNIT = c.CODE_ID
FROM dbo._O_OBJECT o
JOIN dbo._C_CODE_ITEM c
  ON c.COMPANY_ID = 'A' AND c.TYPE_ID = 'UNIT' AND c.CODE_NAME = o.UNIT;
GO

/* ---------- Step 2: P_PURC_HEAD (10) / P_PURC_ITEM (30) ---------- */
DELETE FROM dbo.F_FLOW_OPINION WHERE IDENT = 'MASP001';   -- 2026-12-21 11:30 modified: P_PURC -> MASP001
DELETE FROM dbo.F_FLOW_DOC     WHERE IDENT = 'MASP001';
DELETE FROM dbo.P_PURC_ITEM;
DELETE FROM dbo.P_PURC_HEAD;

-- 2-1 heads: supplier + contact from _T_COMPAY, money is calculated in 2-3
-- STAFF_ID = 006 (黃淑芬, 採購)
-- 2026-12-22 17:00 modified: DEPT_ID, [END], VOID removed from P_PURC_HEAD (FUN_ID stays NULL)
-- 2026-12-24 17:00 modified: + CLASS_ID = 'M6' (物件分類 is on the head, OBJ-0001 ~ OBJ-0030 are M6)
INSERT INTO dbo.P_PURC_HEAD (DNO, COMPANY_ID, DNO_DATE, STAFF_ID, DEBIT_ID, CONTACT, CLASS_ID,
                             TOTAL, DISCOUNT, TAX, AMOUNT, REMARK)
SELECT H.DNO, 'A', H.DNO_DATE, '006', H.DEBIT_ID, C.CONTACT, 'M6', 0, 0, 0, 0, H.REMARK
FROM (VALUES
    ('2026120001', '2026-12-01', '15638266', N'辦公文具'),
    ('2026120002', '2026-12-02', '17792710', N'影印紙補貨'),
    ('2026120003', '2026-12-03', '21491226', N'電腦耗材'),
    ('2026120004', '2026-12-04', '17792710', N'新進人員電腦'),
    ('2026120005', '2026-12-05', '35514488', N'網路材料'),
    ('2026120006', '2026-12-08', '46196007', N'廠務五金'),
    ('2026120007', '2026-12-09', '30166192', N'包裝材料'),
    ('2026120008', '2026-12-10', '36605681', N'清潔用品'),
    ('2026120009', '2026-12-11', '39834654', N'辦公室設備'),
    ('2026120010', '2026-12-12', '50849644', N'茶水間用品')
) AS H (DNO, DNO_DATE, DEBIT_ID, REMARK)
LEFT JOIN dbo._T_COMPAY AS C ON C.DEBIT_ID = H.DEBIT_ID;

-- 2-2 items: unit comes from _O_OBJECT
-- 2026-12-22 09:36 modified: ITEM -> SEQ, SUBTOTAL column removed
-- 2026-12-22 16:10 modified: UNIT column removed (shown from _O_OBJECT)
-- 2026-12-24 17:00 modified: CLASS_ID removed (moved to P_PURC_HEAD)
INSERT INTO dbo.P_PURC_ITEM (DNO, COMPANY_ID, SEQ, OBJECT_ID, NUM, PRICE, REMARK)
SELECT I.DNO, 'A', I.ITEM, I.OBJECT_ID, I.NUM, I.PRICE, NULL
FROM (VALUES
    ('2026120001', 1, 'OBJ-0002',   5,   120),   -- 1 level
    ('2026120001', 2, 'OBJ-0005',  10,    45),
    ('2026120001', 3, 'OBJ-0022',  20,    30),
    ('2026120002', 1, 'OBJ-0001',  10,   650),   -- 1 level
    ('2026120002', 2, 'OBJ-0004',   5,    60),
    ('2026120003', 1, 'OBJ-0006',   5,  2200),   -- 2 levels
    ('2026120003', 2, 'OBJ-0007',   4,   950),
    ('2026120003', 3, 'OBJ-0008',  10,   450),
    ('2026120003', 4, 'OBJ-0009',   5,   590),
    ('2026120004', 1, 'OBJ-0011',   4, 28000),   -- 2 levels (> 100000)
    ('2026120004', 2, 'OBJ-0010',   4,  4500),
    ('2026120004', 3, 'OBJ-0012',  10,   260),
    ('2026120005', 1, 'OBJ-0013',   2,  2300),   -- 1 level
    ('2026120005', 2, 'OBJ-0014',  20,    90),
    ('2026120006', 1, 'OBJ-0017',  20,   150),   -- 2 levels
    ('2026120006', 2, 'OBJ-0018',  20,   120),
    ('2026120006', 3, 'OBJ-0019',   3,  3200),
    ('2026120006', 4, 'OBJ-0020', 100,    35),
    ('2026120006', 5, 'OBJ-0021',  10,   380),
    ('2026120007', 1, 'OBJ-0023', 100,    55),   -- 2 levels
    ('2026120007', 2, 'OBJ-0024',  20,   850),
    ('2026120007', 3, 'OBJ-0022',  50,    30),
    ('2026120008', 1, 'OBJ-0025',  10,    95),   -- 1 level
    ('2026120008', 2, 'OBJ-0026',  20,    85),
    ('2026120009', 1, 'OBJ-0030',  30,  3500),   -- 2 levels (> 100000)
    ('2026120009', 2, 'OBJ-0016',   2,  6800),
    ('2026120009', 3, 'OBJ-0015',   2,  1500),
    ('2026120010', 1, 'OBJ-0027',   5,   720),   -- 2 levels (just over 10000)
    ('2026120010', 2, 'OBJ-0028',  10,   450),
    ('2026120010', 3, 'OBJ-0029',  20,   160)
) AS I (DNO, ITEM, OBJECT_ID, NUM, PRICE)
LEFT JOIN dbo._O_OBJECT AS O ON O.OBJECT_ID = I.OBJECT_ID;

-- 2-3 head money: TOTAL = sum of items, TAX = 5%, AMOUNT = TOTAL - DISCOUNT + TAX
UPDATE H SET
    TOTAL  = S.TOTAL,
    TAX    = ROUND(S.TOTAL * 0.05, 0),
    AMOUNT = S.TOTAL + ROUND(S.TOTAL * 0.05, 0)
FROM dbo.P_PURC_HEAD AS H
JOIN (SELECT DNO, COMPANY_ID, SUM(CAST(ROUND(NUM * PRICE, 0) AS INT)) AS TOTAL   -- 2026-12-22 09:36 modified
      FROM dbo.P_PURC_ITEM
      GROUP BY DNO, COMPANY_ID) AS S
  ON S.DNO = H.DNO AND S.COMPANY_ID = H.COMPANY_ID;
GO

/* ---------- Step 3: program MASP001 -> controller MASPurchase ---------- */
UPDATE dbo.SYS_PROGRAM
SET CONTROLLER_NAME = 'MASPurchase', ACTION_NAME = 'List'
WHERE FORM_ID = 'MASP001';   -- 2026-12-21 11:30 modified: P_PURC -> MASP001
GO

/* ---------- Step 4: menu FLOW001 待我簽核 (TR_SYS_PROGRAM adds SYS_PROGRAM_D) ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.SYS_PROGRAM WHERE FORM_ID = 'FLOW001')
BEGIN
    INSERT INTO dbo.SYS_PROGRAM
        (FORM_ID, FORM_CAPTION, PARENT_ID, SORT_NO, CONTROLLER_NAME, ACTION_NAME, ROUTE_NAME, IS_ENABLED, REMARK)
    VALUES
        ('FLOW001', N'待我簽核', 'MAS', '04', 'MASFlowSign', 'List', NULL, 1, NULL);
END
GO

/* ---------- Check ---------- */
SELECT COUNT(*) AS OBJECTS FROM dbo._O_OBJECT;
SELECT DNO, DEBIT_ID, CONTACT, TOTAL, TAX, AMOUNT,
       CASE WHEN AMOUNT <= 10000 THEN 1 ELSE 2 END AS LEVELS
FROM dbo.P_PURC_HEAD ORDER BY DNO;
SELECT COUNT(*) AS ITEMS FROM dbo.P_PURC_ITEM;
SELECT FORM_ID, FORM_CAPTION, SORT_NO, CONTROLLER_NAME, ACTION_NAME FROM dbo.SYS_PROGRAM WHERE PARENT_ID = 'MAS' ORDER BY SORT_NO;
GO
