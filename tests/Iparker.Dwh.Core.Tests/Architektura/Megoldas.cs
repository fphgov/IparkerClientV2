using System.Xml.Linq;

namespace Iparker.Dwh.Core.Tests.Architektura;

/// <summary>A valódi megoldás: a <c>src/</c> alatti projektfájlok és a projekt-hivatkozásaik.</summary>
internal static class Megoldas
{
    private const string MegoldasFajl = "IparkerClientV2.slnx";

    public static IReadOnlyList<ProjektInfo> SrcProjektek()
    {
        var src = Path.Combine(GyokerKonyvtar(), "src");

        return Directory.GetFiles(src, "*.csproj", SearchOption.AllDirectories)
            .Select(Beolvas)
            .ToList();
    }

    private static string GyokerKonyvtar()
    {
        var konyvtar = new DirectoryInfo(AppContext.BaseDirectory);

        while (konyvtar is not null && !File.Exists(Path.Combine(konyvtar.FullName, MegoldasFajl)))
        {
            konyvtar = konyvtar.Parent;
        }

        return konyvtar?.FullName
            ?? throw new InvalidOperationException($"A(z) {MegoldasFajl} nem található a teszt könyvtára fölött.");
    }

    private static ProjektInfo Beolvas(string projektFajl)
    {
        var hivatkozasok = XDocument.Load(projektFajl)
            .Descendants("ProjectReference")
            .Select(elem => (string?)elem.Attribute("Include") ?? string.Empty)

            // A csproj Windows-os elválasztót használ; Linuxon a Path nem bontaná.
            .Select(utvonal => Path.GetFileNameWithoutExtension(utvonal.Replace('\\', '/')))
            .ToList();

        return new ProjektInfo(Path.GetFileNameWithoutExtension(projektFajl), hivatkozasok);
    }
}
