using System.Diagnostics.CodeAnalysis;

namespace Iparker.Dwh.Core.Feladat;

/// <summary>
/// A <c>KuldesFeladat.Tipus</c> szövegének beolvasása (8.2, 8.3).
/// </summary>
public static class FeladatTipusok
{
    /// <summary>
    /// Beolvassa a DB-ben tárolt típusnevet. Csak a pontos (kis- és nagybetűre is egyező) név érvényes; szám vagy
    /// ismeretlen név nem.
    /// </summary>
    /// <param name="szoveg">A <c>Tipus</c> oszlop értéke.</param>
    /// <param name="tipus">A típus, ha a név ismert.</param>
    /// <returns><see langword="true"/>, ha a név ismert.</returns>
    public static bool TryOlvas(string? szoveg, [NotNullWhen(true)] out FeladatTipus? tipus)
    {
        foreach (var t in Enum.GetValues<FeladatTipus>())
        {
            if (string.Equals(t.ToString(), szoveg, StringComparison.Ordinal))
            {
                tipus = t;
                return true;
            }
        }

        tipus = null;
        return false;
    }
}
