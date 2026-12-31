-- T-3.1, SPEC 8.2: a küldések állapottörténete (BR-52, BR-53).
IF OBJECT_ID(N'dbo.KuldesLogEsemeny', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.KuldesLogEsemeny (
        Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_KuldesLogEsemeny PRIMARY KEY,
        KuldesLogId int NOT NULL CONSTRAINT FK_KuldesLogEsemeny_KuldesLog REFERENCES dbo.KuldesLog (Id),
        Idopont datetime2 NOT NULL,
        RegiStatusz int NULL,
        UjStatusz int NOT NULL,
        Uzenet nvarchar(2000) NULL,
        KuldesFeladatId int NULL CONSTRAINT FK_KuldesLogEsemeny_KuldesFeladat REFERENCES dbo.KuldesFeladat (Id));
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_KuldesLogEsemeny_KuldesLogId' AND object_id = OBJECT_ID(N'dbo.KuldesLogEsemeny'))
    CREATE INDEX IX_KuldesLogEsemeny_KuldesLogId ON dbo.KuldesLogEsemeny (KuldesLogId);
