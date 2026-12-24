using Iparker.Dwh.Core.Allapot;
using static Iparker.Dwh.Core.Eloellenorzes.DwhHibakod;

namespace Iparker.Dwh.Core.Hibakezeles;

/// <summary>
/// A DWH-hibák újrakezdési pontja (BR-64a, pontosítás 0.12). A leképezés a hibakód-katalógus (v4.1) minden
/// felhasználói (<c>F</c>) kódjára kiterjed; csak a kódon múlik, a programon nem. A <c>DwhHibakod</c> törzstábla
/// feltöltése (T-3.1) és a kézikönyv hibaelhárítási táblázata ebből készül.
/// </summary>
public static class UjrakezdesiPontok
{
    /// <summary>
    /// A <c>DWHFileService</c> SOAP faultjainak (kód nélküli metaadat-hibák) újrakezdési pontja (BR-60a).
    /// </summary>
    public const UjrakezdesiPont SoapFault = UjrakezdesiPont.Tomorites;

    /// <summary>
    /// Ahonnan a worker ténylegesen javít: mindig teljes újraépítéssel, a leválogatástól, mert ez minden pontot lefed
    /// (BR-64a).
    /// </summary>
    public const UjrakezdesiPont Javitas = UjrakezdesiPont.Levalogatas;

    /// <summary>
    /// A DWH hibakód újrakezdési pontja, vagy <c>null</c>, ha a kódnak nincs feladó oldali újrakezdési pontja: a
    /// katalógus technikai (<c>T</c>) kódjai a DWH oldali feldolgozás hibái (DWH support), és ide tartozik az ismeretlen
    /// kód is.
    /// </summary>
    public static UjrakezdesiPont? Kodhoz(int kod) => kod switch
    {
        // Metaadat és fájltípus alapú ellenőrzés.
        NemKibonthato or Checksum or Kicsomagolas => UjrakezdesiPont.Tomorites,

        // Vírusellenőrzés és formátum; a név és a Deperson-verzió is a kiöntéskor dől el.
        Oszlopszerkezet or Sorvegjel or VirusEllenorzesHiba or Virus or OszlopFormatum or Nev or Karakterkodolas
            or DepersonVerzio => UjrakezdesiPont.Kiontes,

        // Naplófájl alapú ellenőrzés.
        NincsNaplo or AllomanySzam or NaploSorszam or HianyzoAllomany or NaploFormatum => UjrakezdesiPont.NaploElallitas,

        // Adattartalom (Data lake) és SSIS.
        Egyediseg or UrlapIdoszakKezdete or Eloellenorzes.DwhHibakod.Idoszak or UresKulcsmezo or Azonositok or UrlapPirAzon
            or TesztPrefix or ElsoCsakOsfeltoltes or OsfeltoltesCsakElso or FolyamatStatusz.HibasIdoIntervallum
            or IdoszakEvElso or IdoszakPentek or IdoszakHoVege or FolyamatStatusz.CsomagHibas
            => UjrakezdesiPont.Levalogatas,

        _ => null,
    };
}
