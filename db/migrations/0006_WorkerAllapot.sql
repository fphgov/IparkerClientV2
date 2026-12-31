-- T-3.1, SPEC 8.2: a worker szívverése (FR-34, BR-65d). Az UtolsoKapcsolatteszt az első kapcsolatteszt előtt NULL (SPEC 0.16).
IF OBJECT_ID(N'dbo.WorkerAllapot', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WorkerAllapot (
        Peldany nvarchar(100) NOT NULL CONSTRAINT PK_WorkerAllapot PRIMARY KEY,
        Kornyezet varchar(10) NOT NULL,
        Verzio varchar(50) NOT NULL,
        Indulas datetime2 NOT NULL,
        UtolsoSzivveres datetime2 NOT NULL,
        KovetkezoNapiFutas datetime2 NOT NULL,
        TokenLejarat datetime2 NOT NULL,
        GatewayTanusitvanyLejarat datetime2 NULL,
        GatewayTanusitvanyInfo nvarchar(500) NULL,
        UtolsoKapcsolatteszt nvarchar(max) NULL);
END;
