namespace Iparker.Dwh.Core.Idoszak;

/// <summary>
/// Az üzleti nap meghatározása explicit időzónában (NFR-20). A futtató gép helyi időzónája nem számít.
/// </summary>
public static class UzletiNap
{
    /// <summary>
    /// A megadott időzóna szerinti mai nap.
    /// </summary>
    /// <param name="ido">Az idő forrása (tesztben rögzített).</param>
    /// <param name="zona">Az üzleti időzóna (a <c>Utemezes:Idozona</c>, alapértelmezés Europe/Budapest).</param>
    public static DateOnly Ma(TimeProvider ido, TimeZoneInfo zona)
    {
        ArgumentNullException.ThrowIfNull(ido);
        ArgumentNullException.ThrowIfNull(zona);

        var helyi = TimeZoneInfo.ConvertTime(ido.GetUtcNow(), zona);
        return DateOnly.FromDateTime(helyi.DateTime);
    }

    /// <summary>
    /// A megadott időzóna szerinti tegnapi nap: a küldhető időszak legkésőbbi vége (BR-10, BR-15).
    /// </summary>
    /// <param name="ido">Az idő forrása (tesztben rögzített).</param>
    /// <param name="zona">Az üzleti időzóna (a <c>Utemezes:Idozona</c>, alapértelmezés Europe/Budapest).</param>
    public static DateOnly Tegnap(TimeProvider ido, TimeZoneInfo zona) => Ma(ido, zona).AddDays(-1);
}
