using System.Formats.Tar;
using System.IO.Compression;
using Iparker.Dwh.Core.Csomag;

namespace Iparker.Dwh.Infrastructure.Csomag;

/// <summary>
/// tar.gz író <c>System.Formats.Tar</c>-ral és <c>GZipStream</c>-mel, a memóriában (BR-09a, SPEC 9.3). GNU fejléc, mint a
/// régi kliens SharpZipLib-je; könyvtárbejegyzés nincs; a fájlok <c>0440</c> jogosultságúak, <c>uid/gid</c> 0, üres
/// felhasználó- és csoportnév (a gép felhasználóneve nem kerül bele).
/// </summary>
public sealed class TarGzIro : ITarGzIro
{
    /// <summary>A fájlok jogosultsága: <c>0440</c> (r--r-----).</summary>
    public const UnixFileMode Jogosultsag = UnixFileMode.UserRead | UnixFileMode.GroupRead;

    public byte[] Ir(IReadOnlyList<CsomagAllomany> allomanyok, DateTimeOffset idopont)
    {
        var sorrend = CsomagAllomanyEllenorzes.Ellenoriz(allomanyok);

        using var kimenet = new MemoryStream();
        using (var gzip = new GZipStream(kimenet, CompressionLevel.Optimal, leaveOpen: true))
        using (var tar = new TarWriter(gzip, TarEntryFormat.Gnu, leaveOpen: true))
        {
            foreach (var allomany in sorrend)
            {
                using var adat = new MemoryStream(allomany.Tartalom.ToArray(), writable: false);
                var bejegyzes = new GnuTarEntry(TarEntryType.RegularFile, allomany.Nev)
                {
                    Mode = Jogosultsag,
                    Uid = 0,
                    Gid = 0,
                    UserName = string.Empty,
                    GroupName = string.Empty,
                    ModificationTime = idopont,
                    AccessTime = idopont,
                    ChangeTime = idopont,
                    DataStream = adat,
                };
                tar.WriteEntry(bejegyzes);
            }
        }

        return kimenet.ToArray();
    }
}
