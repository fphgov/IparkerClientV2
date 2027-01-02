using System.Net;
using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Csomag;
using Iparker.Dwh.Core.Deperszonalizalas;
using Iparker.Dwh.Core.Egyeztetes;
using Iparker.Dwh.Core.Ertesites;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Indulas;
using Iparker.Dwh.Core.Kapcsolatteszt;
using Iparker.Dwh.Core.Kuldes;
using Iparker.Dwh.Core.Levalogatas;
using Iparker.Dwh.Core.Statusz;
using Iparker.Dwh.Core.Szivveres;
using Iparker.Dwh.Core.Zarolas;
using Iparker.Dwh.Infrastructure.Adatbazis;
using Iparker.Dwh.Infrastructure.Csomag;
using Iparker.Dwh.Infrastructure.Deperszonalizalas;
using Iparker.Dwh.Infrastructure.Ertesites;
using Iparker.Dwh.Infrastructure.Feladat;
using Iparker.Dwh.Infrastructure.Kapcsolatteszt;
using Iparker.Dwh.Infrastructure.Kuldes;
using Iparker.Dwh.Infrastructure.Levalogatas;
using Iparker.Dwh.Infrastructure.Migracio;
using Iparker.Dwh.Infrastructure.Statusz;
using Iparker.Dwh.Infrastructure.Szivveres;
using Iparker.Dwh.Infrastructure.Tls;
using Iparker.Dwh.Infrastructure.Zarolas;
using Iparker.Dwh.Worker.Beallitasok;
using Iparker.Dwh.Worker.Feldolgozas;
using Iparker.Dwh.Worker.Indulas;
using Iparker.Dwh.Worker.Szivveres;
using Iparker.Dwh.Worker.Utemezes;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Options;

namespace Iparker.Dwh.Worker;

/// <summary>
/// A worker konfigurációja és szolgáltatásai (SPEC 9.3, 10). Minden szekció típusos Options, induláskor ellenőrizve
/// (<c>ValidateOnStart</c>); a komponensek az Infrastructure megvalósításai a Core interfészein.
/// </summary>
public static class IparkerDwhServiceCollectionExtensions
{
    /// <summary>Regisztrálja a beállításokat és a komponenseket.</summary>
    public static IServiceCollection AddIparkerDwh(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        Beallitas<AdatbazisOptions, AdatbazisOptionsValidator>(services, configuration, AdatbazisOptions.Szekcio);
        Beallitas<DwhOptions, DwhOptionsValidator>(services, configuration, DwhOptions.Szekcio, DwhOptions.Kiegeszito);
        services.AddSingleton<IValidateOptions<DwhOptions>, DwhKornyezetEllenorzes>();
        Beallitas<DepersonOptions, DepersonOptionsValidator>(services, configuration, DepersonOptions.Szekcio, DepersonOptions.Kiegeszito);
        Beallitas<UtemezesOptions, UtemezesOptionsValidator>(services, configuration, UtemezesOptions.Szekcio, UtemezesOptions.Kiegeszito);
        Beallitas<FeladatOptions, FeladatOptionsValidator>(services, configuration, FeladatOptions.Szekcio);
        Beallitas<CsomagtarOptions, CsomagtarOptionsValidator>(services, configuration, CsomagtarOptions.Szekcio);
        Beallitas<ErtesitesOptions, ErtesitesOptionsValidator>(services, configuration, ErtesitesOptions.Szekcio, ErtesitesOptions.Kiegeszito);
        Beallitas<HealthOptions, HealthOptionsValidator>(services, configuration, HealthOptions.Szekcio);

        // Idő és üzleti nap (NFR-20).
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(sp => Ertek<UtemezesOptions>(sp).Zona());
        services.AddSingleton<AllapotGep>();

        // Adatbázis (D-09).
        services.AddSingleton<IDbKapcsolatGyar>(sp => new SqlDbKapcsolatGyar(Ertek<AdatbazisOptions>(sp).Iparker));
        services.AddSingleton<ILevalogato, SqlLevalogato>();
        services.AddSingleton<SqlKuldesLogRepository>();
        services.AddSingleton<IKuldesLogRepository>(sp => sp.GetRequiredService<SqlKuldesLogRepository>());
        services.AddSingleton<IEgyeztetesRepository>(sp => sp.GetRequiredService<SqlKuldesLogRepository>());
        services.AddSingleton<IKuldesFeladatRepository, SqlKuldesFeladatRepository>();
        services.AddSingleton<IHibaNaplo, SqlHibaNaplo>();
        services.AddSingleton<ICsomagtar, SqlCsomagtar>();
        services.AddSingleton<IDwhHibanaploRepository, SqlDwhHibanaploRepository>();
        services.AddSingleton<IKuldesiZar, SqlKuldesiZar>();
        services.AddSingleton<IWorkerAllapotRepository, SqlWorkerAllapotRepository>();
        services.AddSingleton(sp => new SemaMigralo(Ertek<AdatbazisOptions>(sp).Iparker, sp.GetRequiredService<ILogger<SemaMigralo>>()));

        // Csomag.
        services.AddSingleton<ITarGzIro, TarGzIro>();

        // Deperson (7.2): a hívás időkorlátját a kliens maga kezeli, a HttpClient-é nem lehet kisebb (T-2.3).
        services.AddSingleton(sp => Ertek<DepersonOptions>(sp).Beallitasok());
        services.AddHttpClient<IDeperson, HttpDeperson>(c => c.Timeout = Timeout.InfiniteTimeSpan);

        // Értesítés (7.4, NFR-23).
        services.AddSingleton(sp => Ertek<ErtesitesOptions>(sp).Beallitasok());
        services.AddSingleton<IErtesito, SmtpErtesito>();

        // A gateway TLS-ellenőrzése (BR-65): a CA-könyvtár az első feloldáskor töltődik be, ez az indulási ellenőrzés.
        services.AddSingleton(sp => CaKonyvtar.Betolt(Ertek<DwhOptions>(sp).Tls.CaKonyvtar));
        services.AddSingleton<GatewayTanusitvanyEllenorzo>();

        // Indulási ellenőrzések (SPEC 9.4/5): az első hosted service; a lépések a regisztráció sorrendjében futnak.
        services.AddSingleton<MegszakadtFelismeres>();
        services.AddSingleton<IIndulasiLepes, CaKonyvtarLepes>();
        services.AddSingleton<IIndulasiLepes, TokenLepes>();
        services.AddSingleton<IIndulasiLepes, SemaVerzioLepes>();
        services.AddSingleton<IIndulasiLepes, MegszakadtKuldesLepes>();
        services.AddHostedService<IndulasiEllenorzes>();

        // Ütemező (9.4/1, D-12): az indulási ellenőrzések után indul.
        services.AddHostedService<Utemezo>();

        // Automatikus egyeztetés (FR-08, 6.9a): a StatuszLekerdezes hívja, az a T-2.5-ben kerül be.
        services.AddSingleton<EgyeztetesSzabaly>();
        services.AddSingleton<IAutomatikusEgyeztetes, AutomatikusEgyeztetes>();

        // Küldési folyamat (9.4/3): a metaadatok konfigurációs értékei (7.1). A KuldesFolyamat, a StatuszLekerdezes és a
        // NapiKuldes/PotloKuldes/StatuszLekerdezes végrehajtó a DWH SOAP klienssel (IDwhFeltolto, IDwhStatusz) együtt kerül be
        // (T-2.5); addig ezek a feladatok NincsVegrehajto-val zárulnak.
        services.AddSingleton(sp =>
        {
            var dwh = Ertek<DwhOptions>(sp);
            return new KuldesBeallitasok(dwh.Pir, dwh.Felado, dwh.FajlVerzio, dwh.DeperszonVerzio);
        });

        // Feltöltés újrapróbálása (BR-61, BR-61a): az UjraprobaloFeltolto az IDwhFeltoltesKiserlet SOAP-megvalósításával
        // együtt kerül be mint IDwhFeltolto (T-2.5).
        services.AddSingleton(sp =>
        {
            var dwh = Ertek<DwhOptions>(sp);
            return new FeltoltesUjraprobalas(dwh.Feltoltes.MaxProbalkozas, TimeSpan.FromSeconds(dwh.FeltoltesIdokorlatMp));
        });

        // Feladatfeldolgozó (9.4/2, 0.21): a típusok végrehajtói IFeladatVegrehajto-ként regisztrálódnak (T-2.5, T-3.11).
        services.AddSingleton<FeladatFeldolgozas>();
        services.AddHostedService<FeladatFeldolgozo>();

        // Kézi feladattípusok (T-3.11). Megszakadt küldés lezárása (FR-15): csak DB kell hozzá.
        services.AddSingleton<MegszakadtKuldesLezaras>();
        services.AddSingleton<IFeladatVegrehajto, KuldesLezarasaVegrehajto>();

        // Kézi lánc-igazítás (FR-21, BR-59d, T-3.11a): csak DB kell hozzá.
        services.AddSingleton<KeziLancIgazitas>();
        services.AddSingleton<IFeladatVegrehajto, LancIgazitasVegrehajto>();

        // Kapcsolatteszt (FR-16, 0.27): az adatbázis- és a Deperson-próba itt; a DwhKapcsolatProba, a
        // KapcsolattesztFuttatas és a KapcsolattesztVegrehajto (WorkerAzonosito.Gepnev példánnyal) a DWH SOAP klienssel
        // (IDwhStatusz) együtt kerül be (T-2.5), hogy a teszt ne fusson le a DWH-lépés nélkül.
        services.AddSingleton<IKapcsolattesztRepository, SqlKapcsolattesztRepository>();
        services.AddSingleton<IKapcsolatProba, SqlAdatbazisProba>();
        services.AddHttpClient<HttpDepersonProba>(c => c.Timeout = Timeout.InfiniteTimeSpan);
        services.AddTransient<IKapcsolatProba>(sp => sp.GetRequiredService<HttpDepersonProba>());

        // Szívverés és /health (9.4/4, 9.4/7, NFR-31, 0.23): a végpont csak a loopback címen figyel (NFR-13); a Kestrel
        // beállítása csak a webes hoston (Program) hat, a tesztek generic hostján nem.
        services.AddSingleton<SzivveresFigyelo>();
        services.AddHostedService<SzivveresSzolgaltatas>();
        services.AddHealthChecks().AddCheck<SzivveresHealthCheck>(SzivveresHealthCheck.Nev);
        services.AddOptions<KestrelServerOptions>()
            .Configure<IOptions<HealthOptions>>((kestrel, health) => kestrel.Listen(IPAddress.Loopback, health.Value.Port));

        return services;
    }

    private static T Ertek<T>(IServiceProvider sp)
        where T : class => sp.GetRequiredService<IOptions<T>>().Value;

    private static void Beallitas<TOptions, TValidator>(
        IServiceCollection services,
        IConfiguration configuration,
        string szekcio,
        Func<TOptions, ValidateOptionsResult>? kiegeszito = null)
        where TOptions : class
        where TValidator : class, IValidateOptions<TOptions>
    {
        services.AddOptions<TOptions>().Bind(configuration.GetSection(szekcio)).ValidateOnStart();
        services.AddSingleton<IValidateOptions<TOptions>, TValidator>();
        if (kiegeszito is not null)
        {
            services.AddSingleton<IValidateOptions<TOptions>>(new KiegeszitoEllenorzes<TOptions>(kiegeszito));
        }
    }

    private sealed class KiegeszitoEllenorzes<TOptions>(Func<TOptions, ValidateOptionsResult> ellenoriz) : IValidateOptions<TOptions>
        where TOptions : class
    {
        public ValidateOptionsResult Validate(string? name, TOptions options) => ellenoriz(options);
    }
}
