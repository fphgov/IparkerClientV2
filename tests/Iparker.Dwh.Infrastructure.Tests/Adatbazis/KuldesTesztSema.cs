namespace Iparker.Dwh.Infrastructure.Tests.Adatbazis;

/// <summary>
/// A meglévő (8.1) táblák a tesztekhez, a migráció előtti éles állapot szerint: a <c>KuldesLog</c> és az <c>ERRORS</c>
/// az éles séma szerint (oszloptípusok, NULL-ozhatóság, alapértékek, 2026-12-25-i lekérdezés), a <c>FolyamatStatusz</c>
/// és az <c>AdatkorTipus</c> a webapp EF-modellje szerint, a <c>FolyamatStatusz</c> csak a ma élesben meglévő kódokkal.
/// A 8.2 táblákat és a <c>FolyamatStatusz</c> kiegészítését a migráció hozza létre (D-13, T-3.1).
/// </summary>
internal static class KuldesTesztSema
{
    /// <summary>Szállás adatkör (<c>AdatkorTipus</c>).</summary>
    public const int Szallas = 3;

    /// <summary>Üzlet adatkör (<c>AdatkorTipus</c>).</summary>
    public const int Uzlet = 6;

    /// <summary>A <c>FolyamatStatusz</c> kódjai a migráció előtt (éles, 6.9): 0–6, 50, 60, 200–206, 210.</summary>
    public static IReadOnlyList<int> MeglevoStatuszok { get; } =
        [.. Enumerable.Range(0, 7), 50, 60, .. Enumerable.Range(200, 7), 210];

    /// <summary>A meglévő kód szintetikus neve a tesztben.</summary>
    public static string MeglevoNev(int kod) => $"Meglévő {kod}";

    public static IReadOnlyList<string> Utasitasok() =>
    [
        "CREATE TABLE FolyamatStatusz (Id int NOT NULL PRIMARY KEY, Megnevezes nvarchar(128) NOT NULL)",
        "CREATE TABLE AdatkorTipus (Id int NOT NULL PRIMARY KEY, Megnevezes nvarchar(32) NULL)",
        """
        CREATE TABLE KuldesLog (
            Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
            IdoszakEleje date NOT NULL,
            IdoszakVege date NULL,
            KuldesSorszama int NOT NULL DEFAULT ((0)),
            Checksum char(32) NULL DEFAULT ('null'),
            Fajlnev varchar(256) NULL,
            Ures bit NOT NULL DEFAULT ((0)),
            FolyamatStatuszId int NOT NULL DEFAULT ((1)) CONSTRAINT FK_KuldesLog_FolyamatStatusz REFERENCES FolyamatStatusz (Id),
            UzenetAzonosito varchar(64) NULL,
            FeladasAzonosito char(36) NOT NULL,
            FeladasIdopontja datetime NULL,
            VarakozasiIdo int NULL,
            AdatkorId int NOT NULL CONSTRAINT FK_KuldesLog_AdatkorTipus REFERENCES AdatkorTipus (Id),
            KuldesIdopontja datetime2 NULL)
        """,
        """
        CREATE TABLE ERRORS (
            ID int IDENTITY(1,1) NOT NULL PRIMARY KEY,
            ERRORDATE datetime2 NOT NULL,
            MSGDATA text NULL,
            EXCEPTIONLIST text NOT NULL,
            STACKTRACE text NULL,
            KuldesLogId int NULL)
        """,
        $"INSERT INTO AdatkorTipus (Id, Megnevezes) VALUES ({Szallas}, N'Szállás'), ({Uzlet}, N'Üzlet')",

        // A migráció előtt élesben meglévő kódok (6.9), szintetikus névvel; a migráció ezeket nem írhatja felül.
        "INSERT INTO FolyamatStatusz (Id, Megnevezes) VALUES "
            + string.Join(", ", MeglevoStatuszok.Select(k => $"({k}, N'{MeglevoNev(k)}')")),
    ];
}
