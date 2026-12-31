using Iparker.Dwh.Core.Allapot;

namespace Iparker.Dwh.Infrastructure.Tests.Adatbazis;

/// <summary>
/// A küldési táblák a tesztekhez (SPEC 8.1, 8.2). A <c>KuldesLog</c> és az <c>ERRORS</c> az éles séma szerint (oszloptípusok,
/// NULL-ozhatóság, alapértékek, 2026-12-25-i lekérdezés). A <c>KuldesLogEsemeny</c> tesztbeli DDL a 8.2 szerint, a
/// <c>KuldesFeladat</c> FK-ja nélkül: a valódi séma gazdája a T-3.1 migrációja (D-13), amelyre a fixture ott átáll.
/// </summary>
internal static class KuldesTesztSema
{
    /// <summary>Szállás adatkör (<c>AdatkorTipus</c>).</summary>
    public const int Szallas = 3;

    /// <summary>Üzlet adatkör (<c>AdatkorTipus</c>).</summary>
    public const int Uzlet = 6;

    public static IReadOnlyList<string> Utasitasok() =>
    [
        "CREATE TABLE FolyamatStatusz (Id int NOT NULL PRIMARY KEY, Megnevezes nvarchar(200) NULL)",
        "CREATE TABLE AdatkorTipus (Id int NOT NULL PRIMARY KEY, Megnevezes nvarchar(200) NULL)",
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
        """
        CREATE TABLE KuldesLogEsemeny (
            Id bigint IDENTITY(1,1) NOT NULL PRIMARY KEY,
            KuldesLogId int NOT NULL CONSTRAINT FK_KuldesLogEsemeny_KuldesLog REFERENCES KuldesLog (Id),
            Idopont datetime2 NOT NULL,
            RegiStatusz int NULL,
            UjStatusz int NOT NULL,
            Uzenet nvarchar(2000) NULL,
            KuldesFeladatId int NULL)
        """,
        $"INSERT INTO AdatkorTipus (Id, Megnevezes) VALUES ({Szallas}, N'Szállás'), ({Uzlet}, N'Üzlet')",

        // A 6.9 minden kódja (a 901/902/903/999 a T-3.1 migrációjával kerül az éles táblába).
        "INSERT INTO FolyamatStatusz (Id) VALUES "
            + string.Join(", ", Enumerable.Range(0, 1000).Where(FolyamatStatusz.Ervenyes).Select(k => $"({k})")),
    ];
}
