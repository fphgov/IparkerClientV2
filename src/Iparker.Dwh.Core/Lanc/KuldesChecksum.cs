namespace Iparker.Dwh.Core.Lanc;

/// <summary>
/// Egy küldés checksumjai (BR-21, BR-22).
/// </summary>
/// <param name="Dwh">A feltöltés <c>checksum</c> mezője; üres csomagnál <see langword="null"/> (BR-21).</param>
/// <param name="KuldesLog">
/// A <c>KuldesLog.Checksum</c>-ba írandó érték: nem üres csomagnál ugyanaz, mint a <paramref name="Dwh"/>, üres
/// csomagnál az előző checksum (BR-22).
/// </param>
public readonly record struct KuldesChecksum(string? Dwh, string? KuldesLog);
