/* ============================================================
   coreERP - 簽核 (Flow)                                       2026-12-18 14:00 added
   Safe to run many times.

   Approver = SYS_ROLES.ROLE_ID (one role = one user, SYS_ROLES.USER_ID).
   A user with many roles sees the flows of all his roles:
       ROLE_ID IN (SELECT ROLE_ID FROM SYS_ROLES WHERE USER_ID = @UserId)

   Setting tables (one time per program)
     1. _P_FLOW_DOC     : programs that need flow (IDENT = SYS_PROGRAM.FORM_ID)
     2. _P_FLOW_STAFF   : approvers of a program, by level (ITEM)
   Document tables (one per document)
     3. F_FLOW_DOC      : flow status of one document
     4. F_FLOW_OPINION  : one row per level of one document (who must sign / result)

   Level rule (CONDITION_OVER_AMOUNT = top amount of this level):
     ITEM 1 : 10000   -> amount <= 10000  : sign level 1 only
     ITEM 2 : 100000  -> amount >  10000  : sign level 1, then level 2
     NUMBER_FLOW = (rows with CONDITION_OVER_AMOUNT < amount) + 1, max = number of levels

   Not copied from zzzJWERP:
     CRATE_* / MODIFY_*, FLOW_AGENTERS, IS_EXIT, EXIT_AGENTER, INSTRUCT_AGENTER
     (agent will use SYS_ROLES_AGENT later)
   SEND_CLOSURE / AFTER_CLOSURE are kept, meaning to be decided later.

   5. (2026-12-21 11:30 removed: rename MASP001 -> P_PURC, the program code is MASP001 again)
   6. Demo setting for MASP001 (採購申請)
   ============================================================ */
USE JSERP;
GO

/* ---------- Step 1: _P_FLOW_DOC ---------- */
IF OBJECT_ID('dbo._P_FLOW_DOC', 'U') IS NULL
BEGIN
    CREATE TABLE dbo._P_FLOW_DOC (
        IDENT          VARCHAR(30)   NOT NULL,             -- 程式代號 (SYS_PROGRAM.FORM_ID)
        COMPANY_ID     NVARCHAR(8)   NOT NULL,             -- 公司別
        SEND_CLOSURE   BIT           NOT NULL DEFAULT 0,   -- (meaning to be decided)
        AFTER_CLOSURE  BIT           NOT NULL DEFAULT 0,   -- (meaning to be decided)
        NOTICE         NVARCHAR(500) NULL,                 -- 注意事項
        IS_STOP        BIT           NOT NULL DEFAULT 0,   -- 停用
        REMARK         NVARCHAR(500) NULL,                 -- 備註
        CONSTRAINT PK__P_FLOW_DOC PRIMARY KEY (IDENT, COMPANY_ID)
    );
END
GO

/* ---------- Step 2: _P_FLOW_STAFF (approver = ROLE_ID) ---------- */
IF OBJECT_ID('dbo._P_FLOW_STAFF', 'U') IS NULL
BEGIN
    CREATE TABLE dbo._P_FLOW_STAFF (
        IDENT                  VARCHAR(30)   NOT NULL,             -- 程式代號
        COMPANY_ID             NVARCHAR(8)   NOT NULL,             -- 公司別
        ITEM                   SMALLINT      NOT NULL,             -- 層級 (sign order)
        ROLE_ID                VARCHAR(12)   NOT NULL,             -- 簽核角色 (SYS_ROLES.ROLE_ID)
        CONDITION_OVER_AMOUNT  INT           NOT NULL DEFAULT 0,   -- 本層金額上限
        IS_STOP                BIT           NOT NULL DEFAULT 0,   -- 停用
        NOTICE                 NVARCHAR(500) NULL,                 -- 注意事項
        CONSTRAINT PK__P_FLOW_STAFF PRIMARY KEY (IDENT, COMPANY_ID, ITEM)
    );
END
GO

/* ---------- Step 3: F_FLOW_DOC ---------- */
IF OBJECT_ID('dbo.F_FLOW_DOC', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.F_FLOW_DOC (
        IDENT           VARCHAR(30)   NOT NULL,             -- 程式代號
        DNO             NVARCHAR(20)  NOT NULL,             -- 單號
        COMPANY_ID      NVARCHAR(8)   NOT NULL,             -- 公司別
        SEND_CLOSURE    BIT           NOT NULL DEFAULT 0,   -- copied from _P_FLOW_DOC when sent
        AFTER_CLOSURE   BIT           NOT NULL DEFAULT 0,   -- copied from _P_FLOW_DOC when sent
        NUMBER_FLOW     SMALLINT      NOT NULL DEFAULT 0,   -- 需簽核層數
        NUMBER_AGREE    SMALLINT      NOT NULL DEFAULT 0,   -- 已同意層數
        NUMBER_NOAGR    SMALLINT      NOT NULL DEFAULT 0,   -- 已不同意層數
        IS_FLOW         BIT           NOT NULL DEFAULT 0,   -- 已送簽
        IS_END          BIT           NOT NULL DEFAULT 0,   -- 簽核結束
        LAST_FLOW_DATE  DATETIME      NULL,                 -- 最後簽核日期時間
        LAST_FLOW_ID    VARCHAR(20)   NULL,                 -- 最後簽核人 (USERS.USERID)
        CONSTRAINT PK_F_FLOW_DOC PRIMARY KEY (IDENT, DNO, COMPANY_ID)
    );
END
GO

/* ---------- Step 4: F_FLOW_OPINION ---------- */
IF OBJECT_ID('dbo.F_FLOW_OPINION', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.F_FLOW_OPINION (
        IDENT          VARCHAR(30)   NOT NULL,             -- 程式代號
        DNO            NVARCHAR(20)  NOT NULL,             -- 單號
        COMPANY_ID     NVARCHAR(8)   NOT NULL,             -- 公司別
        ITEM           SMALLINT      NOT NULL,             -- 層級
        ROLE_ID        VARCHAR(12)   NOT NULL,             -- 應簽角色 (from _P_FLOW_STAFF when sent)
        IS_AGREE       BIT           NOT NULL DEFAULT 0,   -- 同意
        NO_AGREE       BIT           NOT NULL DEFAULT 0,   -- 不同意
        INSTRUCTIONS   NVARCHAR(500) NULL,                 -- 簽核意見
        SIGN_USER_ID   VARCHAR(20)   NULL,                 -- 實際簽核人 (USERS.USERID)
        SIGN_DATE      DATETIME      NULL,                 -- 簽核日期時間
        CONSTRAINT PK_F_FLOW_OPINION PRIMARY KEY (IDENT, DNO, COMPANY_ID, ITEM)
    );
END
GO

/* ---------- Step 5: removed 2026-12-21 11:30 ---------- */
/* (was: rename MASP001 -> P_PURC. The program code is MASP001 again, see 20_rename_p_purc_to_masp001.sql) */

/* ---------- Step 6: demo setting for MASP001 (採購申請) ---------- */
/* 2026-12-21 11:30 modified: P_PURC -> MASP001 */
IF NOT EXISTS (SELECT * FROM dbo._P_FLOW_DOC WHERE IDENT = 'MASP001' AND COMPANY_ID = 'A')
BEGIN
    INSERT INTO dbo._P_FLOW_DOC (IDENT, COMPANY_ID, SEND_CLOSURE, AFTER_CLOSURE, IS_STOP)
    VALUES ('MASP001', 'A', 1, 1, 0);
END

IF NOT EXISTS (SELECT * FROM dbo._P_FLOW_STAFF WHERE IDENT = 'MASP001' AND COMPANY_ID = 'A')
BEGIN
    INSERT INTO dbo._P_FLOW_STAFF (IDENT, COMPANY_ID, ITEM, ROLE_ID, CONDITION_OVER_AMOUNT, IS_STOP)
    VALUES ('MASP001', 'A', 1, 'PUR01', 10000, 0),    -- level 1: 採購-黃淑芬
           ('MASP001', 'A', 2, 'MIS03', 100000, 0);   -- level 2: S
END
GO
