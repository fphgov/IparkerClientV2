using System.Data.Common;
using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Indulas;
using Iparker.Dwh.Core.Zarolas;

namespace Iparker.Dwh.Worker.Indulas;

/// <summary>
/// A megszakadt küldések felismerése induláskor (BR-55, FR-06): a <see cref="MegszakadtFelismeres"/> eredményének
/// naplózása. Az értesítés e-mailje a T-3.15 (FR-40) dolga.
/// </summary>
internal sealed partial class MegszakadtKuldesLepes(MegszakadtFelismeres felismeres, ILogger<MegszakadtKuldesLepes> logger) : IIndulasiLepes
{
    /// <summary>Ennyit vár a küldési zárra; foglalt zárnál a felismerés kimarad.</summary>
    public static readonly TimeSpan ZarVarakozas = TimeSpan.FromSeconds(10);

    public async Task VegrehajtAsync(CancellationToken cancellationToken)
    {
        MegszakadtFelismeresEredmeny eredmeny;
        try
        {
            eredmeny = await felismeres.FelismerAsync(ZarVarakozas, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is DbException or KuldesiZarHibaException)
        {
            throw new IndulasiHibaException("Megszakadt küldések", "A megszakadt küldések felismerése adatbázis-hiba miatt nem futott le (BR-55).", ex);
        }

        if (eredmeny.ZarFoglaltVolt)
        {
            ZarFoglaltNaplo(ZarVarakozas.TotalSeconds);
            return;
        }

        foreach (var feladat in eredmeny.LezartFeladatok)
        {
            FeladatLezarvaNaplo(feladat);
        }

        foreach (var kuldes in eredmeny.Kuldesek)
        {
            if (kuldes.RegiStatusz == FolyamatStatusz.KuldesInditasa)
            {
                FeltoltesNaplo(kuldes.KuldesLogId, kuldes.AdatkorId);
            }
            else
            {
                ElokeszitesNaplo(kuldes.KuldesLogId, kuldes.AdatkorId);
            }
        }

        foreach (var kuldesLogId in eredmeny.Utkozottek)
        {
            UtkozesNaplo(kuldesLogId);
        }
    }

    [LoggerMessage(
        EventId = IndulasEsemenyek.MegszakadtZarFoglalt,
        Level = LogLevel.Warning,
        Message = "A küldési zár {VarakozasMp} mp alatt sem szabadult fel: a megszakadt küldések felismerése kimaradt, a következő futás dönt (BR-55, BR-70).")]
    private partial void ZarFoglaltNaplo(double varakozasMp);

    [LoggerMessage(
        EventId = IndulasEsemenyek.FeladatLezarva,
        Level = LogLevel.Warning,
        Message = "A {KuldesFeladatId} feladat a worker leállása miatt félbemaradt; Hibas állapotba lezárva (BR-55).")]
    private partial void FeladatLezarvaNaplo(int kuldesFeladatId);

    [LoggerMessage(
        EventId = IndulasEsemenyek.MegszakadtElokeszites,
        Level = LogLevel.Warning,
        Message = "A {KuldesLogId} küldés ({Adatkor}) csomagelőkészítés közben megszakadt: 901. A feltöltés nem kezdődött el, a következő küldés folytatódhat (BR-55).")]
    private partial void ElokeszitesNaplo(int kuldesLogId, int adatkor);

    [LoggerMessage(
        EventId = IndulasEsemenyek.MegszakadtFeltoltes,
        Level = LogLevel.Error,
        Message = "A {KuldesLogId} küldés ({Adatkor}) feltöltés közben megszakadt: 901. Nem tudható, megkapta-e a DWH a csomagot; az adatkör lánca admin döntésig blokkolt (BR-55, FR-15, SPEC 14.4).")]
    private partial void FeltoltesNaplo(int kuldesLogId, int adatkor);

    [LoggerMessage(
        EventId = IndulasEsemenyek.MegszakadtUtkozes,
        Level = LogLevel.Warning,
        Message = "A {KuldesLogId} küldés állapota a felismerés közben megváltozott, nem lett 901; fut-e a régi kliens (BR-71)?")]
    private partial void UtkozesNaplo(int kuldesLogId);
}
