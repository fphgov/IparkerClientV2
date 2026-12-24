using Iparker.Dwh.Core.Hibakezeles;
using Iparker.Dwh.Core.Tests.Spec;

namespace Iparker.Dwh.Core.Tests.Hibakezeles;

/// <summary>
/// A DWH-hibák újrakezdési pontja (BR-64a, pontosítás 0.12).
/// </summary>
public sealed class UjrakezdesiPontokTests
{
    // A katalógus technikainak jelöli, de a BR-64a táblázata példaként pontot ad neki (a SPEC az irányadó):
    // 31 – a vírusellenőrzés nem futott le → kiöntés.
    private static readonly int[] _specSzerintPontosTechnikaiKodok = [31];

    // A BR-64a táblázatának példakódjai.
    [Theory]
    [InlineData(22, UjrakezdesiPont.Tomorites)]
    [InlineData(31, UjrakezdesiPont.Kiontes)]
    [InlineData(32, UjrakezdesiPont.Kiontes)]
    [InlineData(13, UjrakezdesiPont.Tomorites)]
    [InlineData(34, UjrakezdesiPont.Tomorites)]
    [InlineData(20, UjrakezdesiPont.Kiontes)]
    [InlineData(28, UjrakezdesiPont.Kiontes)]
    [InlineData(33, UjrakezdesiPont.Kiontes)]
    [InlineData(54, UjrakezdesiPont.Kiontes)]
    [InlineData(16, UjrakezdesiPont.NaploElallitas)]
    [InlineData(17, UjrakezdesiPont.NaploElallitas)]
    [InlineData(18, UjrakezdesiPont.NaploElallitas)]
    [InlineData(19, UjrakezdesiPont.NaploElallitas)]
    [InlineData(41, UjrakezdesiPont.NaploElallitas)]
    [InlineData(29, UjrakezdesiPont.Levalogatas)]
    [InlineData(58, UjrakezdesiPont.Levalogatas)]
    [InlineData(59, UjrakezdesiPont.Levalogatas)]
    [InlineData(203, UjrakezdesiPont.Levalogatas)]
    [InlineData(210, UjrakezdesiPont.Levalogatas)]
    public void BR64a_tablazat_peldakodjai(int kod, UjrakezdesiPont elvart)
    {
        Assert.Equal(elvart, UjrakezdesiPontok.Kodhoz(kod));
    }

    // A pontosítás 0.12 szerinti további kódok.
    [Theory]
    [InlineData(51, UjrakezdesiPont.Kiontes)]
    [InlineData(61, UjrakezdesiPont.Kiontes)]
    [InlineData(52, UjrakezdesiPont.Levalogatas)]
    [InlineData(53, UjrakezdesiPont.Levalogatas)]
    [InlineData(60, UjrakezdesiPont.Levalogatas)]
    [InlineData(200, UjrakezdesiPont.Levalogatas)]
    [InlineData(201, UjrakezdesiPont.Levalogatas)]
    [InlineData(202, UjrakezdesiPont.Levalogatas)]
    [InlineData(204, UjrakezdesiPont.Levalogatas)]
    [InlineData(205, UjrakezdesiPont.Levalogatas)]
    [InlineData(206, UjrakezdesiPont.Levalogatas)]
    public void BR64a_pontositas_kodjai(int kod, UjrakezdesiPont elvart)
    {
        Assert.Equal(elvart, UjrakezdesiPontok.Kodhoz(kod));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    [InlineData(11)]
    [InlineData(12)]
    [InlineData(14)]
    [InlineData(21)]
    [InlineData(23)]
    [InlineData(27)]
    [InlineData(30)]
    [InlineData(35)]
    [InlineData(40)]
    [InlineData(50)]
    [InlineData(999)]
    public void BR64a_technikai_siker_es_ismeretlen_kodnak_nincs_pontja(int kod)
    {
        Assert.Null(UjrakezdesiPontok.Kodhoz(kod));
    }

    [Fact]
    public void BR64a_SOAP_fault_ujrakezdesi_pontja_tomorites()
    {
        Assert.Equal(UjrakezdesiPont.Tomorites, UjrakezdesiPontok.SoapFault);
    }

    [Fact]
    public void BR64a_a_worker_mindig_a_levalogatastol_javit()
    {
        Assert.Equal(UjrakezdesiPont.Levalogatas, UjrakezdesiPontok.Javitas);
    }

    [Fact]
    public void BR64a_a_DB_szoveg_a_tagnev_es_belefer_a_varchar30_ba()
    {
        Assert.Equal(
            ["Levalogatas", "Kiontes", "NaploElallitas", "Tomorites"],
            Enum.GetNames<UjrakezdesiPont>());
        Assert.All(Enum.GetNames<UjrakezdesiPont>(), n => Assert.InRange(n.Length, 1, 30));
    }

    [Fact]
    public void BR64a_a_katalogus_minden_felhasznaloi_kodjanak_van_pontja_a_csak_technikainak_nincs()
    {
        var kodok = SpecDokumentumok.Hibakodok()
            .GroupBy(h => h.Kod)
            .Select(g => (Kod: g.Key, Felhasznaloi: g.Any(h => h.Tipus == "F") || _specSzerintPontosTechnikaiKodok.Contains(g.Key)))
            .ToList();

        Assert.NotEmpty(kodok);
        Assert.All(kodok, k =>
        {
            if (k.Felhasznaloi)
            {
                Assert.True(UjrakezdesiPontok.Kodhoz(k.Kod) is not null, $"A(z) {k.Kod} felhasználói kódnak nincs pontja.");
            }
            else
            {
                Assert.True(UjrakezdesiPontok.Kodhoz(k.Kod) is null, $"A(z) {k.Kod} technikai kódnak van pontja.");
            }
        });
    }
}
