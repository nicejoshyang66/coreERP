/* ============================================================
   coreERP - local JSERP -> Azure JSERP (SqlPackage)          2026-12-18 17:30 added
   Run this script ONLY on the local SQL Server (127.0.0.1). Safe to run many times.

   How to use (SSMS, local server):
       EXEC DBTOOLS.dbo.SP_SYNC_TO_AZURE;

   What it does:
     1. Export : local JSERP -> C:\Tools\backup\JSERP_sync.bacpac (tables, views, procedures,
                 functions, triggers + all data)
     2. Import : bacpac -> Azure new database JSERP_NEW (Basic, 2 GB, same as the old one)
     3. Swap   : Azure JSERP -> JSERP_OLD (backup), JSERP_NEW -> JSERP
                 (the old JSERP_OLD is dropped first)
     If step 1 or 2 fails, the Azure JSERP is not touched.

   Needs (set up once, 2026-12-18):
     - SqlPackage in C:\Tools\sqlpackage (NT Service\MSSQLSERVER can read / run it)
     - C:\Tools\backup (NT Service\MSSQLSERVER can write)
     - xp_cmdshell on (step 1 below)
     - The Azure firewall allows this computer's IP

   NOTE: Azure data is replaced by local data (the old data stays in JSERP_OLD).
   NOTE: the passwords are in this procedure. The procedure is in DBTOOLS (local only),
         so it is never copied to Azure.
   ============================================================ */
USE master;
GO

/* ---------- Step 1: xp_cmdshell on (SQL Server can run sqlpackage / sqlcmd) ---------- */
EXEC sp_configure 'show advanced options', 1;
RECONFIGURE;
EXEC sp_configure 'xp_cmdshell', 1;
RECONFIGURE;
GO

/* ---------- Step 2: tool database (not JSERP, so this procedure is not synced) ---------- */
IF DB_ID('DBTOOLS') IS NULL
BEGIN
    CREATE DATABASE DBTOOLS;
END
GO

USE DBTOOLS;
GO

/* ---------- Step 3: run one command line, show its output, return 0 = OK ---------- */
CREATE OR ALTER PROCEDURE dbo.SP_RUN_CMD
    @Step NVARCHAR(100),     -- shown in the messages, e.g. 1. Export
    @Cmd  NVARCHAR(4000),    -- the command line
    @Show NVARCHAR(4000)     -- the command line without passwords (shown in the messages)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @rc INT, @line NVARCHAR(4000), @msg NVARCHAR(4000);
    DECLARE @output TABLE (N INT IDENTITY(1,1), LINE NVARCHAR(4000));

    SET @msg = N'---- ' + @Step + N' ----';
    RAISERROR(@msg, 0, 1) WITH NOWAIT;      -- WITH NOWAIT = show the message at once
    RAISERROR(@Show, 0, 1) WITH NOWAIT;

    -- cmd.exe removes the first and last quote when the line starts with a quote,
    -- so the whole line is put in one more pair of quotes
    SET @Cmd = N'"' + @Cmd + N'"';

    INSERT INTO @output (LINE)
    EXEC @rc = master.dbo.xp_cmdshell @Cmd;

    -- show the output lines (skip empty lines)
    DECLARE output_cursor CURSOR LOCAL FAST_FORWARD FOR
        SELECT LINE FROM @output WHERE LINE IS NOT NULL AND LTRIM(LINE) <> '' ORDER BY N;
    OPEN output_cursor;
    FETCH NEXT FROM output_cursor INTO @line;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @line = REPLACE(@line, N'%', N'%%');   -- % has a special meaning in RAISERROR
        RAISERROR(@line, 0, 1) WITH NOWAIT;
        FETCH NEXT FROM output_cursor INTO @line;
    END
    CLOSE output_cursor;
    DEALLOCATE output_cursor;

    RETURN @rc;   -- 0 = OK
END
GO

/* ---------- Step 4: the sync procedure ---------- */
CREATE OR ALTER PROCEDURE dbo.SP_SYNC_TO_AZURE
    @TargetDb SYSNAME = 'JSERP'   -- Azure database name (another name = test, the real JSERP is not touched)
AS
BEGIN
    SET NOCOUNT ON;

    /* ===== settings ===== */
    DECLARE @SqlPackage    NVARCHAR(300) = N'C:\Tools\sqlpackage\sqlpackage.exe';
    DECLARE @SqlCmd        NVARCHAR(300) = N'C:\Program Files\Microsoft SQL Server\Client SDK\ODBC\170\Tools\Binn\SQLCMD.EXE';
    DECLARE @Bacpac        NVARCHAR(300) = N'C:\Tools\backup\JSERP_sync.bacpac';

    DECLARE @LocalDb       SYSNAME       = N'JSERP';
    DECLARE @LocalUser     NVARCHAR(100) = N'sa';
    DECLARE @LocalPwd      NVARCHAR(100) = N'1';

    DECLARE @AzureServer   NVARCHAR(200) = N'joshsrv.database.windows.net';
    DECLARE @AzureUser     NVARCHAR(100) = N'josh';
    DECLARE @AzurePwd      NVARCHAR(100) = N'J@sh3323';

    DECLARE @NewDb SYSNAME = @TargetDb + N'_NEW';   -- import into this one first
    DECLARE @OldDb SYSNAME = @TargetDb + N'_OLD';   -- the old data is kept here

    DECLARE @cmd NVARCHAR(4000), @show NVARCHAR(4000), @rc INT, @msg NVARCHAR(4000);
    DECLARE @startTime DATETIME = GETDATE();

    -- the start of every sqlcmd line to Azure master (-b = exit code 1 when SQL fails)
    DECLARE @azureMaster NVARCHAR(1000) = N'"' + @SqlCmd + N'" -S ' + @AzureServer + N' -d master -U ' + @AzureUser
                                        + N' -P "' + @AzurePwd + N'" -b -Q ';
    DECLARE @azureMasterShow NVARCHAR(1000) = N'sqlcmd -S ' + @AzureServer + N' -d master -U ' + @AzureUser + N' -P *** -b -Q ';

    SET @msg = N'==== 同步開始：本機 ' + @LocalDb + N' -> Azure ' + @TargetDb + N'  ' + CONVERT(VARCHAR(19), @startTime, 120) + N' ====';
    RAISERROR(@msg, 0, 1) WITH NOWAIT;

    /* ===== 1. Export local JSERP -> bacpac ===== */
    SET @cmd = N'"' + @SqlPackage + N'" /Action:Export /Quiet:True'
             + N' /SourceConnectionString:"Server=127.0.0.1;Database=' + @LocalDb + N';User ID=' + @LocalUser
             + N';Password=' + @LocalPwd + N';TrustServerCertificate=True"'
             + N' /TargetFile:"' + @Bacpac + N'"';
    SET @show = N'sqlpackage /Action:Export  ' + @LocalDb + N' -> ' + @Bacpac;
    EXEC @rc = dbo.SP_RUN_CMD N'1. Export 本機資料庫', @cmd, @show;
    IF @rc <> 0
    BEGIN
        RAISERROR(N'步驟 1 Export 失敗，Azure 沒有任何變更。', 16, 1);
        RETURN;
    END

    /* ===== 2. drop the old _NEW (left by a failed run) ===== */
    -- 2026-12-18 18:10 modified: DB_ID() returns NULL for user databases in Azure master, use sys.databases
    SET @cmd = @azureMaster + N'"IF EXISTS (SELECT 1 FROM sys.databases WHERE name = ''' + @NewDb + N''') EXEC(''DROP DATABASE [' + @NewDb + N']'')"';
    SET @show = @azureMasterShow + N'DROP DATABASE ' + @NewDb + N' (if it exists)';
    EXEC @rc = dbo.SP_RUN_CMD N'2. 清除 Azure 上次留下的暫存資料庫', @cmd, @show;
    IF @rc <> 0
    BEGIN
        RAISERROR(N'步驟 2 失敗 (無法連到 Azure? 請檢查防火牆)，Azure 沒有任何變更。', 16, 1);
        RETURN;
    END

    /* ===== 3. Import bacpac -> Azure _NEW (Basic, 2 GB) ===== */
    SET @cmd = N'"' + @SqlPackage + N'" /Action:Import /Quiet:True'
             + N' /SourceFile:"' + @Bacpac + N'"'
             + N' /TargetConnectionString:"Server=tcp:' + @AzureServer + N',1433;Initial Catalog=' + @NewDb
             + N';User ID=' + @AzureUser + N';Password=' + @AzurePwd + N';Encrypt=True;TrustServerCertificate=False"'
             + N' /p:DatabaseEdition=Basic /p:DatabaseServiceObjective=Basic /p:DatabaseMaximumSize=2';
    SET @show = N'sqlpackage /Action:Import  ' + @Bacpac + N' -> Azure ' + @NewDb + N' (Basic, 2 GB)';
    EXEC @rc = dbo.SP_RUN_CMD N'3. Import 到 Azure (需要幾分鐘)', @cmd, @show;
    IF @rc <> 0
    BEGIN
        RAISERROR(N'步驟 3 Import 失敗，Azure 上的資料庫沒有被替換。', 16, 1);
        RETURN;
    END

    /* ===== 4. swap: _OLD dropped, target -> _OLD, _NEW -> target ===== */
    SET @cmd = @azureMaster + N'"IF EXISTS (SELECT 1 FROM sys.databases WHERE name = ''' + @OldDb + N''') EXEC(''DROP DATABASE [' + @OldDb + N']'')"';   -- 2026-12-18 18:10 modified
    SET @show = @azureMasterShow + N'DROP DATABASE ' + @OldDb + N' (if it exists)';
    EXEC @rc = dbo.SP_RUN_CMD N'4-1. 刪除上一次的備份', @cmd, @show;
    IF @rc <> 0
    BEGIN
        RAISERROR(N'步驟 4-1 失敗，網站仍使用原本的資料庫；新資料在 Azure 的暫存資料庫。', 16, 1);
        RETURN;
    END

    -- 2026-12-18 17:50 modified: right after the import Azure may still be busy with the new database,
    -- so a rename can fail for a short time: try again every 10 seconds, at most 6 times
    DECLARE @try INT;

    SET @cmd = @azureMaster + N'"IF EXISTS (SELECT 1 FROM sys.databases WHERE name = ''' + @TargetDb + N''') EXEC(''ALTER DATABASE [' + @TargetDb   -- 2026-12-18 18:10 modified
             + N'] MODIFY NAME = [' + @OldDb + N']'')"';
    SET @show = @azureMasterShow + N'ALTER DATABASE ' + @TargetDb + N' MODIFY NAME = ' + @OldDb;
    SET @try = 1;
    EXEC @rc = dbo.SP_RUN_CMD N'4-2. 目前的資料庫改名為備份', @cmd, @show;
    WHILE @rc <> 0 AND @try < 6
    BEGIN
        RAISERROR(N'   Azure 忙碌中，10 秒後重試...', 0, 1) WITH NOWAIT;
        WAITFOR DELAY '00:00:10';
        SET @try = @try + 1;
        EXEC @rc = dbo.SP_RUN_CMD N'4-2. 目前的資料庫改名為備份 (重試)', @cmd, @show;
    END
    IF @rc <> 0
    BEGIN
        RAISERROR(N'步驟 4-2 失敗 (資料庫使用中?)，網站仍使用原本的資料庫，請稍後再執行一次。', 16, 1);
        RETURN;
    END

    SET @cmd = @azureMaster + N'"ALTER DATABASE [' + @NewDb + N'] MODIFY NAME = [' + @TargetDb + N']"';
    SET @show = @azureMasterShow + N'ALTER DATABASE ' + @NewDb + N' MODIFY NAME = ' + @TargetDb;
    SET @try = 1;   -- 2026-12-18 17:50 added: retry, same as 4-2
    EXEC @rc = dbo.SP_RUN_CMD N'4-3. 新資料庫改名為正式名稱', @cmd, @show;
    WHILE @rc <> 0 AND @try < 6
    BEGIN
        RAISERROR(N'   Azure 忙碌中，10 秒後重試...', 0, 1) WITH NOWAIT;
        WAITFOR DELAY '00:00:10';
        SET @try = @try + 1;
        EXEC @rc = dbo.SP_RUN_CMD N'4-3. 新資料庫改名為正式名稱 (重試)', @cmd, @show;
    END
    IF @rc <> 0
    BEGIN
        -- put the old one back, so the web site still works
        SET @cmd = @azureMaster + N'"IF EXISTS (SELECT 1 FROM sys.databases WHERE name = ''' + @OldDb + N''') EXEC(''ALTER DATABASE [' + @OldDb   -- 2026-12-18 18:10 modified
                 + N'] MODIFY NAME = [' + @TargetDb + N']'')"';
        SET @show = @azureMasterShow + N'ALTER DATABASE ' + @OldDb + N' MODIFY NAME = ' + @TargetDb;
        EXEC dbo.SP_RUN_CMD N'4-4. 失敗，把原本的資料庫改回來', @cmd, @show;
        RAISERROR(N'步驟 4-3 失敗，已嘗試把原本的資料庫改回正式名稱，請檢查 Azure。', 16, 1);
        RETURN;
    END

    SET @msg = N'==== 同步完成！共 ' + CAST(DATEDIFF(SECOND, @startTime, GETDATE()) AS NVARCHAR(10))
             + N' 秒。Azure 舊資料保留在 ' + @OldDb + N' (下次同步時刪除) ====';
    RAISERROR(@msg, 0, 1) WITH NOWAIT;
END
GO
