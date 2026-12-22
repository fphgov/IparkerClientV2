# Jegyzetek – rendszerterv

A végleges `docs/rendszerterv.md` alapja. Szabályok: [`README.md`](README.md).

## 1. Áttekintés és célok
- Forrás: SPEC 1, 9.1. (még nincs megvalósítási jegyzet)

## 2. Architektúra
- **Projektek és függőségi irány** (T-0.4): `Iparker.Dwh.Core` → (semmi), `Iparker.Dwh.Infrastructure` → Core, `Iparker.Dwh.Worker` → Core + Infrastructure. A szabályt a `tests/Iparker.Dwh.Core.Tests/Architektura/` tesztje kényszeríti ki a `src/*.csproj` fájlok `ProjectReference` elemeiből; új `src/` projektet előbb a `ProjektHivatkozasSzabalyok` táblájába kell felvenni, különben a teszt piros.
- **Worker** (T-0.4): `Microsoft.NET.Sdk.Worker`, egyelőre üres Generic Host (`Host.CreateApplicationBuilder`).

## 3. Domain (Core)
- Forrás: SPEC 6. (még nincs megvalósítási jegyzet)

## 4. Integrációk (Infrastructure)
- Forrás: SPEC 7. (még nincs megvalósítási jegyzet)

## 5. Adatmodell és migrációk
- Forrás: SPEC 8. (még nincs megvalósítási jegyzet)

## 6. Integrációs szerződés a webes admin modullal
- Forrás: SPEC 8.2, 8.3, 11. (még nincs megvalósítási jegyzet)

## 7. Konfiguráció
- Forrás: SPEC 10. (még nincs megvalósítási jegyzet)

## 8. Hibakezelés, naplózás, megfigyelhetőség
- Forrás: SPEC 6.10, 12 (NFR-30, NFR-31). (még nincs megvalósítási jegyzet)

## 9. Fejlesztési környezet és kódminőség
- **SDK** (T-0.4): .NET 10, `global.json` `10.0.100` + `rollForward: latestFeature`; tesztfuttató a Microsoft Testing Platform (`global.json` → `test.runner`).
- **Build-szabályok** (T-0.4, `Directory.Build.props`): nullable, warnings as errors, `AnalysisLevel latest-recommended`, `EnforceCodeStyleInBuild`, determinisztikus build; StyleCop, BannedApiAnalyzers és MinVer minden projektre (`GlobalPackageReference`).
- **Csomagverziók** (T-0.4): csak a `Directory.Packages.props`-ban (CPM, tranzitív rögzítéssel); a `.csproj`-ban verzió nélküli `PackageReference`.
- **Tiltott API-k** (T-0.4): `BannedSymbols.txt` – `DateTime.Now/UtcNow/Today`, `DateTimeOffset.Now/UtcNow`; megsértésük `RS0030` buildhiba (NFR-20).
- **Stílus** (T-0.4): `.editorconfig` (LF, file-scoped namespace, `_camelCase` privát mezők, nincs kötelező fájlfejléc és XML-dokumentáció), `stylecop.json`. Ellenőrzés: `dotnet format --verify-no-changes`.
- **Tesztprojektek** (T-0.4): a `tests/` alatti `*Tests` projektek automatikusan xUnit v3 futtatható projektek (`tests/Directory.Build.props`); tesztnévben aláhúzás megengedett (CA1707). Üres tesztprojekt nem lehet: a Microsoft Testing Platform 0 teszt esetén 8-as kóddal bukik, ezért egy tesztprojekt csak az első valódi tesztjével jön létre.
- **Verzió** (T-0.4): MinVer a `vX.Y.Z` git tagekből; tag nélkül `0.0.0-alpha.0.<commitszám>`.

## 10. Tesztelési stratégia
- Forrás: SPEC 15. (még nincs megvalósítási jegyzet)

## 11. Döntések
- Forrás: SPEC 20. A megvalósítás közben hozott kisebb döntések ide, a feladat azonosítójával.
- (T-0.4) Az `Infrastructure.Tests` és a `Golden.Tests` projekt az első valódi tesztjükkel jön létre (T-2.1, T-4.2), lásd 9. fejezet.
- (T-0.13) SPEC v0.4: a küldés és a státuszlekérdezés két külön ütemezett feladat, polling nincs (SPEC D-17, FR-03, BR-62); a `Dwh:Statusz:*` várakozási kulcsok megszűntek. Új feladattípus a `LancIgazitas` (SPEC FR-21, BR-59d): a worker oldala T-3.11a, a felület T-6.5a.
