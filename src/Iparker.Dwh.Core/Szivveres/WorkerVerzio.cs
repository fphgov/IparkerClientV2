namespace Iparker.Dwh.Core.Szivveres;

/// <summary>A worker verziója a <c>WorkerAllapot.Verzio</c> oszlophoz (SPEC 8.2: <c>varchar(50)</c>).</summary>
public static class WorkerVerzio
{
    /// <summary>A <c>Verzio</c> oszlop hossza.</summary>
    public const int Hossz = 50;

    /// <summary>
    /// A MinVer-verzió a <c>+</c> utáni build-metaadat (commit hash) nélkül, legfeljebb <see cref="Hossz"/> karakter;
    /// hiányzó verziónál <c>?</c>.
    /// </summary>
    /// <param name="informacios">Az <c>AssemblyInformationalVersion</c> értéke.</param>
    public static string Tisztit(string? informacios)
    {
        var verzio = informacios?.Split('+', 2)[0].Trim();
        if (string.IsNullOrEmpty(verzio))
        {
            return "?";
        }

        return verzio.Length > Hossz ? verzio[..Hossz] : verzio;
    }
}
