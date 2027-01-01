using System.Text;
using Iparker.Dwh.Core.Adatkorok;

namespace Iparker.Dwh.Core.Formazas;

/// <summary>
/// Egy <c>.dat</c> állomány sorai a leíró alapján (BR-07, 6.1): fejléc, majd a rendezett sorok
/// (BR-08a), <c>|</c> mezőelválasztóval és <c>\n</c> sorvéggel, záró sorvég és üres sor nélkül (mint a
/// régi kliens <c>Trim('\n')</c> utáni kimenete). Idézőjelezés nincs.
/// </summary>
public static class SorFormazo
{
    public const char MezoElvalaszto = '|';

    public const char SorVeg = '\n';

    /// <summary>A fejléc: az oszlopnevek a leíró sorrendjében.</summary>
    public static string Fejlec(AllomanyLeiro leiro)
    {
        ArgumentNullException.ThrowIfNull(leiro);
        return string.Join(MezoElvalaszto, leiro.Oszlopok.Select(o => o.Nev));
    }

    /// <summary>Egy adatsor: az első öt mező a <paramref name="fejresz"/>-ből, a többi a <see cref="MezoFormazo"/>-val.</summary>
    /// <exception cref="MezoFormazasException">Hiányzó oszlop vagy nem illő típusú érték.</exception>
    public static string Sor(AllomanyLeiro leiro, FejreszErtekek fejresz, IReadOnlyDictionary<string, object?> nyersSor)
    {
        ArgumentNullException.ThrowIfNull(leiro);
        ArgumentNullException.ThrowIfNull(fejresz);
        ArgumentNullException.ThrowIfNull(nyersSor);

        return string.Join(MezoElvalaszto, leiro.Oszlopok.Select(o => Mezo(leiro, o, fejresz, nyersSor)));
    }

    /// <summary>A teljes állomány: fejléc és a rendezett sorok.</summary>
    /// <exception cref="MezoFormazasException">Hiányzó oszlop vagy nem illő típusú érték.</exception>
    public static FormazottAllomany Allomany(
        AllomanyLeiro leiro,
        FejreszErtekek fejresz,
        IEnumerable<IReadOnlyDictionary<string, object?>> sorok)
    {
        ArgumentNullException.ThrowIfNull(leiro);
        ArgumentNullException.ThrowIfNull(fejresz);
        ArgumentNullException.ThrowIfNull(sorok);

        var rendezett = SorRendezo.Rendez(leiro, sorok);
        var sb = new StringBuilder(Fejlec(leiro));
        foreach (var sor in rendezett)
        {
            sb.Append(SorVeg).Append(Sor(leiro, fejresz, sor));
        }

        return new FormazottAllomany(sb.ToString(), rendezett.Count);
    }

    private static string Mezo(
        AllomanyLeiro leiro,
        OszlopLeiro oszlop,
        FejreszErtekek fejresz,
        IReadOnlyDictionary<string, object?> nyersSor) => oszlop.Forras switch
        {
            FejreszForras f => fejresz.Ertek(f.Mezo),
            DbOszlopForras db => MezoFormazo.Formaz(oszlop, NyersSor.Ertek(leiro, nyersSor, db.Oszlop)),
            DbOszlopEleje eleje => MezoFormazo.Formaz(oszlop, NyersSor.Ertek(leiro, nyersSor, eleje.Oszlop)),
            _ => MezoFormazo.Formaz(oszlop, null),
        };
}
