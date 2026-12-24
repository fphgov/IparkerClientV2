# TASKS.md – IPARKER DWH adatküldő

Forrás: `docs/SPEC.md` 16–19. fejezet (v0.3, 2026-12-21). Ha egy feladat és a SPEC eltér, a SPEC az irányadó.

## Szabályok

- **Jelölés:** `[ ]` nyitott · `[~]` folyamatban · `[x]` kész · `[-]` elhagyva (indoklással) · `⛔ NY-xx` nyitott kérdés blokkolja · `→ T-x.y` függőség · **👤** a feladatot (részben) a felhasználónak vagy az üzemeltetésnek kell elvégeznie: Claude ellenőrzőlistát, SQL-t, levéltervezetet vagy dokumentációt készít, a beállítást nem végzi el.
- **Méret:** egy feladat nagyjából fél–két nap munka. Ha nagyobbnak bizonyul, a terv javasolja a szétbontását (`T-1.2a`, `T-1.2b`).
- **Sorrend:** mérföldkövenként a számozás szerint, a függőségeket (`→`) és a blokkolókat (`⛔`) figyelembe véve.
- **Feladat-azonosító és ág:** kezdés előtt Claude megadja a feladatkezelőbe felveendő task címét és leírását; a felhasználó létrehozza, és megadja az azonosítót. Ág: `task/<FeladatId>-<T-azonosító>-<rövid-név>`, a `master`-ből. Az azonosító és az ág a Munkanaplóba kerül.
- **Kész** egy feladat, ha:
  - a kész-feltétele teljesül;
  - minden hivatkozott üzleti szabálynak (BR-xx) van tesztje;
  - a `dotnet build`, a `dotnet test` és a `dotnet format --verify-no-changes` zöld;
  - a SPEC-módosítási javaslatok jóvá vannak hagyva és be vannak vezetve;
  - a dokumentációs jegyzetek (`docs/jegyzetek/`) frissítve vannak azzal, ami a feladatból a rendszertervhez, a telepítési és üzemeltetési leíráshoz vagy a kézikönyvhöz kell;
  - a TASKS.md frissítve van.
- **Archiválás:** a merge után a kész feladat sora a `docs/tasks-done.md`-be kerül, néhány mondatos megjegyzéssel (mi készült el, a döntések, a nyitott pontok); a nyitott pontok a célfeladatba. Itt csak a Munkanapló sora marad.
- **Időnyilvántartás** (Munkanapló): Europe/Budapest, `ÉÉÉÉ-HH-NN óó:pp`.
  - **Kezdet:** a feladat tervének jóváhagyása; Claude a rendszerórából rögzíti.
  - **Befejezés:** a PR merge-ének ideje (`gh pr view --json mergedAt`); PR nélkül az utolsó push ideje.
  - **Eltelt:** naptári idő (éjszaka, hétvége is), `n`/`ó`/`p` egységben. Utólagos munka egy lezárt feladaton külön sorba kerül (`T-x.y (javítás)`), a feladatidő a sorok összege.
  - A 👤 feladatoknál az időt a felhasználó adja meg, ha kéri; egyébként üres marad.
  - Mérföldkő-összesítés a Munkanapló alatt: *Átfutás* (első kezdettől utolsó befejezésig, csak lezárt mérföldkőnél) és *Feladatidő* (a feladatok összeadott ideje).

## Állapot (átadás)

A session-ök közötti átadás (CLAUDE.md, „Session indítása”). Minden fordulópontnál frissül; mindig a **jelen** állapotot írja le.

- **Frissítve:** 2026-12-24 17:48
- **Utolsó lezárt feladat:** T-1.14 (#38366, PR #18, merge 2026-12-24 17:41). Archiválva a `tasks-done.md`-ben.
- **Folyamatban lévő feladat:** **T-1.15** (hibaosztályozás és újrakezdési pont, BR-60, BR-64a), #38367, ág `task/38367-T-1.15-hibaosztalyozas` (létrehozva). Fázis: **terv jóváhagyva (2026-12-24 17:48); kód kész** (`Core/Hibakezeles/`, `DwhHibakod` új konstansai, tesztek `Hibakezeles/`, katalógus-olvasó a `SpecDokumentumok`-ban; build, test 3783, format zöld; rendszerterv- és kézikönyv-jegyzet frissítve). **SPEC 0.12 bevezetve** (jóváhagyva 2026-12-24; BR-60: `Egyeb` nem átmeneti; BR-64a teljes leképezés; 8.2 `UjrakezdesiPont` NULL = nincs feladó oldali pont). Commit, push, **PR #19** nyitva. A 31-es kódot a katalógus T-nek jelöli, a BR-64a kiöntésnek: a teszt név szerinti kivétellel a SPEC-et követi. Terv: `Core/Hibakezeles/` – `HibaJelleg` (Idotullepes, HalozatiHiba, HttpStatusz, SoapKommunikacio, SoapUzletiFault, Hitelesites, Egyeb) → `HibaOsztalyozas.Osztalyoz` → `Atmeneti`/`NemAtmeneti` (BR-60; `Egyeb` nem átmeneti); `UjrakezdesiPont` (Levalogatas, Kiontes, NaploElallitas, Tomorites) és `UjrakezdesiPontok.Kodhoz(kod)` a teljes v4.1 katalógusra, csak kód szerint (a T-kódok `null`: DWH-oldali technikai); spec-teszt a katalógus xlsx ellen. Jóváhagyott leképezés: tömörítés = SOAP fault, 13, 22, 34; kiöntés = 20, 28, 31, 32, 33, 51, 54, 61; napló = 16–19, 41; leválogatás = 29, 52, 53, 58, 59, 60, 200–206, 210; nincs = 10–12, 14, 21, 23–27, 30, 35, 40. SPEC 0.12 pontosításként javasolandó. A T-1.11 továbbra is blokkolt (⛔ NY-02, NY-03, NY-22).
- **Nem commitolt változások az ágon:** a T-1.14 archiválása (Munkanapló befejezés, `tasks-done.md`, a sor törlése), a T-1.15 kezdése, ez a szakasz; a T-1.15 első commitjába kerülnek.
- **Megbeszélés alatt (2026-12-23):** a mostani **Windows Server 2012 R2** teszt host (IP-je a gatewaynél engedélyezett) használata, amíg a Linux host IP-je (2027. január) nincs meg. Irány: **kézi telepítés** (self-contained win-x64 zip + PowerShell-script Windows Service-ként, a T-7.2 korábban), self-hosted runner nélkül. A .NET 10 támogatja a 2012 R2-t (x64, ESU mellett; VC++ 2015–2019 redist). A felhasználó szerint a 2022-es host valószínűleg nem kell: a végleges teszt is Linux/Docker lesz, a 2012 R2 csak átmeneti. SPEC 13.2-javaslat (Claude, 2026-12-23) jóváhagyásra vár; utána T-0.1, T-7.2, T-7.3a, NY-09 igazítása. Nyitott: van-e ESU a gépen.
- **Függőben:** Dependabot PR #7 (`global.json` SDK-minimum 10.0.100 → 10.0.405, CI zöld). A fejlesztői gépen 10.0.401 van; merge előtt az SDK-t frissíteni kell (≥ 10.0.405), különben a helyi build nem indul (`rollForward: latestFeature`).
- **Ágvédelem:** kész (2026-12-22), `master-vedelem` ruleset; ellenőrizve.
- **Következő lépés:** CI és review, merge (a felhasználó); utána archiválás (`tasks-done.md`, Munkanapló befejezés `mergedAt`-ből), majd a következő M1/M2 feladat.
- **A felhasználótól várt:** a T-1.15 PR merge-e; opcionálisan a 10146 ellenőrzése (üres csomag volt-e; a T-3.9 előtt); döntés a SPEC 13.2-javaslatról (nem sürgős, a T-2.5-ig); döntés a PR #7-ről (előbb a helyi SDK ≥ 10.0.405); a `FakeTimeProvider` felvétele a T-3.x-nél kérdés.

## Munkanapló

| Feladat | Feladat-ID | Ág | Kezdet | Befejezés | Eltelt |
|---|---|---|---|---|---|
| T-0.4 | #38335 | `task/38335-T-0.4-solution-vaz` | 2026-12-21 19:59 | 2026-12-22 08:17 | 12ó 18p |
| T-0.13 | #38336 | `task/38336-T-0.13-spec-0.4` | 2026-12-22 09:49 | 2026-12-22 10:02 | 13p |
| T-0.5 | #38337 | `task/38337-T-0.5-ci` | 2026-12-22 10:11 | 2026-12-22 10:31 | 20p |
| T-0.7 | #38338 | `task/38338-T-0.7-spec-xlsx` | 2026-12-22 11:18 | 2026-12-22 12:38 | 1ó 20p |
| T-1.1 | #38339 | `task/38339-T-1.1-adatkor-leirok` | 2026-12-22 13:19 | 2026-12-22 14:03 | 44p |
| T-1.4 | #38341 | `task/38341-T-1.4-mezoformazok` | 2026-12-22 18:42 | 2026-12-22 20:00 | 1ó 18p |
| T-1.5 | #38354 | `task/38354-T-1.5-sorformazo` | 2026-12-23 09:15 | 2026-12-23 14:49 | 5ó 34p |
| T-1.6 | #38355 | `task/38355-T-1.6-naplo` | 2026-12-23 17:19 | 2026-12-23 17:54 | 35p |
| T-1.7 | #38360 | `task/38360-T-1.7-csomagnev` | 2026-12-23 22:55 | 2026-12-23 23:04 | 9p |
| T-1.8 | #38361 | `task/38361-T-1.8-checksum` | 2026-12-24 09:38 | 2026-12-24 09:47 | 9p |
| T-1.9 | #38362 | `task/38362-T-1.9-idoszak` | 2026-12-24 10:23 | 2026-12-24 10:58 | 35p |
| T-1.10 | #38363 | `task/38363-T-1.10-allapotgep` | 2026-12-24 11:21 | 2026-12-24 13:15 | 1ó 54p |
| T-1.12 | #38364 | `task/38364-T-1.12-egyeztetes` | 2026-12-24 13:50 | 2026-12-24 14:03 | 13p |
| T-1.13 | #37426 | `task/37426-T-1.13-elozetes-ellenorzes` | 2026-12-24 14:20 | 2026-12-24 14:49 | 29p |
| T-1.14 | #38366 | `task/38366-T-1.14-feladat-validacio` | 2026-12-24 16:53 | 2026-12-24 17:41 | 48p |
| T-1.15 | #38367 | `task/38367-T-1.15-hibaosztalyozas` | 2026-12-24 17:48 | | |

| Mérföldkő | Átfutás | Feladatidő |
|---|---|---|
| – | | |

---

## Azonnali teendők (a régi kliens és az éles üzem)

Ezek nem az új repó feladatai, de az átállásig a régi kliens üzeme rajtuk múlik. Mind 👤.

| ID | Feladat | Határidő | Kész, ha |
|---|---|---|---|
| A-1 | [~] **DWH tokenek megújítása.** Éles: kész (2026-12). Teszt: még nincs feltéve (lejár 2027-01-08; a teszt kliens most nem fut) | a teszt kliens következő használata előtt; az új kliensnél a telepítéskor (felhasználó intézi) | a régi kliens az új tokennel sikeresen kérdez státuszt |
| A-2 | [ ] Az e-mail gyorsjavítás (`Utility.cs`: `SendEmail` hibája csak naplózódik, R-20) Release buildje és telepítése az éles szerverre | azonnal | a szállás napi futása SMTP-hiba mellett is eljut a feltöltésig |
| A-3 | [ ] A 2026-12-i incidens lezárása: `-status` próba (10146), majd `-upload`; a szállás csomag `2026-12-12`-től tegnapig | A-2 után | szállás és üzlet utolsó küldése 50 vagy 6; Melléklet D lekérdezése nem mutat új hézagot |
| A-4 | [ ] A kapcsolatbontások okának tisztázása, ha a `-status` továbbra is hibázik (a NISZ-értesítés 2026-11-09-i, nem magyarázza) | A-3 közben | ok ismert, vagy a hiba megszűnt |
| A-5 | [ ] A `KuldesLog_Mentes_20261218` mentőtábla törlése | A-3 után 2–3 héttel | tábla törölve |
| A-6 | [ ] Az SMTP relay (`172.22.1.104:25`) elérhetetlenségének bejelentése az üzemeltetésnek | azonnal | értesítő e-mailek újra mennek |

---

## M0 – Előkészítés (SPEC 16 F0)

| ID | Feladat | SPEC | Kész, ha |
|---|---|---|---|
| T-0.1 | [ ] 👤 Az új teszt (Windows 2022) és éles (Linux Docker) host **kimenő IP-címének engedélyeztetése** a KKSzB-nél. Hosszú átfutás: elsőként indítani. Docker esetén a NAT-olt cím számít. A felhasználó intézi, az ünnepek után (a szerver kiválasztása után, NY-10). | 7.1, F0 | mindkét IP engedélyezve, visszaigazolással |
| T-0.2 | [ ] 👤 Titokrotáció: régi tokenek, a `DWHService.cs` teszt jelszava, a `docker-compose.yml` DB jelszava; a titkok eltávolítása a régi repók aktív ágáról | 10, R-06 | a régi titkok érvénytelenek |
| T-0.6 | [ ] 👤 Az aktuális WSDL beszerzése a KKSzB gateway-ről, verziózva a repóba ⛔ NY-19 | 7.1 | WSDL a repóban, forrással és dátummal |
| T-0.8 | [ ] 👤 R-01 hatásfelmérés (Melléklet C) az éles DB-n, mind a hat táblára | 18, NY-08 | érintett rekordszám táblánként dokumentálva |
| T-0.9 | [ ] 👤 A teljes `KuldesLog` folytonossági vizsgálata (Melléklet D); a hézagok és beragadt rekordok (pl. 4748) tisztázása | 16 F0 | eltéréslista, mindegyikhez döntés |
| T-0.10 | [ ] 👤 Kérdéscsomag a DWH supportnak: NY-02, 03, 04, 05, 07, 08, 13, 17, 19, 20, 22 | 19 | válaszok a SPEC-be bevezetve |
| T-0.11 | [ ] 👤 Kérdések az üzemeltetésnek: NY-06, 09, 10, 12, 14, 21, 25; az IT-nak: NY-11; a szakrendszergazdának: NY-16, NY-23 | 19 | válaszok a SPEC-be bevezetve |

---

## M1 – Domain mag (`Iparker.Dwh.Core`)

IO-mentes, teljesen unit-tesztelt. Lefedettség ≥ 90% (NFR-41).

| ID | Feladat | SPEC | Kész, ha |
|---|---|---|---|
| T-1.11 | [ ] DWH státuszszöveg és hibanapló értelmezése (6-os átminősítés, 210 kivétel, 203 intervallum kiolvasása) | BR-63, BR-58 ⛔ NY-02, NY-03, NY-22 | unit tesztek valós (anonimizált) szövegmintákkal |
| T-1.15 | [~] Hibaosztályozás (átmeneti / nem átmeneti) és újrakezdési pont | BR-60, BR-64a | unit tesztek |

---

## M2 – Integrációk (`Iparker.Dwh.Infrastructure`)

| ID | Feladat | SPEC | Kész, ha |
|---|---|---|---|
| T-2.1 | [ ] SQL leválogatás a leírókból (félig nyitott intervallum, `uzem` JOIN + DISTINCT); az `Iparker.Dwh.Infrastructure.Tests` projekt itt jön létre. A sor a DB-oszlopnév → érték szótár, a `RendezesiOszlopok`-kal együtt; `ORDER BY` nem kell, a Core rendez (T-1.5) | BR-10a – BR-10c | Testcontainers: határesetek `23:59:59.997` és `00:00:00` |
| T-2.2 | [ ] `KuldesLog`, `KuldesLogEsemeny`, `ERRORS` repó; nullable modell; az azonos időszakú korábbi `KuldesSorszama`-k leválogatása állapotszűrés nélkül (BR-14, → `CsomagVerzio`) | 8.1, 8.2, R-08, R-17, BR-14 | integrációs tesztek; `KuldesLogId` soha 0 |
| T-2.3 | [ ] Deperson kliens (HTTP-státusz, `ErrorCode`, fejléc- és sorszám-ellenőrzés, időkorlát) | 7.2, BR-50 – BR-53d | WireMock: siker, 500, `ErrorCode`, lassú válasz |
| T-2.4 | [ ] tar.gz író (`System.Formats.Tar`) | BR-09a | könyvtár nélküli, `0440`; GNU `tar` kibontja |
| T-2.5 | [ ] SOAP kliens generálása a T-0.6 WSDL-ből; fejlécek, `nseip:Tenant`, MTOM | 7.1, D-08 → T-0.6 | WireMock fake ellen működik; **MTOM-próba a teszt hostról** az int-kkszb felé (→ T-0.1) |
| T-2.6 | [ ] Tartalék: kézi SOAP 1.2 + MTOM `HttpClient`-tel (csak ha T-2.5 MTOM-próbája bukik) | D-08 | 3 művelet működik |
| T-2.7 | [ ] TLS: CA-könyvtár, `CustomRootTrust`, tanúsítványadatok rögzítése, érthető hibaüzenet | BR-65a – BR-65e | teszt saját CA-val: elfogad, idegen gyökeret elutasít, az üzenet megnevezi az okot |
| T-2.8 | [ ] `GetDocumentStatusByFilename` (ha a WSDL-ben van) | BR-55, BR-58 ⛔ NY-19 | WireMock teszt |
| T-2.9 | [ ] Csomagtár (`KuldesCsomag`) és megőrzés szerinti takarítás | D-11 ⛔ NY-14 | integrációs teszt |
| T-2.10 | [ ] Applock (`sp_getapplock`) | BR-70 | két párhuzamos futásból egy kapja meg |
| T-2.11 | [ ] SMTP értesítő, hibatűrő (hiba csak naplózódik) | 7.4, NFR-23 | elérhetetlen SMTP mellett a küldés lefut |

---

## M3 – Worker (`Iparker.Dwh.Worker`) és migrációk

| ID | Feladat | SPEC | Kész, ha |
|---|---|---|---|
| T-3.1 | [ ] DbUp migrációk: 8.2 táblák; `FolyamatStatusz` kiegészítése (katalógus kódjai, 901/902/903/999); `DwhHibakod` feltöltése a v4.1 katalógusból | 8, BR-50a2, BR-50c | üres és éles másolat DB-n is lefut; idempotens |
| T-3.2 | [ ] Host, konfiguráció (`Options` + `ValidateOnStart`), Windows Service és konténer mód | 9.3, 10, NFR-42 | mindkét módban elindul |
| T-3.3 | [ ] Indulási ellenőrzések: környezet-végpont egyezés, sémaverzió, token lejárat, megszakadt küldések | 9.4/5, NFR-05, BR-55 | eltérő környezetnél nem indul |
| T-3.4 | [ ] Ütemező (Cronos, Europe/Budapest), idempotens feladatbeszúrás | FR-01, FR-03, D-12 | napváltás és DST tesztelve |
| T-3.5 | [ ] Feladatfeldolgozó: atomikus kivétel, applock, újravalidálás, lezárás | 9.4/2, FR-19, FR-20 | integrációs teszt |
| T-3.6 | [ ] Küldési folyamat végig (időszak → leválogatás → Deperson → állományok → előellenőrzés, FR-07; a hibás előellenőrzés állapotkódja nyitott, T-1.13 → tar.gz → checksum → csomagtár → feltöltés → státusz) | 9.4/3 | WireMock-kal üres és nem üres csomag mindkét adatkörre |
| T-3.7 | [ ] Feltöltés újrapróbálás, időkorlát, 903 | BR-57, BR-61, BR-61a | fake timeout → 903, nem 60 |
| T-3.8 | [ ] Esti státuszlekérdezés (polling nélkül, D-17), hibanapló letöltés (`DwhHibanaplo`), „Nem tartozik hiba log” kezelése | FR-03, FR-04, FR-46, BR-60c, BR-62 | fake státuszsorozatok |
| T-3.9 | [ ] Automatikus egyeztetés bekötése (a napi korlát számolása a `KuldesLogEsemeny`-ből, BR-59b; a `Javitas` végrehajtása egy tranzakcióban; a 10146 ellenőrzése: üres csomag volt-e) | FR-08, 6.9a → T-1.12 | a 10144/10145 eset végigfut fake DWH-val |
| T-3.10 | [ ] Fault-kezelés („A csomag már létezik.”, metaadat-hibák) | BR-60a, BR-60b | fake faultokkal |
| T-3.11 | [ ] Kézi feladattípusok: StatuszLekerdezes, PotloKuldes, DryRun, Ujrakuldes, LancUjrainditas, KuldesLezarasa, Kapcsolatteszt | FR-10 – FR-17 | típusonként integrációs teszt |
| T-3.12 | [ ] `TeljesTablaKuldes` (opcionális) | FR-18 ⛔ NY-08 | – |
| T-3.11a | [ ] `LancIgazitas`: előnézet (dry-run) és végrehajtás, elavult előnézet elutasítása, `KuldesLogEsemeny` + `ERRORS` napló | FR-21, BR-59d, BR-59c, G3 | a 2026-12-18-i kézi javítás regressziós tesztként lejátszható; előnézet nem módosít |
| T-3.13 | [ ] CLI: `run-once <feladattípus> [--adatkor] [--dry-run]`, `KuldesFeladat` naplózással | 9.4/6 | UI nélkül pótló küldés indítható |
| T-3.14 | [ ] Szívverés (`WorkerAllapot`), `/health` | 9.4/4, 9.4/7, NFR-31 | Docker `HEALTHCHECK` működik |
| T-3.15 | [ ] Értesítések: FR-40 – FR-46 | 5.4 | eseményenként teszt (Mailpit vagy fake SMTP) |
| T-3.16 | [ ] Strukturált naplózás (Serilog, konzol JSON / gördülő fájl) | NFR-30 | a kötelező mezők megjelennek; token nincs a naplóban |

---

## M4 – Összevetés és tesztelés

| ID | Feladat | SPEC | Kész, ha |
|---|---|---|---|
| T-4.1 | [ ] Szintetikus seed az integrációs tesztekhez (valós személyes adat nélkül) | 15.4, NFR-11 | mindkét adatkör minden állományához van adat |
| T-4.2 | [ ] Golden teszt keretrendszer: régi kliens kimenete vs. új dry-run, kibontva, rendezett sorhalmazként; elvárt eltérések kimutatása; az `Iparker.Dwh.Golden.Tests` projekt itt jön létre | 15.3, NFR-01 | egy kiválasztott napra lefut az éles DB másolatán |
| T-4.3 | [ ] E2E a teszt hostról az int-kkszb felé: üres, nem üres, ismételt küldés, lánc-újraindítás | 15.5 → T-0.1 | mind a négy eset sikeres |
| T-4.4 | [ ] Átállási próba az éles DB másolatán, visszaállással | 15.6 | jegyzőkönyv |

---

## M5 – Deperson költöztetés

| ID | Feladat | SPEC | Kész, ha |
|---|---|---|---|
| T-5.1 | [ ] 👤 A futó Deperson verzió, DB, salt és konfiguráció felmérése ⛔ NY-06, NY-21 | 13.3, BR-56d | leltár |
| T-5.2 | [ ] Konténer (izolált hálózat, publikált port nélkül, csak olvasható FS ahol lehet) | 13.3, NFR-13 | elindul a backend hálózaton |
| T-5.3 | [ ] 👤 DB, kulcsok, konfiguráció változatlan átvitele | 13.3, BR-56d | – |
| T-5.4 | [ ] Kimenet-összevetés régi és új példány között | 13.3 | ugyanarra a bemenetre bájtra azonos kimenet |

---

## M6 – Webes admin modul (`IPARKER` repó)

| ID | Feladat | SPEC | Kész, ha |
|---|---|---|---|
| T-6.1 | [ ] EF bővítés a 8.2 táblákkal (csak olvasás + `KuldesFeladat` írás) | 11.1, 8.3 | – |
| T-6.2 | [ ] Jogosultságok: `DwhMegtekinto`, `DwhSzakrendszergazda`, `DwhAdmin` ⛔ NY-11 | 11.3 | a mátrix minden sora tesztelve |
| T-6.3 | [ ] Áttekintés (adatkör-kártyák, hézagjelzés, szívverés, token- és tanúsítványlejárat) | FR-30, FR-34 | – |
| T-6.4 | [ ] Küldések lista és részletek (idővonal, hibanapló, `ERRORS`, csomag letöltése) | FR-31, FR-32 | – |
| T-6.5 | [ ] Feladatok lista, új feladat varázsló, visszavonás; megerősítés a kockázatos műveleteknél | FR-33, FR-17, 11.2 | – |
| T-6.5a | [ ] „Lánc igazítása” űrlap (DWH szerinti időszak, forrás, indoklás), előnézet megjelenítése, jóváhagyás után végrehajtás | FR-21, BR-59d, 11.3 | csak admin; előnézet nélkül nem indítható |
| T-6.6 | [ ] Rendszer oldal, kapcsolatteszt indítása | FR-34, FR-16 | – |
| T-6.7 | [ ] Környezetjelző sáv (ÉLES / TESZT) | FR-35 | minden oldalon |
| T-6.8 | [ ] 👤 Felhasználói elfogadás a szakrendszergazdával | F5 | elfogadva |

A webes kliens .NET 10-re emelése külön feladat (NY-18; a .NET 9 támogatása 2026 novemberében lejárt).

---

## M7 – Telepítés és dokumentáció

| ID | Feladat | SPEC | Kész, ha |
|---|---|---|---|
| T-7.1 | [ ] Worker Dockerfile (nem-root, `runtime:10.0`, `TZ`), compose (frontend/backend hálózat, CA-kötet, `env_file`) ⛔ NY-10 (host: LINVDOCK1T/LINVDOCK1 vagy új szerver, döntés folyamatban) | 13.1 | éles hoston elindul |
| T-7.2 | [ ] Windows Service telepítő script (`deploy/windows`) ⛔ NY-09 | 13.2 | teszt hoston telepíthető és eltávolítható |
| T-7.3 | [ ] Image build és push (pinelt címkék) | 13.1 ⛔ NY-10 | – |
| T-7.3a | [ ] **CD a teszt környezetbe:** PR-re a CI (T-0.5) fut; a `master`-be merge után automatikus telepítés a teszt hostra (Windows Service vagy Docker, NY-09), utána füstteszt (`/health`, kapcsolatteszt); élesre telepítés kézi jóváhagyással (GitHub Environment). Self-hosted runner a teszt, illetve az éles hoston (a gateway IP-szűrése és a belső hálózat miatt). Titkok GitHub Environment secretből vagy a hoston lévő `env_file`-ból, soha nem a repóból | 13 → T-0.5, T-7.1/T-7.2 ⛔ NY-09, NY-10 | egy PR merge-e után a teszt hoston az új verzió fut, és a füstteszt zöld |
| T-7.4 | [ ] A `docs/jegyzetek/` alapján: `docs/rendszerterv.md` (benne: Integrációs szerződés) | 0, 5–12, 20 | áttekintve |
| T-7.5 | [ ] A `docs/jegyzetek/` alapján: `docs/telepites-uzemeltetes.md` (runbook, CA-csere, tokencsere) | 4, 10, 12–14 | üzemeltetés áttekintette |
| T-7.6 | [ ] A `docs/jegyzetek/` alapján: `docs/felhasznaloi-kezikonyv.md` | 3, 5, 6.4–6.9, 11, 14.4 | szakrendszergazda áttekintette |

---

## M8 – Átállás (SPEC 16 F4–F7)

| ID | Feladat | SPEC | Kész, ha |
|---|---|---|---|
| T-8.1 | [ ] Párhuzamos futás: élesben az új worker dry-run módban, a régi küld; napi golden összevetés; az ütemezés átfedés nélkül | F4, BR-71 | **10 egymást követő nap** nem várt eltérés nélkül |
| T-8.2 | [ ] 👤 Cutover: régi Task Scheduler feladat letiltása, új worker éles módba | F6 | 3 egymást követő sikeres nap mindkét adatkörben |
| T-8.3 | [ ] Visszaállási terv kipróbálva (utolsó rekord nem lehet 901/902/903/999 vagy új DWH kód) | 16 | – |
| T-8.4 | [ ] R-01 adatpótlás ⛔ NY-08 | F7, FR-18 | a DWH visszaigazolja |
| T-8.5 | [ ] `egyeb_uzem_azon` deperszonalizálására átállás, ha a DWH support és az adatvédelem így dönt ⛔ NY-07 | BR-04a | döntés megszületett; ha átállás, egyeztetett időpontban élesítve |
| T-8.6 | [ ] 👤 Régi kliens archiválása | F7 | repó archivált, Task Scheduler feladat törölve |
| T-8.7 | [ ] Dokumentáció véglegesítése | F7 | elfogadva |

---

## Nyitott kérdések és amit blokkolnak

| NY | Téma | Kitől | Blokkolja |
|---|---|---|---|
| NY-02 | 6-os státusz, státuszszöveg formátuma | DWH support | T-1.11 |
| NY-03 | hibanapló kódoszlopa | DWH support | T-1.11 |
| NY-04 | ismételt küldés checksumja | DWH support | T-3.11 (Ujrakuldes) |
| NY-05 | timeout utáni „A csomag már létezik.” | DWH support | T-3.10 |
| NY-06 | Deperson DB, salt, verzió | üzemeltetés, ASP Keret | T-5.1 – T-5.4 |
| NY-07 | `egyeb_uzem_azon` bevezetése | DWH support, adatvédelem | T-8.5 |
| NY-08 | R-01 pótlás módja | DWH support | T-3.12, T-8.4 |
| NY-09 | teszt host kialakítása | üzemeltetés | T-7.2 |
| NY-10 | éles host (LINVDOCK1T/LINVDOCK1 vagy új szerver), registry, SQL login | felhasználó, üzemeltetés | T-7.1, T-7.3 |
| NY-11 | Entra ID szerepkörök | IT, szakrendszergazda | T-6.2 |
| NY-12 | SMTP relay Linuxról | üzemeltetés | T-2.11 élesítése |
| NY-13 | Tenant azonosító környezetfüggése | DWH support | T-2.5 |
| NY-14 | csomagok megőrzési ideje | adatvédelem | T-2.9 |
| ~~NY-15~~ | lezárva: `fphgov/IparkerClientV2`, publikus | – | – |
| NY-16 | ősfeltöltés | szakrendszergazda, DWH | – (nem cél) |
| NY-17 | spec-verziók frissessége | DWH support | T-0.7 |
| NY-18 | webes kliens .NET 10 | fejlesztés | M6 ütemezése |
| NY-19 | aktuális WSDL, `GetDocumentStatusByFilename` | DWH support, KKSzB | T-0.6, T-2.5, T-2.8 |
| NY-20 | javító csomag időszaka | DWH support | T-1.9 véglegesítése |
| NY-21 | Deperson verzió lekérdezése | ASP Keret, üzemeltetés | T-5.1, FR-16 |
| NY-22 | figyelmeztetés vs. hiba a naplóban | DWH support | T-1.11 |
| NY-23 | ADO `bevallas` (9) adatkör | fejlesztés, szakrendszergazda, DWH | hatókör |
| NY-25 | RFNY-kapcsolattartók, éles tanúsítványlevél | üzemeltetés | T-7.5 (CA-csere folyamata) |
