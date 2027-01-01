namespace Iparker.Dwh.Core.Kapcsolatteszt;

/// <summary>
/// A kapcsolatteszt egy lépése (FR-16). Csak olvas: állapotot nem vált, a küldési táblákat nem írja. A várt hibát
/// (elérhetetlenség, elutasítás) eredményként adja vissza; kivétel csak programhiba. Az időkorlátot a
/// <see cref="KapcsolattesztFuttatas"/> adja a megszakítással.
/// </summary>
public interface IKapcsolatProba
{
    /// <summary>A lépés; lépésenként legfeljebb egy próba lehet.</summary>
    KapcsolattesztLepes Lepes { get; }

    /// <summary>Elvégzi a próbát.</summary>
    /// <param name="cancellationToken">Megszakítás: a leállítás vagy a lépés időkorlátja.</param>
    Task<ProbaEredmeny> ProbaAsync(CancellationToken cancellationToken);
}
