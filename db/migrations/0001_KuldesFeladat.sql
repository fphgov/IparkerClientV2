-- T-3.1, SPEC 8.2: a worker feladatsora és auditnaplója. A webes modul beszúr és Varakozik -> Visszavonva módosít (8.3).
-- A CHECK kényszerek a 8.2 szerződésének értékei (Tipus, Forras, Allapot); új érték csak új migrációval.
IF OBJECT_ID(N'dbo.KuldesFeladat', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.KuldesFeladat (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_KuldesFeladat PRIMARY KEY,
        Tipus varchar(40) NOT NULL CONSTRAINT CK_KuldesFeladat_Tipus CHECK (Tipus IN (
            'NapiKuldes', 'StatuszLekerdezes', 'PotloKuldes', 'DryRun', 'Ujrakuldes', 'LancUjrainditas',
            'KuldesLezarasa', 'Kapcsolatteszt', 'TeljesTablaKuldes', 'LancIgazitas')),
        AdatkorId int NULL CONSTRAINT FK_KuldesFeladat_AdatkorTipus REFERENCES dbo.AdatkorTipus (Id),
        Parameterek nvarchar(max) NULL,
        Indoklas nvarchar(1000) NULL,
        Forras varchar(20) NOT NULL CONSTRAINT CK_KuldesFeladat_Forras CHECK (Forras IN ('Utemezett', 'Kezi')),
        Allapot varchar(20) NOT NULL CONSTRAINT CK_KuldesFeladat_Allapot CHECK (Allapot IN (
            'Varakozik', 'Fut', 'Kesz', 'Hibas', 'Visszavonva')),
        KeroFelhasznalo nvarchar(256) NULL,
        KeresIdopontja datetime2 NOT NULL,
        KezdesIdopontja datetime2 NULL,
        BefejezesIdopontja datetime2 NULL,
        EredmenyUzenet nvarchar(max) NULL,
        KuldesLogId int NULL CONSTRAINT FK_KuldesFeladat_KuldesLog REFERENCES dbo.KuldesLog (Id),
        WorkerPeldany nvarchar(100) NULL);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_KuldesFeladat_Allapot_KeresIdopontja' AND object_id = OBJECT_ID(N'dbo.KuldesFeladat'))
    CREATE INDEX IX_KuldesFeladat_Allapot_KeresIdopontja ON dbo.KuldesFeladat (Allapot, KeresIdopontja);
