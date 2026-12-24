# Jegyzetek – rendszerterv

A végleges `docs/rendszerterv.md` alapja. Szabályok: [`README.md`](README.md).

## 1. Áttekintés és célok
- Forrás: SPEC 1, 9.1. (még nincs megvalósítási jegyzet)

## 2. Architektúra
- **Projektek és függőségi irány** (T-0.4): `Iparker.Dwh.Core` → (semmi), `Iparker.Dwh.Infrastructure` → Core, `Iparker.Dwh.Worker` → Core + Infrastructure. A szabályt a `tests/Iparker.Dwh.Core.Tests/Architektura/` tesztje kényszeríti ki a `src/*.csproj` fájlok `ProjectReference` elemeiből; új `src/` projektet előbb a `ProjektHivatkozasSzabalyok` táblájába kell felvenni, különben a teszt piros.
- **Worker** (T-0.4): `Microsoft.NET.Sdk.Worker`, egyelőre üres Generic Host (`Host.CreateApplicationBuilder`).

## 3. Domain (Core)
- Forrás: SPEC 6.
- **Adatkör-leírók** (T-1.1): `src/Iparker.Dwh.Core/Adatkorok/`. `AdatkorLeirok.Szallas` / `.Uzlet` / `.Osszes` → `AdatkorLeiro` (kód, `AdatkorId`, állományok) → `AllomanyLeiro` (név, `ForrasLeiro`, oszlopok) → `OszlopLeiro` (DWH-név, `DwhTipus`, `OszlopForras`, PK, eljárásnév). A leírók: `SzallasLeirok.cs`, `UzletLeirok.cs`; az oszloplista csak itt él (BR-01).
- **Az első öt oszlop** (T-1.1): `AllomanyLeiro.FejreszOszlopok`, a konstruktor teszi a saját oszlopok elé; forrásuk `FejreszForras`.
- **Oszlopforrások** (T-1.1): `DbOszlopForras` (DB-oszlop; `NullErtek`: NULL helyett írt érték, a régi `SafeGetInt` miatt `"0"` az üzlet néhány azonosítójánál), `DbOszlopEleje` (szöveg első n karaktere: `adoszam` → 8 / 2), `UresForras` (mindig üres, pl. `cim_azon`; `bevasarlokp.hrsz`: a táblában nincs, a fieldMappingben marad, R-24), `AllandoForras` (üzlet és üzlet/uzem `cim_azon` = `0`: a táblában nincs, a régi kliens 0-t írt; `kulonengedely.aktiv` = `1`: a táblában nincs, R-24). Az `ntak_azon` (szhely, uzlet) a DB-ből jön (R-23). A DB-oszlopneveket az éles séma (INFORMATION_SCHEMA, 2026-12-22) alapján ellenőriztük.
- **Forrás és sorszűrés** (T-1.1): `ForrasLeiro` (tábla, `DeltaOszlop` = `UtolsoModDatuma`), `LetezikKapcsoltFeltetel` (az `uzem` állományok: csak a szálláshelyhez / üzlethez kötött üzemek; a régi `DISTINCT … INNER JOIN` helyett `EXISTS`), `PozitivFeltetel` (`uzletkertevjell`: csak `VlatoTipusId > 0`, mint a régi kliensben). A SQL-t az Infrastructure generálja.
- **Származtatott adatok** (T-1.1): `AllomanyLeiro.FieldMapping` (a Depersonnak küldött `mező|eljárás,…`, kisbetűs eljárásnévvel, BR-04), `ElsodlegesKulcs` (FR-07), `RendezesiOszlopok` (delta-oszlop, majd a kulcs DB-oszlopai, BR-08a).
- **Állománysorrend** (T-1.1): az adatkörön belül a régi kliens naplósorrendje (szállás: esemeny, forg, szhely, uzem, ntakellenorzes; üzlet: a SPEC 6.1 táblája szerint). A napló (BR-09, T-1.6) ezt használhatja; a golden teszt ellenőrzi.
- **Mezőformázás** (T-1.4): `src/Iparker.Dwh.Core/Formazas/`. `MezoFormazo.Formaz(OszlopLeiro, object? nyers)` a forrás és a `DwhTipus` szerint (BR-08): NULL/`DBNull` → üres vagy a `NullErtek`; szöveg (`Karakteres`, `Ido`, szöveges `Azonosito`) → `Trim()` + `MezoTisztito` (BR-07a: `|` → `;`, `\r`/`\n` → szóköz); egész és `decimal` → a futtató kultúrától függetlenül, a decimal skálájával és `,` tizedesjellel (`120,00`, mint a régi kliens magyar Windowson; BR-08, SPEC 0.6), a tizedesjel egy konstansban (`MezoFormazo.TizedesJel`); `Datum` → `yyyy-MM-dd`, az 1400 előtti dátum változatlanul; `Ev` → `yyyy` (`int` a DB-ben, R-24); `Logikai` → `1`/`0`; `DbOszlopEleje` → trimmelt szöveg első n karaktere, rövidebbnél a teljes (a hossz az FR-07 dolga). Nem illő CLR-típus → `MezoFormazasException` (programhiba, a csomag nem készül el). Az első öt oszlopot a sorformázó tölti (T-1.5). Eltérés a régi klienstől: a `reader["x"]`-szel olvasott szövegeket is trimmeljük (döntés 2026-12-22).
- **Sorformázás és rendezés** (T-1.5): `src/Iparker.Dwh.Core/Formazas/`. A nyers sor `IReadOnlyDictionary<string, object?>`, kulcsa a DB-oszlopnév (a Dapper-sor is ilyen); a leválogatásnak (T-2.1) a leíró DB-oszlopait **és** a `RendezesiOszlopok`-at is vissza kell adnia. `FejreszErtekek` (adatkör, `Tol`, `Ig`; konstansok `iparker`, `735638`) → az első öt mező (6.1). `SorRendezo.Rendez` (BR-08a): **memóriában**, a delta-oszlop, majd a kulcs DB-oszlopai szerint; stabil, NULL a legkisebb, szöveg ordinálisan (nem a DB kollációja szerint), a típusokat rendezés előtt ellenőrzi (eltérő vagy nem rendezhető típus → `MezoFormazasException`). `SorFormazo`: `Fejlec`, `Sor`, `Allomany` → `FormazottAllomany(Tartalom, SorDb)`: fejléc + sorok `\n`-nel, záró sorvég nélkül, mint a régi kliens `Trim('\n')` utáni kimenete (BR-07); a `SorDb` a napló `sor_db` mezője (T-1.6). Hiányzó oszlop a sorban → `MezoFormazasException`. Döntés (2026-12-23): memóriabeli rendezés, mert a sorrend így determinisztikus és tesztelhető; a deperszonalizálás és a tar.gz amúgy is a teljes állományt igényli, így az állomány mérete a memóriaigény felső korlátja.
- **Napló és állománynév** (T-1.6): `src/Iparker.Dwh.Core/Formazas/`. `AllomanyNev.Alapnev(FejreszErtekek, állomány)` → `iparker_<adatkör>_735638_<állomány>_735638_<yyyyMMdd>_<yyyyMMdd>`, kiterjesztés és `_n` nélkül (BR-06); a kiterjesztést, a csomagnevet és a csomagverziót a T-1.7 teszi hozzá. `NaploFormazo.Naplo(AdatkorLeiro, FejreszErtekek, állománynév → FormazottAllomany)`: minden `.dat`-hoz pontosan egy `<alapnév>|<tol yyyy-MM-dd>|<ig yyyy-MM-dd>|<SorDb>` sor, fejléc nélkül, `
- **Csomag- és állománynév, csomagverzió** (T-1.7): `src/Iparker.Dwh.Core/Formazas/`. `AllomanyNev.Dat` (`<alapnév>.dat`) és `AllomanyNev.Naplo` (`…_naplo_….log`); az `Alapnev` az állománynevet is ellenőrzi (BR-06a). `CsomagNev.Nev(FejreszErtekek, kuldesSorszama)` → `iparker_<adatkör>_735638_735638_<tol>_<ig>[_<n>].tar.gz`, `_n` csak `n > 0`-nál (BR-05), `test_` előtag nélkül (SPEC 4); a képlet a régi klienssel azonos (teszt ellenőrzi). `CsomagVerzio.Kovetkezo(korábbi sorszámok)` → a legnagyobb + 1, különben 0 (BR-14). Döntés (SPEC 0.7, 2026-12-23): az azonos adatkörű és `tol`–`ig` időszakú **összes** korábbi küldés számít, állapottól függetlenül, mert az állapotból nem dönthető el, hogy a küldés eljutott-e a feltöltésig; a hézag nem hiba. A repó (T-2.x) feladata a sorszámok leválogatása: `SELECT KuldesSorszama FROM KuldesLog WHERE AdatkorId = @a AND IdoszakEleje = @tol AND IdoszakVege = @ig`, szűrés nélkül, az applock alatt (BR-70).
`-nel, záró sorvég nélkül (BR-09); a sorrend az `AdatkorLeiro.Allomanyok` sorrendje, amely a régi kliens naplósorrendje (a teszt a régi listát szó szerint tartalmazza). Üres állomány: csak fejléc, a naplóban `0` (BR-23). Hiányzó vagy ismeretlen állomány, eltérő adatkörkód → `ArgumentException` (programhiba). Azt, hogy teljesen üres csomaghoz nem készül napló (BR-21), a csomagképzés dönti el.
- **Checksum-lánc** (T-1.8): `src/Iparker.Dwh.Core/Lanc/`. `ChecksumLanc.Szamol(előző, bájtok)` → `lowercase_hex(MD5(ascii(előző) ‖ bájtok))`, sorvégjel nélkül (BR-30); az előző checksumot ellenőrzi (32 kisbetűs hex, különben `ArgumentException`). `ChecksumLanc.Kuldes(előző, bájtok?, lancUjrainditas)` → `KuldesChecksum(Dwh, KuldesLog)`: nem üres csomagnál mindkettő az új checksum, az előtag az előző érték, újraindításnál vagy előző hiányában a `LancKezdo` (`d41d8cd98f00b204e9800998ecf8427e`, BR-31, BR-33); üres csomagnál `Dwh = null`, a `KuldesLog` az előzőt kapja, a lánc nem lép (BR-21, BR-22), és az újraindítás nem hat rá. A viselkedés a régi kliensé (`BasePackage.cs`): az előző = az adatkör utolsó sikeres (50/6) küldésének `KuldesLog.Checksum`-ja, üres küldésé is, mert az az előzőt viszi tovább; a leválogatás a repó (T-2.x) feladata. Eltérés csak R-11: előző hiányában a régi kliens előtag nélkül számolt. Az MD5 miatti CA5351 a hívás helyén, indoklással van elnyomva (protokollkövetelmény, nem biztonsági cél). A tesztvektorok a spec referencia-eljárásával (`certutil` / `md5sum`) készültek (BR-33b).
- **Érvényesség** (T-1.1): a konstruktor kivételt dob érvénytelen név (BR-06a), ismétlődő oszlop- vagy állománynév, nem DB-ből jövő kulcsoszlop vagy deperszonalizált mező esetén.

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
- **Spec-dokumentumok** (T-0.7): `docs/spec/` – az üzleti melléklet v3.1, a fieldMapping v1.3 és a hibakód-katalógus v4.1 xlsx **tisztított** másolata (szerző, megjegyzések, nyomtatóbeállítás, helyi útvonal nélkül; a cellatartalom azonos). Forrás, verzió, SHA-256 és az eltávolított megjegyzések szövege: `docs/spec/README.md`; új verziónál a `docs/spec/xlsx_tisztitas.py` scripttel kell tisztítani. A spec-megfelelőségi teszt (BR-02) ezeket olvassa.
- **Spec-megfelelőségi teszt** (T-1.1): `tests/Iparker.Dwh.Core.Tests/Spec/`. `XlsxOlvaso` (saját, `System.IO.Compression` + `XDocument`; új csomag nélkül), `SpecDokumentumok` (beolvasás; a fejlécsor oszlopcímeit ellenőrzi, szerkezetváltozásnál hibát dob), `SpecOsszevetes` (tiszta függvény: állományok, oszlopnevek, sorrend, típus és formátum, PK, deperszonalizálás az xlsx és a v1.3 szerint), `SpecKivetelek` (szándékos eltérések szabályazonosítóval; a teszt a feleslegessé vált tételt is jelzi). Az xlsx-ek a csproj-ból a kimenet `spec/` mappájába másolódnak. Új specverziónál: a fájl cseréje után a `SpecDokumentumok` fájlnév-konstansát kell átírni.
- **Teszt-riport** (T-0.5): xUnit v3 TRX (`--report-xunit-trx`), a CI artifactjában.

## 11. Döntések
- Forrás: SPEC 20. A megvalósítás közben hozott kisebb döntések ide, a feladat azonosítójával.
- **Kompatibilitás a régi klienssel** (T-1.1, felhasználói döntés 2026-12-22): a régi kliens által ténylegesen küldött értékek (fieldMapping, NULL → `0`, állandó oszlopok) maradnak; javítás csak nyilvánvaló elírásnál, visszaállíthatóan (R-22).
- **StyleCop** (T-1.1): az SA1611, SA1615, SA1623, SA1642 kikapcsolva (`.editorconfig`): az XML-dokumentáció magyar, és nem kötelező; az angol kötött kezdőszövegek („Gets …”) nem illenek hozzá.
- (T-0.4) Az `Infrastructure.Tests` és a `Golden.Tests` projekt az első valódi tesztjükkel jön létre (T-2.1, T-4.2), lásd 9. fejezet.
- (T-0.13) SPEC v0.4: a küldés és a státuszlekérdezés két külön ütemezett feladat, polling nincs (SPEC D-17, FR-03, BR-62); a `Dwh:Statusz:*` várakozási kulcsok megszűntek. Új feladattípus a `LancIgazitas` (SPEC FR-21, BR-59d): a worker oldala T-3.11a, a felület T-6.5a.
