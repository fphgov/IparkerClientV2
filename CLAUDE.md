# CLAUDE.md – IPARKER DWH adatküldő

Az IPARKER szakrendszer napi adatátadása az ASP2 adattárháznak (DWH), a KKSzB gateway SOAP interfészén. Ez a repó (`fphgov/IparkerClientV2`) a régi .NET Framework kliens (`IparkerClient`) **újraírása** .NET 10-en: háttérszolgáltatás (worker), amely ütemezetten és a webes admin modulból kért feladatok alapján küld.

Ez a fájl a Claude Code tartós projektkontextusa. Minden munkamenet elején olvasd el, és tartsd be.

## Igazságforrások

- [`docs/SPEC.md`](docs/SPEC.md) – specifikáció: követelmények, üzleti szabályok, adatmodell, architektúra, döntések (20. fejezet), nyitott kérdések (19. fejezet). **Ez az irányadó.**
- [`docs/TASKS.md`](docs/TASKS.md) – feladatlista, állapot, időnyilvántartás. A kész feladatok: [`docs/tasks-done.md`](docs/tasks-done.md).
- [`docs/jegyzetek/`](docs/jegyzetek/README.md) – feladatonként bővülő jegyzetek, amelyekből a végén a rendszerterv, a telepítési és üzemeltetési leírás és a felhasználói kézikönyv készül (T-7.4 – T-7.6).
- A szabályokra az azonosítójukkal hivatkozz (BR-xx, FR-xx, NFR-xx, D-xx, R-xx, NY-xx): kódkommentben, tesztnévben, commitüzenetben.

Ha a kód és a SPEC eltér, a SPEC az irányadó. Ha a SPEC hiányos vagy ellentmondásos, **állj meg és kérdezz**, ne találgass.

### Olvasási szabály

A dokumentumok nem töltődnek be automatikusan, és a SPEC hosszú (1100+ sor). Ezért:
1. Terv előtt: a TASKS.md „Szabályok” szakasza és a soron következő feladat sora.
2. Utána csak az, amire a feladat hivatkozik. A fejezetet a címsorokból keresd (`^#{2,3} ` grep), és `offset`/`limit`-tel olvasd; a szabályazonosítót (`BR-30`, `NY-19`) grep-pel keresd.
3. Egy fájlt egy sessionben csak egyszer olvass be, ha közben nem változott. Teljes dokumentumot csak akkor olvass, ha a feladat egészében érinti.
4. Egy korábbi feladat döntései a `docs/tasks-done.md`-ben vannak (grep a feladat azonosítójára).

### Kontextus-takarékosság

- Egy döntés egy helyen szerepel: a szabály és a döntés a SPEC-ben, a feladat és az állapota a TASKS.md-ben. Ugyanazt a szöveget ne másold át.
- A TASKS.md-ben csak a nyitott és folyamatban lévő feladatok vannak; a kész feladat a merge után a `docs/tasks-done.md`-be kerül, legfeljebb néhány mondatos megjegyzéssel (mi készült el, a döntések, a nyitott pontok).
- **Memória** (`~/.claude/…/memory`): csak a felhasználóról és a munkamódról szóló tartós tudnivaló. Projekttény, terv vagy feladatállapot a repóba kerül, mert az új session ott keresi.

## Session indítása (kötelező, minden `/clear` után)

Az előző session beszélgetése elveszik; a folytatáshoz szükséges állapot **csak a repóban** van. Mielőtt bármit javasolsz:
1. Olvasd el a TASKS.md **„Állapot (átadás)”** szakaszát és a Munkanaplót.
2. Futtasd: `git status --short`, `git branch --show-current`, `git log --oneline -5`, `gh pr list --state all --limit 3`.
3. Vesd össze a kettőt (pl. van-e nem commitolt változás, nyitott PR, merge utáni archiválás), és **foglald össze a felhasználónak** néhány sorban: hol tartunk, mi a következő lépés, mire vársz tőle. Csak ezután haladj.

Az „Állapot (átadás)” szakaszt **minden fordulópontnál frissítsd**: feladat kezdése (ID, ág), terv jóváhagyása, eltérés vagy nyitott kérdés, commit/PR, merge, SPEC-javaslat elfogadása, és mindig, mielőtt a felhasználónak `/clear`-t javasolsz. Ide kerül minden, ami csak a beszélgetésben hangzott el, de a folytatáshoz kell (jóváhagyott terv lényege, félbehagyott lépés, a felhasználótól várt válasz). Röviden; a kész feladat megjegyzése a merge után a `tasks-done.md`-be megy, az Állapot szakasz pedig a következő lépésre áll.

**A `/clear` ütemezése.** A `/clear`-t a felhasználó adja ki, de **Claude jelzi, mikor jöhet**, egy külön sorban: `🔄 Jöhet a /clear – az új session: <mi következik>`. Előtte az Állapot szakasz naprakész, és a munkakönyvtár változásait az Állapot leírja. Jelzési pontok:
- **feladathatár:** az előző feladat lezárása és az új feladat ágának létrehozása után (ez a rendes eset, feladatonként egyszer);
- **hosszú session közben:** ha a beszélgetés már hosszú (sok fájlolvasás, több kör javítás), a következő biztonságos ponton: jóváhagyott terv után, vagy commit után, zöld builddel. Félbehagyott szerkesztés, piros build vagy megválaszolatlan kérdés mellett nem.

## Munkamód (kötelező)

1. **Egyszerre egy feladat** a TASKS.md-ből, a sorrendet és a függőségeket tartva.
2. **Feladat-azonosító és ág.** Kezdés előtt add meg a felhasználónak a feladatkezelőben (OpenProject) létrehozandó task **címét és rövid leírását** (a TASKS.md sora, a SPEC-hivatkozásokkal és a kész-feltétellel). A felhasználó létrehozza, és megadja az azonosítóját. Ezután:
   - ág: `task/<FeladatId>-<T-azonosító>-<rövid-név>` (pl. `task/1234-T-1.8-checksum`), a `master`-ből ágaztatva;
   - a TASKS.md „Munkanapló” táblájába beírod a feladat-azonosítót és az ágat.
3. **Először terv, aztán kód.** Kódírás előtt írd le röviden: mit csinálsz, mely fájlokat érinti, milyen teszteket írsz. Várd meg a jóváhagyást.
4. **Időnyilvántartás** (TASKS.md, „Szabályok”): a terv jóváhagyásakor kérd le a pontos időt a rendszerórából (Europe/Budapest), és írd be a kezdetet a Munkanaplóba. A befejezés a merge (vagy PR nélkül az utolsó push) ideje.
5. A jóváhagyott terv szerint dolgozz. Ha közben eltérés kell, állj meg és jelezd.
6. A feladat végén: `dotnet build`, `dotnet test`, `dotnet format --verify-no-changes` – mind zöld legyen. Utána frissítsd a TASKS.md-t és a **dokumentációs jegyzeteket** (`docs/jegyzetek/`: rendszerterv, telepítés-üzemeltetés, felhasználói kézikönyv; szabályok: `docs/jegyzetek/README.md`), és foglald össze, mi változott.
7. **A SPEC.md-t engedély nélkül ne módosítsd.** Ha módosítás kell (új szabály, új konfigurációs kulcs, nyitott kérdés lezárása), javasold.
8. Ne kezdj bele a következő feladatba kérés nélkül. **Feladatonként új session:** a merge után frissítsd az „Állapot (átadás)” szakaszt, és figyelmeztesd a felhasználót, hogy új session következik (`/clear`). Az új session a „Session indítása” lépései szerint folytatja. Nem commitolt változás `/clear` előtt csak akkor maradhat, ha az Állapot szakasz leírja, mi az és mi a sorsa.
9. Commit, push és PR csak a felhasználó kérésére. Commitüzenet magyarul, a feladat azonosítójával: `<rövid összefoglaló> [T-1.8]`.
10. A felhasználó magyarul kommunikál; a válaszaid magyarul írd.

## Parancsok

```
dotnet build
dotnet test                                   # unit + spec + integrációs (Docker kell a Testcontainershez)
dotnet test --filter Category!=Integration    # Docker nélkül
dotnet format --verify-no-changes
dotnet run --project src/Iparker.Dwh.Worker -- run-once PotloKuldes --adatkor SZALLAS --dry-run
```

Csomagverzió csak a `Directory.Packages.props`-ban lehet (Central Package Management); a `.csproj`-ban verzió nélküli `PackageReference`. **Új NuGet-csomag felvétele előtt kérdezz.** Csomagváltás után a `packages.lock.json` fájlokat is commitold (a CI `--locked-mode`-ban restore-ol).

## Felépítés (SPEC 9)

| Projekt | Tartalom | Szabály |
|---|---|---|
| `Iparker.Dwh.Core` | adatkör-leírók, időszak-szabály, állapotgép, sor- és naplóformázás, checksum, előellenőrzés, feladat-validáció | **IO-mentes**: nincs DB, HTTP, fájl. Nem hivatkozhat az Infrastructure-re (architektúra-teszt ellenőrzi). |
| `Iparker.Dwh.Infrastructure` | Dapper-repók, DWH SOAP kliens, Deperson kliens, tar.gz, SMTP, csomagtár, applock | a Core interfészeit valósítja meg |
| `Iparker.Dwh.Worker` | Generic Host: ütemező, feladatfeldolgozó, szívverés, `/health`, CLI | csak összeköt, üzleti logika nincs benne |
| `db/migrations` | DbUp SQL scriptek | a küldési táblák sémájának egyetlen gazdája (D-13) |

A webes admin modul a meglévő `IPARKER` Blazor repóban van. **Csak a DB-n keresztül** kommunikál a workerrel (`KuldesFeladat` beszúrása, listák olvasása), DWH-t és Depersont nem hív, tokent nem ismer (D-03). Közös DLL nincs; a szerződés a táblák és a `Tipus`/`Allapot` értékek (SPEC 8.2, 8.3).

## Technikai keret (SPEC 9.3)

.NET 10, C# 14 · `Microsoft.Data.SqlClient` + **Dapper, nem EF** (D-09) · DbUp (EF-migráció nem, mert a DB-n a webalkalmazás EF-contextje is osztozik) · `dotnet-svcutil` + `System.ServiceModel.Http` (D-08) · Cronos (D-12) · `System.Formats.Tar` + `GZipStream` · Serilog · `IOptions<T>` + `ValidateOnStart` · xUnit v3, Testcontainers (MSSQL), WireMock.Net, Verify, `FakeTimeProvider`.

**Kódminőség, eszközzel kikényszerítve** (`Directory.Build.props`): nullable, warnings as errors, `AnalysisLevel latest-recommended`, `EnforceCodeStyleInBuild`, StyleCop, Banned API (`BannedSymbols.txt`), `dotnet format`. CI-ben gitleaks.

Nem kell: EF Core, Hangfire, Quartz, Newtonsoft.Json, SharpZipLib.

## Elnevezés (D-16)

A domain-azonosítók **magyarul, ékezet nélkül**, a DB és a DWH-spec szóhasználatával: `KuldesLog`, `IdoszakEleje`, `Adatkor`, `PotloKuldes`, `Checksum`. A fogalmak jelentése a SPEC 2. fejezetében (Fogalomtár) van; új domain-fogalomnál nézd meg ott, és ha hiányzik, javasold a felvételét. A technikai keret angolul marad (`Repository`, `Options`, `Handler`, `Async`). Kódkomment magyarul.

## Domain-szabályok, amelyeket nem szabad elrontani

Ezek a lánc és a DWH-kompatibilitás alapjai. Mindegyikhez kell teszt (NFR-41).

**Időszak és leválogatás**
- `tol` = az adatkör utolsó **sikeres** (50 vagy 6) küldésének `IdoszakVege + 1`; `ig` = tegnap, **Europe/Budapest** szerint; ha `tol > ig`, nincs teendő (BR-10, R-18).
- Delta-szűrés: `UtolsoModDatuma >= @tol AND UtolsoModDatuma < @igPlus1`. **`BETWEEN` tilos** (BR-10a, R-01): hat táblában `datetime` az oszlop, és a régi forma elhagyta az utolsó nap módosításait.
- Hibás küldés után ugyanez a szabály számol, a hibás időszak újra benne lesz (BR-12).

**Csomag**
- Név: `iparker_<adatkör>_735638_735638_<yyyyMMdd>_<yyyyMMdd>[_<n>].tar.gz`; az `_n` csak a csomagnéven van, az állományneveken nincs (BR-05, BR-06). A csomagnév egyedi: `KuldesSorszama` a BR-14 szerint (R-15).
- Állományok: `|` elválasztó, `\n` sorvég, fejléc, nincs trailer, UTF-8 **BOM nélkül** (BR-07, BR-09b).
- Mezőtisztítás: `|` → `;`, `\r`/`\n` → szóköz (BR-07a). Rendezés `UtolsoModDatuma`, majd elsődleges kulcs szerint (BR-08a).
- Napló: `<fajlnev kiterjesztés nélkül>|<tol>|<ig>|<sor_db>`, fejléc nélkül, minden `.dat`-hoz egy sor (BR-09).
- tar.gz: könyvtár nélkül, fájlok `0440` (BR-09a).
- Az oszloplista **csak a deklaratív adatkör-leíróban** él (BR-01, D-10); kézzel írt `SELECT`-ben vagy formázóban ne ismételd meg.

**Checksum-lánc (BR-30 – BR-33)**
- `lowercase_hex(MD5(ascii(előző_checksum) ‖ tar.gz bájtok))`, sorvégjel nélkül.
- Az előző: az utolsó sikeres, **nem üres** küldés checksumja. Lánckezdő és reset: `d41d8cd98f00b204e9800998ecf8427e`.
- Üres csomag: nincs tar.gz, `ures = 1`, `checksum` és `fajlContent` nélkül; a `KuldesLog.Checksum` az előző értéket kapja, a lánc nem lép (BR-21, BR-22).

**Állapotok (SPEC 6.9, D-14)**
- `FolyamatStatuszId` értékei kompatibilisek a meglévő adatokkal. A **60 helyi** „Sikertelen feltöltés”. Új helyi kódok: 901 Megszakadt, 902 Elvetve, 903 Bizonytalan, 999 Ismeretlen. Ne találj ki új kódot a SPEC módosítása nélkül. Kódban nevesített konstans, „mágikus” szám (`== 50`) nem.
- Minden állapotváltás az állapotgép komponensen megy át, és `KuldesLogEsemeny` sort ír (BR-52, BR-53). Közvetlen `UPDATE KuldesLog SET FolyamatStatuszId` máshol tilos.
- Timeout vagy kapcsolatbontás a kérés elküldése után: **903, nem 60** (BR-57, R-21). Az egyeztetés a 6.9a szerint, napi korláttal (BR-59b).
- Mellékes szolgáltatás (SMTP) hibája soha nem állíthatja meg a küldést (NFR-23, R-20).

**Párhuzamosság:** egy küldési művelet környezetenként, `sp_getapplock` (`IparkerDwh`) alatt (BR-70).

## Tiltások

- **DWH- vagy gateway-hívás fejlesztői gépről tilos.** A gateway IP-szűrést alkalmaz. Fejlesztéshez és teszthez a WireMock-os fake szolgáltatás kell (SPEC 7.1, 15.4). Valós hívás csak a teszt hostról, az integrációs síkra (`gw.int-kkszb.gov.hu`) mehet, és csak a felhasználó kifejezett kérésére.
- **Deperson-hívás fejlesztői gépről nem lehetséges** (a szolgáltatás a szerver tartományban van, a tűzfal blokkolja; SPEC 7.2). Fejlesztéshez és teszthez a WireMock-os fake kell; valós hívás csak a teszt hostról, a felhasználó kérésére. A válasz formájának nem igazolt részei: NY-26.
- **Környezetet kódból vagy felületről átkapcsolni tilos** (D-05). Az endpoint konfigurációból jön; induláskor a `Dwh:Kornyezet` és a host egyezését ellenőrizni kell (NFR-05). Bedrótozott URL nem lehet (R-04).
- **TLS-validáció kikapcsolása tilos** (NFR-12, R-05). A gateway CA-i a `Dwh:Tls:CaKonyvtar` könyvtárból jönnek, `CustomRootTrust`-tal; pinning tilos, ECC és RSA is elfogadott (BR-65).
- **Élesben a worker nem migrál** automatikusan; csak a sémaverziót ellenőrzi (D-13).
- A meglévő táblák (`KuldesLog`, `ERRORS`, `FolyamatStatusz`) szerkezetét ne módosítsd; csak új sorok és új táblák (D-06, NFR-02). A régi kliensnek az új rekordokat is értelmeznie kell (visszaállás, SPEC 16).
- Az `ERRORS.KuldesLogId` soha nem 0: vagy valós Id, vagy `NULL` (R-17).

## Kódolási konvenciók

- `async` végig, `CancellationToken` minden I/O-n.
- **Idő csak becsomagolva** (NFR-20): `DateTime.Now`, `DateTime.UtcNow`, `DateTime.Today`, `DateTimeOffset.Now/UtcNow` tilos (Banned API). Az idő `TimeProvider`-ből jön; az üzleti nap Europe/Budapest szerint. Tesztben `FakeTimeProvider`.
- SQL csak paraméterezve; **string-összefűzött SQL tilos**. A leíróból generált `SELECT` oszlop- és táblaneve csak a leíróból (nem bemenetből) jöhet. Dátumhatárt `datetime2` paraméterrel adj át.
- Konfiguráció: típusos `Options` osztály szekciónként, `ValidateOnStart` (SPEC 10). Új kulcsnál a SPEC 10. fejezetét is frissíteni kell (javaslatként).
- Hibakezelés: átmeneti és nem átmeneti hiba a BR-60 szerint; általános `catch (Exception)` csak a feladatfeldolgozó határán, naplózva. Üres `catch` tilos.
- **Naplózás** (NFR-30):
  - üzenetsablonnal (`{Nev}` helyőrző vagy `[LoggerMessage]`); string-interpoláció és -összefűzés a naplóüzenetben tilos;
  - kötelező mezők, ahol értelmezett: `KuldesLogId`, `KuldesFeladatId`, `Adatkor`, `FeladasAzonosito`, `DocumentId`;
  - **személyes adat és titok nem kerülhet naplóba**: állománytartalom, deperszonalizálás előtti mező, token, kapcsolati karakterlánc;
  - szintek: `Error` csak beavatkozást igénylő hibánál (riasztás lehet belőle); várt üzleti kimenet (pl. üres csomag, DWH 203 automatikus egyeztetéssel) legfeljebb `Information` vagy `Warning`;
  - riasztási pont stabil eseményazonosítót kap.

## Tesztelés (SPEC 15)

- Minden BR-hez legalább egy teszt; a tesztnév tartalmazza az azonosítót (pl. `BR10_tol_nagyobb_mint_ig_eseten_nincs_teendo`). `Core` sorlefedettség ≥ 90% (NFR-41).
- Spec-megfelelőségi teszt a `docs/spec/` alatti xlsx-ek ellen (15.2). Szándékos eltérés csak a kivétellistában.
- Golden teszt: régi és új kimenet kibontva, fejléc után rendezett sorhalmazként összevetve (15.3).
- Integrációs: Testcontainers MSSQL szintetikus seeddel (`Category=Integration`); delta-határok `23:59:59.997` és `00:00:00`; WireMock a Depersonra és a DWH-ra.
- Architektúra-teszt: a Core nem hivatkozik az Infrastructure-re és a Workerre.
- Regressziós eset: a 2026-12-i szállás-incidens (10144/10145), a várt kimenetel a BR-59c szerint.
- Teszt nem javítható úgy, hogy kikapcsolod, `Skip`-eled vagy lazítod az elvárását; ha a teszt rossz, mondd meg, miért.

## Biztonság, titkok, személyes adat

- **A repó publikus** (NY-15). Titok (token, jelszó, kapcsolati karakterlánc) **soha** nem kerülhet a repóba, a git-előzményekbe sem, naplóba, hibaüzenetbe vagy tesztbe (NFR-10, R-06). Fejlesztéshez `dotnet user-secrets`; teszt- és éles környezetben környezeti változó / `env_file` / Docker secret (SPEC 10).
- Deperszonalizálás előtti adat csak memóriában vagy ideiglenes, futás végén törölt könyvtárban lehet (NFR-11, BR-52d).
- Tesztadat **csak szintetikus**. A 2018-as mintacsomag, éles DB-kivonat vagy DWH-hibanapló valós adattal nem kerülhet a repóba.

## Háttéranyagok (nem a repó része)

- DWH-specifikációk és mellékletek: `H:\MUNKA\IPARKER\FRISS\` (a lista: SPEC Melléklet A). A tesztekhez szükséges xlsx-ek másolata a `docs/spec/` alatt lesz (T-0.7). A mintacsomag személyes adatot tartalmaz: nem másolható be.
- Régi kliens: `C:\Users\hatvanis\source\repos\IparkerClient` (`fphgov/IparkerClient`). Csak referencia: viselkedést onnan csak akkor vegyél át, ha a SPEC nem rendelkezik másként; az ismert hibáit (SPEC 18) ne vidd át.
- Webes kliens: `C:\Users\hatvanis\source\repos\IPARKER` (`fphgov/IPARKER`); EF-modell: `IPARKER.Persistence/iparkerKKSzBProdContext.cs`.
- Éles vagy teszt DB-hez nincs közvetlen hozzáférésed: a lekérdezést a felhasználó futtatja, te adod meg az SQL-t.
