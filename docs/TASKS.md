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

- **Frissítve:** 2027-01-01 (T-3.8: PR #35 nyitva)
- **Utolsó lezárt feladat:** T-3.14 (#38383, PR #34, merge 2027-01-01 15:44). Archiválva a `tasks-done.md`-ben (a T-3.8 ágán).
- **Folyamatban lévő feladat:** **T-3.8** (esti státuszlekérdezés, BR-51 függő küldés, hibanapló; FR-03, FR-04, FR-46, BR-60c, BR-62, D-17). #38384, ág `task/38384-T-3.8-statuszlekerdezes`. Fázis: **kód, tesztek, jegyzetek kész; build, teszt (4411), format zöld; SPEC 0.24 bevezetve (a két javaslat jóváhagyva, 2027-01-01); commit `15f7a0a`, PR #35 nyitva, review/merge-re vár.** Eltérések a tervtől (jóváhagyva vagy jelezve, 2027-01-01): ütemezett `StatuszLekerdezes` függő küldés nélkül `Kesz` (a `FeladatValidacio` kézi forrásnál utasít el `NincsFuggoKuldes`-szel; felhasználói döntés); új repó-metódus nem kellett (`FeladatKuldesekAsync`); az események az 1501–1507 sávban (az 1401– a szívverésé), új `EsemenyAzonositoTests`; a T-3.14 `SzivveresTests.NFR31_…` versenyhelyzetének javítása kapuval (a `master`-en is bukott). SPEC 0.24 (jóváhagyva): (1) 5.2 `StatuszLekerdezes` sora: „küldés nélkül kézi kérésnél, ha van függő küldés; az ütemezett esti lekérdezés függő küldés nélkül is érvényes, nincs teendő”; (2) BR-62 pontosítás: a lekérdezés újrapróbálása a feltöltés beállításaival (`Dwh:Feltoltes:MaxProbalkozas`, `Dwh:FeltoltesIdokorlatMp`, 2-4-8-16 mp). Nyitott pontok a célfeladatokba (archiváláskor): T-2.5 `IDwhStatusz` SOAP + a `StatuszLekerdezes`, `StatuszLekerdezesVegrehajto` DI-je (a `KuldesFolyamat` is kéri); T-3.11 kézi, `KuldesLogId`-s `StatuszLekerdezes`; T-3.15 FR-46 e-mail (1507); T-1.11 BR-63. Terv: Core `Statusz/` (`IDwhStatusz` fake-kel, SOAP a T-2.5-ben; `DwhStatuszErtelmezes` `"<kód>[: szöveg]"` → kód / 999; `StatuszLekerdezes` egy küldésre, BR-60 újrapróba, hibanapló → `DwhHibanaplo` + `ERRORS`, BR-60c; `EstiStatuszLekerdezes` minden 3/0-ra, FR-46 eredmény), BR-51 a `KuldesFolyamat.NapiAsync`-ben (egy lekérdezés, újradöntés), `FuggoKuldesekAsync`, `IDwhHibanaploRepository` + SQL; Worker `StatuszLekerdezesVegrehajto`, `StatuszEsemenyek` 1401–; DI a T-2.5-ben. Döntések (felhasználó, 2027-01-01): BR-63 átminősítés a T-1.11-ben (NY-03, NY-22), most csak nyers mentés; a hibanapló az `ERRORS`-ba is (a régi kliens szerint). Kimarad: kézi `StatuszLekerdezes` (T-3.11), e-mail (T-3.15).
- **Nem commitolt változások az ágon:** nincs.
- **Teszt host (SPEC 0.20, jóváhagyva 2027-01-01):** átmenetileg a Windows Server 2012 R2 gép, kézi telepítéssel (T-7.2); véglegesen Linux Docker. Nyitott: van-e ESU a gépen (NY-09).
- **Függőben:** Dependabot PR #7 (`global.json` SDK-minimum 10.0.100 → 10.0.405, CI zöld). A fejlesztői gépen a 10.0.405 SDK telepítve (2027-01-01), a PR merge-elhető.
- **Ágvédelem:** kész (2026-12-22), `master-vedelem` ruleset; ellenőrizve.
- **Következő lépés:** a PR #35 CI-ja és merge-e; után a T-3.8 archiválása (a nyitott pontok a célfeladatokba) a következő feladat ágán.
- **A felhasználótól várt:** a PR #35 átnézése és merge-e; a következő feladat OpenProject-azonosítója; opcionálisan a 10146 ellenőrzése (a T-3.9 előtt); döntés a PR #7-ről.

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
| T-1.15 | #38367 | `task/38367-T-1.15-hibaosztalyozas` | 2026-12-24 17:48 | 2026-12-24 18:18 | 30p |
| T-2.1 | #38368 | `task/38368-T-2.1-levalogatas` | 2026-12-25 09:36 | 2026-12-25 10:45 | 1ó 9p |
| T-2.2 | #38369 | `task/38369-T-2.2-kuldeslog-repo` | 2026-12-25 16:06 | 2026-12-31 09:38 | 137ó 32p |
| T-2.3 | #38370 | `task/38370-T-2.3-deperson-kliens` | 2026-12-31 09:46 | 2026-12-31 10:06 | 20p |
| T-2.4 | #38371 | `task/38371-T-2.4-targz-iro` | 2026-12-31 10:38 | 2026-12-31 11:11 | 33p |
| T-2.7 | #38372 | `task/38372-T-2.7-tls` | 2026-12-31 11:59 | 2026-12-31 12:26 | 27p |
| T-2.10 | #38373 | `task/38373-T-2.10-applock` | 2026-12-31 12:56 | 2026-12-31 13:32 | 36p |
| T-2.11 | #38374 | `task/38374-T-2.11-smtp` | 2026-12-31 14:05 | 2026-12-31 15:10 | 1ó 5p |
| T-3.1 | #38375 | `task/38375-T-3.1-migraciok` | 2026-12-31 15:45 | 2026-12-31 16:19 | 34p |
| T-3.2 | #38376 | `task/38376-T-3.2-host` | 2026-12-31 16:53 | 2026-12-31 17:52 | 59p |
| T-3.3 | #38377 | `task/38377-T-3.3-indulasi-ellenorzesek` | 2026-12-31 17:57 | 2026-12-31 18:23 | 26p |
| T-3.4 | #38378 | `task/38378-T-3.4-utemezo` | 2026-12-31 18:34 | 2026-12-31 18:48 | 14p |
| T-3.5 | #38380 | `task/38380-T-3.5-feladatfeldolgozo` | 2027-01-01 12:03 | 2027-01-01 12:41 | 38p |
| T-3.6 | #38381 | `task/38381-T-3.6-kuldesi-folyamat` | 2027-01-01 13:02 | 2027-01-01 14:09 | 1ó 7p |
| T-3.7 | #38382 | `task/38382-T-3.7-feltoltes-ujraproba` | 2027-01-01 14:20 | 2027-01-01 14:34 | 14p |
| T-3.14 | #38383 | `task/38383-T-3.14-szivveres` | 2027-01-01 15:08 | 2027-01-01 15:44 | 36p |
| T-3.8 | #38384 | `task/38384-T-3.8-statuszlekerdezes` | 2027-01-01 15:50 | | |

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
| T-0.1 | [ ] 👤 A végleges teszt és az éles host (mindkettő Linux Docker; SPEC 13.2) **kimenő IP-címének engedélyeztetése** a KKSzB-nél. Hosszú átfutás: elsőként indítani. Docker esetén a NAT-olt cím számít. A felhasználó intézi, az ünnepek után (a szerver kiválasztása után, NY-10). | 7.1, F0 | mindkét IP engedélyezve, visszaigazolással |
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

---

## M2 – Integrációk (`Iparker.Dwh.Infrastructure`)

| ID | Feladat | SPEC | Kész, ha |
|---|---|---|---|
| T-2.5 | [ ] SOAP kliens generálása a T-0.6 WSDL-ből; fejlécek, `nseip:Tenant`, MTOM; az `IDwhFeltolto` megvalósítása és a `NapiKuldes`/`PotloKuldes` végrehajtók DI-regisztrációja (T-3.6) | 7.1, D-08 → T-0.6 | WireMock fake ellen működik; **MTOM-próba a teszt hostról** az int-kkszb felé (→ T-0.1) |
| T-2.6 | [ ] Tartalék: kézi SOAP 1.2 + MTOM `HttpClient`-tel (csak ha T-2.5 MTOM-próbája bukik) | D-08 | 3 művelet működik |
| T-2.8 | [ ] `GetDocumentStatusByFilename` (ha a WSDL-ben van) | BR-55, BR-58 ⛔ NY-19 | WireMock teszt |
| T-2.9 | [ ] Csomagtár (`KuldesCsomag`) és megőrzés szerinti takarítás | D-11 ⛔ NY-14 | integrációs teszt |

---

## M3 – Worker (`Iparker.Dwh.Worker`) és migrációk

| ID | Feladat | SPEC | Kész, ha |
|---|---|---|---|
| T-3.8 | [~] Esti státuszlekérdezés (polling nélkül, D-17); a napi küldés előtti státuszlekérdezés függő (3, 0) küldésnél (BR-51; a T-3.6 csak kihagyja az adatkört), hibanapló letöltés (`DwhHibanaplo`), „Nem tartozik hiba log” kezelése | FR-03, FR-04, FR-46, BR-60c, BR-62 | fake státuszsorozatok |
| T-3.9 | [ ] Automatikus egyeztetés bekötése (a napi korlát számolása a `KuldesLogEsemeny`-ből, BR-59b; a `Javitas` végrehajtása egy tranzakcióban; a 10146 ellenőrzése: üres csomag volt-e) | FR-08, 6.9a → T-1.12 | a 10144/10145 eset végigfut fake DWH-val |
| T-3.10 | [ ] Fault-kezelés („A csomag már létezik.”, metaadat-hibák) | BR-60a, BR-60b | fake faultokkal |
| T-3.11 | [ ] Kézi feladattípusok: StatuszLekerdezes, PotloKuldes, DryRun, Ujrakuldes, LancUjrainditas, KuldesLezarasa, Kapcsolatteszt | FR-10 – FR-17 | típusonként integrációs teszt |
| T-3.12 | [ ] `TeljesTablaKuldes` (opcionális) | FR-18 ⛔ NY-08 | – |
| T-3.11a | [ ] `LancIgazitas`: előnézet (dry-run) és végrehajtás, elavult előnézet elutasítása, `KuldesLogEsemeny` + `ERRORS` napló | FR-21, BR-59d, BR-59c, G3 | a 2026-12-18-i kézi javítás regressziós tesztként lejátszható; előnézet nem módosít |
| T-3.13 | [ ] CLI: `run-once <feladattípus> [--adatkor] [--dry-run]`, `KuldesFeladat` naplózással; `migrate` (a T-3.1 `SemaMigralo.MigralAsync`, D-13) | 9.4/6 | UI nélkül pótló küldés indítható |
| T-3.15 | [ ] Értesítések: FR-40 – FR-46; R-20 regresszió a teljes küldésen (SMTP-hiba nem állítja meg, a T-2.11-ből) | 5.4 | eseményenként teszt (Mailpit vagy fake SMTP) |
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
| T-7.1 | [ ] Worker Dockerfile (nem-root, `aspnet:10.0` (SPEC 0.23), `TZ`, `HEALTHCHECK` a `health` argumentummal), compose (frontend/backend hálózat, CA-kötet, `env_file`) ⛔ NY-10 (host: LINVDOCK1T/LINVDOCK1 vagy új szerver, döntés folyamatban) | 13.1 | éles hoston elindul |
| T-7.2 | [ ] Windows Service telepítő script (`deploy/windows`) az átmeneti 2012 R2 teszt hostra: self-contained win-x64 zip, telepítés, frissítés, eltávolítás PowerShellből; a .NET runtime ≥ 10.0.16 (GHSA-jhxf-6qff-p2jg, T-2.1); az ESU megléte: NY-09 | 13.2 | teszt hoston telepíthető és eltávolítható |
| T-7.3 | [ ] Image build és push (pinelt címkék) | 13.1 ⛔ NY-10 | – |
| T-7.3a | [ ] **CD a teszt környezetbe:** PR-re a CI (T-0.5) fut; a `master`-be merge után automatikus telepítés a **végleges (Linux Docker) teszt hostra** (az átmeneti 2012 R2 hostra kézzel, T-7.2; SPEC 13.2), utána füstteszt (`/health`, kapcsolatteszt); élesre telepítés kézi jóváhagyással (GitHub Environment). Self-hosted runner a végleges teszt, illetve az éles hoston (a gateway IP-szűrése és a belső hálózat miatt). Titkok GitHub Environment secretből vagy a hoston lévő `env_file`-ból, soha nem a repóból | 13 → T-0.5, T-7.1, T-0.1 ⛔ NY-10 | egy PR merge-e után a teszt hoston az új verzió fut, és a füstteszt zöld |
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
