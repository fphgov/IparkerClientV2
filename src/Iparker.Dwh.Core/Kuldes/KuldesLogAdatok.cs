namespace Iparker.Dwh.Core.Kuldes;

/// <summary>
/// Az állapotváltással együtt írt <c>KuldesLog</c> mezők (pl. a feltöltés után a <c>documentId</c>, a feladás ideje és
/// a várakozási idő). A <see langword="null"/> mező nem változik.
/// </summary>
/// <param name="UzenetAzonosito">A DWH <c>documentId</c>-ja (BR-59: az egyeztetés jelölése is).</param>
/// <param name="FeladasIdopontja">A feltöltés ideje; helyi időként tárolódik (SPEC 8, 0.14).</param>
/// <param name="VarakozasiIdo">A DWH <c>varhatoAllapotValtozasSec</c> értéke.</param>
/// <param name="Checksum">A <c>KuldesLog.Checksum</c> értéke (BR-22, BR-59a).</param>
/// <param name="Fajlnev">A csomagnév.</param>
/// <param name="Ures">Üres csomag (BR-21).</param>
public sealed record KuldesLogAdatok(
    string? UzenetAzonosito = null,
    DateTimeOffset? FeladasIdopontja = null,
    int? VarakozasiIdo = null,
    string? Checksum = null,
    string? Fajlnev = null,
    bool? Ures = null);
