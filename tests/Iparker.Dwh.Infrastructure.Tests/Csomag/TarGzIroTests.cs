using System.Diagnostics;
using System.Formats.Tar;
using System.IO.Compression;
using System.Text;
using Iparker.Dwh.Core.Csomag;
using Iparker.Dwh.Infrastructure.Csomag;

namespace Iparker.Dwh.Infrastructure.Tests.Csomag;

/// <summary>A tar.gz író (BR-09a): könyvtár nélkül, <c>0440</c>, GNU fejléc; külső <c>tar</c> is kibontja.</summary>
public sealed class TarGzIroTests
{
    private const string Szhely = "iparker_szallas_735638_szhely_735638_20261230_20261230.dat";
    private const string Uzem = "iparker_szallas_735638_uzem_735638_20261230_20261230.dat";
    private const string Naplo = "iparker_szallas_735638_naplo_735638_20261230_20261230.log";

    private static readonly DateTimeOffset _idopont = new(2026, 12, 31, 1, 30, 5, TimeSpan.FromHours(1));

    private static readonly CsomagAllomany[] _allomanyok =
    [
        new(Uzem, Encoding.UTF8.GetBytes("fej|nev\n1|Üzemeltető Kft.")),
        new(Naplo, Encoding.UTF8.GetBytes(
            "iparker_szallas_735638_szhely_735638_20261230_20261230|2026-12-30|2026-12-30|2\n"
            + "iparker_szallas_735638_uzem_735638_20261230_20261230|2026-12-30|2026-12-30|1")),
        new(Szhely, Encoding.UTF8.GetBytes("fej|nev\n1|árvíztűrő\n2|tükörfúrógép")),
    ];

    [Fact]
    public void BR09a_gzip_tomoritett_GNU_tar_konyvtar_nelkul_0440_jogosultsaggal()
    {
        var bajtok = new TarGzIro().Ir(_allomanyok, _idopont);

        Assert.Equal(0x1F, bajtok[0]);
        Assert.Equal(0x8B, bajtok[1]);

        var bejegyzesek = Beolvas(bajtok);

        Assert.Equal([Naplo, Szhely, Uzem], bejegyzesek.Select(b => b.Nev));
        Assert.All(bejegyzesek, b =>
        {
            Assert.Equal(TarEntryType.RegularFile, b.Tipus);
            Assert.Equal(TarEntryFormat.Gnu, b.Formatum);
            Assert.Equal(TarGzIro.Jogosultsag, b.Mod);
            Assert.Equal(0, b.Uid);
            Assert.Equal(0, b.Gid);
            Assert.Equal(string.Empty, b.Felhasznalo);
            Assert.Equal(string.Empty, b.Csoport);
            Assert.Equal(_idopont, b.Ido);
        });
    }

    [Fact]
    public void BR09a_a_tartalom_bajtra_azonos()
    {
        var bejegyzesek = Beolvas(new TarGzIro().Ir(_allomanyok, _idopont));

        foreach (var allomany in _allomanyok)
        {
            Assert.Equal(allomany.Tartalom.ToArray(), bejegyzesek.Single(b => b.Nev == allomany.Nev).Tartalom);
        }
    }

    [Fact]
    public void BR09a_ures_fejleces_allomany_is_bekerul()
    {
        var bejegyzesek = Beolvas(new TarGzIro().Ir(
            [new(Szhely, Encoding.UTF8.GetBytes("fej|nev")), new(Naplo, Encoding.UTF8.GetBytes("x|2026-12-30|2026-12-30|0"))],
            _idopont));

        Assert.Equal("fej|nev", Encoding.UTF8.GetString(bejegyzesek.Single(b => b.Nev == Szhely).Tartalom));
    }

    [Fact]
    public void BR09a_ervenytelen_listara_hiba()
    {
        Assert.Throws<ArgumentException>(() => new TarGzIro().Ir([new(Szhely, "x"u8.ToArray())], _idopont));
    }

    [Fact]
    public void BR34_azonos_bemenet_es_idopont_azonos_bajtokat_ad()
    {
        Assert.Equal(new TarGzIro().Ir(_allomanyok, _idopont), new TarGzIro().Ir(_allomanyok, _idopont));
    }

    [Fact]
    public async Task BR09a_kulso_tar_kibontja_es_a_jogosultsag_0440()
    {
        var mappa = Directory.CreateTempSubdirectory("iparker-targz-");
        try
        {
            const string Archivum = "csomag.tar.gz";
            await File.WriteAllBytesAsync(
                Path.Combine(mappa.FullName, Archivum),
                new TarGzIro().Ir(_allomanyok, _idopont),
                TestContext.Current.CancellationToken);

            var lista = await Tar(mappa.FullName, "-tvzf", Archivum);
            var sorok = lista.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            Assert.Equal(3, sorok.Length);
            Assert.All(sorok, s => Assert.StartsWith("-r--r-----", s, StringComparison.Ordinal));

            var kibontas = mappa.CreateSubdirectory("ki");
            await Tar(kibontas.FullName, "-xzf", Path.Combine("..", Archivum));

            Assert.Equal(
                [Naplo, Szhely, Uzem],
                kibontas.GetFileSystemInfos().Select(f => f.Name).Order(StringComparer.Ordinal));
            foreach (var allomany in _allomanyok)
            {
                Assert.Equal(
                    allomany.Tartalom.ToArray(),
                    await File.ReadAllBytesAsync(Path.Combine(kibontas.FullName, allomany.Nev), TestContext.Current.CancellationToken));
            }
        }
        finally
        {
            // A kibontott fájlok csak olvashatók; törlés előtt írhatóvá tesszük őket.
            foreach (var fajl in mappa.EnumerateFiles("*", SearchOption.AllDirectories))
            {
                fajl.IsReadOnly = false;
            }

            mappa.Delete(recursive: true);
        }
    }

    private static List<Bejegyzes> Beolvas(byte[] bajtok)
    {
        using var gzip = new GZipStream(new MemoryStream(bajtok), CompressionMode.Decompress);
        using var olvaso = new TarReader(gzip);
        var eredmeny = new List<Bejegyzes>();
        while (olvaso.GetNextEntry(copyData: true) is { } bejegyzes)
        {
            using var tartalom = new MemoryStream();
            bejegyzes.DataStream?.CopyTo(tartalom);
            var gnu = Assert.IsType<GnuTarEntry>(bejegyzes);
            eredmeny.Add(new Bejegyzes(
                bejegyzes.Name,
                bejegyzes.EntryType,
                bejegyzes.Format,
                bejegyzes.Mode,
                bejegyzes.Uid,
                bejegyzes.Gid,
                gnu.UserName,
                gnu.GroupName,
                bejegyzes.ModificationTime,
                tartalom.ToArray()));
        }

        return eredmeny;
    }

    private static async Task<string> Tar(string munkakonyvtar, params string[] argumentumok)
    {
        var indito = new ProcessStartInfo("tar")
        {
            WorkingDirectory = munkakonyvtar,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var argumentum in argumentumok)
        {
            indito.ArgumentList.Add(argumentum);
        }

        using var folyamat = Process.Start(indito) ?? throw new InvalidOperationException("A tar nem indult el.");
        var kimenet = await folyamat.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        var hiba = await folyamat.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
        await folyamat.WaitForExitAsync(TestContext.Current.CancellationToken);

        Assert.True(folyamat.ExitCode == 0, $"tar {string.Join(' ', argumentumok)} hibakód {folyamat.ExitCode}: {hiba}");
        return kimenet;
    }

    private sealed record Bejegyzes(
        string Nev,
        TarEntryType Tipus,
        TarEntryFormat Formatum,
        UnixFileMode Mod,
        int Uid,
        int Gid,
        string Felhasznalo,
        string Csoport,
        DateTimeOffset Ido,
        byte[] Tartalom);
}
