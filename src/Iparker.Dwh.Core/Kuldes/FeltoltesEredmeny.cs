namespace Iparker.Dwh.Core.Kuldes;

/// <summary>Az <see cref="IDwhFeltolto"/> kimenete (6.9, BR-57, BR-60, BR-61).</summary>
public abstract record FeltoltesEredmeny
{
    private FeltoltesEredmeny()
    {
    }

    /// <summary>A DWH átvette a csomagot (átvételi elismervény) → 3.</summary>
    /// <param name="DocumentId">A DWH <c>documentId</c>-ja (<c>KuldesLog.UzenetAzonosito</c>).</param>
    /// <param name="VarhatoAllapotValtozasSec">A <c>varhatoAllapotValtozasSec</c> (<c>KuldesLog.VarakozasiIdo</c>, BR-62).</param>
    public sealed record Atvett(string DocumentId, int? VarhatoAllapotValtozasSec) : FeltoltesEredmeny;

    /// <summary>A DWH válaszolt, és elutasította (SOAP fault, BR-60a; nem átmeneti hiba) → 60.</summary>
    /// <param name="Ok">A fault szövege; személyes adatot nem tartalmaz.</param>
    public sealed record Elutasitva(string Ok) : FeltoltesEredmeny;

    /// <summary>
    /// A DWH „A csomag már létezik.” faulttal utasította el (BR-60b, BR-14). Válasz nélküli kísérlet után a csomag
    /// valószínűleg az előző kísérletben megérkezett → 901 (admin döntés); egyébként a BR-14 sérült (programhiba) → 60 és
    /// riasztás.
    /// </summary>
    /// <param name="Ok">Az összegzés a fault szövegével.</param>
    /// <param name="ElozoKiserletValaszNelkul">Volt-e korábbi, válasz nélkül maradt kísérlet (BR-57).</param>
    public sealed record MarLetezik(string Ok, bool ElozoKiserletValaszNelkul) : FeltoltesEredmeny;

    /// <summary>Egyik kísérlet sem jutott el a szerverig (DNS, TCP-kapcsolódás, TLS, BR-61) → 60.</summary>
    /// <param name="Ok">A hiba oka.</param>
    public sealed record NemJutottEl(string Ok) : FeltoltesEredmeny;

    /// <summary>Legalább egy kísérletnél a kérés elment, de válasz nem jött (timeout, kapcsolatbontás) → 903 (BR-57).</summary>
    /// <param name="Ok">A hiba oka.</param>
    public sealed record Bizonytalan(string Ok) : FeltoltesEredmeny;
}
