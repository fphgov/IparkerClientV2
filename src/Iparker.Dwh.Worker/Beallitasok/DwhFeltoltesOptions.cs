using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace Iparker.Dwh.Worker.Beallitasok;

/// <summary>A feltöltés beállításai (SPEC 10: <c>Dwh:Feltoltes:*</c>).</summary>
public sealed class DwhFeltoltesOptions
{
    /// <summary>A feltöltési kísérletek legnagyobb száma (BR-61).</summary>
    [Range(1, 100)]
    public int MaxProbalkozas { get; set; } = 5;
}
