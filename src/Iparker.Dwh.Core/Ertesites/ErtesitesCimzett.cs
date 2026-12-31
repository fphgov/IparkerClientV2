namespace Iparker.Dwh.Core.Ertesites;

/// <summary>Az értesítések címzettcsoportja (SPEC 5.4); a címek csoportonként konfigurációból jönnek (SPEC 10).</summary>
public enum ErtesitesCimzett
{
    /// <summary>Üzemeltető (<c>Ertesites:Cimzettek:Uzemelteto</c>).</summary>
    Uzemelteto,

    /// <summary>Szakrendszergazda (<c>Ertesites:Cimzettek:Szakrendszergazda</c>).</summary>
    Szakrendszergazda,
}
