using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace Iparker.Dwh.Worker.Beallitasok;

/// <summary>A feladatfeldolgozó beállításai (SPEC 9.4/2, 10: <c>Feladat:*</c>).</summary>
public sealed class FeladatOptions
{
    /// <summary>A konfigurációs szekció.</summary>
    public const string Szekcio = "Feladat";

    /// <summary>A várakozó feladatok lekérdezésének időköze másodpercben.</summary>
    [Range(1, 3600)]
    public int LekerdezesiIdokozMp { get; set; } = 20;
}
