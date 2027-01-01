using System.ComponentModel.DataAnnotations;
using Iparker.Dwh.Core.Indulas;
using Microsoft.Extensions.Options;

namespace Iparker.Dwh.Worker.Beallitasok;

/// <summary>
/// A DWH-gateway beállításai (SPEC 10: <c>Dwh:*</c>). Az endpoint és a token csak környezetenkénti konfigurációból vagy
/// titokból jöhet (R-04, NFR-10); az endpoint és a környezet egyezését a <see cref="DwhKornyezetEllenorzes"/> ellenőrzi (NFR-05).
/// </summary>
public sealed class DwhOptions
{
    /// <summary>A konfigurációs szekció.</summary>
    public const string Szekcio = "Dwh";

    /// <summary>A környezet: <c>TESZT</c> vagy <c>ELES</c> (D-05).</summary>
    [Required]
    [RegularExpression("^(TESZT|ELES)$")]
    public string Kornyezet { get; set; } = string.Empty;

    /// <summary>A gateway szolgáltatás címe (abszolút https; SPEC 4).</summary>
    [Required]
    public string Endpoint { get; set; } = string.Empty;

    /// <summary>A gateway token (JWT). Titok (NFR-10).</summary>
    [Required]
    public string Token { get; set; } = string.Empty;

    /// <summary>A tenant azonosítója (GUID, NY-13).</summary>
    [Required]
    public string TenantId { get; set; } = string.Empty;

    /// <summary>A PIR-szám.</summary>
    [Required]
    [RegularExpression("^[0-9]+$")]
    public string Pir { get; set; } = string.Empty;

    /// <summary>A feladó azonosítója.</summary>
    [Required]
    [RegularExpression("^[0-9]+$")]
    public string Felado { get; set; } = string.Empty;

    /// <summary>A fájlverzió.</summary>
    [Required]
    public string FajlVerzio { get; set; } = string.Empty;

    /// <summary>A deperszonalizálás verziója.</summary>
    [Required]
    public string DeperszonVerzio { get; set; } = string.Empty;

    /// <summary>A feltöltés beállításai.</summary>
    [ValidateObjectMembers]
    public DwhFeltoltesOptions Feltoltes { get; set; } = new();

    /// <summary>A TLS beállításai (BR-65b).</summary>
    [ValidateObjectMembers]
    public DwhTlsOptions Tls { get; set; } = new();

    /// <summary>Egy feltöltés időkorlátja másodpercben.</summary>
    [Range(1, 86400)]
    public int FeltoltesIdokorlatMp { get; set; } = 300;

    /// <summary>A forrásgenerált ellenőrzésen túli szabályok; a hibaüzenet csak a kulcsot nevezi meg, értéket nem.</summary>
    internal static ValidateOptionsResult Kiegeszito(DwhOptions o)
    {
        var hibak = new List<string>();
        if (!Uri.TryCreate(o.Endpoint, UriKind.Absolute, out var cim) || cim.Scheme != Uri.UriSchemeHttps)
        {
            hibak.Add("Dwh:Endpoint: abszolút https cím kell.");
        }

        if (!string.IsNullOrWhiteSpace(o.Token))
        {
            try
            {
                DwhToken.Lejarat(o.Token);
            }
            catch (FormatException)
            {
                // A token titok: az üzenet csak a kulcsot nevezi meg (NFR-10).
                hibak.Add("Dwh:Token: JWT kell, a payloadban exp mezővel (SPEC 7.1).");
            }
        }

        if (!Guid.TryParse(o.TenantId, out _))
        {
            hibak.Add("Dwh:TenantId: GUID kell.");
        }

        return hibak.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(hibak);
    }
}
