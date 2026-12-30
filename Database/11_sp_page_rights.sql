/* ============================================================
   jsERP - SP_PAGE_RIGHTS : rights of the login user on one program   2026-12-01 09:01 added
   Safe to run many times.
   Used by Services/RightsService.cs (GetRights)

   Steps (same idea as SP_MENU, use #TABLE step by step):
     1. Program must exist and IS_ENABLED = 1, else all rights = 0
     2. #TB1 : ROLE_ID of the user        (SYS_ROLES)
     3. #TB2 : ROLEGROUP_ID of the roles  (SYS_ROLEGROUPS_D)   e.g. JOSH -> MIS, STK
     4. Return rights of SYS_PROGRAM_D (this FORM_ID + groups in #TB2)
        A user may be in many role groups: if one group has the right -> 1 (MAX)

   Note: super user is checked in C# (RightsService.IsSuperUser), not here.
   ============================================================ */
USE JSERP;
GO

CREATE OR ALTER PROCEDURE dbo.SP_PAGE_RIGHTS
(
    @USER_ID varchar(20),
    @FORM_ID varchar(30)
)
AS
BEGIN
    SET NOCOUNT ON;

    /* #TB1: roles of the user */
    CREATE TABLE #TB1
    (
        N_SEQ   INT IDENTITY(1,1),
        ROLE_ID VARCHAR(12) NULL
    )

    /* #TB2: role groups of the roles (one row per group) */
    CREATE TABLE #TB2
    (
        N_SEQ        INT IDENTITY(1,1),
        ROLEGROUP_ID VARCHAR(12) NULL
    )

    /* Step 1: program not found or disabled -> no rights */
    IF NOT EXISTS (SELECT 1 FROM SYS_PROGRAM WHERE FORM_ID = @FORM_ID AND IS_ENABLED = 1)
    BEGIN
        SELECT CAST(0 AS bit) AS CanView,
               CAST(0 AS bit) AS CanAdd,
               CAST(0 AS bit) AS CanEdit,
               CAST(0 AS bit) AS CanDelete,
               CAST(0 AS bit) AS CanPrint,
               CAST(0 AS bit) AS CanSign
        RETURN
    END

    /* Step 2: #TB1 <- SYS_ROLES  (JOSH -> MIS00, STK02 ...) */
    INSERT INTO #TB1 (ROLE_ID)
    SELECT DISTINCT ROLE_ID
    FROM SYS_ROLES
    WHERE USER_ID = @USER_ID

    /* Step 3: #TB2 <- SYS_ROLEGROUPS_D  (MIS00 -> MIS, STK02 -> STK) */
    INSERT INTO #TB2 (ROLEGROUP_ID)
    SELECT DISTINCT ROLEGROUP_ID
    FROM SYS_ROLEGROUPS_D
    WHERE ROLE_ID IN (SELECT ROLE_ID FROM #TB1)

    /* Step 4: return the rights
       How to read one column, from inside to outside:
         CAST(IS_VIEW AS int) : bit -> int (MAX can not use bit)
         MAX(...)             : 1 when any role group has the right
         ISNULL(..., 0)       : no row found -> 0
         CAST(... AS bit)     : int -> bit, so Dapper gives true / false */
    SELECT CAST(ISNULL(MAX(CAST(IS_VIEW   AS int)), 0) AS bit) AS CanView,
           CAST(ISNULL(MAX(CAST(IS_ADD    AS int)), 0) AS bit) AS CanAdd,
           CAST(ISNULL(MAX(CAST(IS_EDIT   AS int)), 0) AS bit) AS CanEdit,
           CAST(ISNULL(MAX(CAST(IS_DELETE AS int)), 0) AS bit) AS CanDelete,
           CAST(ISNULL(MAX(CAST(IS_PRINT  AS int)), 0) AS bit) AS CanPrint,
           CAST(ISNULL(MAX(CAST(IS_SIGN   AS int)), 0) AS bit) AS CanSign
    FROM SYS_PROGRAM_D
    WHERE FORM_ID = @FORM_ID
      AND ROLEGROUP_ID IN (SELECT ROLEGROUP_ID FROM #TB2)
END
GO

/*

EXEC SP_PAGE_RIGHTS 'JOSH', 'BASP001'

*/
