namespace Iparker.Dwh.Infrastructure.Kuldes;

/// <summary>
/// A <c>KuldesLog</c>, a <c>KuldesLogEsemeny</c> és az <c>ERRORS</c> SQL-je (SPEC 8.1, 8.2). Rögzített szöveg, csak
/// paraméterekkel; az állapotot (<c>FolyamatStatuszId</c>) csak az <see cref="AllapotValtasUpdate"/> írja (BR-52).
/// </summary>
internal static class KuldesLogSql
{
    /// <summary>A <c>KuldesLog</c> oszlopai a <see cref="SqlKuldesLogRepository"/> sorának sorrendjében.</summary>
    public const string Oszlopok =
        "Id, IdoszakEleje, IdoszakVege, KuldesSorszama, Checksum, Fajlnev, Ures, FolyamatStatuszId, UzenetAzonosito, "
        + "FeladasAzonosito, FeladasIdopontja, VarakozasiIdo, AdatkorId, KuldesIdopontja";

    public const string Leker = "SELECT " + Oszlopok + " FROM KuldesLog WHERE Id = @Id";

    // BR-10, BR-54: az 50 és a 6 egyaránt sikeres; az utolsó a legnagyobb azonosító (mint a régi kliensben).
    public const string UtolsoSikeres =
        "SELECT TOP (1) " + Oszlopok + " FROM KuldesLog "
        + "WHERE AdatkorId = @AdatkorId AND FolyamatStatuszId IN (@Sikeres, @Figyelmeztetes) ORDER BY Id DESC";

    // BR-55: a helyi folyamatban lévő állapotok (1, 2), mindkét adatkörből.
    public const string HelyiFolyamatban =
        "SELECT " + Oszlopok + " FROM KuldesLog "
        + "WHERE FolyamatStatuszId IN (@Csomagelokeszites, @KuldesInditasa) ORDER BY Id";

    // BR-14: állapotszűrés nélkül.
    public const string KorabbiSorszamok =
        "SELECT KuldesSorszama FROM KuldesLog WHERE AdatkorId = @AdatkorId AND IdoszakEleje = @Tol AND IdoszakVege = @Ig";

    // SCOPE_IDENTITY, mint a régi kliensben (az OUTPUT INSERTED trigger mellett nem működne).
    public const string Letrehoz =
        "INSERT INTO KuldesLog (IdoszakEleje, IdoszakVege, KuldesSorszama, Checksum, Fajlnev, Ures, FolyamatStatuszId, "
        + "FeladasAzonosito, AdatkorId, KuldesIdopontja) "
        + "VALUES (@IdoszakEleje, @IdoszakVege, @KuldesSorszama, @Checksum, @Fajlnev, @Ures, @FolyamatStatuszId, "
        + "@FeladasAzonosito, @AdatkorId, @KuldesIdopontja); "
        + "SELECT CAST(SCOPE_IDENTITY() AS int);";

    // A NULL paraméter nem módosít; az állapot csak akkor vált, ha még a régi (BR-52).
    public const string AllapotValtasUpdate =
        "UPDATE KuldesLog SET FolyamatStatuszId = @UjStatusz, "
        + "UzenetAzonosito = COALESCE(@UzenetAzonosito, UzenetAzonosito), "
        + "FeladasIdopontja = COALESCE(@FeladasIdopontja, FeladasIdopontja), "
        + "VarakozasiIdo = COALESCE(@VarakozasiIdo, VarakozasiIdo), "
        + "Checksum = COALESCE(@Checksum, Checksum), "
        + "Fajlnev = COALESCE(@Fajlnev, Fajlnev), "
        + "Ures = COALESCE(@Ures, Ures) "
        + "WHERE Id = @Id AND FolyamatStatuszId = @RegiStatusz";

    public const string EsemenyBeszur =
        "INSERT INTO KuldesLogEsemeny (KuldesLogId, Idopont, RegiStatusz, UjStatusz, Uzenet, KuldesFeladatId) "
        + "VALUES (@KuldesLogId, @Idopont, @RegiStatusz, @UjStatusz, @Uzenet, @KuldesFeladatId)";

    // A régi kliens Utility.ErrorLog-jával azonos (BR-64).
    public const string HibaBeszur =
        "INSERT INTO ERRORS (ERRORDATE, MSGDATA, EXCEPTIONLIST, STACKTRACE, KuldesLogId) "
        + "VALUES (@Datum, @Msgdata, @Kivetelek, @Verem, @KuldesLogId)";
}
