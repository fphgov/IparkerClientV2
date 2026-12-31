using Cronos;

namespace Iparker.Dwh.Core.Utemezes;

/// <summary>
/// Egy ütemezett feladat időpontjai: ötmezős cron kifejezés az üzleti időzónában (SPEC 9.4/1, 10: <c>Utemezes:*</c>,
/// D-12). Az időpontok időzóna-tudatosak: a nyári időszámítás kezdetekor nem létező helyi időpont az átállás utáni
/// első pillanatra esik, az őszi átálláskor kétszer előforduló időpont egyszer fut (Cronos).
/// </summary>
public sealed class Utemterv
{
    private readonly CronExpression _kifejezes;

    private Utemterv(CronExpression kifejezes, TimeZoneInfo zona)
    {
        _kifejezes = kifejezes;
        Zona = zona;
    }

    /// <summary>Az üzleti időzóna.</summary>
    public TimeZoneInfo Zona { get; }

    /// <summary>Az ütemterv a cron kifejezésből.</summary>
    /// <param name="cron">Ötmezős cron kifejezés (perc, óra, nap, hónap, a hét napja), pl. <c>30 1 * * *</c>.</param>
    /// <param name="zona">Az üzleti időzóna (alapértelmezés Europe/Budapest).</param>
    /// <exception cref="ArgumentException">A kifejezés hibás.</exception>
    public static Utemterv Letrehoz(string cron, TimeZoneInfo zona)
    {
        ArgumentNullException.ThrowIfNull(zona);
        if (!Ertelmez(cron, out var kifejezes))
        {
            throw new ArgumentException("Hibás cron kifejezés (öt mező: perc óra nap hónap hét napja).", nameof(cron));
        }

        return new Utemterv(kifejezes, zona);
    }

    /// <summary>A kifejezés érvényes ötmezős cron kifejezés-e (a konfiguráció ellenőrzéséhez, SPEC 10).</summary>
    /// <param name="cron">A kifejezés.</param>
    public static bool Ervenyes(string? cron) => Ertelmez(cron, out _);

    /// <summary>Az első esedékes időpont <paramref name="utan"/> után (azt nem számítva); ha nincs több, <c>null</c>.</summary>
    /// <param name="utan">Az időpont, amely után keresünk.</param>
    public DateTimeOffset? Kovetkezo(DateTimeOffset utan) => _kifejezes.GetNextOccurrence(utan, Zona, inclusive: false);

    /// <summary>
    /// Az üzleti nap (<paramref name="most"/> napja az időzónában) utolsó esedékes időpontja, amely már elmúlt
    /// (<paramref name="most"/>-ot is beleértve); ha ma még nem volt, <c>null</c>. Az induláskori pótláshoz (0.19).
    /// </summary>
    /// <param name="most">A jelen időpont.</param>
    public DateTimeOffset? MaiElmult(DateTimeOffset most)
    {
        var napKezdete = NapKezdete(most);
        return _kifejezes.GetOccurrences(napKezdete, most, Zona, fromInclusive: true, toInclusive: true)
            .Cast<DateTimeOffset?>()
            .LastOrDefault();
    }

    /// <summary>Az időpont üzleti napja az időzónában.</summary>
    /// <param name="idopont">Az időpont.</param>
    public DateOnly Nap(DateTimeOffset idopont) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(idopont, Zona).DateTime);

    private static bool Ertelmez(string? cron, out CronExpression kifejezes)
    {
        // Csak az ötmezős (másodperc nélküli) forma: a SPEC 10 alapértékei ilyenek.
        return CronExpression.TryParse(cron?.Trim() ?? string.Empty, CronFormat.Standard, out kifejezes!);
    }

    // A nap első pillanata az időzónában. Ha az éjfél egy átállás miatt nem létezik, a nap első létező pillanata.
    private DateTimeOffset NapKezdete(DateTimeOffset idopont)
    {
        var ejfel = Nap(idopont).ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        while (Zona.IsInvalidTime(ejfel))
        {
            ejfel = ejfel.AddMinutes(1);
        }

        // Kétértelmű éjfélnél (őszi átállás éjfélkor) a korábbi, nagyobb eltolású pillanat.
        var eltolas = Zona.IsAmbiguousTime(ejfel) ? Zona.GetAmbiguousTimeOffsets(ejfel).Max() : Zona.GetUtcOffset(ejfel);
        return new DateTimeOffset(ejfel, eltolas);
    }
}
