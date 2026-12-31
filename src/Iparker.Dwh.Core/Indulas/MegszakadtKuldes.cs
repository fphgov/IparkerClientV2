namespace Iparker.Dwh.Core.Indulas;

/// <summary>Egy 901 állapotba váltott küldés.</summary>
/// <param name="KuldesLogId">A küldés.</param>
/// <param name="AdatkorId">Az adatkör.</param>
/// <param name="RegiStatusz">Az előző állapot: 1 (a feltöltés nem kezdődött el) vagy 2 (a DWH megkaphatta a csomagot).</param>
public sealed record MegszakadtKuldes(int KuldesLogId, int AdatkorId, int RegiStatusz);
