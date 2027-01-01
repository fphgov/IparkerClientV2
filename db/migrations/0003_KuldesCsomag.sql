-- T-3.1, SPEC 8.2, D-11: az elküldött és a dry-run csomagok; a megőrzés szerinti takarítás a Letrehozva alapján (NY-14).
IF OBJECT_ID(N'dbo.KuldesCsomag', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.KuldesCsomag (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_KuldesCsomag PRIMARY KEY,
        KuldesLogId int NULL CONSTRAINT FK_KuldesCsomag_KuldesLog REFERENCES dbo.KuldesLog (Id),
        KuldesFeladatId int NOT NULL CONSTRAINT FK_KuldesCsomag_KuldesFeladat REFERENCES dbo.KuldesFeladat (Id),
        Fajlnev varchar(256) NOT NULL,
        Tartalom varbinary(max) NOT NULL,
        Meret int NOT NULL,
        Letrehozva datetime2 NOT NULL);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_KuldesCsomag_Letrehozva' AND object_id = OBJECT_ID(N'dbo.KuldesCsomag'))
    CREATE INDEX IX_KuldesCsomag_Letrehozva ON dbo.KuldesCsomag (Letrehozva);
