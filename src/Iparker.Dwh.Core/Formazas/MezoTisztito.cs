namespace Iparker.Dwh.Core.Formazas;

/// <summary>Szöveges mező tisztítása (BR-07a, R-14).</summary>
public static class MezoTisztito
{
    /// <summary>
    /// A <c>|</c> mezőelválasztót <c>;</c>-re, a <c>\r</c> és <c>\n</c> karaktert szóközre cseréli,
    /// hogy a mező ne csúsztassa el az oszlopokat és a sorokat (BR-07, BR-07a).
    /// </summary>
    public static string Tisztit(string ertek)
    {
        ArgumentNullException.ThrowIfNull(ertek);
        if (ertek.AsSpan().IndexOfAny('|', '\r', '\n') < 0)
        {
            return ertek;
        }

        return string.Create(ertek.Length, ertek, static (cel, forras) =>
        {
            for (var i = 0; i < forras.Length; i++)
            {
                cel[i] = forras[i] switch
                {
                    '|' => ';',
                    '\r' or '\n' => ' ',
                    var c => c,
                };
            }
        });
    }
}
