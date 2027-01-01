namespace Iparker.Dwh.Core.Feladat;

/// <summary>A feldolgozó egy körének eredménye.</summary>
public abstract record FeldolgozasEredmeny
{
    private FeldolgozasEredmeny()
    {
    }

    /// <summary>A küldési zár foglalt (BR-70); feladat nem került kivételre.</summary>
    public static FeldolgozasEredmeny ZarFoglalt { get; } = new Semmi(true);

    /// <summary>Nincs várakozó feladat.</summary>
    public static FeldolgozasEredmeny NincsFeladat { get; } = new Semmi(false);

    /// <summary>Nem volt feldolgozható feladat.</summary>
    /// <param name="Foglalt">A zár foglalt volt.</param>
    public sealed record Semmi(bool Foglalt) : FeldolgozasEredmeny;

    /// <summary>Egy feladat feldolgozva.</summary>
    /// <param name="Feladat">A kivett feladat.</param>
    /// <param name="Kimenet">A kimenetel.</param>
    /// <param name="Lezaras">A lezárás (végállapot, üzenet, küldés).</param>
    /// <param name="ElutasitasOkai">Az elutasítás okai (<see cref="FeladatKimenet.Ervenytelen"/>); egyébként üres.</param>
    /// <param name="Kivetel">A végrehajtás kivétele (<see cref="FeladatKimenet.Kivetel"/>, <see cref="FeladatKimenet.Megszakitva"/>).</param>
    /// <param name="Lezarva">A lezárás kiíródott; hamis, ha a feladat közben már nem <see cref="FeladatAllapot.Fut"/> volt.</param>
    public sealed record Feldolgozva(
        KivettFeladat Feladat,
        FeladatKimenet Kimenet,
        FeladatLezaras Lezaras,
        IReadOnlyList<FeladatHibaOka> ElutasitasOkai,
        Exception? Kivetel,
        bool Lezarva) : FeldolgozasEredmeny;
}
