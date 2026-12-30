/* ============================================================
   jsERP - DEV menu + super user admin                      2026-11-30 11:00 added
   Safe to run many times.  Run 04_sp_menu.sql first (SP_MENU gets @IS_SUPER).

   1. Backup SYS_PROGRAM / SYS_PROGRAM_D (only the first time)
   2. Super user: USERS.USERID = 'jserp' (no role needed; appsettings.json "SuperUsers")   2026-11-30 12:10 modified
   3. New master menu DEV 系統開發 (sort S02, after MIS 系統管理 S01)
   4. Move 系統程式資料維護 MISP005 -> DEVP001 under DEV
   5. DEV + DEVP001: no right for every role group (only the super user can use them)
      (TR_SYS_PROGRAM gives all rights = 1 to every group on INSERT, so we clear them here)
   6. MIS 系統管理: only role group MIS can see it (IS_VIEW = 0 for other groups)
   ============================================================ */
USE JSERP;
GO

/* Step 1: backup (only the first time) */
IF OBJECT_ID('dbo.SYS_PROGRAM_BAK20261130') IS NULL
    SELECT * INTO dbo.SYS_PROGRAM_BAK20261130 FROM dbo.SYS_PROGRAM

IF OBJECT_ID('dbo.SYS_PROGRAM_D_BAK20261130') IS NULL
    SELECT * INTO dbo.SYS_PROGRAM_D_BAK20261130 FROM dbo.SYS_PROGRAM_D
GO

/* Step 2: super user jserp (first password = jserp)
   2026-11-30 12:10 modified: super user id admin / jadmin -> jserp (all lower case)
   2026-11-30 12:00 modified: password admin -> jserp (Chrome: "admin" is a leaked password) */
IF NOT EXISTS (SELECT 1 FROM dbo.USERS WHERE USERID = 'jserp')
BEGIN
    -- 2026-11-30 12:10 modified: rename old admin / jadmin to jserp
    UPDATE dbo.USERS SET USERID = 'jserp' WHERE USERID IN ('admin', 'jadmin')
END

IF NOT EXISTS (SELECT 1 FROM dbo.USERS WHERE USERID = 'jserp')
BEGIN
    INSERT INTO dbo.USERS (USERID, USERNAME, PWD2, IS_ACTIVE, DESCRIPTION)
    VALUES ('jserp', N'系統管理員', 'jserp', 1, N'super user (appsettings.json SuperUsers)')   -- 2026-11-30 12:10 modified: jserp
END
GO

/* Step 3: master menu DEV (TR_SYS_PROGRAM adds the SYS_PROGRAM_D rows) */
IF NOT EXISTS (SELECT 1 FROM dbo.SYS_PROGRAM WHERE FORM_ID = 'DEV')
BEGIN
    INSERT INTO dbo.SYS_PROGRAM
        (FORM_ID, FORM_CAPTION, PARENT_ID, SORT_NO, CONTROLLER_NAME, ACTION_NAME, ROUTE_NAME, IS_ENABLED, REMARK)
    VALUES
        ('DEV', N'系統開發', '', 'S02', NULL, NULL, NULL, 1, N'super user only')
END
GO

/* Step 4: MISP005 -> DEVP001 (UPDATE does not fire TR_SYS_PROGRAM, so also update SYS_PROGRAM_D) */
IF EXISTS (SELECT 1 FROM dbo.SYS_PROGRAM WHERE FORM_ID = 'MISP005')
   AND NOT EXISTS (SELECT 1 FROM dbo.SYS_PROGRAM WHERE FORM_ID = 'DEVP001')
BEGIN
    UPDATE dbo.SYS_PROGRAM
    SET FORM_ID = 'DEVP001', PARENT_ID = 'DEV', SORT_NO = '01'
    WHERE FORM_ID = 'MISP005'

    UPDATE dbo.SYS_PROGRAM_D
    SET FORM_ID = 'DEVP001'
    WHERE FORM_ID = 'MISP005'
END
GO

/* Step 5: DEV menu -> no right for every role group */
UPDATE dbo.SYS_PROGRAM_D
SET IS_VIEW = 0, IS_ADD = 0, IS_EDIT = 0, IS_DELETE = 0, IS_PRINT = 0, IS_SIGN = 0
WHERE FORM_ID IN ('DEV', 'DEVP001')
GO

/* Step 6: MIS menu -> only role group MIS can see it */
UPDATE D
SET D.IS_VIEW = 0, D.IS_ADD = 0, D.IS_EDIT = 0, D.IS_DELETE = 0, D.IS_PRINT = 0, D.IS_SIGN = 0
FROM dbo.SYS_PROGRAM_D D
JOIN dbo.SYS_PROGRAM P ON P.FORM_ID = D.FORM_ID
WHERE (P.FORM_ID = 'MIS' OR P.PARENT_ID = 'MIS')
  AND D.ROLEGROUP_ID <> 'MIS'
GO

/* Check */
SELECT FORM_ID, FORM_CAPTION, PARENT_ID, SORT_NO, CONTROLLER_NAME
FROM dbo.SYS_PROGRAM
WHERE FORM_ID IN ('DEV', 'MIS') OR PARENT_ID IN ('DEV', 'MIS')
ORDER BY ISNULL(NULLIF(PARENT_ID, ''), FORM_ID), SORT_NO

SELECT ROLEGROUP_ID, FORM_ID, IS_VIEW
FROM dbo.SYS_PROGRAM_D
WHERE FORM_ID IN ('DEV', 'DEVP001', 'MIS') AND IS_VIEW = 1
ORDER BY FORM_ID, ROLEGROUP_ID
GO

/*
-- Undo (back to the backup):
-- DELETE FROM dbo.SYS_PROGRAM;   INSERT INTO dbo.SYS_PROGRAM ... FROM dbo.SYS_PROGRAM_BAK20261130
-- (ROW_ID is IDENTITY, use SET IDENTITY_INSERT if needed)
*/
