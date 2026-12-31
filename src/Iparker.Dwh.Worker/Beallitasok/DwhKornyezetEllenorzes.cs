using Iparker.Dwh.Core.Indulas;
using Microsoft.Extensions.Options;

namespace Iparker.Dwh.Worker.Beallitasok;

/// <summary>
/// A <c>Dwh:Kornyezet</c> és a <c>Dwh:Endpoint</c> egyezése (NFR-05, SPEC 4): a konfiguráció ellenőrzésének része, így
/// eltérésnél a worker el sem indul. Fejlesztői (<c>Development</c>) környezetben a <c>TESZT</c> loopback címet is elfogad
/// (WireMock-os fake, SPEC 15.4); az <c>ELES</c> soha.
/// </summary>
internal sealed class DwhKornyezetEllenorzes(IHostEnvironment kornyezet) : IValidateOptions<DwhOptions>
{
    public ValidateOptionsResult Validate(string? name, DwhOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        // Az érvénytelen címet és környezetet a többi ellenőrzés jelzi; itt csak az egyezés.
        if (!Uri.TryCreate(options.Endpoint, UriKind.Absolute, out var cim)
            || cim.Scheme != Uri.UriSchemeHttps
            || options.Kornyezet is not (KornyezetSzabaly.Teszt or KornyezetSzabaly.Eles))
        {
            return ValidateOptionsResult.Skip;
        }

        var hiba = KornyezetSzabaly.Hiba(options.Kornyezet, cim, kornyezet.IsDevelopment());
        return hiba is null ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(hiba);
    }
}
