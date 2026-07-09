-- ==========================================
-- Triggers to Prevent Duplicate Entries
-- Tables: RemoteSend, RemoteSend_Meta, RemoteSendTemplate
-- Duplicate Window: 10 minutes
-- URL Normalization: Strips dynamic links starting with http:// or https:// for comparison
-- ==========================================

-- 1. Trigger for RemoteSend
IF OBJECT_ID('trg_RemoteSend_DuplicateCheck', 'TR') IS NOT NULL
    DROP TRIGGER trg_RemoteSend_DuplicateCheck;
GO

CREATE TRIGGER trg_RemoteSend_DuplicateCheck
ON RemoteSend
INSTEAD OF INSERT
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO RemoteSend (
        Cell, Msg, EMS, SendBy, ConversationID, Type, FileName, Base64, fn, SendAsSMS, Pc, Quoted, WhatsAppID, MessageSend, PreWhatsAppID, DateCreated, [Key]
    )
    SELECT 
        i.Cell, i.Msg, ISNULL(i.EMS, 0), i.SendBy, i.ConversationID, i.Type, i.FileName, i.Base64, i.fn, i.SendAsSMS, i.Pc, i.Quoted, i.WhatsAppID, i.MessageSend, i.PreWhatsAppID, ISNULL(i.DateCreated, GETDATE()), i.[Key]
    FROM inserted i
    WHERE NOT EXISTS (
        SELECT 1
        FROM RemoteSend r
        WHERE r.Cell = i.Cell
          AND r.DateCreated >= DATEADD(minute, -10, GETDATE())
          AND ISNULL(
                CASE 
                    WHEN CHARINDEX('http://', r.Msg) > 0 THEN SUBSTRING(r.Msg, 1, CHARINDEX('http://', r.Msg) - 1)
                    WHEN CHARINDEX('https://', r.Msg) > 0 THEN SUBSTRING(r.Msg, 1, CHARINDEX('https://', r.Msg) - 1)
                    ELSE r.Msg
                END, ''
              ) = 
              ISNULL(
                CASE 
                    WHEN CHARINDEX('http://', i.Msg) > 0 THEN SUBSTRING(i.Msg, 1, CHARINDEX('http://', i.Msg) - 1)
                    WHEN CHARINDEX('https://', i.Msg) > 0 THEN SUBSTRING(i.Msg, 1, CHARINDEX('https://', i.Msg) - 1)
                    ELSE i.Msg
                END, ''
              )
    );
END;
GO

-- 2. Trigger for RemoteSend_Meta
IF OBJECT_ID('trg_RemoteSend_Meta_DuplicateCheck', 'TR') IS NOT NULL
    DROP TRIGGER trg_RemoteSend_Meta_DuplicateCheck;
GO

CREATE TRIGGER trg_RemoteSend_Meta_DuplicateCheck
ON RemoteSend_Meta
INSTEAD OF INSERT
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO RemoteSend_Meta (
        Cell, Msg, EMS, SendBy, ConversationID, Type, FileName, Base64, fn, Outgoing, Quoted, WhatsAppID, MessageSend, Send, MessageID, DateCreated, Error, Success, MetaId
    )
    SELECT 
        i.Cell, i.Msg, ISNULL(i.EMS, 0), i.SendBy, i.ConversationID, i.Type, i.FileName, i.Base64, i.fn, i.Outgoing, i.Quoted, i.WhatsAppID, i.MessageSend, i.Send, i.MessageID, ISNULL(i.DateCreated, GETDATE()), i.Error, i.Success, i.MetaId
    FROM inserted i
    WHERE NOT EXISTS (
        SELECT 1
        FROM RemoteSend_Meta r
        WHERE r.Cell = i.Cell
          AND r.DateCreated >= DATEADD(minute, -10, GETDATE())
          AND ISNULL(
                CASE 
                    WHEN CHARINDEX('http://', r.Msg) > 0 THEN SUBSTRING(r.Msg, 1, CHARINDEX('http://', r.Msg) - 1)
                    WHEN CHARINDEX('https://', r.Msg) > 0 THEN SUBSTRING(r.Msg, 1, CHARINDEX('https://', r.Msg) - 1)
                    ELSE r.Msg
                END, ''
              ) = 
              ISNULL(
                CASE 
                    WHEN CHARINDEX('http://', i.Msg) > 0 THEN SUBSTRING(i.Msg, 1, CHARINDEX('http://', i.Msg) - 1)
                    WHEN CHARINDEX('https://', i.Msg) > 0 THEN SUBSTRING(i.Msg, 1, CHARINDEX('https://', i.Msg) - 1)
                    ELSE i.Msg
                END, ''
              )
    );
END;
GO

-- 3. Trigger for RemoteSendTemplate
IF OBJECT_ID('trg_RemoteSendTemplate_DuplicateCheck', 'TR') IS NOT NULL
    DROP TRIGGER trg_RemoteSendTemplate_DuplicateCheck;
GO

CREATE TRIGGER trg_RemoteSendTemplate_DuplicateCheck
ON RemoteSendTemplate
INSTEAD OF INSERT
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO RemoteSendTemplate (
        ToNumber, Template, Type, ParameterJson, HeaderJson, FileURL, FileName, Send, SendBy, Msg, Error, Success, MetaID, BatchID, ButtonLink, RetryCount, FileName2, ButtonLink2
    )
    SELECT 
        i.ToNumber, i.Template, i.Type, i.ParameterJson, i.HeaderJson, i.FileURL, i.FileName, i.Send, i.SendBy, i.Msg, i.Error, i.Success, i.MetaID, i.BatchID, i.ButtonLink, ISNULL(i.RetryCount, 0), i.FileName2, i.ButtonLink2
    FROM inserted i
    WHERE NOT EXISTS (
        SELECT 1
        FROM RemoteSendTemplate t
        WHERE t.ToNumber = i.ToNumber
          AND (t.Send IS NULL OR t.Send >= DATEADD(minute, -10, GETDATE()))
          AND ISNULL(t.Template, '') = ISNULL(i.Template, '')
    );
END;
GO
