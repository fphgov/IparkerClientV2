using Microsoft.Extensions.Options;

namespace Iparker.Dwh.Worker.Beallitasok;

/// <summary>
/// Az Infrastructure-ben már meglévő, konstruktorban ellenőrző beállítás-recordok (pl. <c>DepersonBeallitasok</c>)
/// szabályainak átvétele az Options-ellenőrzésbe, hogy a szabályok ne kettőződjenek meg.
/// </summary>
internal static class BeallitasEllenorzes
{
    /// <summary>
    /// Létrehozza a recordot; ha a konstruktor <see cref="ArgumentException"/>-t dob, a szekció nevével és az üzenettel
    /// bukik. Az Infrastructure üzenetei értéket (címet, titkot) nem tartalmaznak.
    /// </summary>
    public static ValidateOptionsResult Ellenoriz<T>(string szekcio, Func<T> letrehoz)
    {
        try
        {
            _ = letrehoz();
            return ValidateOptionsResult.Success;
        }
        catch (ArgumentException ex)
        {
            return ValidateOptionsResult.Fail($"{szekcio}: {ex.Message}");
        }
    }
}
