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
- **NuGet lock fájlok** (T-0.5): `RestorePackagesWithLockFile` (`Directory.Build.props`); projektenként `packages.lock.json`, commitolva. Csomagváltás után a `dotnet restore` frissíti őket, ezeket is commitolni kell; a CI `--locked-mode`-ban restore-ol, eltérésnél bukik. Buktató: XML-kommentben `--` nem lehet (a props betöltése hibázik, a restore „TargetFramework ''” hibát ad).
- **Helyi eszközök** (T-0.5): `dotnet-tools.json` (gyökér) – `dotnet-reportgenerator-globaltool`; telepítés: `dotnet tool restore`.
- **PR-sablon** (T-0.5): `.github/pull_request_template.md` – feladat-ID, T-azonosító, érintett szabályok, ellenőrzőlista.

## 10. Tesztelési stratégia
- Forrás: SPEC 15.
- **Lefedettség** (T-0.5): `Microsoft.Testing.Extensions.CodeCoverage` minden tesztprojektben (`tests/Directory.Build.props`). Helyben: `dotnet test --results-directory TestResults --coverage --coverage-output-format cobertura`, majd `dotnet tool run reportgenerator "-reports:TestResults/**/*.cobertura.xml" -targetdir:TestResults/coverage -reporttypes:HtmlInline`. A tesztprojektek nem számítanak bele.
- **NFR-41 kapu** (T-0.5): `.github/scripts/coverage_gate.py` – az összefésült Coberturában az `Iparker.Dwh.Core` sorlefedettsége ≥ 90%, különben a CI piros. Amíg a Core-ban nincs mérhető sor, figyelmeztetéssel átenged.
- **Spec-dokumentumok** (T-0.7): `docs/spec/` – az üzleti melléklet v3.1, a fieldMapping v1.3 és a hibakód-katalógus v4.1 xlsx **tisztított** másolata (szerző, megjegyzések, nyomtatóbeállítás, helyi útvonal nélkül; a cellatartalom azonos). Forrás, verzió, SHA-256 és az eltávolított megjegyzések szövege: `docs/spec/README.md`; új verziónál a `docs/spec/xlsx_tisztitas.py` scripttel kell tisztítani. A spec-megfelelőségi teszt (BR-02) ezeket olvassa; az xlsx-olvasó választása az M1-ben.
- **Teszt-riport** (T-0.5): xUnit v3 TRX (`--report-xunit-trx`), a CI artifactjában.

## 11. Döntések
- Forrás: SPEC 20. A megvalósítás közben hozott kisebb döntések ide, a feladat azonosítójával.
- (T-0.4) Az `Infrastructure.Tests` és a `Golden.Tests` projekt az első valódi tesztjükkel jön létre (T-2.1, T-4.2), lásd 9. fejezet.
- (T-0.13) SPEC v0.4: a küldés és a státuszlekérdezés két külön ütemezett feladat, polling nincs (SPEC D-17, FR-03, BR-62); a `Dwh:Statusz:*` várakozási kulcsok megszűntek. Új feladattípus a `LancIgazitas` (SPEC FR-21, BR-59d): a worker oldala T-3.11a, a felület T-6.5a.
