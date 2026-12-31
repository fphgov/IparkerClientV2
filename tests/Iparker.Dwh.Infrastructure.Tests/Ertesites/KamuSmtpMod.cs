namespace Iparker.Dwh.Infrastructure.Tests.Ertesites;

/// <summary>A kamu SMTP-szerver viselkedése.</summary>
internal enum KamuSmtpMod
{
    /// <summary>Mindent elfogad, és rögzíti a levelet.</summary>
    Elfogad,

    /// <summary>A címzettet 550-nel elutasítja.</summary>
    CimzettetElutasit,

    /// <summary>Fogadja a kapcsolatot, de nem válaszol (időtúllépés).</summary>
    Hallgat,
}
