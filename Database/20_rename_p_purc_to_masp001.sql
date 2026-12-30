/* ============================================================
   coreERP - program code of 採購申請: P_PURC -> MASP001        2026-12-21 11:30 added
   Safe to run many times (nothing happens when P_PURC is not found).

   Changes FORM_ID / IDENT in:
     SYS_PROGRAM, SYS_PROGRAM_D (rights),
     _P_FLOW_DOC, _P_FLOW_STAFF (flow setting),
     F_FLOW_DOC, F_FLOW_OPINION (documents already sent)
   P_PURC_HEAD / P_PURC_ITEM (table names) are not changed.
   All in one transaction: all changed, or nothing changed.
   ============================================================ */
USE JSERP;
GO

SET XACT_ABORT ON;   -- any error -> roll back everything

IF EXISTS (SELECT 1 FROM dbo.SYS_PROGRAM WHERE FORM_ID = 'P_PURC')
   AND NOT EXISTS (SELECT 1 FROM dbo.SYS_PROGRAM WHERE FORM_ID = 'MASP001')
BEGIN
    BEGIN TRAN;

    /* TR_SYS_PROGRAM only runs on INSERT / DELETE, so SYS_PROGRAM_D is updated here too */
    UPDATE dbo.SYS_PROGRAM    SET FORM_ID = 'MASP001' WHERE FORM_ID = 'P_PURC';
    UPDATE dbo.SYS_PROGRAM_D  SET FORM_ID = 'MASP001' WHERE FORM_ID = 'P_PURC';
    UPDATE dbo._P_FLOW_DOC    SET IDENT   = 'MASP001' WHERE IDENT   = 'P_PURC';
    UPDATE dbo._P_FLOW_STAFF  SET IDENT   = 'MASP001' WHERE IDENT   = 'P_PURC';
    UPDATE dbo.F_FLOW_DOC     SET IDENT   = 'MASP001' WHERE IDENT   = 'P_PURC';
    UPDATE dbo.F_FLOW_OPINION SET IDENT   = 'MASP001' WHERE IDENT   = 'P_PURC';

    COMMIT;
    PRINT N'已將 P_PURC 改為 MASP001。';
END
ELSE
BEGIN
    PRINT N'沒有 P_PURC (或 MASP001 已存在)，不需要修改。';
END
GO

/* ---------- Check: every count of P_PURC must be 0 ---------- */
SELECT 'SYS_PROGRAM' AS TBL,
       (SELECT COUNT(*) FROM dbo.SYS_PROGRAM    WHERE FORM_ID = 'P_PURC')  AS P_PURC,
       (SELECT COUNT(*) FROM dbo.SYS_PROGRAM    WHERE FORM_ID = 'MASP001') AS MASP001
UNION ALL SELECT 'SYS_PROGRAM_D',
       (SELECT COUNT(*) FROM dbo.SYS_PROGRAM_D  WHERE FORM_ID = 'P_PURC'),
       (SELECT COUNT(*) FROM dbo.SYS_PROGRAM_D  WHERE FORM_ID = 'MASP001')
UNION ALL SELECT '_P_FLOW_DOC',
       (SELECT COUNT(*) FROM dbo._P_FLOW_DOC    WHERE IDENT = 'P_PURC'),
       (SELECT COUNT(*) FROM dbo._P_FLOW_DOC    WHERE IDENT = 'MASP001')
UNION ALL SELECT '_P_FLOW_STAFF',
       (SELECT COUNT(*) FROM dbo._P_FLOW_STAFF  WHERE IDENT = 'P_PURC'),
       (SELECT COUNT(*) FROM dbo._P_FLOW_STAFF  WHERE IDENT = 'MASP001')
UNION ALL SELECT 'F_FLOW_DOC',
       (SELECT COUNT(*) FROM dbo.F_FLOW_DOC     WHERE IDENT = 'P_PURC'),
       (SELECT COUNT(*) FROM dbo.F_FLOW_DOC     WHERE IDENT = 'MASP001')
UNION ALL SELECT 'F_FLOW_OPINION',
       (SELECT COUNT(*) FROM dbo.F_FLOW_OPINION WHERE IDENT = 'P_PURC'),
       (SELECT COUNT(*) FROM dbo.F_FLOW_OPINION WHERE IDENT = 'MASP001');
GO
