/* ============================================================
   coreERP - 物件分類 demo data                               2026-12-24 10:40 added
   Safe to run many times.  (all data here is fake, for demo only)
   Run with: sqlcmd ... -f 65001 -i 30_object_class_demo.sql  (file is UTF-8)

   Run 29_object_class.sql first.
   _P_OBJCLS is NOT changed here.

   1. _O_OBJCLS: delete rows whose object is not in _O_OBJECT
      (the 93 old rows copied from zzzJWERP)
   2. _O_OBJCLS: OBJ-0001 ~ OBJ-031 (old demo objects) -> CLASS_ID 'M6'
   3. _O_OBJECT + _O_OBJCLS: 5 fake objects for each other class
      (OBJ-0032 ~ OBJ-0081)
   4. _O_OBJCLS: OBJ-0062, OBJ-0063 are also in 'M6'
      (demo: one object in two classes)
   ============================================================ */
USE JSERP;
GO

/* ---------- Step 1: delete rows with no object ---------- */
DELETE L
FROM dbo._O_OBJCLS L
WHERE NOT EXISTS (SELECT 1 FROM dbo._O_OBJECT O WHERE O.OBJECT_ID = L.OBJECT_ID);
GO

/* ---------- Step 2: old demo objects -> M6 買賣.成品 ---------- */
INSERT INTO dbo._O_OBJCLS (OBJECT_ID, CLASS_ID, IS_STOP, REMARK)
SELECT O.OBJECT_ID, 'M6', 0, NULL
FROM dbo._O_OBJECT O
WHERE O.OBJECT_ID BETWEEN 'OBJ-0001' AND 'OBJ-031'
  AND NOT EXISTS (SELECT 1 FROM dbo._O_OBJCLS X
                  WHERE X.OBJECT_ID = O.OBJECT_ID AND X.CLASS_ID = 'M6');
GO

/* ---------- Step 3: 5 fake objects for each class ---------- */
-- V.CLASS_ID is only used for _O_OBJCLS
DECLARE @demo TABLE (
    OBJECT_ID    NVARCHAR(20),
    OBJECT_NAME  NVARCHAR(60),
    UNIT         NVARCHAR(6),
    IS_STORE     BIT,
    IS_COST      BIT,
    CLASS_ID     NVARCHAR(12)
);

INSERT INTO @demo (OBJECT_ID, OBJECT_NAME, UNIT, IS_STORE, IS_COST, CLASS_ID) VALUES
-- C1 業務費用 (expense: no stock)
('OBJ-0032', N'計程車資',         'PC',   0, 1, 'C1'),
('OBJ-0033', N'高鐵車票',         'SHT',  0, 1, 'C1'),
('OBJ-0034', N'出差住宿費',       'DAY',  0, 1, 'C1'),
('OBJ-0035', N'客戶餐敘費',       'PC',   0, 1, 'C1'),
('OBJ-0036', N'業務贈品',         'BOX',  0, 1, 'C1'),
-- G1 總務.辦公用品
('OBJ-0037', N'白板筆',           'STK',  1, 1, 'G1'),
('OBJ-0038', N'修正帶',           'PC',   1, 1, 'G1'),
('OBJ-0039', N'迴紋針',           'BOX',  1, 1, 'G1'),
('OBJ-0040', N'透明資料袋',       'PKG',  1, 1, 'G1'),
('OBJ-0041', N'計算機',           'PC',   1, 1, 'G1'),
-- M1 生產.原料
('OBJ-0042', N'冷軋鋼板',         'TON',  1, 1, 'M1'),
('OBJ-0043', N'鋁錠',             'KG',   1, 1, 'M1'),
('OBJ-0044', N'ABS 塑膠粒',       'KG',   1, 1, 'M1'),
('OBJ-0045', N'銅線',             'ROL',  1, 1, 'M1'),
('OBJ-0046', N'不鏽鋼管',         'BAR',  1, 1, 'M1'),
-- M2 生產.物料
('OBJ-0047', N'潤滑油',           'BTL',  1, 1, 'M2'),
('OBJ-0048', N'砂輪片',           'PC',   1, 1, 'M2'),
('OBJ-0049', N'焊條',             'BOX',  1, 1, 'M2'),
('OBJ-0050', N'包裝膜',           'ROL',  1, 1, 'M2'),
('OBJ-0051', N'防鏽劑',           'BTL',  1, 1, 'M2'),
-- M3 生產.半成品
('OBJ-0052', N'鋼板裁切件',       'PC',   1, 1, 'M3'),
('OBJ-0053', N'鋁殼粗胚',         'PC',   1, 1, 'M3'),
('OBJ-0054', N'塑膠外殼(未噴漆)', 'PC',   1, 1, 'M3'),
('OBJ-0055', N'馬達組件',         'SET',  1, 1, 'M3'),
('OBJ-0056', N'電路板組件',       'PC',   1, 1, 'M3'),
-- M4 生產.製成品
('OBJ-0057', N'金屬工具箱',       'PC',   1, 1, 'M4'),
('OBJ-0058', N'組合式置物架',     'SET',  1, 1, 'M4'),
('OBJ-0059', N'鋁製門把',         'PC',   1, 1, 'M4'),
('OBJ-0060', N'塑膠收納盒',       'PC',   1, 1, 'M4'),
('OBJ-0061', N'電動推車',         'SET',  1, 1, 'M4'),
-- M5 生產.成品
('OBJ-0062', N'電動螺絲起子',     'SET',  1, 1, 'M5'),
('OBJ-0063', N'工業用風扇',       'SET',  1, 1, 'M5'),
('OBJ-0064', N'LED 工作燈',       'PC',   1, 1, 'M5'),
('OBJ-0065', N'不鏽鋼工作台',     'SET',  1, 1, 'M5'),
('OBJ-0066', N'移動式空壓機',     'SET',  1, 1, 'M5'),
-- Q1 設施.廠房 (no stock, no cost)
('OBJ-0067', N'A 棟廠房',         'AREA', 0, 0, 'Q1'),
('OBJ-0068', N'B 棟倉庫',         'AREA', 0, 0, 'Q1'),
('OBJ-0069', N'員工宿舍',         'AREA', 0, 0, 'Q1'),
('OBJ-0070', N'辦公大樓',         'AREA', 0, 0, 'Q1'),
('OBJ-0071', N'員工停車場',       'AREA', 0, 0, 'Q1'),
-- Q2 設施.機具
('OBJ-0072', N'CNC 車床',         'SET',  0, 0, 'Q2'),
('OBJ-0073', N'油壓沖床',         'SET',  0, 0, 'Q2'),
('OBJ-0074', N'柴油堆高機',       'SET',  0, 0, 'Q2'),
('OBJ-0075', N'螺旋式空壓機',     'SET',  0, 0, 'Q2'),
('OBJ-0076', N'雷射切割機',       'SET',  0, 0, 'Q2'),
-- Q3 設施.車輛
('OBJ-0077', N'3.5 噸貨車',       'SET',  0, 0, 'Q3'),
('OBJ-0078', N'業務用轎車',       'SET',  0, 0, 'Q3'),
('OBJ-0079', N'九人座廂型車',     'SET',  0, 0, 'Q3'),
('OBJ-0080', N'公務機車',         'SET',  0, 0, 'Q3'),
('OBJ-0081', N'電動堆高車',       'SET',  0, 0, 'Q3');

-- 3-1 objects
INSERT INTO dbo._O_OBJECT (OBJECT_ID, OBJECT_NAME, UNIT, DESCRIBE, IS_STORE, IS_COST, IS_STOP, REMARK)
SELECT D.OBJECT_ID, D.OBJECT_NAME, D.UNIT, NULL, D.IS_STORE, D.IS_COST, 0, NULL
FROM @demo D
WHERE NOT EXISTS (SELECT 1 FROM dbo._O_OBJECT O WHERE O.OBJECT_ID = D.OBJECT_ID);

-- 3-2 object -> class
INSERT INTO dbo._O_OBJCLS (OBJECT_ID, CLASS_ID, IS_STOP, REMARK)
SELECT D.OBJECT_ID, D.CLASS_ID, 0, NULL
FROM @demo D
WHERE NOT EXISTS (SELECT 1 FROM dbo._O_OBJCLS X
                  WHERE X.OBJECT_ID = D.OBJECT_ID AND X.CLASS_ID = D.CLASS_ID);
GO

/* ---------- Step 4: one object in two classes (M5 + M6) ---------- */
INSERT INTO dbo._O_OBJCLS (OBJECT_ID, CLASS_ID, IS_STOP, REMARK)
SELECT V.OBJECT_ID, 'M6', 0, N'生產也外購轉賣 (demo)'
FROM (VALUES ('OBJ-0062'), ('OBJ-0063')) AS V (OBJECT_ID)
WHERE NOT EXISTS (SELECT 1 FROM dbo._O_OBJCLS X
                  WHERE X.OBJECT_ID = V.OBJECT_ID AND X.CLASS_ID = 'M6');
GO

/* ---------- Check ---------- */
-- objects per class (M6 = 31 + 2, others = 5)
SELECT P.CLASS_ID, P.CLASS_NAME, COUNT(L.OBJECT_ID) AS OBJECT_COUNT
FROM dbo._P_OBJCLS P
LEFT JOIN dbo._O_OBJCLS L ON L.CLASS_ID = P.CLASS_ID
GROUP BY P.CLASS_ID, P.CLASS_NAME
ORDER BY P.CLASS_ID;

-- should be 0: map rows with no object, or with a class not in _P_OBJCLS
SELECT
    (SELECT COUNT(*) FROM dbo._O_OBJCLS L
      WHERE NOT EXISTS (SELECT 1 FROM dbo._O_OBJECT O WHERE O.OBJECT_ID = L.OBJECT_ID)) AS NO_OBJECT,
    (SELECT COUNT(*) FROM dbo._O_OBJCLS L
      WHERE NOT EXISTS (SELECT 1 FROM dbo._P_OBJCLS P WHERE P.CLASS_ID = L.CLASS_ID)) AS NO_CLASS,
    (SELECT COUNT(*) FROM dbo._O_OBJECT O
      WHERE NOT EXISTS (SELECT 1 FROM dbo._O_OBJCLS L WHERE L.OBJECT_ID = O.OBJECT_ID)) AS OBJECT_NO_CLASS;

-- objects in more than one class
SELECT L.OBJECT_ID, O.OBJECT_NAME, L.CLASS_ID
FROM dbo._O_OBJCLS L
JOIN dbo._O_OBJECT O ON O.OBJECT_ID = L.OBJECT_ID
WHERE L.OBJECT_ID IN (SELECT OBJECT_ID FROM dbo._O_OBJCLS GROUP BY OBJECT_ID HAVING COUNT(*) > 1)
ORDER BY L.OBJECT_ID, L.CLASS_ID;
GO
