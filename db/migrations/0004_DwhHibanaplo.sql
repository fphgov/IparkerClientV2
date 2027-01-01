-- T-3.1, SPEC 8.2: a DWH hibanaplója nyersen (GetDocumentErrorLog, BR-62).
IF OBJECT_ID(N'dbo.DwhHibanaplo', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DwhHibanaplo (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_DwhHibanaplo PRIMARY KEY,
        KuldesLogId int NOT NULL CONSTRAINT FK_DwhHibanaplo_KuldesLog REFERENCES dbo.KuldesLog (Id),
        Fajlnev nvarchar(256) NOT NULL,
        Tartalom nvarchar(max) NOT NULL,
        Letoltve datetime2 NOT NULL);
END;
