using System.Globalization;
using System.Text;
using System.Text.Unicode;
using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Formazas;

namespace Iparker.Dwh.Core.Eloellenorzes;

/// <summary>
/// Feladó oldali előellenőrzés (FR-07): a csomag végleges (deperszonalizált) tartalmán ugyanazokat a formai
/// ellenőrzéseket végzi, amelyeket a DWH a <c>dat_ellenorzes.sh</c> és a <c>dat_lista.sh</c> lépésben. Csak a
/// bájtokat és a leírót nézi, a formázókat nem hívja, így azok hibáját is megfogja. Hiba esetén a csomag nem mehet
/// el. Az üres csomagra (BR-21) nem vonatkozik, mert ott nincs tar.gz.
/// </summary>
public static class CsomagEloellenorzes
{
    /// <summary>Hibánként legfeljebb ennyi sorszám kerül az eredménybe.</summary>
    public const int MaxSorszam = 10;

    private const string DatumFormatum = "yyyy-MM-dd";

    private static readonly byte[] _bom = [0xEF, 0xBB, 0xBF];

    /// <summary>Ellenőrzi a csomag nevét és állományait.</summary>
    /// <param name="adatkor">Az adatkör leírója; az állományai és az oszlopaik a mérce (BR-01).</param>
    /// <param name="fejresz">A csomag adatköre és időszaka; az első öt oszlop és a nevek elvárt értéke.</param>
    /// <param name="csomagNev">A tar.gz neve (BR-05).</param>
    /// <param name="allomanyok">A csomag állományai: fájlnév → a tar.gz-be kerülő bájtok (a napló is).</param>
    /// <exception cref="ArgumentException">A fejrész adatköre nem az <paramref name="adatkor"/>.</exception>
    public static EloellenorzesEredmeny Ellenoriz(
        AdatkorLeiro adatkor,
        FejreszErtekek fejresz,
        string csomagNev,
        IReadOnlyDictionary<string, ReadOnlyMemory<byte>> allomanyok)
    {
        ArgumentNullException.ThrowIfNull(adatkor);
        ArgumentNullException.ThrowIfNull(fejresz);
        ArgumentNullException.ThrowIfNull(csomagNev);
        ArgumentNullException.ThrowIfNull(allomanyok);

        if (fejresz.AdatkorKod != adatkor.Kod)
        {
            throw new ArgumentException(
                $"A fejrész adatköre ('{fejresz.AdatkorKod}') nem egyezik az adatkörrel ('{adatkor.Kod}').",
                nameof(fejresz));
        }

        var hibak = new HibaGyujto();

        if (!CsomagNevRendben(fejresz, csomagNev))
        {
            hibak.Allomany(DwhHibakod.Nev, csomagNev);
        }

        var naploNev = AllomanyNev.Naplo(fejresz);
        var vart = adatkor.Allomanyok.ToDictionary(a => AllomanyNev.Dat(fejresz, a.Nev), StringComparer.Ordinal);
        var datok = allomanyok.Keys.Where(n => n != naploNev).Order(StringComparer.Ordinal).ToList();

        // 51 / 59: a név nem a BR-06 szerinti.
        foreach (var nev in datok.Where(n => !vart.ContainsKey(n)))
        {
            hibak.Allomany(RosszPir(nev) ? DwhHibakod.Azonositok : DwhHibakod.Nev, nev);
        }

        // 16 / 41 / 53 / 54: a napló.
        Dictionary<string, int>? naplo = null;
        if (allomanyok.TryGetValue(naploNev, out var naploBajtok))
        {
            naplo = Naplo(naploNev, naploBajtok.Span, fejresz, hibak);
        }
        else
        {
            hibak.Allomany(DwhHibakod.NincsNaplo, naploNev);
        }

        // 17 / 19: az állománykészlet a naplóhoz és az adatkörhöz képest (BR-09: minden .dat-hoz egy naplósor).
        if (naplo is not null)
        {
            if (datok.Count != naplo.Count)
            {
                hibak.Allomany(DwhHibakod.AllomanySzam, naploNev);
            }

            foreach (var alapnev in naplo.Keys.Where(a => !allomanyok.ContainsKey(a + ".dat")))
            {
                hibak.Allomany(DwhHibakod.HianyzoAllomany, alapnev + ".dat");
            }
        }

        foreach (var (nev, leiro) in vart)
        {
            if (!allomanyok.TryGetValue(nev, out var bajtok))
            {
                if (naplo is null || !naplo.ContainsKey(Alapnev(nev)))
                {
                    hibak.Allomany(DwhHibakod.AllomanySzam, nev);
                }

                continue;
            }

            var sorDb = Dat(leiro, nev, bajtok.Span, fejresz, hibak);

            // 18: a napló sor_db mezője (BR-09).
            if (sorDb is not null && naplo is not null && naplo.TryGetValue(Alapnev(nev), out var naploSorDb) && naploSorDb != sorDb)
            {
                hibak.Allomany(DwhHibakod.NaploSorszam, nev);
            }
        }

        return hibak.Eredmeny();
    }

    /// <summary>Egy <c>.dat</c> állomány; a fejléc nélküli sorok száma, vagy <see langword="null"/>, ha nem olvasható.</summary>
    private static int? Dat(AllomanyLeiro leiro, string nev, ReadOnlySpan<byte> bajtok, FejreszErtekek fejresz, HibaGyujto hibak)
    {
        var sorok = Sorok(nev, bajtok, DwhHibakod.Sorvegjel, hibak);
        if (sorok is null)
        {
            return null;
        }

        // 20: a fejléc a leíró oszlopai (BR-01).
        var fejlec = string.Join(SorFormazo.MezoElvalaszto, leiro.Oszlopok.Select(o => o.Nev));
        if (sorok[0] != fejlec)
        {
            hibak.Sor(DwhHibakod.Oszlopszerkezet, nev, null, 1);
            return null;
        }

        var oszlopSzam = leiro.Oszlopok.Count;
        var fejreszMezok = leiro.Oszlopok
            .Select((o, i) => (o, i))
            .Where(x => x.o.Forras is FejreszForras)
            .Select(x => (Index: x.i, x.o.Nev, Mezo: ((FejreszForras)x.o.Forras).Mezo))
            .ToList();
        var kulcsIndexek = leiro.Oszlopok
            .Select((o, i) => (o, i))
            .Where(x => x.o.ElsodlegesKulcs)
            .Select(x => x.i)
            .ToList();
        var kulcsNev = string.Join(',', leiro.ElsodlegesKulcs);
        var kulcsok = new HashSet<string>(StringComparer.Ordinal);

        for (var i = 1; i < sorok.Length; i++)
        {
            var sorszam = i + 1;
            var mezok = sorok[i].Split(SorFormazo.MezoElvalaszto);

            // 20: a mezőszám (egy tisztítatlan | vagy üres sor is ide fut, BR-07a).
            if (mezok.Length != oszlopSzam)
            {
                hibak.Sor(DwhHibakod.Oszlopszerkezet, nev, null, sorszam);
                continue;
            }

            // 59 / 53: az első öt oszlop (6.1).
            foreach (var (index, oszlopNev, mezo) in fejreszMezok)
            {
                if (mezok[index] != fejresz.Ertek(mezo))
                {
                    var kod = mezo is FejreszMezo.IdoszakTol or FejreszMezo.IdoszakIg ? DwhHibakod.Idoszak : DwhHibakod.Azonositok;
                    hibak.Sor(kod, nev, oszlopNev, sorszam);
                }
            }

            // 58: üres kulcsmező; 29: a kulcs egyedisége az állományon belül.
            var uresKulcs = false;
            foreach (var index in kulcsIndexek.Where(k => mezok[k].Length == 0))
            {
                hibak.Sor(DwhHibakod.UresKulcsmezo, nev, leiro.Oszlopok[index].Nev, sorszam);
                uresKulcs = true;
            }

            // A mezőkben nincs |, így az összefűzött kulcs egyértelmű.
            if (!uresKulcs && !kulcsok.Add(string.Join(SorFormazo.MezoElvalaszto, kulcsIndexek.Select(k => mezok[k]))))
            {
                hibak.Sor(DwhHibakod.Egyediseg, nev, kulcsNev, sorszam);
            }
        }

        return sorok.Length - 1;
    }

    /// <summary>A napló sorai (BR-09): alapnév → <c>sor_db</c>; <see langword="null"/>, ha nem olvasható.</summary>
    private static Dictionary<string, int>? Naplo(string nev, ReadOnlySpan<byte> bajtok, FejreszErtekek fejresz, HibaGyujto hibak)
    {
        var sorok = Sorok(nev, bajtok, DwhHibakod.NaploFormatum, hibak);
        if (sorok is null)
        {
            return null;
        }

        var tol = fejresz.Ertek(FejreszMezo.IdoszakTol);
        var ig = fejresz.Ertek(FejreszMezo.IdoszakIg);
        var eredmeny = new Dictionary<string, int>(StringComparer.Ordinal);

        for (var i = 0; i < sorok.Length; i++)
        {
            var sorszam = i + 1;
            var mezok = sorok[i].Split(SorFormazo.MezoElvalaszto);
            if (mezok.Length != NaploLeiro.Oszlopok.Count
                || !AllomanyLeiro.ErvenyesNev(mezok[0])
                || !Datum(mezok[1])
                || !Datum(mezok[2])
                || !int.TryParse(mezok[3], NumberStyles.None, CultureInfo.InvariantCulture, out var sorDb)
                || !eredmeny.TryAdd(mezok[0], sorDb))
            {
                hibak.Sor(DwhHibakod.NaploFormatum, nev, null, sorszam);
                continue;
            }

            if (mezok[1] != tol)
            {
                hibak.Sor(DwhHibakod.Idoszak, nev, "idoszak_tol", sorszam);
            }

            if (mezok[2] != ig)
            {
                hibak.Sor(DwhHibakod.Idoszak, nev, "idoszak_ig", sorszam);
            }
        }

        return eredmeny;
    }

    /// <summary>
    /// A szöveg sorai; 54, ha nem BOM nélküli UTF-8 (BR-09b); <paramref name="sorvegKod"/>, ha <c>\r</c> vagy záró
    /// <c>\n</c> van benne (BR-07). Hibánál <see langword="null"/>.
    /// </summary>
    private static string[]? Sorok(string nev, ReadOnlySpan<byte> bajtok, int sorvegKod, HibaGyujto hibak)
    {
        if (bajtok.StartsWith(_bom) || !Utf8.IsValid(bajtok))
        {
            hibak.Allomany(DwhHibakod.Karakterkodolas, nev);
            return null;
        }

        var sorok = Encoding.UTF8.GetString(bajtok).Split(SorFormazo.SorVeg);
        var rossz = false;
        for (var i = 0; i < sorok.Length; i++)
        {
            if (sorok[i].Contains('\r', StringComparison.Ordinal))
            {
                hibak.Sor(sorvegKod, nev, null, i + 1);
                rossz = true;
            }
        }

        if (sorok.Length > 1 && sorok[^1].Length == 0)
        {
            hibak.Sor(sorvegKod, nev, null, sorok.Length);
            rossz = true;
        }

        return rossz ? null : sorok;
    }

    /// <summary>A csomagnév a BR-05 szerinti, tetszőleges csomagverzióval (<c>_n</c>, n ≥ 1, vezető nulla nélkül).</summary>
    private static bool CsomagNevRendben(FejreszErtekek fejresz, string csomagNev)
    {
        const string Kiterjesztes = ".tar.gz";
        var elso = CsomagNev.Nev(fejresz, 0);
        if (csomagNev == elso)
        {
            return true;
        }

        var alap = elso[..^Kiterjesztes.Length] + "_";
        if (!csomagNev.StartsWith(alap, StringComparison.Ordinal) || !csomagNev.EndsWith(Kiterjesztes, StringComparison.Ordinal))
        {
            return false;
        }

        var verzio = csomagNev[alap.Length..^Kiterjesztes.Length];
        return verzio.Length > 0 && verzio[0] != '0' && verzio.All(char.IsAsciiDigit);
    }

    /// <summary>
    /// A név a BR-06 szerkezetű, de valamelyik PIR-azonosító nem a feladóé (59, „rossz PIR értéket tartalmaz”).
    /// </summary>
    private static bool RosszPir(string nev)
    {
        if (!nev.EndsWith(".dat", StringComparison.Ordinal))
        {
            return false;
        }

        var reszek = Alapnev(nev).Split('_');
        if (reszek.Length < 7 || reszek[0] != FejreszErtekek.SzakrendszerAzonosito)
        {
            return false;
        }

        string[] pirek = [reszek[2], reszek[^3]];
        return pirek.All(p => p.Length > 0 && p.All(char.IsAsciiDigit))
            && pirek.Any(p => p != FejreszErtekek.CsomagPirAzonosito);
    }

    private static string Alapnev(string datNev) => datNev[..^".dat".Length];

    private static bool Datum(string ertek) =>
        DateOnly.TryParseExact(ertek, DatumFormatum, CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
}
