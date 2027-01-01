using System.Globalization;
using Iparker.Dwh.Core.Statusz;

namespace Iparker.Dwh.Core.Kapcsolatteszt;

/// <summary>
/// A kapcsolatteszt DWH-lépése (FR-16, 0.27): egyetlen <c>GetDocumentStatus</c> a legutóbbi ismert <c>documentId</c>-ra,
/// újrapróbálás nélkül. A válasz csak azt igazolja, hogy a gateway elérhető és a token elfogadott; a küldés állapota
/// nem változik.
/// </summary>
/// <param name="repo">A kapcsolatteszt adatbázis-igényei.</param>
/// <param name="dwh">A DWH státuszlekérdezése.</param>
public sealed class DwhKapcsolatProba(IKapcsolattesztRepository repo, IDwhStatusz dwh) : IKapcsolatProba
{
    /// <summary>Az üzenet, ha nincs documentId-val rendelkező küldés.</summary>
    public const string NincsDokumentumUzenet = "Nem végezhető: nincs documentId-val rendelkező küldés.";

    private readonly IKapcsolattesztRepository _repo = repo ?? throw new ArgumentNullException(nameof(repo));
    private readonly IDwhStatusz _dwh = dwh ?? throw new ArgumentNullException(nameof(dwh));

    public KapcsolattesztLepes Lepes => KapcsolattesztLepes.Dwh;

    public async Task<ProbaEredmeny> ProbaAsync(CancellationToken cancellationToken)
    {
        if (await _repo.UtolsoDokumentumAsync(cancellationToken).ConfigureAwait(false) is not { } dokumentum)
        {
            return ProbaEredmeny.Hiba(NincsDokumentumUzenet);
        }

        return await _dwh.StatuszAsync(dokumentum.DocumentId, cancellationToken).ConfigureAwait(false) switch
        {
            StatuszValasz.Megjott m => ProbaEredmeny.Ok(string.Create(
                CultureInfo.InvariantCulture,
                $"A DWH válaszolt (KuldesLogId {dokumentum.KuldesLogId}, státuszkód {DwhStatuszErtelmezes.Kod(m.Szoveg)}).")),
            StatuszValasz.Sikertelen { Hiba: var h } => ProbaEredmeny.Hiba(string.Create(
                CultureInfo.InvariantCulture,
                $"A DWH nem válaszolt (KuldesLogId {dokumentum.KuldesLogId}): {h.Jelleg}{(h.HttpStatusz is { } s ? " HTTP " + s : string.Empty)}, {h.Ok}")),
            _ => throw new InvalidOperationException("Ismeretlen StatuszValasz."),
        };
    }
}
