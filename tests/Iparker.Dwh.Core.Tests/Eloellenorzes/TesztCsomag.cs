using System.Text;
using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Eloellenorzes;
using Iparker.Dwh.Core.Formazas;

namespace Iparker.Dwh.Core.Tests.Eloellenorzes;

/// <summary>
/// Szintetikus, érvényes csomagtartalom a formázókkal előállítva; a tesztek egy-egy bájtot vagy mezőt rontanak el
/// benne.
/// </summary>
internal sealed class TesztCsomag
{
    private TesztCsomag(AdatkorLeiro adatkor, FejreszErtekek fejresz)
    {
        Adatkor = adatkor;
        Fejresz = fejresz;
        Nev = CsomagNev.Nev(fejresz, 0);
    }

    public AdatkorLeiro Adatkor { get; }

    public FejreszErtekek Fejresz { get; }

    public string Nev { get; set; }

    public Dictionary<string, ReadOnlyMemory<byte>> Allomanyok { get; } = new(StringComparer.Ordinal);

    public string NaploNev => AllomanyNev.Naplo(Fejresz);

    /// <summary>Érvényes csomag; minden állományban <paramref name="sorDb"/> sor, az <paramref name="uresek"/> üresek.</summary>
    public static TesztCsomag Ervenyes(AdatkorLeiro adatkor, int sorDb = 3, params string[] uresek)
    {
        var csomag = new TesztCsomag(adatkor, new FejreszErtekek(adatkor.Kod, new DateOnly(2026, 12, 12), new DateOnly(2026, 12, 22)));
        var formazott = new Dictionary<string, FormazottAllomany>(StringComparer.Ordinal);
        foreach (var leiro in adatkor.Allomanyok)
        {
            var db = uresek.Contains(leiro.Nev) ? 0 : sorDb;
            var allomany = SorFormazo.Allomany(leiro, csomag.Fejresz, Enumerable.Range(0, db).Select(i => MintaSor(leiro, i)));
            formazott.Add(leiro.Nev, allomany);
            csomag.Allomanyok[csomag.Dat(leiro.Nev)] = Utf8(allomany.Tartalom);
        }

        csomag.Allomanyok[csomag.NaploNev] = Utf8(NaploFormazo.Naplo(adatkor, csomag.Fejresz, formazott));
        return csomag;
    }

    public static ReadOnlyMemory<byte> Utf8(string szoveg) => new UTF8Encoding(false).GetBytes(szoveg);

    public string Dat(string allomany) => AllomanyNev.Dat(Fejresz, allomany);

    public EloellenorzesEredmeny Ellenoriz() => CsomagEloellenorzes.Ellenoriz(Adatkor, Fejresz, Nev, Allomanyok);

    public string Szoveg(string fajl) => Encoding.UTF8.GetString(Allomanyok[fajl].Span);

    public void Szoveg(string fajl, string szoveg) => Allomanyok[fajl] = Utf8(szoveg);

    public string[] Sorok(string fajl) => Szoveg(fajl).Split('\n');

    public void Sorok(string fajl, string[] sorok) => Szoveg(fajl, string.Join('\n', sorok));

    /// <summary>Egy adatsor (1-től; a fájl <paramref name="adatSor"/> + 1. sora) egy mezőjének cseréje.</summary>
    public void Mezo(string allomany, int adatSor, string oszlop, string ertek)
    {
        var leiro = Adatkor.Allomany(allomany);
        var index = leiro.Oszlopok.Select(o => o.Nev).ToList().IndexOf(oszlop);
        Assert.True(index >= 0, oszlop);

        var sorok = Sorok(Dat(allomany));
        var mezok = sorok[adatSor].Split('|');
        mezok[index] = ertek;
        sorok[adatSor] = string.Join('|', mezok);
        Sorok(Dat(allomany), sorok);
    }

    /// <summary>A leíró minden DB-oszlopára típushelyes, soronként eltérő szintetikus érték (a kulcs egyedi).</summary>
    private static Dictionary<string, object?> MintaSor(AllomanyLeiro leiro, int i)
    {
        var sor = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            [leiro.Forras.DeltaOszlop] = new DateTime(2026, 12, 12, 8, 0, 0).AddMinutes(i),
        };

        foreach (var oszlop in leiro.Oszlopok)
        {
            switch (oszlop.Forras)
            {
                case DbOszlopEleje eleje:
                    sor[eleje.Oszlop] = "12345678-1-42";
                    break;
                case DbOszlopForras db:
                    sor[db.Oszlop] = oszlop.Tipus switch
                    {
                        DwhTipus.Azonosito or DwhTipus.Numerikus => i + 1,
                        DwhTipus.Datum => new DateTime(2026, 12, 1).AddDays(i),
                        DwhTipus.Ev => 2000 + i,
                        DwhTipus.Logikai => i % 2 == 0,
                        DwhTipus.Ido => "08:00",
                        _ => $"szoveg {i}",
                    };
                    break;
                default:
                    break;
            }
        }

        return sor;
    }
}
