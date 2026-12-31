-- T-3.1, SPEC 8.2, BR-50c: a DWH hibakód-katalógus törzstáblája; a tartalom a 0008-as (és a későbbi katalógus-) scriptből.
-- A JavasoltTeendo NULL-ozható (a 14.4 csak néhány esetet ír le); a HibaVagyFigyelmeztetes a katalógus H/F oszlopa (SPEC 0.16).
IF OBJECT_ID(N'dbo.DwhHibakod', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DwhHibakod (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_DwhHibakod PRIMARY KEY,
        Program varchar(50) NOT NULL,
        Kod int NULL,
        UzenetMinta nvarchar(500) NOT NULL,
        Jelentes nvarchar(1000) NOT NULL,
        Tipus char(1) NOT NULL CONSTRAINT CK_DwhHibakod_Tipus CHECK (Tipus IN ('T', 'F')),
        HibaVagyFigyelmeztetes char(1) NULL CONSTRAINT CK_DwhHibakod_HibaVagyFigyelmeztetes CHECK (HibaVagyFigyelmeztetes IN ('H', 'F')),
        UjrakezdesiPont varchar(30) NULL CONSTRAINT CK_DwhHibakod_UjrakezdesiPont CHECK (UjrakezdesiPont IN (
            'Levalogatas', 'Kiontes', 'NaploElallitas', 'Tomorites')),
        JavasoltTeendo nvarchar(1000) NULL);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DwhHibakod_Kod' AND object_id = OBJECT_ID(N'dbo.DwhHibakod'))
    CREATE INDEX IX_DwhHibakod_Kod ON dbo.DwhHibakod (Kod);
