using Iparker.Dwh.Core.Hibakezeles;

namespace Iparker.Dwh.Core.Kuldes;

/// <summary>Egy feltöltési kísérlet kimenete (BR-57, BR-60, BR-61).</summary>
public abstract record FeltoltesKiserletEredmeny
{
    private FeltoltesKiserletEredmeny()
    {
    }

    /// <summary>A DWH átvette a csomagot (átvételi elismervény).</summary>
    /// <param name="DocumentId">A DWH <c>documentId</c>-ja.</param>
    /// <param name="VarhatoAllapotValtozasSec">A <c>varhatoAllapotValtozasSec</c>.</param>
    public sealed record Atvett(string DocumentId, int? VarhatoAllapotValtozasSec) : FeltoltesKiserletEredmeny;

    /// <summary>A szerver válaszolt, de hibával: SOAP fault, HTTP 4xx vagy 5xx, SOAP-kommunikációs hiba.</summary>
    /// <param name="Jelleg">A hiba jellege (BR-60).</param>
    /// <param name="HttpStatusz">A HTTP-státusz, <see cref="HibaJelleg.HttpStatusz"/> jellegnél.</param>
    /// <param name="Ok">A hiba oka; személyes adatot és titkot nem tartalmaz.</param>
    public sealed record Valaszolt(HibaJelleg Jelleg, int? HttpStatusz, string Ok) : FeltoltesKiserletEredmeny;

    /// <summary>A kérés nem jutott el a szerverig: DNS, TCP-kapcsolódás, TLS (BR-65e).</summary>
    /// <param name="Jelleg">A hiba jellege: <see cref="HibaJelleg.HalozatiHiba"/> vagy <see cref="HibaJelleg.Hitelesites"/>.</param>
    /// <param name="Ok">A hiba oka.</param>
    public sealed record NemJutottEl(HibaJelleg Jelleg, string Ok) : FeltoltesKiserletEredmeny;

    /// <summary>A kérés elment, de válasz nem jött: időtúllépés, kapcsolatbontás (BR-57).</summary>
    /// <param name="Ok">A hiba oka.</param>
    public sealed record ValaszNelkul(string Ok) : FeltoltesKiserletEredmeny;
}
