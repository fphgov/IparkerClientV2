namespace Iparker.Dwh.Core.Adatkorok;

/// <summary>
/// Egy <c>.dat</c> állomány deklaratív leírása (BR-01, D-10, D-15). Az oszloplista csak itt él:
/// a fejléc, a SQL, a formázás, a rendezés és a fieldMapping is ebből készül.
/// </summary>
public sealed class AllomanyLeiro
{
    /// <summary>Létrehozza és ellenőrzi a leírót.</summary>
    /// <param name="nev">Az állomány azonosítója (pl. <c>szhely</c>); a fájlnévbe kerül (BR-06, BR-06a).</param>
    /// <param name="forras">A forrás.</param>
    /// <param name="sajatOszlopok">Az első öt utáni oszlopok, sorrendben.</param>
    public AllomanyLeiro(string nev, ForrasLeiro forras, IReadOnlyList<OszlopLeiro> sajatOszlopok)
    {
        ArgumentNullException.ThrowIfNull(forras);
        ArgumentNullException.ThrowIfNull(sajatOszlopok);

        Nev = nev;
        Forras = forras;
        Oszlopok = [.. FejreszOszlopok, .. sajatOszlopok];

        Ellenoriz();

        ElsodlegesKulcs = [.. Oszlopok.Where(o => o.ElsodlegesKulcs).Select(o => o.Nev)];
        RendezesiOszlopok =
        [
            forras.DeltaOszlop,
            .. Oszlopok
                .Where(o => o.ElsodlegesKulcs)
                .Select(o => o.Forras)
                .OfType<DbOszlopForras>()
                .Select(f => f.Oszlop),
        ];
        ForrasOszlopok =
        [
            .. new[] { forras.DeltaOszlop }
                .Concat(Oszlopok.Select(o => o.Forras switch
                {
                    DbOszlopForras db => db.Oszlop,
                    DbOszlopEleje eleje => eleje.Oszlop,
                    _ => null,
                }).OfType<string>())
                .Distinct(StringComparer.Ordinal),
        ];
        FieldMapping = string.Join(
            ',',
            Oszlopok.Where(o => o.DeperszonEljaras is not null).Select(o => o.Nev + "|" + o.DeperszonEljaras));
    }

    /// <summary>A minden állományban azonos első öt oszlop (6.1).</summary>
    public static IReadOnlyList<OszlopLeiro> FejreszOszlopok { get; } =
    [
        new("szr_azon", DwhTipus.Azonosito, new FejreszForras(FejreszMezo.SzakrendszerAzonosito)),
        new("ak_azon", DwhTipus.Azonosito, new FejreszForras(FejreszMezo.AdatkorAzonosito)),
        new("csomag_pir_azon", DwhTipus.Azonosito, new FejreszForras(FejreszMezo.CsomagPirAzonosito), ElsodlegesKulcs: true),
        new("idoszak_tol", DwhTipus.Datum, new FejreszForras(FejreszMezo.IdoszakTol)),
        new("idoszak_ig", DwhTipus.Datum, new FejreszForras(FejreszMezo.IdoszakIg)),
    ];

    public string Nev { get; }

    public ForrasLeiro Forras { get; }

    /// <summary>Mind az oszlopok, az első öttel együtt, a fejléc sorrendjében.</summary>
    public IReadOnlyList<OszlopLeiro> Oszlopok { get; }

    /// <summary>Az elsődleges kulcs oszlopnevei (FR-07 egyediség-ellenőrzés).</summary>
    public IReadOnlyList<string> ElsodlegesKulcs { get; }

    /// <summary>
    /// A rendezés forrásoszlopai: a delta-oszlop, majd a kulcs forrásoszlopai (BR-08a). A
    /// <c>csomag_pir_azon</c> állandó, ezért nem szerepel.
    /// </summary>
    public IReadOnlyList<string> RendezesiOszlopok { get; }

    /// <summary>
    /// A leválogatandó DB-oszlopok, ismétlés nélkül: a delta-oszlop, majd az oszlopok forrásai sorrendben (BR-10a,
    /// BR-10c). A leválogatott sor kulcsai pontosan ezek.
    /// </summary>
    public IReadOnlyList<string> ForrasOszlopok { get; }

    /// <summary>
    /// A Depersonnak küldött <c>mező|eljárás,…</c> leképezés oszlopsorrendben (BR-04, 7.2); üres, ha
    /// az állományt nem kell deperszonalizálni.
    /// </summary>
    public string FieldMapping { get; }

    public bool Deperszonalizalando => FieldMapping.Length > 0;

    internal static bool ErvenyesNev(string nev) =>
        nev.Length > 0 && nev.All(c => c is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '_');

    private void Ellenoriz()
    {
        if (!ErvenyesNev(Nev))
        {
            throw new ArgumentException($"Érvénytelen állománynév: '{Nev}' (csak kisbetű, számjegy és _, BR-06a).", nameof(Nev));
        }

        foreach (var oszlop in Oszlopok)
        {
            if (!ErvenyesNev(oszlop.Nev))
            {
                throw new ArgumentException($"{Nev}: érvénytelen oszlopnév: '{oszlop.Nev}'.", nameof(Oszlopok));
            }

            if (oszlop.ElsodlegesKulcs && oszlop.Forras is not (DbOszlopForras or FejreszForras))
            {
                throw new ArgumentException($"{Nev}.{oszlop.Nev}: kulcsoszlop csak adatbázis-oszlopból jöhet (BR-08a).", nameof(Oszlopok));
            }

            if (oszlop.DeperszonEljaras is not null && oszlop.Forras is not (DbOszlopForras or DbOszlopEleje or UresForras))
            {
                throw new ArgumentException($"{Nev}.{oszlop.Nev}: állandó vagy fejrész-mezőt nem lehet deperszonalizálni.", nameof(Oszlopok));
            }
        }

        var ismetlodo = Oszlopok.GroupBy(o => o.Nev, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1);
        if (ismetlodo is not null)
        {
            throw new ArgumentException($"{Nev}: ismétlődő oszlopnév: '{ismetlodo.Key}'.", nameof(Oszlopok));
        }
    }
}
