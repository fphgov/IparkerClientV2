# IPARKER DWH adatküldő – Specifikáció

| | |
|---|---|
| **Dokumentum** | SPEC.md – az IPARKER → ASP2 adattárház (DWH) adatküldő kliens újraírásának specifikációja |
| **Verzió** | 0.29 (tervezet) |
| **Dátum** | 2027-01-02 |
| **Változás (0.29)** | Kézi lánc-igazítás (T-3.11a): az előnézet eredménye és a `KuldesLog` ujjlenyomata az előnézet feladatának `EredmenyUzenet`-jében; a nem javítható előnézet hibás; a végrehajtás ugyanazokkal a paraméterekkel, az ujjlenyomat egyezésével, időkorlát nélkül; az indoklás és az `UzenetAzonosito` régi és új értéke az eseménybe kerül (BR-59d, 8.2) |
| **Változás (0.28)** | A küldést módosító kézi feladatok (T-3.11b): a lánc-újraindítás azonnali küldés a BR-10 szerinti időszakra, üres csomagnál a reset nem hat; a dry-run hibás előellenőrzésnél is menti a csomagot, a feladat hibás (FR-12, FR-14, 5.2) |
| **Változás (0.27)** | Kapcsolatteszt (T-3.11): a DWH-lépés a legutóbbi `documentId`-val rendelkező küldésre kérdez, új konfigurációs kulcs nélkül; a Deperson-lépés egyszerű HTTP-elérhetőség; lépésenként 30 mp időkorlát; a `WorkerAllapot.UtolsoKapcsolatteszt` JSON-sémája (FR-16, 8.2) |
| **Változás (0.26)** | Fault-kezelés (T-3.10): „A csomag már létezik.” felismerése tartalmazás alapján; válasz nélküli kísérlet utáni újrapróbálásnál 901, első kísérletre 60 és riasztás (BR-60b) |
| **Változás (0.25)** | Automatikus egyeztetés (T-3.9): a 203-as intervallum kiolvasása a szövegből, oszlopszerkezettől függetlenül; a 210 is indít egyeztetést; checksum nélküli igazolt küldésnél blokkolás; a blokkolt egyeztetés a napi küldést nem állítja meg (BR-58, BR-59, BR-59a, BR-59b) |
| **Változás (0.24)** | Státuszlekérdezés (T-3.8): az ütemezett esti `StatuszLekerdezes` függő küldés nélkül is érvényes, nincs teendő (5.2); a státusz- és a hibanapló-lekérdezés újrapróbálása a feltöltés beállításaival (BR-62) |
| **Változás (0.22)** | A hibás feladó oldali előellenőrzés a küldést 60-as (Sikertelen feltöltés) állapotba teszi, a DWH-kód csak az `ERRORS` üzenetébe kerül (FR-07) |
| **Változás (0.21)** | A Deperson válaszformája igazolva, NY-26 lezárva (7.2, BR-50); a feladatfeldolgozó előbb a küldési zárat szerzi meg, csak utána veszi ki a feladatot (9.4/2) |
| **Változás (0.20)** | Teszt host: átmenetileg a meglévő Windows Server 2012 R2 (IP-je engedélyezett), kézi telepítéssel Windows Service-ként, self-hosted runner nélkül; véglegesen Linux Docker, az éleshez azonos felépítéssel (G2, 4, 7.1, 13.2, 16 F4, NY-09) |
| **Változás (0.19)** | Ütemező: az idempotencia napja a `KeresIdopontja` üzleti napja, csak `Forras = Utemezett` mellett és bármely állapotban; induláskor az aznap elmúlt időpont pótlása, korábbi napé nem; a Cronos a Core-ban (9.4/1) |
| **Változás (0.18)** | NFR-05: pontos hostegyezés, fejlesztői loopback-kivétel a TESZT-nek (4) |
| **Változás (0.17)** | Új tesztprojekt: `Iparker.Dwh.Worker.Tests` a host, a konfiguráció és a DI-bekötés tesztjeihez (9.2) |
| **Változás (0.16)** | A migrációk (T-3.1): a migráló az Infrastructure-ben, a napló a `DwhMigracioNaplo` tábla, a kézi futtatás a worker CLI-jéből (8.3); a `KuldesFeladat` `Tipus`, `Forras` és `Allapot` oszlopa CHECK kényszert kap; a `DwhHibakod.JavasoltTeendo` NULL-ozható, új oszlop a katalógus H/F jelölése (`HibaVagyFigyelmeztetes`); a `WorkerAllapot.UtolsoKapcsolatteszt` NULL-ozható; a `FolyamatStatusz` új sorainak neve (8.1, 8.2) |
| **Változás (0.15)** | A Deperson fejlesztői gépről nem érhető el (tűzfal, szerver tartomány): fejlesztéshez és teszthez WireMock, valós hívás csak a teszt hostról (7.2); a válasz formájának igazolása: NY-26 (0.21-ben lezárva) |
| **Változás (0.14)** | Az adatbázis időbélyegei Europe/Budapest helyi időben, mint a régi kliensben; a `KuldesLog.Checksum` `'null'` szöveges alapértéke olvasáskor hiányzó érték (8) |
| **Változás (0.13)** | BR-10b: az `INNER JOIN` + `DISTINCT` helyett az ezzel egyenértékű `EXISTS` félösszekapcsolás is megengedett |
| **Változás (0.12)** | A hibaosztályozás (BR-60) és az újrakezdési pontok (BR-64a) pontosítása: a nem besorolható hiba nem átmeneti; a hibakód-katalógus v4.1 minden kódjának újrakezdési pontja, csak kód szerint; a technikai kódoknak nincs feladó oldali pontja (8.2) |
| **Változás (0.11)** | A feladat-validáció (FR-19) típusonkénti szabályai; a szerepkört csak a felület ellenőrzi; a bizonytalan (903) és a feltöltés közben megszakadt (901) küldés blokkolja a láncot módosító feladatokat; a `TeljesTablaKuldes` az NY-08 lezárásáig nem indítható; az `Indoklas` az FR-21-nél is kötelező (8.2) |
| **Változás (0.10)** | A feladó oldali előellenőrzés (FR-07) kódlistája a hibakód-katalógus v4.1 szerint bővül: az időszak-mezők (53), a `szr_azon` (59), az állomány- és csomagnév (51), a napló hiánya (16), a hiányzó `.dat` (19), az állományszám (17) és a naplóformátum (41) |
| **Változás (0.9)** | Az egyeztetés pontosítása (BR-59, BR-59b): kliens előrébb tart, a 902-be kerülő küldések köre, az igazolható küldés kiválasztása, futó küldés mellett nincs egyeztetés, az igazolás jelölése az `UzenetAzonosito`-ban, a napi korlátba számító egyeztetések |
| **Változás (0.8)** | Az állapotgép kiegészül a BR-55, a BR-59, a BR-59d és a BR-60b által előírt átmenetekkel; az átmenet kulcsa (régi, új állapot, forrás), azonos állapot nem váltás (BR-53); a DWH-hibakódok tartománya az 50 nélkül értendő (6.9) |
| **Változás (0.7)** | A csomagverzió (BR-14) az azonos időszakú korábbi küldések mindegyikét figyelembe veszi, állapottól függetlenül |
| **Változás (0.6)** | A tört szám tizedesjele `,`, mint a régi kliensben, a DB-skálával (BR-08); a szöveges mezők trimmelése szándékos eltérés (NFR-01, 15.3) |
| **Változás (0.5)** | A Deperson felé a régi kliens fieldMappingje megy, az `egyeb_uzem_azon` továbbra is deperszonalizálás nélkül (BR-04, BR-04a, R-13, NY-07); a bevásárlóközpont `\|v` elírása javítva (R-22); a régi kliens további hibái a DB-séma alapján (R-23, R-24); a spec-teszt a típust és a formátumot is összeveti (15.2); „Adatkör-leíró” a fogalomtárban |
| **Változás (0.4)** | A küldés és a státuszlekérdezés külön ütemezve marad, mint a régi kliensben: hajnali küldés, napi egy esti státuszlekérdezés, folyamatos követés nélkül (FR-03, BR-62, BR-59, FR-46, D-17); kódmódosítás nélkül javítható hiba felületről javítható (G3), új `LancIgazitas` művelet (FR-21, BR-59d, 14.4) |
| **Változás (0.3)** | A 2026-12-i incidens tényei (kézi láncjavítás, a NISZ-értesítés dátuma); 903 a mérföldkövekben; a CA-kezelés egységesítése (BR-65b); új repó (`fphgov/IparkerClientV2`), repószerkezet, kódminőségi eszközök; D-09 megerősítve, D-16 (magyar azonosítók) |
| **Változás (0.2)** | Pontosítás az általános interfész-specifikáció v2.6, a hibakód-katalógus v4.1, a deperszonalizációs fieldMapping v1.3, a Smoke-leírás v1.2 és a WSDL-elérhetőségi tájékoztató alapján |
| **Státusz** | Egyeztetésre vár (lásd [19. Nyitott kérdések](#19-nyitott-kérdések)) |
| **Készítette** | Hatvani Sándor, Claude Code közreműködésével |

---

## 0. A dokumentum célja és felhasználása

Ez a dokumentum az **egyetlen forrás**, amelyből a projekt többi dokumentuma készül. Ha valami itt és egy származtatott dokumentumban eltér, ez a dokumentum az irányadó; az eltérést itt kell először javítani.

| Származtatott dokumentum | Fő forrásfejezetek | Célközönség |
|---|---|---|
| `CLAUDE.md` | 2, 6, 7, 8, 9, 10, 12, 15, 20 | AI-asszisztált fejlesztés: konvenciók, tiltások, domain-szabályok |
| `docs/TASKS.md` | 16, 17, 18, 19 | Fejlesztési feladatlista mérföldkövenként |
| `docs/rendszerterv.md` | 5–12, 20 | Fejlesztők, architektúra-felülvizsgálat |
| `docs/telepites-uzemeltetes.md` | 4, 10, 12, 13, 14 | Üzemeltetés |
| `docs/felhasznaloi-kezikonyv.md` | 3, 5, 6.4–6.9, 11, 14.4 | Szakrendszergazda, üzemeltető |

Jelölések: **FR-xx** funkcionális követelmény, **NFR-xx** nem-funkcionális követelmény, **BR-xx** üzleti szabály, **D-xx** döntés, **NY-xx** nyitott kérdés, **R-xx** a régi kliens ismert hibája.

---

## 1. Háttér és célok

### 1.1 Háttér

A Fővárosi Önkormányzat (PIR: **735638**) az IPARKER szakrendszer adatait naponta adja át az **ASP2 adattárháznak** (DWH) a KKSzB interoperabilitási gateway-en keresztül, SOAP interfészen. Az átadás két adatkörre terjed ki:

| Adatkör | `adatkor` enum | `AdatkorId` | Állományok száma |
|---|---|---|---|
| Szálláshely | `SZALLAS` | 3 | 5 adat + 1 napló |
| Üzlet | `UZLET` | 6 | 14 adat + 1 napló |

Az átadást a DWH specifikációi szabályozzák. Rangsoruk: a rendszerspecifikus (IPARKER) előírás elsőbbséget élvez az általánossal szemben (általános spec 3. fejezet).

| Dokumentum | Verzió | Tartalom |
|---|---|---|
| *ASP adattárház – Interfész specifikáció* (általános) | v2.6 (2019-03-20) | névkonvenció, karakterkészlet, szeparátorok, rendezés, napló, metaadatok, checksum, üres csomag, tömörítés, csomagverziók, műveletek, hibakezelés |
| *ASP adattárház – Interfész specifikáció – IPARKER* | v2.5 (2021-08-26) | adatkörök, delta-szabályok, pótlás |
| *Üzleti specifikáció (IPARKER) melléklet* | v3.1 (xlsx) | csomagok, állományok oszlopai, kódértékek |
| *ASP2 DWH Hibakódok és üzenetek* | v4.1 (2023-05-12) | a DWH feldolgozás hibakódjai és üzenetei |
| *DWH deperszon műszaki dokumentáció – fieldMapping* | v1.3 | hivatalos deperszonalizációs és reperszonalizációs mezőleképezések |
| *DWH SmokeService használata* | v1.2 | csatlakozási teszt SoapUI-val (történeti) |
| *WSDL tartalom elérhetősége* | – | a WSDL időnként változik; az aktuálisat a gateway szolgáltatja |

Helyük: `H:\MUNKA\IPARKER\FRISS\`. Az ugyanott lévő GAZD üzleti melléklet (v3.9) más szakrendszeré, ehhez a projekthez nem releváns.

### 1.2 Jelenlegi helyzet

- **Webes kliens** (`IPARKER` repó): .NET 9 Blazor Server, Clean Architecture, EF Core, Entra ID, Docker. Az ügyintézők ebben rögzítik az adatokat; minden mentéskor beállítja az `UtolsoModDatuma` mezőt. Működik, nem része az újraírásnak (kivéve az új admin modult, lásd 11. fejezet).
- **Régi adatküldő kliens** (`IparkerClient` repó): .NET Framework 4.7.2 konzolalkalmazás, WCF Connected Service, `App.config`, ClickOnce. Windows Task Scheduler futtatja `-upload` és `-status` paraméterrel. Hibás küldés esetén a javítás jelenleg úgy történik, hogy az üzemeltető Visual Studióban élesre állítja a kódot és kézzel futtatja.
- **Deperszonalizációs szolgáltatás** (ASP.Deperson): a központilag kiadott program (.NET Core 2.x, 2018–2020), jelenleg `http://depersonalization.intra.fph.hu` címen fut.
- **Infrastruktúra:** a fejlesztői/teszt és az éles szerver is elavult, költöztetni kell.

### 1.3 Célok

| # | Cél |
|---|---|
| G1 | A régi klienst **új projektben, újraírással** kiváltani (.NET 10), bit-szinten kompatibilis kimenettel és a meglévő küldési lánc folytatásával. |
| G2 | Éles futtatás **Linux Dockerben**; teszt futtatás átmenetileg **Windows Server 2012 R2**-n, véglegesen Linux Dockerben (13.2). |
| G3 | A hibás vagy kimaradt küldések javítása **webes felületről**, szabályozott műveletekkel, Visual Studio nélkül. **Alapelv:** minden küldési hiba, amely kódmódosítás nélkül javítható (kimaradt időszak, elcsúszott időszak vagy lánc, beragadt állapot, forrásadat-hiba), a felületről javítható; kézi SQL-re nincs szükség. Ami kódmódosítást igényel (programhiba, specifikáció-változás), az fejlesztői javítás. |
| G4 | A küldések, hibák és naplók **átlátható megjelenítése** a szakrendszergazda és az üzemeltető számára. |
| G5 | A régi kliens ismert hibáinak megszüntetése (18. fejezet), különösen a csendes adatvesztésé (R-01). |
| G6 | A Deperson szolgáltatás költöztetése Linux Dockerbe, változatlan kimenettel. |
| G7 | Titkok kivezetése a forráskódból; biztonságos TLS; auditálható működés. |

### 1.4 Nem célok

- A webes kliens funkcióinak módosítása (az admin modulon kívül) és a .NET 10-re emelése (külön feladat, lásd NY-18).
- További adatkörök (piac, rendezvény, telep) támogatása. A felépítés lehetővé teszi, de nem része a szállításnak.
- Az ADO szakrendszer `bevallas` adatköre (`AdatkorId = 9`), amelyet 2020-ban még küldtek, de a régi kliens jelenleg nem kezel. Hatókörbe kerülése NY-23 döntésétől függ.
- Ősfeltöltés (`gyakorisag = OS`) támogatása, hacsak NY-16 másként nem dönt.
- Több tenant / több PIR kezelése (csak a 735638).

---

## 2. Fogalomtár

| Fogalom | Jelentés |
|---|---|
| **DWH** | ASP2 adattárház, a küldések fogadója. |
| **KKSzB gateway** | Az interoperabilitási átjáró, amelyen keresztül a DWH SOAP szolgáltatás elérhető. |
| **Adatkör** | Egy csomagba tartozó állományok köre (szállás, üzlet). |
| **Csomag** | Egy adatkör egy időszakra vonatkozó `.tar.gz` fájlja (adatállományok + napló). |
| **Állomány** | A csomagon belüli `.dat` (adat) vagy `.log` (napló) fájl. |
| **Adatkör-leíró** | Egy adatkör állományainak deklaratív, C#-ban írt leírása: állományonként a forrás (tábla, delta-oszlop), az oszlopok (DWH-név, forrásmező, adattípus, elsődleges kulcs, deperszonalizációs eljárás) (BR-01, D-10, D-15). |
| **Delta** | Az időszakban létrejött vagy módosult rekordok teljes sorai. |
| **Időszak** | `[tol, ig]` zárt napi intervallum; a csomag nevében `yyyyMMdd`, a sorokban `yyyy-MM-dd`. |
| **Küldés** | Egy csomag előállítása és feladása; egy `KuldesLog` rekord. |
| **Küldési lánc** | Adatkörönként az egymást folytonosan követő sikeres küldések sora, checksummal összefűzve. |
| **Checksum-lánc** | MD5 alapú láncolás az előző sikeres küldés checksumjával (BR-30). |
| **Ismételt küldés** | Ugyanarra az `IdoszakVege`-re újabb küldés, `KuldesSorszama + 1`. |
| **Pótló küldés** | Az utolsó sikeres küldés utáni teljes hiányzó időszak egy csomagban (spec 1.2). |
| **Deperszonalizálás** | Személyes adatok álnevesítése a központi Deperson szolgáltatással. |
| **Feladat** | A worker által végrehajtandó munka (`KuldesFeladat` rekord); ütemezett vagy kézi. |
| **Worker** | Az új adatküldő háttérszolgáltatás. |
| **Dry-run** | Csomag előállítása feltöltés és lánc-módosítás nélkül. |
| **Átvételi elismervény** | A DWH `UploadDocument` válasza (`documentId`, `varhatoAllapotValtozasSec`). |

---

## 3. Érintettek és szerepkörök

| Szerepkör | Ki | Feladata a rendszerben |
|---|---|---|
| **Szakrendszergazda** | az IPARKER szakmai gazdája | Küldések állapotának figyelése, hibák áttekintése, pótló küldés és dry-run indítása, csomagok letöltése. |
| **Üzemeltető / admin** | IT üzemeltetés, fejlesztő | Minden, amit a szakrendszergazda; ezen felül újraküldés, lánc-újraindítás, megszakadt küldés lezárása, kapcsolatteszt, telepítés, tokencsere. |
| **Worker** | technikai | Ütemezett és kézi feladatok végrehajtása. |
| **DWH support** | ASP2 adattárház | Specifikáció, státuszkódok, pótlások egyeztetése. |

A jogosultságok részletesen: [11.3](#113-jogosultsági-mátrix).

---

## 4. Környezetek

| | Teszt / fejlesztés | Éles |
|---|---|---|
| **Szerver** | átmenetileg a meglévő Windows Server 2012 R2; véglegesen Linux, Docker (13.2) | Linux, Docker (új) |
| **Worker futtatása** | átmenetileg Windows Service; véglegesen Docker konténer | Docker konténer |
| **Webalkalmazás** | IIS vagy Kestrel (NY-09) | Docker konténer (meglévő image) |
| **Deperson** | Docker vagy Windows csomag (NY-09) | Docker konténer, csak belső hálózaton |
| **Adatbázis** | teszt SQL Server (`iparkerKKSzBProd` másolat) | éles SQL Server |
| **DWH endpoint** | `https://gw.int-kkszb.gov.hu/interop/DWH/v1` (integrációs sík) | `https://gw.kkszb.gov.hu/interop/DWH/v1` |
| **Token** | teszt JWT | éles JWT |
| **SQL hitelesítés** | Windows (Integrated) megengedett | SQL login (Linuxon nincs Integrated) |

**Szabály (D-05):** környezetenként teljesen külön telepítés (worker, web, Deperson, konfiguráció, titkok). Környezetet **futás közben átkapcsolni nem lehet**, sem kódból, sem felületről.

**Védőkorlát (NFR-05):** a worker induláskor ellenőrzi, hogy a `Dwh:Kornyezet` értéke és az endpoint hosztja összeillik-e. A host pontos egyezését nézi: `TESZT` ↔ `gw.int-kkszb.gov.hu`, `ELES` ↔ `gw.kkszb.gov.hu`. Eltérés esetén nem indul el. Kivétel: fejlesztői környezetben (`Development`) a `TESZT` loopback címet is elfogad (a WireMock-os fake, 15.4); az `ELES` soha. Szerveren a `Development` környezet nem használható.

A tesztküldések a teszt környezet integrációs síkjára mennek, a csomagnév **nem** kap `test_` előtagot: a DWH a `test_` előtagú csomagokat már 200-as hibával elutasítja. A régi `App.config` `test` kulcsát nem kell átvenni.

---

## 5. Funkcionális követelmények

### 5.1 Ütemezett működés

| ID | Követelmény |
|---|---|
| FR-01 | **Napi küldés.** Adatkörönként naponta egyszer (alapértelmezés: 01:30 Europe/Budapest, konfigurálható cron) a worker előállítja és feladja a pótló/napi csomagot a BR-10 szerinti időszakra. A DWH az adatküldést 05:00 előtt várja. |
| FR-02 | **Üres csomag.** Ha az időszakban nincs változás, üres csomagot kell feladni (`ures = 1`, BR-21). |
| FR-03 | **Esti státuszlekérdezés.** A küldés és a státuszlekérdezés külön ütemezett feladat (D-17). A feltöltés után a worker nem követi folyamatosan a státuszt. Naponta egyszer, este (alapértelmezés: 20:00 Europe/Budapest, konfigurálható cron) lekérdezi az összes függő (3, 0) küldés DWH-státuszát. Ha a DWH hibát jelez, a hibanapló alapján a feladó oldalon kell javítani (FR-04, BR-64a). Ha a küldés este sem zárult le, értesítés megy (FR-46). Ezen felül státusz csak a napi küldés előtt (BR-51) és kézi kérésre (FR-10) kérdezhető le. |
| FR-04 | **Hibanapló.** Hibás (nem 50/6) DWH-státusz esetén a worker letölti és eltárolja a DWH hibanaplóját (`GetDocumentErrorLog`), és értelmezi (BR-63). |
| FR-05 | **Függő küldés esetén nincs új küldés.** Ha az adatkör utolsó küldése folyamatban van, a napi futás nem állít elő új csomagot, csak státuszt kérdez (BR-51). |
| FR-06 | **Megszakadt küldés felismerése.** Ha egy küldés helyi állapotban (1, 2) ragadt, és nincs futó feladat hozzá, a worker megszakadtnak jelöli és értesít (BR-55). |
| FR-08 | **Automatikus egyeztetés.** Ha a feltöltés kimenetele bizonytalan, vagy a DWH 203-as hibával jelzi, hogy a nyilvántartása eltér a kliensétől, a worker a 6.9a szerint helyreállítja a láncot és folytatja a küldést; ahol ez nem egyértelmű, blokkol és értesít. |
| FR-07 | **Feladó oldali előellenőrzés.** Feltöltés előtt a worker ugyanazokat a formai ellenőrzéseket elvégzi, amelyeket a DWH is elvégez (általános spec 3.2.3): fejléc és oszlopszám az xlsx szerint, sorvégjel, UTF-8, `\|` és sortörés hiánya a mezőkben, a napló sorszámai, elsődleges kulcs egyedisége az állományon belül, kulcsmező nem üres, az első öt oszlop értéke, állomány- és csomagnév, a napló és a csomag állománykészlete. Hiba esetén a csomag nem megy el, a küldés hibás lesz, és az üzenet a megfelelő DWH-hibakódra hivatkozik (katalógus v4.1): 54 kódolás (BOM is), 28 sorvégjel, 20 oszlopszerkezet, 29 kulcs-egyediség, 58 üres kulcsmező, 59 `szr_azon`/`ak_azon`/`csomag_pir_azon` és a PIR az állomány nevében, 53 `idoszak_tol`/`idoszak_ig`, 51 állomány- vagy csomagnév, 18 a napló sorszáma, 16 nincs napló, 19 a naplóban szereplő `.dat` hiányzik, 17 az állományszám eltér a naplótól, 41 a naplósor formátuma. A hibaüzenet mezőértéket nem tartalmaz (NFR-30). (Pontosítás 0.10.) *Pontosítás (0.22):* a küldés állapota ilyenkor **60** (helyi, 1 → 60); a DWH-kód nem kerül a `FolyamatStatuszId`-be, mert a DWH a csomagot nem látta, csak az `ERRORS` üzenetébe. |

### 5.2 Kézi műveletek (feladatok)

Minden kézi művelet **feladatként** (`KuldesFeladat`) kerül rögzítésre; a webes felület nem hív közvetlenül DWH-t vagy Depersont (D-03).

| ID | Feladattípus | Leírás | Ki indíthatja |
|---|---|---|---|
| FR-10 | `StatuszLekerdezes` | Egy küldés (vagy az összes függő) státuszának azonnali lekérdezése. | Szakrendszergazda, admin |
| FR-11 | `PotloKuldes` | A hiányzó időszak feladása. Az időszakot **a rendszer számolja** (BR-10); kézzel nem adható meg. | Szakrendszergazda, admin |
| FR-12 | `DryRun` | Csomag előállítása a megadott adatkörre és a BR-10 szerinti (vagy admin esetén megadott) időszakra; deperszonalizálás igen, feltöltés és lánc-módosítás nem. Az eredmény letölthető. *Pontosítás (0.28):* `KuldesLog` nem jön létre; a csomag a `KuldesCsomag`-ba kerül (`KuldesLogId` NULL), hibás előellenőrzésnél (FR-07) is, ilyenkor a feladat `Hibas`; üres csomagnál nincs letölthető állomány, a feladat `Kesz`. | Szakrendszergazda, admin |
| FR-13 | `Ujrakuldes` | Az utolsó sikeres küldés időszakának ismételt feladása (`KuldesSorszama + 1`, BR-40). Indoklás kötelező. | Admin |
| FR-14 | `LancUjrainditas` | A következő küldés `RESET_CHECKSUM`-mal indul (BR-33). Kétszeres megerősítés és indoklás kötelező. *Pontosítás (0.28):* a feladat maga küld, azonnal, a BR-10 szerinti időszakra (mint a régi kliens reset-paramétere); nem indítható, ha a lánc naprakész vagy nincs sikeres küldés. Üres csomagnál a lánc nem indul újra (BR-22), az eredmény ezt jelzi. | Admin |
| FR-15 | `KuldesLezarasa` | Megszakadt (901) küldés kézi lezárása elvetettként (902), hogy a lánc továbbléphessen. Indoklás kötelező. | Admin |
| FR-16 | `Kapcsolatteszt` | DB, Deperson és DWH gateway elérhetőségének ellenőrzése (DWH-n csak státuszlekérdezés egy ismert `documentId`-ra). | Admin |
| FR-17 | Feladat visszavonása | `Varakozik` állapotú feladat visszavonása. | Indítója, admin |
| FR-18 | `TeljesTablaKuldes` *(opcionális, NY-08)* | Kijelölt táblák összes rekordjának feladása (pl. R-01 pótlása). | Admin |
| FR-21 | `LancIgazitas` | A küldési lánc igazítása a DWH nyilvántartásához, ha a kliens és a DWH szerinti utolsó sikeres időszak eltér, és az automatikus egyeztetés (6.9a) nem tudta rendezni. Bemenet: a DWH szerinti utolsó sikeres időszak és annak forrása (203-as üzenet, `GetDocumentStatusByFilename`, DWH support közlése; kötelező). Előnézet, megerősítés és indoklás kötelező; részletek: BR-59d. | Admin |

FR-19: Feladat csak akkor hozható létre, ha az adott pillanatban érvényes (pl. `PotloKuldes` nem indítható, ha az adatkörnek függő küldése van). Az ellenőrzést **a felület és a worker is** elvégzi; a worker végrehajtás előtt újra ellenőriz.

**Pontosítás (0.11)** – az FR-19 szabályai típusonként (a teljes tábla és a hibakódok a rendszerterv „Integrációs szerződés” fejezetében):
- **Közös:** a `NapiKuldes` csak ütemezett, a többi kézi típus csak kézi forrással érvényes (a `StatuszLekerdezes` ütemezett is lehet, FR-03); az adatkör kötelező, kivéve a `NapiKuldes`, a `StatuszLekerdezes` (NULL = mindkét adatkör) és a `Kapcsolatteszt` (nincs adatköre) esetén; az indoklás, ahol kötelező (8.2), nem állhat csak szóközből.
- **Szerepkör:** a jogosultságot (11.3, a tetszőleges időszakú dry-run is) csak a felület ellenőrzi; a worker a szerepköröket nem ismeri.
- **Blokkoló küldés:** a láncot módosító feladat (`PotloKuldes`, `Ujrakuldes`, `LancUjrainditas`) nem indítható, ha az adatkörnek van futó vagy függő (1, 2, 3, 0), bizonytalan (903) vagy feltöltés közben (2-es állapotból) megszakadt 901-es küldése (BR-51, BR-55, BR-57). Az eseménynapló nélküli régi 901 feltöltés közben megszakadtnak számít.
- **`StatuszLekerdezes`:** megadott küldésre csak függő (3, 0), `UzenetAzonosito`-val rendelkező küldésre; küldés nélkül kézi kérésnél, ha van függő küldés. *Pontosítás (0.24):* az ütemezett esti lekérdezés (FR-03) függő küldés nélkül is érvényes: nincs teendő, a feladat `Kesz`.
- **`PotloKuldes`:** van sikeres küldés (BR-13), a lánc nem naprakész (BR-10); időszak nem adható meg (FR-11). **`DryRun`:** megadott időszaknál `tol ≤ ig ≤ tegnap` (BR-15), egyébként a BR-10 szerinti időszak; függő küldés mellett is indítható. **`Ujrakuldes`:** van sikeres küldés; megadott küldés csak az utolsó sikeres lehet (BR-40). **`KuldesLezarasa`:** csak 901-es küldésre (6.9). **`LancIgazitas`:** a DWH szerinti időszak (`tol ≤ ig ≤ tegnap`) és forrása kötelező; az előnézet és a végrehajtás ugyanaz a típus, a végrehajtás a jóváhagyott előnézet feladatára hivatkozik (`ElonezetFeladatId`). **`TeljesTablaKuldes`:** az NY-08 lezárásáig nem indítható. **`Kapcsolatteszt`:** mindig indítható.
- **Visszavonás (FR-17):** csak `Varakozik` állapotú feladat vonható vissza.

**Pontosítás (0.28)** – `LancUjrainditas`: mint a `PotloKuldes` (van sikeres küldés, BR-13; a lánc nem naprakész, BR-10; nincs lánc-blokkoló); az időszak a BR-10 szerinti.

**Pontosítás (0.27)** – a kapcsolatteszt (FR-16) lépései, sorrendben; egy lépés hibája a többit nem állítja meg, mindegyik legfeljebb 30 másodpercig fut (rögzített):
- **Adatbázis:** kapcsolat és `SELECT 1`. A hibaüzenetben csak az SQL-hiba száma szerepel (NFR-10).
- **Deperson:** egyszerű HTTP-elérhetőség: `GET` a `Deperson:BaseUrl`-re; bármilyen HTTP-válasz (404 és 5xx is) elérhető, hálózati vagy TLS-hiba nem elérhető. Adatot nem küld; a verzió-összevetés (BR-54d) az NY-21-ig nem része.
- **DWH:** egy `GetDocumentStatus` újrapróbálás nélkül a legutóbbi (legnagyobb `Id`-jú) küldés `UzenetAzonosito`-jára, adatkörtől és állapottól függetlenül. A válasz a küldés állapotát **nem** változtatja. Ha nincs ilyen küldés, a lépés „nem végezhető” (sikertelen).
- A feladat `Kesz`, ha minden lépés rendben volt, egyébként `Hibas`; az eredmény a futtató példány `WorkerAllapot.UtolsoKapcsolatteszt` oszlopába kerül (8.2).

FR-20: Egyszerre legfeljebb egy feladat fut (BR-70); a többi sorban vár.

### 5.3 Megjelenítés

| ID | Követelmény |
|---|---|
| FR-30 | Áttekintő: adatkörönként utolsó sikeres küldés, aktuális állapot, következő ütemezett futás, időszak-folytonossági hézag figyelmeztetés. |
| FR-31 | Küldések listája szűréssel (adatkör, státusz, időszak, dátum) és részletes nézettel: metaadatok, státusztörténet, DWH hibanapló (táblázatosan), kapcsolódó `ERRORS` bejegyzések, kapcsolódó feladat. |
| FR-32 | Csomag letöltése (`.tar.gz`) a megőrzési időn belül. |
| FR-33 | Feladatok listája: típus, kérő, időpontok, állapot, eredmény. |
| FR-34 | Rendszerállapot: worker szívverés és verzió, token lejárata, utolsó kapcsolatteszt eredménye, környezet. |
| FR-35 | Minden oldalon jól látható környezetjelző sáv: **ÉLES** (piros) / **TESZT** (sárga). |

### 5.4 Értesítések

| ID | Esemény | Címzett |
|---|---|---|
| FR-40 | Küldés hibával lezárult (60, DWH hibakód, 901, 999); az értesítés tartalmazza a hibakód jelentését (`DwhHibakod`) | üzemeltető, szakrendszergazda |
| FR-41 | Küldés figyelmeztetéssel elfogadva (6) | szakrendszergazda (napi összesítő) |
| FR-42 | Az ütemezett napi futás nem történt meg (worker szívverés hiányzik vagy nincs aznapi küldés 05:00-ig) | üzemeltető |
| FR-43 | DWH token lejár 30, 14, 7 napon belül, majd naponta | üzemeltető |
| FR-44 | Deperson vagy gateway tartósan elérhetetlen (3 egymást követő hiba) | üzemeltető |
| FR-45 | A gateway tanúsítványa 30, 14, 7 napon belül lejár, vagy tanúsítványhiba történt (BR-65d, BR-65e) | üzemeltető |
| FR-46 | Az esti státuszlekérdezéskor a küldés még mindig folyamatban van (3, 0) | üzemeltető, szakrendszergazda |

Címzettek, SMTP adatok: konfigurációból (10. fejezet).

---

## 6. Üzleti szabályok

### 6.1 Adatkörök és állományok

Az oszlopok pontos listája és sorrendje az üzleti specifikáció „Állományok” fülén található; **minden állomány első öt oszlopa** `szr_azon|ak_azon|csomag_pir_azon|idoszak_tol|idoszak_ig`, értékük `iparker|<adatkör>|735638|<yyyy-MM-dd>|<yyyy-MM-dd>`.

**Szálláshely (AdatkorId = 3)**

| Állomány | Forrás (SQL) | Oszlopok | Deperszonalizálandó mezők (spec) |
|---|---|---|---|
| `szhely` | `Szhely` | 43 | szhely_nev, kozter_nev, kozter_jell, cim_hazsz, cim_kieg, hrsz (`egyeb`) |
| `uzem` | `Uzem` ⋈ `Szhely` (DISTINCT, `Uzem.UtolsoModDatuma` szerint) | 17 | uzem_nev, kozter_nev, kozter_jell, hazszam, cim_kieg (`egyeb`); adoazonosito (`adoazon_cdv`) |
| `esemeny` | `Esemeny` | 9 | – |
| `forg` | `Forg` | 11 | – |
| `ntakellenorzes` | `NTAKEllenorzes` | 10 | – |
| `naplo` (.log) | generált | 4 | – |

**Üzlet (AdatkorId = 6)**

| Állomány | Forrás (SQL) | Oszlopok | `aktiv` jel | Deperszonalizálandó mezők (spec) |
|---|---|---|---|---|
| `bevasarlokp` | `Bevasarlokp` | 15 | – | bevkp_nev, kozter_nev, kozter_jell, hazszam, cim_kieg, hrsz |
| `uzlet` | `Uzlet` | 55 | – | uzlet_nev, kozter_nev, kozter_jell, hazszam, cim_kieg, hrsz |
| `uzlettermek` | `UzletTermek` | 10 | ✓ | – |
| `uzem` | `Uzem` ⋈ `Uzlet` (DISTINCT) | 17 | – | uzem_nev, kozter_nev, kozter_jell, hazszam, cim_kieg, egyeb_uzem_azon (`egyeb`); adoszam (`adoazon_cdv`) |
| `tulajdonos` | `Tulajdonos` | 16 | ✓ | tulaj_nev, kozter_nev, kozter_jell, hazszam, cim_kieg |
| `esemeny` | `UzletEsemeny` | 10 | – | – |
| `nyitvatartas` | `Nyitvatartas` | 10 | ✓ | – |
| `szutrend` | `Szutrend` | 12 | ✓ | – |
| `szakhathoz` | `Szakhathoz` | 11 | ✓ | – |
| `kulonengedely` | `Kulonengedely` | 12 | ✓ | – |
| `uzletkertevjell` | `UzletKertevJell` | 9 | ✓ | – |
| `uzltermkertevjell` | `UzletTermekKertevjell` | 10 | ✓ | – |
| `uzletkertevform` | `UzletKertevForm` | 8 | ✓ | – |
| `uzltermkertevform` | `UzletTermekKertevform` | 10 | ✓ | – |
| `naplo` (.log) | generált | 4 | – | – |

- **BR-01:** Az állományok leírását (oszlopok, forrásmezők, formázás, deperszonalizálás) adatkörönként **deklaratív leíróban** kell megadni (D-10), nem kézzel írt metódusokban.
- **BR-02:** Automatikus teszt ellenőrzi, hogy a leírók oszloplistája és deperszonalizációs beállítása megegyezik az üzleti specifikáció xlsx-szel (15.2).
- **BR-03:** Az `aktiv` jel kezelése (törlés jelzése) a forrásadatbázisban történik; a kliens a mezőt változatlanul adja át.
- **BR-04:** A deperszonalizációs mezőleképezés hivatkozási alapja a *fieldMapping v1.3* dokumentum. Az **elküldött** fieldMapping azonban a régi kliens éles konfigurációjával azonos (kompatibilitás: a Deperson ugyanarra a bemenetre ugyanazt az álnevet adja), egyetlen javítással (R-22). Az xlsx „Deperszon. eljárás” oszlopában szereplő `adoazon_cdv` csak megnevezés; a v1.3 szerinti eljárásnév `Adoazonosito_CDV`. A régi kliens minden eljárásnevet kisbetűvel küld (`egyeb`, `adoazonosito_cdv`), ezt a Deperson elfogadja, és az új kliens is így küldi. Az elküldött leképezések:

  | Állomány | Elküldött fieldMapping | Eltérés a v1.3-tól |
  |---|---|---|
  | szallas/uzem | `uzem_nev\|egyeb,adoazonosito\|adoazonosito_cdv,kozter_nev\|egyeb,kozter_jell\|egyeb,hazszam\|egyeb,cim_kieg\|egyeb` | csak kis- és nagybetű |
  | szallas/szhely | `szhely_nev\|egyeb,kozter_nev\|egyeb,kozter_jell\|egyeb,cim_hazsz\|egyeb,cim_kieg\|egyeb,hrsz\|egyeb` | csak kis- és nagybetű |
  | uzlet/bevasarlokp | `bevkp_nev\|egyeb,kozter_nev\|egyeb,kozter_jell\|egyeb,hazszam\|egyeb,cim_kieg\|egyeb,hrsz\|egyeb` | – (a régi kliens `kozter_nev\|v`, `cim_kieg\|v` értékét javítjuk, R-22) |
  | uzlet/uzlet | `uzlet_nev\|egyeb,kozter_nev\|egyeb,kozter_jell\|egyeb,hazszam\|egyeb,cim_kieg\|egyeb,hrsz\|egyeb` | – |
  | uzlet/uzem | `uzem_nev\|egyeb,adoszam\|adoazonosito_cdv,kozter_nev\|egyeb,kozter_jell\|egyeb,hazszam\|egyeb,cim_kieg\|egyeb` | nincs benne `egyeb_uzem_azon\|egyeb` (BR-04a) |
  | uzlet/tulajdonos | `tulaj_nev\|egyeb,kozter_nev\|egyeb,kozter_jell\|egyeb,hazszam\|egyeb,cim_kieg\|egyeb` | – |

  A spec-megfelelőségi teszt (15.2) a v1.3-mal veti össze a leírókat; a fenti eltérések a kivétellistában szerepelnek.
- **BR-04a:** Az uzlet/`uzem` állományban az `egyeb_uzem_azon` mező a régi klienshez hasonlóan **deperszonalizálás nélkül** megy (R-13). A v1.3-ra átállás megváltoztatná a mező értékét a DWH-ban, ezért csak a DWH supporttal egyeztetett, külön döntéssel történhet (NY-07, T-8.5).

### 6.2 Csomag és állományformátum

- **BR-05 Csomagnév:** `iparker_<adatkör>_735638_735638_<tol:yyyyMMdd>_<ig:yyyyMMdd>[_<KuldesSorszama>].tar.gz`. A `_<n>` utótag csak `KuldesSorszama > 0` esetén szerepel.
- **BR-06 Állománynév:** `iparker_<adatkör>_735638_<állomány>_735638_<tol>_<ig>.dat`, illetve `..._naplo_..._<tol>_<ig>.log`. Az állománynevek **nem** kapják meg a `_<n>` utótagot.
- **BR-06a:** Fájlnevekben csak kisbetű, számjegy és `_` állhat (általános spec 3.1.2).
- **BR-07 Sorformátum:** mezőelválasztó `|`, sorvége `\n` (LF), első sor a fejléc, nincs záró (trailer) sor. A fájl elején és végén nincs üres sor (a régi kliens `Trim('\n','\r')`-t alkalmaz). Nincs idézőjelezés; üres érték két szeparátor között semmi (`||`).
- **BR-07a Mezőtisztítás:** szöveges mezőben a `|` karaktert `;`-re, a `\r` és `\n` karaktert szóközre kell cserélni (általános spec 3.1.5). A régi kliens ezt nem teszi meg (R-14).
- **BR-07b Felsorolás:** egy mezőn belüli felsorolás elemeit `,` választja el.
- **BR-08 Mezőformátumok:**
  - szöveg: `Trim()`-elve, BR-07a szerint tisztítva; NULL → üres
  - dátum: `yyyy-MM-dd`; NULL → üres. Az 1400-01-01 előtti dátumokat a DWH 1400-01-01-re cseréli, és adatminőségi riportban jelzi.
  - logikai: `1` / `0`; NULL → üres
  - szám, azonosító: a futtató gép kultúrájától függetlenül, NULL → üres. Egész szám elválasztó nélkül. Tört szám (`numeric`) a DB-skálával és **`,` tizedesjellel** (`120,00`), mert a régi kliens magyar Windowson így küldte (NFR-01, kompatibilitás). Ez szándékos eltérés az általános interfész-specifikáció pontjától (döntés 2026-12-22).
- **BR-08a Rendezés:** delta állományokban a sorok a változás időpontja (`UtolsoModDatuma`) szerint növekvő sorrendben, azonos időpontnál az elsődleges kulcs szerint következnek (általános spec 3.2.1). A régi kliens nem rendez (R-14).
- **BR-09 Napló (`naplo`):** neve `iparker_<adatkör>_735638_naplo_735638_<tol>_<ig>.log`. Soronként `<fajlnev kiterjesztés nélkül>|<idoszak_tol yyyy-MM-dd>|<idoszak_ig yyyy-MM-dd>|<sor_db>`, ahol `sor_db` a fejléc nélküli sorok száma. A csomag minden `.dat` állományához pontosan egy sor tartozik; fejléce nincs. A sorok sorrendjét a régi kliensből kell átvenni (golden teszt).
- **BR-09a Tömörítés:** tar archívum gzip tömörítéssel. Az archívum **nem tartalmazhat könyvtárat**, csak a `.dat` fájlokat és egy `.log` fájlt. Az archívumbeli fájlok jogosultsága `0440` (általános spec 3.3).
- **BR-09b Karakterkódolás:** kizárólag **UTF-8**, BOM nélkül (általános spec 3.1.4). A DWH ellenőrzi, és nem megfelelő kódolásnál 54-es hibával elutasít. A régi kliens is BOM nélküli UTF-8-at ír; a 2018-as mintacsomag ISO-8859 kódolása elavult, nem követendő.

### 6.3 Delta-leválogatás

- **BR-10a:** Egy rekord akkor kerül a csomagba, ha `UtolsoModDatuma >= @tol AND UtolsoModDatuma < @igPlus1`, ahol `@tol = tol 00:00` és `@igPlus1 = (ig + 1 nap) 00:00`. Ez `date` és `datetime` típusú oszlopra is helyes. **A régi `BETWEEN @tol AND @ig` forma tilos** (R-01).
- **BR-10b:** Az `uzem` állomány a csatolt főtáblával (`Szhely`, ill. `Uzlet`) való `INNER JOIN` + `DISTINCT` (vagy az ezzel egyenértékű `EXISTS` félösszekapcsolás; *0.13*) alapján, az `Uzem.UtolsoModDatuma` szerint kerül leválogatásra (a régi működés szerint).
- **BR-10c:** Módosuláskor is a teljes rekord kerül átadásra.

### 6.4 Időszak meghatározása és folytonosság

- **BR-10 Időszak-szabály:** adatkörönként
  - `tol` = az utolsó **sikeres** (50 vagy 6) küldés `IdoszakVege + 1 nap`;
  - `ig` = tegnap (Europe/Budapest időzóna szerint);
  - ha `tol > ig`, nincs teendő (a lánc naprakész).
- **BR-11:** Az időszakok folytonosak: egy új csomag `tol` értéke mindig az előző sikeres csomag `ig + 1`. Átfedés és hézag nem megengedett (spec 1.2).
- **BR-12:** Hibával lezárult küldés után a következő küldés **ugyanazzal a szabállyal** (BR-10) számol, vagyis a hibás küldés időszaka újra benne lesz. (A régi kliens itt állapotonként mást csinált: R-02.) A DWH a folytonosságot ellenőrzi (203-as hiba), és amíg egy hibás csomag javítása be nem töltődik, a következő időszak csomagját nem fogadja el (általános spec 3.1.3). Azt, hogy a javítás a hibás csomag pontos időszakára `_n` verzióként menjen-e, vagy elfogadott a kibővített pótló időszak, a DWH supporttal meg kell erősíteni (NY-20). Amíg ez nem dől el, a BR-10 szabály marad; ha a kiszámolt időszak megegyezik a hibás csomagéval, a BR-14 automatikusan javító verziót képez.
- **BR-13:** Ha még nincs sikeres küldés az adatkörben, a feladat hibával leáll, és kézi beavatkozást kér (ősfeltöltés nem cél; a DWH az első csomagnak ősfeltöltést vár, 201-es hiba).
- **BR-14 Csomagverzió:** a csomagnévnek egyedinek kell lennie (a DWH ugyanazt a nevet „A csomag már létezik.” hibával elutasítja). Ezért `KuldesSorszama` = az azonos adatkörű, azonos `tol`–`ig` időszakú, korábbi küldések **állapotától függetlenül** vett legnagyobb `KuldesSorszama` értéke + 1; ha nincs ilyen, 0. Az állapotból nem dönthető el biztosan, hogy egy küldés eljutott-e a feltöltésig (a 60, 901, 902 keletkezhet előtte és utána is, a régi rekordokhoz nincs eseménynapló); a számozási hézag nem hiba, a kihagyott feltöltött küldés viszont névütközést okoz. A régi kliens csak sikeres küldés megismétlésekor növelte (R-15).
- **BR-15:** `ig` legfeljebb a tegnapi nap lehet, és a leválogatás csak az időszak vége után, éjfél után futhat (a DWH a későbbi `idoszakIg`-et elutasítja).

### 6.5 Ismételt küldés

- **BR-40:** Ismételt küldés: `tol`/`ig` = az utolsó sikeres küldés időszaka; `KuldesSorszama` a BR-14 szerint; a csomagnév `_<n>` utótagot kap, az állománynevek nem (általános spec 3.1.3). Ismételt küldésnél a teljes csomagot (minden állományt) újra kell küldeni.
- **BR-41:** Ismételt küldés checksumja a régi kliens szerint az ismételt küldés alapjául szolgáló sikeres küldés checksumjára épül. Az általános spec példája (`..._1.tar.gz` checksumja az előző sikeres checksumra épül) ezzel összhangban van, de azt nem rendezi, hogy egy *sikeres* csomag újraküldésekor melyik az „előző”. Ezt a DWH supporttal meg kell erősíteni (NY-04).

### 6.6 Üres csomag

- **BR-21:** Ha az adatkör összes állománya üres, a csomag üres: nem készül `.tar.gz`, a feltöltés `ures = 1`, `checksum` és `fajlContent` nélkül történik. (Ha mégis kitöltenénk, a DWH „Üres állomány esetén a fajlContent/checksum nem töltendő” hibával elutasítja.)
- **BR-22:** Üres csomag nem lépteti a checksum-láncot: a `KuldesLog.Checksum` az előző sikeres küldés checksumja lesz. Az üres küldés viszont az időszak-folytonosság része: a következő csomag `tol` értéke az üres küldés `ig + 1` napja (általános spec 3.2.6).
- **BR-23:** Ha egy állomány üres, de a csomag nem, az állomány csak a fejlécsort tartalmazza, és a napló `0` sorszámot mutat.

### 6.7 Checksum-lánc

- **BR-30:** `checksum = lowercase_hex( MD5( ascii(előző_checksum) ‖ csomag_bájtok ) )`, ahol `csomag_bájtok` a `.tar.gz` fájl tartalma; az előző checksum után nincs sorvégjel (általános spec 3.2.5).
- **BR-31:** A lánc első eleménél (nincs előző checksum) `előző_checksum = "d41d8cd98f00b204e9800998ecf8427e"`. A régi kliens ilyenkor előtag nélkül `MD5(csomag_bájtok)`-ot számolt (R-11); ez a meglévő lánc miatt a gyakorlatban nem fordul elő, de az új kliens a spec szerint jár el.
- **BR-32:** `előző_checksum` = az adatkör utolsó **sikeres** (50 vagy 6), **nem üres** küldésének checksumja. A DWH a láncot sikeresen feldolgozott csomagokból fűzi; hibás csomag nem része a láncnak.
- **BR-33:** Lánc-újraindítás esetén `előző_checksum = "d41d8cd98f00b204e9800998ecf8427e"` (az üres bájtsor MD5-je). A DWH ezt elfogadja (lánckezdő checksum), ezért 22-es (checksum) hiba esetén ez a kiút, de csak a DWH supporttal egyeztetve.
- **BR-33a Lánckulcs:** a lánc szakrendszer, adatkör, PIR, feladó és gyakoriság szerint képződik; az ősfeltöltés és az azt követő napi delták egy láncot alkotnak. Nálunk ez adatkörönként egy lánc.
- **BR-33b Tesztvektor:** az általános spec 3.2.5 fejezetének eljárása (Linux `md5sum`, illetve PowerShell `certutil`) az elfogadási tesztben referenciaként használandó: ugyanarra a fájlra a kliens és a referencia-eljárás eredménye egyezik.
- **BR-34:** Mivel a `.tar.gz` időbélyegeket tartalmaz, a checksum futásonként eltér; összehasonlító teszt csak a kibontott tartalomra végezhető (15.3).

### 6.8 Deperszonalizálás

- **BR-50:** Csak a 6.1-ben deperszonalizálandóként jelölt állományok mennek a Depersonhoz, és csak ha van adatsoruk; üres állomány esetén csak a fejléc kerül a fájlba. A csak fejlécsort a Deperson 2202-es hibával elutasítja (7.2, 0.21).
- **BR-51d:** A kérés a teljes állománytartalom (fejléc + sorok), a válasz a deperszonalizált teljes állomány. A hívás részletei: 7.2.
- **BR-52d:** Deperszonalizálás előtti nyers adat **nem kerülhet** tartós tárolóra, naplóba vagy hibaüzenetbe (NFR-11).
- **BR-53d:** A Deperson hibája (nem 2xx válasz, `ErrorCode` a válaszban, eltérő fejlécsor vagy sorszám) a teljes küldést megszakítja. Csomag nem készül, a küldés hibás lesz (R-03). A Deperson formai ellenőrzést is végez; a nem megfelelő formátumú állományt nem deperszonalizálja.
- **BR-54d Verzió:** a metaadatok `deperszonVerzio` mezőjének a ténylegesen futó Deperson verzióját kell tartalmaznia, és ennek a legfrissebb kiadott verziónak kell lennie (a DWH 61-es hibával elutasítja az elavult verzióval készült csomagot). A verziót konfigurációban tartjuk, és telepítéskor, illetve a kapcsolattesztben (FR-16) összevetjük a futó szolgáltatáséval, ha az lekérdezhető (NY-21).
- **BR-55d:** Üres (NULL) érték nem deperszonalizálandó; ezt a központi Deperson kezeli, a kliensnek nincs teendője.
- **BR-56d Reperszonalizáció:** a Deperson saját adatbázisában tárolja az eredeti és a hash-elt értékpárokat (reperszonalizációhoz), és salt értéket használ. Ezek nélkül a költöztetett szolgáltatás más álneveket képezne, és a reperszonalizáció is elveszne. Ezért a Deperson DB-t és konfigurációt változatlanul kell átvinni (13.3, NY-06).

### 6.9 Küldési állapotok és állapotgép

A `KuldesLog.FolyamatStatuszId` értékei **kompatibilisek maradnak** a meglévő adatokkal és a `FolyamatStatusz` táblával (D-06).

A `FolyamatStatusz` tábla jelenlegi tartalma (2026-12-18):

| Id | Megnevezés (DB) | Forrás | Osztály |
|---|---|---|---|
| 1 | Csomagelőkészítés. | helyi | folyamatban |
| 2 | Küldés indítása. | helyi | folyamatban |
| 3 | Sikeres csomagfeltöltés. (átvételi elismervény megvan) | helyi | folyamatban |
| 0 | Üzenetfeldolgozás folyamatban | DWH | folyamatban |
| 4 | Sikeres státuszlekérdezés hibával. | helyi (régi) | csak olvasásra; új kód nem írja |
| 5 | Sikeres hibalekérdezés. | helyi (régi) | csak olvasásra; új kód nem írja |
| 6 | Sikeres feltöltés figyelmeztetéssel | DWH vagy helyi (BR-63) | **sikeres** |
| 50 | Sikeres adatátadás. | DWH | **sikeres** |
| 60 | Sikertelen feltöltés. | **helyi** (BR-50a) | hibás, lezárt |
| 200–206, 210 | a DWH SSIS hibaszövegei (pl. 203 Hibas ido intervallum, 210 A csomag hibas) | DWH | hibás, lezárt |

A DWH hibakód-katalógusának további kódjai **hiányoznak** a táblából. Az új kód ezeket is használja (migrációval felvéve). A gyakorlatban a DWH ritkán ad vissza ilyen státuszt: a régi kliens hat és fél év alatt egyszer futott emiatt FK-hibára (R-16). Ezek a kódok jellemzően a hibanapló soraiban jelennek meg, a státusz ilyenkor 210.

| Kód | Állapot | Forrás | Osztály |
|---|---|---|---|
| 10–49, 51–59, 61 (az 50 sikeres) | DWH ellenőrző lépések hibái a katalógusból (pl. 13 nem kibontható, 18 sorszám-eltérés, 20 oszlopszerkezet, 22 checksum, 28 sorvégjel, 29 egyediség, 54 karakterkódolás, 58 üres kulcsmező, 59 PIR/adatkör eltérés, 61 elavult Deperson) | DWH | hibás, lezárt |
| 901 | Megszakadt (új) | helyi | hibás, lezárt |
| 902 | Kézzel elvetve (új) | helyi | hibás, lezárt |
| 903 | Bizonytalan kimenetel (új): a feltöltés elindult, de válasz nem érkezett (timeout, kapcsolatbontás) | helyi | **egyeztetésre vár** (BR-57); nem sikeres és nem hibás |
| 999 | Ismeretlen DWH státusz (új) | DWH | hibás, lezárt; a nyers státuszszöveg a `KuldesLogEsemeny`-be kerül |

- **BR-50a (D-14):** A 60-as kód **megmarad** helyi „Sikertelen feltöltés” jelentésben, ahogy a DB-ben szerepel. A katalógus 60-as DWH kódja („pir_azon mező hibás”) csak heti és havi űrlapcsomagokra vonatkozik, IPARKER-nél nem fordul elő, így a gyakorlatban nem ütközik. Ez megőrzi a régi klienssel való kompatibilitást (visszaállás). Ha a DWH mégis 60-at adna vissza, a worker a nyers státuszszöveget eltárolja, így a kettő utólag megkülönböztethető.
- **BR-50a2:** A `KuldesLog.FolyamatStatuszId` idegen kulcs a `FolyamatStatusz` táblára. Ha a DWH olyan kódot ad vissza, amely nincs a táblában (pl. 22, 54), a régi kliens állapotfrissítése FK-hibával elszáll (R-16). Ezért a migráció felveszi a katalógus hiányzó kódjait és a 901, 902, 903, 999 kódokat; az ismeretlen kódot a worker 999-re képezi le.
- **BR-50b:** A 6-os kódot a régi fejlesztők vették fel („Sikeres feltöltés figyelmeztetéssel”); a DWH hibakód-katalógusában nem szerepel. A régi kliens kétféleképpen állítja be: ha a `GetDocumentStatus` 6-ot ad vissza, és ha a hibanaplóban csak figyelmeztetés van (BR-63). Hogy a DWH ténylegesen ad-e vissza 6-ot, a DWH supporttal kell megerősíteni (NY-02).
- **BR-50c:** A DWH hibakódjait és üzeneteit a `DwhHibakod` törzstábla tartalmazza (8.2), a katalógus v4.1 alapján. A felület ebből jeleníti meg a hiba jelentését és a javasolt teendőt (6.10, 14.4).

```mermaid
stateDiagram-v2
    [*] --> Elokeszites: feladat indul
    Elokeszites: 1 Csomagelőkészítés
    Feltoltes: 2 Feltöltés folyamatban
    Feltoltve: 3 Sikeres feltöltés
    Feldolgozas: 0 DWH feldolgozás
    Sikeres: 50 Sikeres
    Figyelmeztetes: 6 Figyelmeztetéssel
    Hibas: 60 / DWH hibakód / 999 Hibás
    Megszakadt: 901 Megszakadt
    Elvetve: 902 Elvetve
    Bizonytalan: 903 Bizonytalan

    Elokeszites --> Feltoltes: csomag kész
    Elokeszites --> Hibas: leválogatás/Deperson hiba
    Feltoltes --> Feltoltve: átvételi elismervény
    Feltoltes --> Hibas: nem átmeneti hiba (válasz érkezett)
    Feltoltes --> Bizonytalan: timeout / kapcsolatbontás, retry kimerült
    Bizonytalan --> Feltoltve: egyeztetés: a DWH ismeri (BR-58)
    Bizonytalan --> Sikeres: egyeztetés: 203 igazolja (BR-59)
    Bizonytalan --> Elvetve: egyeztetés: a DWH nem ismeri
    Feltoltve --> Feldolgozas: státusz = 0
    Feltoltve --> Sikeres: státusz = 50
    Feldolgozas --> Sikeres: státusz = 50
    Feldolgozas --> Figyelmeztetes: státusz = 6 / csak figyelmeztetés
    Feltoltve --> Figyelmeztetes
    Feldolgozas --> Hibas: státusz = DWH hibakód
    Feltoltve --> Hibas
    Elokeszites --> Megszakadt: worker leállt
    Feltoltes --> Megszakadt: worker leállt
    Megszakadt --> Elvetve: admin lezárja (FR-15)
    Feltoltes --> Megszakadt: „A csomag már létezik.”, állapot nem kérdezhető (BR-60b)
    Megszakadt --> Feltoltve: egyeztetés: a DWH ismeri a csomagnevet (BR-55)
    Megszakadt --> Sikeres: egyeztetés: 203 igazolja (BR-59)
    Hibas --> Sikeres: 60 → 50, egyeztetés: 203 igazolja (BR-59)
    Hibas --> Elvetve: 203/210 → 902, a rá épülő elutasított küldés (BR-59)
    Hibas --> Sikeres: lánc-igazítás (BR-59d)
    Hibas --> Elvetve: lánc-igazítás (BR-59d)
    Megszakadt --> Elvetve: lánc-igazítás (BR-59d)
    Elvetve --> Sikeres: lánc-igazítás (BR-59d)
    Bizonytalan --> Sikeres: lánc-igazítás (BR-59d)
    Bizonytalan --> Elvetve: lánc-igazítás (BR-59d)
    Sikeres --> [*]
    Figyelmeztetes --> [*]
    Hibas --> [*]
    Elvetve --> [*]
```

- **BR-51:** Ha az adatkör legutolsó küldése *folyamatban* osztályú (1, 2, 3, 0), új küldés nem indul; 3 és 0 esetén a napi futás egyszer lekérdezi a státuszt, és ha a küldés ezzel lezárult, a napi küldés a szokásos módon folytatódik.
- **BR-52:** Minden állapotváltás egyetlen helyen (állapotgép komponens) történik, és `KuldesLogEsemeny` rekordot ír (8.2).
- **BR-53:** Csak a táblázatban és az ábrán szereplő átmenetek megengedettek; minden más kivételt dob. Az átmenet kulcsa (régi, új állapot, forrás); a forrás (küldés, megszakadt-felismerés, státuszlekérdezés, egyeztetés, lánc-igazítás, admin lezárás) része az eseménynek. Azonos régi és új állapot nem váltás, eseményt nem ír (pl. a státuszlekérdezés ismét 0-t ad).
- **BR-54:** A 6-os (figyelmeztetéses) és 50-es állapot a lánc szempontjából egyenértékűen sikeres.
- **BR-55 Megszakadt küldés:** 1 vagy 2 állapotú küldés, amelyhez nem tartozik futó feladat, a worker indulásakor vagy a következő futáskor 901-es állapotba kerül, és értesítés megy ki.
  - 1-es állapotból (feltöltés nem kezdődött el) a következő küldés automatikusan folytatódhat.
  - 2-es állapotból nem tudható, hogy a DWH megkapta-e a csomagot. Ha a gateway támogatja a `GetDocumentStatusByFilename` műveletet (NY-19), a worker a csomagnévvel lekérdezi az állapotot: ha a DWH ismeri a csomagot, a küldés a kapott státusszal folytatódik; ha nem, 901 marad, és a következő küldés automatikusan indulhat. Ha a művelet nem érhető el, a lánc **admin döntésig** (FR-15) blokkolt.

### 6.9a Automatikus egyeztetés (önjavítás)

Cél: ha a kliens és a DWH nyilvántartása elcsúszik (R-21), a rendszer kézi beavatkozás nélkül álljon helyre, és minden lépése visszakövethető legyen.

- **BR-57 Bizonytalan feltöltés:** ha a `UploadDocument` hívás elindult, de átvételi elismervény nem érkezett (timeout, kapcsolatbontás a kérés elküldése után), a küldés **903 (Bizonytalan)** állapotba kerül, nem 60-ba. Az újrapróbálás ugyanazzal a csomaggal és névvel történik; ha erre „A csomag már létezik.” a válasz, a csomag beérkezettnek tekintendő (BR-60b).
- **BR-58 Egyeztetési források**, megbízhatósági sorrendben:
  1. `GetDocumentStatusByFilename` a csomagnévvel, ha a gateway támogatja (NY-19);
  2. „A csomag már létezik.” fault ugyanarra a csomagnévre;
  3. a DWH 203-as hibaüzenete, amely megadja a DWH szerinti utolsó sikeres intervallumot (pl. `Hibas ido intervallum az utolso sikeres intervallum (20261210 - 20261211)`). A worker ezt a hibanaplóból kiolvassa.
  - *Pontosítás (0.25):* a worker a mintát a hibanapló és a státuszszöveg teljes szövegében keresi, a hibanapló oszlopszerkezetétől függetlenül (NY-03 nem érinti). Ha a dátum érvénytelen, vagy több, egymástól eltérő intervallum szerepel, nincs intervallum. Egyeztetést a 203-as és a 210-es állapot indít; 210-nél csak akkor, ha a hibanaplóban 203-as intervallum van. Ha a 203-as küldésnél az intervallum nem olvasható ki, automatikus javítás nincs, `ERRORS` sor készül.
- **BR-59 Egyeztetési szabályok:** a DWH szerinti utolsó sikeres intervallumot (`[A, B]`) összeveti a `KuldesLog`-gal:
  - ha van 903, 60 vagy 901 állapotú küldés pontosan `[A, B]` időszakkal: az **sikeres (50) lesz „DWH által igazolt” megjegyzéssel**; a rá épülő, 203-mal elutasított küldés elvetett (902) lesz; a lánc `B + 1`-től folytatódik; a pótlást a következő ütemezett napi küldés végzi (BR-10), külön küldés nem indul (D-17);
  - ha a `KuldesLog` utolsó sikeres küldése is `[A, B]`: a 203 más okból jött, automatikus javítás nincs, értesítés megy;
  - ha a `KuldesLog`-ban nincs `[A, B]` időszakú küldés, vagy a DWH szerinti `B` későbbi a kliens összes ismert küldésénél: automatikus javítás nincs, a lánc blokkolt, értesítés megy (admin döntés, FR-15).
  - ha a kliens utolsó sikeres küldése a DWH szerinti `B` után ér véget (a kliens előrébb tart): automatikus javítás nincs, a lánc blokkolt, értesítés megy (admin döntés, FR-15).
  - **Pontosítás (0.9):**
    - Igazolható küldés csak a kliens utolsó sikeres küldése utáni lehet; ha több `[A, B]` időszakú jelölt van, a legutolsó (legnagyobb `Id`).
    - Elvetett (902) a DWH által igazolt küldésnél később indított, 203 vagy 210 állapotú küldés; a többi küldés állapota nem változik.
    - Futó vagy függő (1, 2, 3, 0) küldés mellett automatikus egyeztetés sem fut (BR-51, BR-59d).
    - Az igazolás jelölése: az igazolt küldés `UzenetAzonosito`-ja, ha üres, `DWH203-<Id>` (kézi lánc-igazításnál `KEZI-<Id>-DWH203`, a 2026-12-18-i kézi javítás mintájára); a meglévő DWH `documentId` megmarad. A „DWH által igazolt” megjegyzés, az intervallum, a forrás és a DWH üzenete a `KuldesLogEsemeny.Uzenet`-be kerül.
- **BR-59a Checksum az egyeztetés után:** a folytatás előző checksumja a DWH által igazolt küldés checksumja (üres csomagnál a `KuldesLog`-ban tárolt, láncot nem léptető érték, BR-22). *Pontosítás (0.25):* ha az igazolt küldésnek nincs tárolt checksumja (`NULL` vagy `'null'`), automatikus javítás nincs, a lánc blokkolt (admin döntés, FR-21).
- **BR-59b Korlát:** adatkörönként naponta (Europe/Budapest) legfeljebb 2 automatikus egyeztetés futhat; a korlátba a ténylegesen javító (állapotot váltó) egyeztetések számítanak, a csomagnév szerinti egyeztetés (BR-58/1) nem; e fölött a lánc blokkolt, és admin döntés kell. Minden egyeztetési lépés `KuldesLogEsemeny` rekordot ír (régi és új állapot, forrás, a DWH üzenete), és értesítést küld. *Pontosítás (0.25):* a napi számláló az adott napon egyeztetés forrással 50-re váltott események száma (javításonként egy). A „blokkolt” itt azt jelenti, hogy automatikus javítás nincs: a nem javított egyeztetés (blokkolt, nincs teendő) `ERRORS` sort ír és riaszt, de a napi küldést nem állítja meg. Az a BR-12 szerint fut tovább, a korlát másnap újraindul.
- **BR-59d Kézi lánc-igazítás (FR-21):**
  - **Előnézet:** a worker a BR-59 szabályai szerint kiszámolja, melyik küldés milyen állapotot kapna (50 „DWH által igazolt (kézi)” megjegyzéssel, illetve 902 elvetett), melyik checksumra épül tovább a lánc (BR-59a), és mi lesz a következő küldés időszaka (BR-10). Az előnézet nem módosít semmit; dry-run feladatként fut, az eredménye a feladatnál látható.
  - **Végrehajtás:** csak az előnézet jóváhagyása után, megerősítéssel és indoklással. Ha az előnézet óta a `KuldesLog` megváltozott, a végrehajtás leáll, és új előnézet kell.
  - **Visszakövethetőség:** minden érintett küldés régi és új értékei, a forrás és az indoklás `KuldesLogEsemeny` rekordba kerülnek, és `ERRORS` bejegyzés is készül; kézi mentőtábla nem kell.
  - **Korlátok:** csak `KuldesLog` állapot és `UzenetAzonosito` változhat, időszak, checksum és csomag nem; futó vagy függő (1, 2, 3, 0) küldésnél nem indítható (FR-19).
  - A folytatást a következő napi küldés vagy egy „Pótló küldés” végzi (D-17).
  - *Pontosítás (0.29):*
    - Az előnézet eredménye az előnézet feladatának `EredmenyUzenet`-jébe kerül: a javasolt váltások, az új `UzenetAzonosito`, a folytatás checksumja és a következő `tol`, az utolsó sorban `Ujjlenyomat: <hex>`. Az ujjlenyomat az adatkör összes `KuldesLog`-sorának (`Id`, időszak, `FolyamatStatuszId`, `Checksum`, `UzenetAzonosito`) SHA-256 kivonata; „a `KuldesLog` megváltozott” azt jelenti, hogy ez eltér. Séma-módosítás nincs.
    - Ha az előnézet szerint javítás nem lehetséges (blokkolt, nincs teendő), az előnézet feladata `Hibas`, az ok az `EredmenyUzenet`-ben; végrehajtás nem hivatkozhat rá. Az előnézet `ERRORS` sort sem ír.
    - A végrehajtás csak `Kesz` állapotú, `LancIgazitas` típusú, azonos adatkörű és azonos paraméterű (`Tol`, `Ig`, `DwhForras`) előnézetre hivatkozhat; az előnézet nem évül el, de egy előnézet csak egyszer hajtható végre (a végrehajtás után az ujjlenyomat eltér). Elutasítás esetén a feladat `Hibas`, semmi nem változik.
    - Az érintett küldések eseményüzenete tartalmazza az indoklást, az igazolt küldésé az `UzenetAzonosito` régi és új értékét is.
- **BR-59c Regressziós eset:** a 2026-12-12 – 12-14 közötti szállás-eset (10144 timeout → 60, 10145 → 203/210) automatikus tesztként szerepel: a várt eredmény a 10144 → 50, 10145 → 902, majd pótló küldés `2026-12-12`-től. Ugyanez a végeredmény a 2026-12-18-i kézi SQL-javítás helyett `LancIgazitas` művelettel is elérhető (a DWH szerinti időszak megadásával); ez is automatikus teszt.

### 6.10 Hibakezelés és újrapróbálás

- **BR-60:** Átmeneti hibának számít: időtúllépés, hálózati hiba, HTTP 5xx, 408, 429 és `CommunicationException` jellegű SOAP-hiba. Nem átmeneti: SOAP fault üzleti hibával, 4xx (kivéve 408, 429), hitelesítési hiba. *Pontosítás (0.12):* a fentiekbe nem sorolható hiba nem átmeneti; ismeretlen hibára nincs újrapróbálás.
- **BR-61:** Feltöltés: legfeljebb 5 kísérlet, exponenciális várakozással (2, 4, 8, 16 mp, felső korlát 300 mp). Minden kísérlet ugyanazt a `feladasAzonosito`-t és csomagnevet használja (NY-05). Ha a kísérletek kimerültek és legalább egy kísérletnél a kérés elment, de válasz nem jött, az állapot 903 (BR-57); ha egyik kísérlet sem jutott el a szerverig (pl. DNS, TCP-kapcsolódás hiba), 60.
- **BR-61a Időkorlát:** a feltöltés időkorlátja konfigurálható, alapértelmezés 300 mp (a régi kliens 60 mp-e 2026-12-12-én rendszeresen kevésnek bizonyult).
- **BR-62:** Státuszlekérdezés csak három alkalommal történik: az esti ütemezett lekérdezéskor (FR-03), a napi küldés előtt (BR-51) és kézi kérésre (FR-10). Ismételt, időközönkénti lekérdezés (polling) nincs. A `varhatoAllapotValtozasSec` értéket eltároljuk (`VarakozasiIdo`), de az ütemezést nem befolyásolja. Egy lekérdezésen belül az átmeneti hibákra a BR-60 szerinti újrapróbálás érvényes. *Pontosítás (0.24):* a státusz- és a hibanapló-lekérdezés a feltöltés beállításaival próbál újra (`Dwh:Feltoltes:MaxProbalkozas` kísérlet, 2, 4, 8, 16 … mp várakozás, felső korlát 300 mp; a kísérlet időkorlátja `Dwh:FeltoltesIdokorlatMp`, a lejárta átmeneti hiba); új konfigurációs kulcs nincs.
- **BR-60a SOAP fault üzenetek:** a `DWHFileService` a metaadat-hibákat kód nélkül, szöveges fault üzenetként (`UploadDocumentFault`) adja vissza (pl. „Hiányzó metaadatok”, „Hibás fájl név”, „A fájlnév és a metadatok nem egyeznek (időszaktól)”, „A küldő nem jogosult feltölteni ezt az adatot”). Ezek nem átmeneti hibák; a küldés 60-as (Sikertelen feltöltés) állapotba kerül, a fault szövege eltárolódik. Újrakezdési pont: tömörítés (általános spec 7. táblázat).
- **BR-60b „A csomag már létezik.”:** ilyenkor a csomagnév már szerepel a DWH-ban. Ha ez egy átmeneti hiba utáni újrapróbálásnál jön, a csomag valószínűleg az előző kísérletben megérkezett: a worker `GetDocumentStatusByFilename`-mel (ha elérhető, NY-19) lekérdezi és átveszi az állapotot; egyébként 901 és admin döntés. Egyéb esetben a BR-14 megsértését jelzi (programhiba). *Pontosítás (0.26):* a worker a faultot a szöveg tartalmazása alapján ismeri fel, kis- és nagybetűtől függetlenül (a pontos szöveg az NY-19, illetve a T-2.5 után igazolható). Az átmeneti hiba utáni esetben, amíg a `GetDocumentStatusByFilename` nem érhető el: 901. Programhiba esetén a DWH a feltöltést elutasította: 60 és riasztás; a lánc nem lép, a következő küldés a BR-14 szerinti új sorszámmal megy. Ha a válasz nélküli kísérlet után más fault jön, a küldés 903 marad (BR-57).
- **BR-60c „Nem tartozik hiba log …”:** a `GetDocumentErrorLog` erre a faultra nem hibát jelez, hanem azt, hogy nincs hibanapló. Ez **210-es státusz mellett is előfordul** (igazolt: `KuldesLog` 4745, 2020-06-04). Ilyenkor a küldés 210 marad, a felület jelzi, hogy a hiba oka a DWH-tól nem kérhető le, és az értesítés a DWH tájékoztató e-mailjére (14.2), illetve a DWH supportra irányít.
- **BR-63:** DWH hibanapló értelmezése: ha minden sor kódja 0 vagy 50, a küldés 6-os (figyelmeztetéses) állapotba kerül; egyébként hibás. A 210-es státusz definíció szerint „legalább egy nem figyelmeztető jellegű hiba” jelenlétét jelenti, ezért 210 esetén a csak-figyelmeztetés átminősítés nem alkalmazható. A kódoszlop pozíciója nem egyértelmű (régi kód: 4. oszlop, illetve utolsó oszlop), lásd NY-03. A nyers hibanaplót mindig el kell tárolni.
- **BR-64a Újrakezdési pontok:** a DWH oldalon nincs hibajavítás; hiba esetén a feladó oldalon a következő ponttól kell újrakezdeni (általános spec 3.7):

  | DWH ellenőrzés | Újrakezdés a feladónál | Példa kódok |
  |---|---|---|
  | Metaadat alapú | tömörítés | SOAP fault, 22 |
  | Vírusellenőrzés | kiöntés (állományok újra előállítása) | 31, 32 |
  | Fájltípus | tömörítés | 13, 34 |
  | Formátum | kiöntés | 20, 28, 33, 54 |
  | Naplófájl alapú | napló előállítása | 16, 17, 18, 19, 41 |
  | Data lake / SSIS | szakrendszeri leválogatás | 29, 58, 59, 203, 210 |

  A worker minden esetben teljes újraépítéssel (leválogatástól) javít, mert ez minden pontot lefed. A táblázat a felhasználói kézikönyv hibaelhárítási részének alapja.

  *Pontosítás (0.12):* a katalógus v4.1 kódjainak pontja: tömörítés – SOAP fault, 13, 22, 34; kiöntés – 20, 28, 31, 32, 33, 51, 54, 61; napló előállítása – 16–19, 41; leválogatás – 29, 52, 53, 58, 59, 60, 200–206, 210. A leképezés csak a kódon múlik (a 34-nél a felhasználói jelentés dönt). A technikai kódoknak (10–12, 14, 21, 23–27, 30, 35, 40) nincs feladó oldali pontja: DWH-oldali hibák, DWH support.
- **BR-64:** Minden hiba a `KuldesLog`-hoz kötve rögzül (`ERRORS` tábla, kompatibilis formában), és a strukturált naplóba is bekerül.

### 6.11 Párhuzamosság

- **BR-70:** Egy környezetben egyszerre legfeljebb egy küldési művelet futhat. Ezt adatbázis-zár biztosítja (`sp_getapplock`, erőforrás: `IparkerDwh`). A zár akkor is véd, ha véletlenül két worker, vagy az átállás alatt a régi és az új kliens egyszerre futna.
- **BR-71:** A régi kliens nem ismeri a zárat. Az átállás alatt az ütemezést úgy kell beállítani, hogy a kettő ne fusson átfedésben, és az új kliens addig csak dry-run módban fut (16. fejezet).

---

## 7. Külső interfészek

### 7.1 DWH SOAP szolgáltatás (KKSzB gateway)

- **Kötés:** SOAP 1.2, MTOM kódolás, HTTPS. WSDL: `Connected Services/ASPService/DWHFileService.wsdl` (régi repó).
- **Műveletek:**

| Művelet | Bemenet | Kimenet |
|---|---|---|
| `UploadDocument` | `UploadDocumentMetaData` + `UploadDocumentData.fajlContent` (bájtok) | `AtveteliElismerveny { documentId, varhatoAllapotValtozasSec }` |
| `GetDocumentStatus` | `documentId` | `status` szöveg, formátum: `"<kód>[: szöveg]"` |
| `GetDocumentErrorLog` | `documentId` | `fileName`, `fileContent` (bájtok, CSV-szerű szöveg); ha nincs napló: „Nem tartozik hiba log …” fault |
| `GetDocumentStatusByFilename` | `fajlNev` | `status`. Az általános spec v2.6 (3.6.3) leírja, de a régi kliens WSDL-jében nem szerepel; elérhetőségét az aktuális WSDL-ben ellenőrizni kell (NY-19). |

- **WSDL forrása:** a WSDL időnként változik, ezért nem a régi repóban lévő példányt, hanem a gateway által szolgáltatott aktuálisat kell használni (az ASP gateway-en ez `.../EIPMetadataService.svc/GetWsdl/DWHFileService` volt; a KKSzB-s megfelelőjét be kell szerezni, NY-19). A WSDL-ben szereplő `soap12:address` cím nem mérvadó; a végpont mindig konfigurációból jön. Az aktuális WSDL-t a repóban verziózva kell tárolni, és a generált kliens ebből készül.
- **Metaadatnevek:** a WSDL mezőnevei az irányadók (pl. `felado`, `szakrendszer`, `levalogatsIdopontja`); az általános spec szövegében szereplő eltérő nevek (`feladoRendszer`, `szallito`, `levalogatasIdopontja`) nem.
- **Időpont formátum:** `feladasIdopontja`, `levalogatsIdopontja`: `yyyy-MM-ddTHH:mm:ss`; `idoszakTol`, `idoszakIg`: `yyyy-MM-dd`. A leválogatás időpontja nem lehet korábbi az `idoszakIg`-nél.

- **`UploadDocumentMetaData` kitöltése:**

| Mező | Érték |
|---|---|
| `fajlNev` | csomagnév (BR-05) |
| `pirCode` | `735638` |
| `felado` | `735638` |
| `adatkorAzon` | `SZALLAS` / `UZLET` |
| `szakrendszer` | `IPARKER` |
| `gyakorisag` | `NAPI` |
| `fajlVerzio` | konfiguráció (jelenleg `1.0`, decimális) |
| `deperszonVerzio` | konfiguráció (jelenleg `1.0.622.0`) |
| `feladasAzonosito` | új GUID küldésenként (`KuldesLog.FeladasAzonosito`) |
| `feladasIdopontja`, `levalogatsIdopontja` | a feltöltés időpontja |
| `idoszakTol`, `idoszakIg` | időszak |
| `ures` | `1` / `0` |
| `checksum` | BR-30; üres csomagnál `null` |
| `forras` | `lokalis` |

- **Kötelező HTTP fejlécek:**
  - `x-kk-authentication`: a környezet JWT tokenje (titok);
  - `x-request-id`: feltöltésnél a `feladasAzonosito`, státusz- és hibanapló-lekérdezésnél a `documentId`.
- **SOAP envelope kiegészítés** (a régi `ClientMessageInspector` szerint): `xmlns:nseip="http://asp.hu/eip"` az Envelope-on, és `nseip:Tenant` SOAP fejléc a tenant azonosítóval (konfiguráció; NY-13).
- **IP-szűrés:** a gateway csak engedélyezett forrás IP-címről fogad kéréseket. Az átmeneti teszt host (Windows Server 2012 R2) IP-címe engedélyezett; a végleges teszt és az éles (Linux Docker) host kimenő IP-címét a KKSzB-nél engedélyeztetni kell; Docker esetén a konténer kimenő forgalmának címe (NAT) számít. Fejlesztői gépről a DWH-hívások nem tesztelhetők, ezért a fejlesztéshez fake szolgáltatás kell (15.4).
- **TLS:** a szervertanúsítvány ellenőrzése **kötelező** (R-05). Ügyféltanúsítvány (mTLS) nem szükséges (NY-24).
- **Gateway-tanúsítványok cseréje (BR-65):** a KKSzB a gateway tanúsítványát rendszeresen cseréli, a köztes és a gyökértanúsítványokkal együtt, és az algoritmus is változhat. Eddigi esetek a teszt környezetben (`*.int-kkszb.gov.hu`): 2025-12-10 (Microsec e-Szigno Root CA 2009 + köztes, ECC), 2026-12-21 (e-Szigno TLS Root CA 2023, e-Szigno RSA TLS Root CA 2025, e-Szigno RSA OV TLS CA 2026, RSA 3k; a tanúsítvány 2027-06-30-ig érvényes). Az élesre (`*.kkszb.gov.hu`) hasonló cserék várhatók. Követelmények:
  - **BR-65a:** az ellenőrzés a láncra épül, megbízható gyökér alapján; levéltanúsítvány vagy algoritmus rögzítése (pinning) tilos. ECC és RSA tanúsítványt is el kell fogadni (a KKSzB kifejezett ajánlása).
  - **BR-65b:** a megbízható gyökér- és köztes tanúsítványok konfigurációból jönnek: egy könyvtár (`Dwh:Tls:CaKonyvtar`), amelybe a KKSzB által kiadott fájlok változatlanul bemásolhatók. A worker ezekkel egyedi megbízhatósági láncot épít (`X509ChainTrustMode.CustomRootTrust`), csak a gateway felé, a rendszer trust store-jának módosítása nélkül. Több gyökér egyszerre is lehet a könyvtárban, így a régi és az új lánc átmenetileg párhuzamosan elfogadható.
  - **BR-65c:** csere a worker újraindításával, kódváltoztatás és új image nélkül (Docker: kötetként csatolt könyvtár; Windows: telepítési könyvtár).
  - **BR-65d:** a worker minden sikeres kapcsolatnál rögzíti a gateway tanúsítványának lejáratát (`WorkerAllapot.GatewayTanusitvanyLejarat`), a lánc gyökerét és az algoritmust; a lejárat előtt 30, 14 és 7 nappal, majd naponta értesít (FR-45), és a felület Rendszer oldalán megjeleníti.
  - **BR-65e:** tanúsítványhiba (`RemoteCertificateChainErrors`, `NameMismatch`) esetén a hibaüzenet egyértelműen nevezze meg az okot (pl. „ismeretlen gyökér: e-Szigno … 2025”), mert ez a leggyakoribb üzemeltetési teendő. Nem átmeneti hiba: nem próbálkozik újra, a küldés 60 lesz, és azonnali értesítés megy.
- A tanúsítványokat a KKSzB a regisztrált RFNY-kapcsolattartóknak e-mailben jelzi; letöltés: `https://szeusz.gov.hu/szeusz/kkszb` (TANÚSÍTVÁNYOK); támogatás: `kkszb@idomsoft.hu`.
- **Hálózati zavarok:** a KKSzB/NISZ oldali hálózati problémák akadozó csomagfogadást okozhatnak (pl. NISZ-értesítés, 2026-11-09). Ilyenkor timeout és kapcsolatbontás jelentkezik; a kezelésük a BR-57 – BR-61 szerint történik. Ha a lánc gyökere nem ismert, a CA-fájlt a `Dwh:Tls:CaKonyvtar` könyvtárba kell tenni (BR-65b); a validáció kikapcsolása tilos.
- **Token:** JWT, egy évig érvényes. A lejárat (`exp`) a tokenből olvasható; a worker induláskor és naponta ellenőrzi (FR-43). A jelenlegi tokenek **2027-01-08 (teszt) és 2027-01-09 (éles) napon lejárnak**.
- **Megvalósítás (D-08):** `dotnet-svcutil`-lal generált kliens, `System.ServiceModel.Http` 8.x csomaggal. Az első mérföldkő része annak igazolása, hogy az MTOM és a fejlécek így működnek a gateway felé. Ha nem, kézzel összeállított SOAP 1.2 + MTOM kérés `HttpClient`-tel (3 művelet).
- A régi, Basic auth-os ASP gateway (`gw-i.asp.lgov.hu`) támogatását **nem kell** átvenni.

### 7.2 Deperson REST szolgáltatás

- **Hívás:** `POST {Deperson:BaseUrl}/api/v1/depersonfile/{dataSourceCode}?fieldMapping={mapping}&fileName={csomagmappa neve}`
  - `dataSourceCode` = `FPH_<állomány>_<yyyyMMdd>` (a futás napja)
  - `fieldMapping` = `mező|eljárás,mező|eljárás,...` (a leíróból, BR-01)
  - törzs: az állomány teljes szövege (`text/plain`, UTF-8)
  - `Accept: text/csv`
- **Válasz:** a deperszonalizált állomány szövege.
- **Hibakezelés:** nem 2xx státusz, vagy `ErrorCode` a válaszban → hiba (BR-53d). Időkorlát konfigurálható (alapértelmezés: 120 mp).
- **Elérés:** csak belső Docker-hálózaton, publikált port nélkül (NFR-13). A jelenlegi szolgáltatás a szerver tartományban van, fejlesztői gépről a tűzfal miatt nem érhető el: fejlesztéshez és teszthez a WireMock-os fake kell (15.4), valós hívás csak a teszt hostról.
- **Igazolt válaszforma (0.21, NY-26):** szintetikus `szhely` mintával a teszt hostról, 2027-01-01.
  - Siker: HTTP 200, `text/csv`; UTF-8 BOM nélkül, `
` sorvég, egy záró `
`; a fejlécsor és a sorszám változatlan; a deperszonalizálandó mező 64 jegyű hexa értéket kap, az üres mező üres marad, a többi mező változatlan.
  - Hiba: HTTP 400, `application/json`: `{"ErrorCode":"<szám>","ErrorMessage":"<szöveg>"}` (pl. 2202 „Hibás forrásfájl”, a csak fejlécsort tartalmazó állományra; 2001 hibás paraméter). Az `ErrorMessage` a paraméter értékét is visszaírhatja, ezért csak az `ErrorCode` kerül naplóba.
  - Az `Adoazonosito_CDV` eljárás kimenetéről nincs minta; a kliens ellenőrzései ettől nem függnek.

### 7.3 SQL Server

- Forrástáblák: 6.1 (csak olvasás).
- Küldési táblák: 8. fejezet (írás-olvasás).
- Elérés: `Microsoft.Data.SqlClient`, titkosított kapcsolat (`Encrypt=True`).

### 7.4 SMTP

- Belső relay, 25-ös port, hitelesítés nélkül (a jelenlegi működés szerint). Feladó és címzettek konfigurációból. Elérhetőség Linuxról: NY-12.

---

## 8. Adatmodell

**Időbélyegek (0.14):** a worker minden időbélyeget (a 8.1 és a 8.2 tábláiban is) **Europe/Budapest helyi időben** ír, időzóna-jelölés nélkül, mint a régi kliens (`DateTime.Now`); a webes felület így olvassa. Az idő a `TimeProvider`-ből jön (NFR-20).

### 8.1 Meglévő táblák (szerkezetük nem változik)

**`KuldesLog`** – egy küldés.

| Oszlop | Típus | Megjegyzés |
|---|---|---|
| `Id` | int identity | PK |
| `IdoszakEleje` | date | `tol` |
| `IdoszakVege` | date NULL | `ig` |
| `KuldesSorszama` | int | ismételt küldés sorszáma (0 = első) |
| `Checksum` | char(32) NULL | BR-30, BR-22 |
| `Fajlnev` | varchar(256) NULL | csomagnév |
| `Ures` | bit | |
| `FolyamatStatuszId` | int, FK → `FolyamatStatusz` | 6.9 |
| `UzenetAzonosito` | varchar(64) NULL | DWH `documentId` |
| `FeladasAzonosito` | char(36) | GUID |
| `FeladasIdopontja` | datetime NULL | |
| `VarakozasiIdo` | int NULL | `varhatoAllapotValtozasSec` |
| `AdatkorId` | int, FK → `AdatkorTipus` | 3 / 6 |
| `KuldesIdopontja` | datetime2 NULL | rekord létrehozása |

A `Checksum` oszlop alapértéke a `'null'` **szöveg** (`DEFAULT ('null')`). Olvasáskor ez hiányzó értéknek számít; a worker ilyen értéket nem ír (R-08, 0.14). A `KuldesSorszama` alapértéke 0, az `Ures`-é 0, a `FolyamatStatuszId`-é 1.

**`ERRORS`** – hibanapló (`ID` int identity, `ERRORDATE` datetime2, `MSGDATA` text NULL, `EXCEPTIONLIST` text, `STACKTRACE` text NULL, `KuldesLogId` int NULL). Az új kliens is ide ír, a meglévő formátumban.

**`FolyamatStatusz`** (`Id`, `Megnevezes` nvarchar(128)) – jelenleg 0–6, 50, 60, 200–206, 210 (6.9). Migrációval kiegészül a DWH ellenőrző lépéseinek kódjaival (a 6.9 tartományai: 10–49, 51–59, 61), valamint a 901, 902, 903 és 999 kódokkal (BR-50a2). Az új DWH-kódok neve egységesen „DWH ellenőrzési hiba (<kód>)”, mert egy kód programonként mást jelenthet (a jelentés a `DwhHibakod`-ban); a helyi kódoké a 6.9 szerinti („Megszakadt”, „Kézzel elvetve”, „Bizonytalan kimenetel”, „Ismeretlen DWH státusz”). A meglévő sorok nem változnak (0.16).

**`AdatkorTipus`** – csak olvasás.

**`KuldesLogView`** – meglévő nézet, a felület használhatja.

### 8.2 Új táblák

**`KuldesFeladat`** – a worker feladatsora és egyben auditnapló.

| Oszlop | Típus | Megjegyzés |
|---|---|---|
| `Id` | int identity | PK |
| `Tipus` | varchar(40) | CHECK (0.16): `NapiKuldes`, `StatuszLekerdezes`, `PotloKuldes`, `DryRun`, `Ujrakuldes`, `LancUjrainditas`, `KuldesLezarasa`, `Kapcsolatteszt`, `TeljesTablaKuldes`, `LancIgazitas` |
| `AdatkorId` | int NULL | NULL = mindkét adatkör, ahol értelmezett |
| `Parameterek` | nvarchar(max) NULL | JSON (pl. `KuldesLogId`, `Tol`, `Ig` dry-runnál, `Tablak`) |
| `Indoklas` | nvarchar(1000) NULL | kötelező az FR-13, 14, 15, 18, 21 esetén |
| `Forras` | varchar(20) | CHECK (0.16): `Utemezett` / `Kezi` |
| `Allapot` | varchar(20) | CHECK (0.16): `Varakozik`, `Fut`, `Kesz`, `Hibas`, `Visszavonva` |
| `KeroFelhasznalo` | nvarchar(256) NULL | UPN; ütemezettnél NULL |
| `KeresIdopontja` | datetime2 | |
| `KezdesIdopontja`, `BefejezesIdopontja` | datetime2 NULL | |
| `EredmenyUzenet` | nvarchar(max) NULL | |
| `KuldesLogId` | int NULL | a feladat által létrehozott/érintett küldés |
| `WorkerPeldany` | nvarchar(100) NULL | gépnév + verzió |

Index: `(Allapot, KeresIdopontja)`.

**`KuldesLogEsemeny`** – állapottörténet.

| Oszlop | Típus |
|---|---|
| `Id` | bigint identity |
| `KuldesLogId` | int FK |
| `Idopont` | datetime2 |
| `RegiStatusz`, `UjStatusz` | int NULL, int |
| `Uzenet` | nvarchar(2000) NULL |
| `KuldesFeladatId` | int NULL FK |

**`KuldesCsomag`** – az elküldött vagy dry-run csomagok (D-11).

| Oszlop | Típus |
|---|---|
| `Id` | int identity |
| `KuldesLogId` | int NULL (dry-runnál NULL) |
| `KuldesFeladatId` | int FK |
| `Fajlnev` | varchar(256) |
| `Tartalom` | varbinary(max) |
| `Meret` | int |
| `Letrehozva` | datetime2 |

Megőrzés: konfigurálható (alapértelmezés: 365 nap). A lejártakat a worker naponta törli (NY-14).

**`DwhHibanaplo`** – a DWH hibanaplója nyersen és sorokra bontva.

| Oszlop | Típus |
|---|---|
| `Id` | int identity |
| `KuldesLogId` | int FK |
| `Fajlnev` | nvarchar(256) |
| `Tartalom` | nvarchar(max) |
| `Letoltve` | datetime2 |

**`DwhHibakod`** – törzstábla a DWH hibakód-katalógus (v4.1) alapján; a felület és az értesítések használják.

| Oszlop | Típus | Megjegyzés |
|---|---|---|
| `Id` | int identity | PK |
| `Program` | varchar(50) | pl. `dat_ellenorzes.sh`, `SSIS`, `DWHFileService` |
| `Kod` | int NULL | a `DWHFileService` faultjainak nincs kódja |
| `UzenetMinta` | nvarchar(500) | a naplóbeli szöveg mintája (`[DATFILE]` stb. helyőrzőkkel) |
| `Jelentes` | nvarchar(1000) | |
| `Tipus` | char(1) | `T` technikai / `F` felhasználói |
| `UjrakezdesiPont` | varchar(30) | BR-64a; NULL, ha nincs feladó oldali pont |
| `HibaVagyFigyelmeztetes` | char(1) NULL | a katalógus H/F oszlopa (0.16); a v4.1 csak a `DWHFileService` soraiban tölti ki |
| `JavasoltTeendo` | nvarchar(1000) NULL | 14.4 alapján; amíg nincs szöveg, NULL (0.16) |

Feltöltése migrációs scriptből; katalógus-változáskor új script.

**`WorkerAllapot`** – szívverés.

| Oszlop | Típus |
|---|---|
| `Peldany` | nvarchar(100) PK |
| `Kornyezet` | varchar(10) |
| `Verzio` | varchar(50) |
| `Indulas` | datetime2 |
| `UtolsoSzivveres` | datetime2 |
| `KovetkezoNapiFutas` | datetime2 |
| `TokenLejarat` | datetime2 |
| `GatewayTanusitvanyLejarat` | datetime2 NULL |
| `GatewayTanusitvanyInfo` | nvarchar(500) NULL (alany, kibocsátó, gyökér, algoritmus) |
| `UtolsoKapcsolatteszt` | nvarchar(max) NULL JSON (az első kapcsolatteszt előtt NULL, 0.16). Séma (0.27): `{"Idopont": ISO 8601 eltolással, "KuldesFeladatId": int, "Rendben": bool, "Lepesek": [{"Nev": "Adatbazis" \| "Deperson" \| "Dwh", "Rendben": bool, "IdotartamMs": int, "Uzenet": string}]}` |

### 8.3 Séma-tulajdonjog

- **D-13:** A 8.2 táblák és a 8.1 táblák módosításai (pl. új `FolyamatStatusz` sorok) az **új DWH repó** migrációs scriptjeiben (`db/migrations`, DbUp) élnek. A worker induláskor ellenőrzi a séma verzióját, de **nem** migrál automatikusan élesben.
- **Migráció (0.16):** a scriptek az Infrastructure assemblybe ágyazva, névsorrendben, scriptenként saját tranzakcióban futnak; mindegyik újrafuttatható (létezés-ellenőrzéssel). A lefutottakat a `dbo.DwhMigracioNaplo` tábla tartja nyilván (a webapp EF-migrációs naplójától független); a várt sémaverzió az utolsó script neve. A kézi futtatás a worker CLI-jének `migrate` parancsa (9.4/6).
- A webalkalmazás ezeket a táblákat EF-fel csak olvassa, kivéve a `KuldesFeladat` beszúrását és a `Varakozik` → `Visszavonva` módosítást.
- A közös szerződést (táblák, `Tipus` és `Allapot` értékek, `Parameterek` JSON sémája) a rendszerterv „Integrációs szerződés” fejezete rögzíti. Közös DLL nincs.

---

## 9. Architektúra

### 9.1 Áttekintés

```mermaid
flowchart LR
    subgraph ENV["Környezet (éles: Linux Docker / teszt: átmenetileg Windows 2012 R2, majd Linux Docker)"]
        WEB["IPARKER Blazor<br/>+ Adatküldés admin modul"]
        WRK["Iparker.Dwh.Worker<br/>ütemező + feladatfeldolgozó"]
        DEP["ASP.Deperson<br/>(belső hálózat)"]
        DB[("SQL Server<br/>iparkerKKSzBProd")]
    end
    GW["KKSzB gateway<br/>DWH SOAP"]
    SMTP["SMTP relay"]
    USR["Szakrendszergazda /<br/>üzemeltető"]

    USR -->|HTTPS, Entra ID| WEB
    WEB -->|KuldesFeladat INSERT,<br/>listák olvasása| DB
    WRK -->|forrásadatok, KuldesLog,<br/>feladatok| DB
    WRK -->|HTTP POST| DEP
    WRK -->|SOAP 1.2 + MTOM, HTTPS| GW
    WRK --> SMTP
```

**Alapelvek:**
- **D-03:** A webalkalmazás csak a DB-n keresztül kommunikál a workerrel; DWH-t és Depersont nem ér el, tokent nem ismer.
- A worker az egyetlen komponens, amely küld. Az ütemezett és a kézi küldés ugyanazon a kódúton megy.
- A tiszta üzleti logika (időszak, állapotgép, formátum, checksum) IO-mentes, és önállóan tesztelhető.

### 9.2 Repó- és projektstruktúra (`fphgov/IparkerClientV2`)

```
IparkerClientV2/
├─ src/
│  ├─ Iparker.Dwh.Core/            # IO-mentes domain: adatkör-leírók, időszak-szabály,
│  │                               # állapotgép, sor- és naplóformázás, checksum, feladat-validáció
│  ├─ Iparker.Dwh.Infrastructure/  # Dapper/SqlClient repók, DWH SOAP kliens, Deperson kliens,
│  │                               # tar.gz író, SMTP, csomagtár, applock
│  └─ Iparker.Dwh.Worker/          # Generic Host: ütemező, feladatfeldolgozó, szívverés,
│                                  # health endpoint, CLI parancsok, Windows Service / Docker
├─ tests/
│  ├─ Iparker.Dwh.Core.Tests/            # unit
│  ├─ Iparker.Dwh.Infrastructure.Tests/  # Testcontainers MSSQL, WireMock
│  ├─ Iparker.Dwh.Worker.Tests/          # host, konfiguráció (Options), DI-bekötés (0.17)
│  └─ Iparker.Dwh.Golden.Tests/          # régi vs. új kimenet összevetése
├─ db/migrations/                  # DbUp SQL scriptek
├─ deploy/
│  ├─ docker/                      # Dockerfile-ok (worker, deperson), compose
│  └─ windows/                     # Windows Service telepítő script
├─ docs/                           # SPEC.md, TASKS.md, tasks-done.md, rendszerterv,
│                                  # üzemeltetés, kézikönyv; spec/ (DWH xlsx-ek másolata)
├─ .github/                        # CI, Dependabot, PR-sablon
├─ Directory.Build.props, Directory.Packages.props, global.json, .editorconfig,
│  stylecop.json, BannedSymbols.txt
└─ CLAUDE.md
```

### 9.3 Technológiai keret

| Terület | Választás |
|---|---|
| Futtatókörnyezet | .NET 10 (LTS), C# 14, nullable enabled, warnings as errors |
| Host | `Microsoft.Extensions.Hosting`; `UseWindowsService()` és konténer |
| Ütemezés | `BackgroundService` + Cronos (cron kifejezések, időzóna-tudatos) (D-12) |
| Adatelérés | `Microsoft.Data.SqlClient` + Dapper (D-09) |
| Migráció | DbUp |
| SOAP | `dotnet-svcutil` + `System.ServiceModel.Http` 8.x (D-08) |
| HTTP | `IHttpClientFactory` + `Microsoft.Extensions.Http.Resilience` |
| Tömörítés | `System.Formats.Tar` + `GZipStream` (külső függőség nélkül) |
| Naplózás | Serilog (konzol JSON + gördülő fájl) |
| Konfiguráció | `IOptions<T>` + `ValidateOnStart` |
| Teszt | xUnit v3, Testcontainers (MSSQL), WireMock.Net, Verify (snapshot), `FakeTimeProvider` |
| Kódminőség | nullable, warnings as errors, `AnalysisLevel latest-recommended`, StyleCop, Banned API (`DateTime.Now` és társai), `dotnet format`, Central Package Management, MinVer; CI-ben gitleaks |
| Admin UI | meglévő Blazor Server + Radzen, Entra ID |

### 9.4 Worker belső felépítése

1. **Ütemező:** cron szerint `NapiKuldes` és `StatuszLekerdezes` feladatokat szúr be (`Forras = Utemezett`). Ha a feladat már létezik az adott napra, nem szúr be újat (idempotens). **Pontosítás (0.19):** „az adott nap” az üzleti nap (`Utemezes:Idozona`), amelyre a feladat `KeresIdopontja` esik; csak az azonos típusú, `Forras = Utemezett` feladat számít, bármilyen állapotban (a visszavont is), a kézi nem. A beszúrás egy utasításban, párhuzamos hívásnál is egyszeri. Ha a worker az esedékes időpontban nem futott, induláskor pótolja az aznap már elmúlt időpontot (`Warning`); korábbi napot nem pótol, azt a következő küldés a BR-10 szerint lefedi, a kimaradt napot `Error` jelzi. Adatbázis-hibánál ugyanazon az üzleti napon újrapróbál. A cron kifejezés ötmezős (perc, óra, nap, hónap, a hét napja), a kiértékelés a Cronosszal a Core-ban (IO-mentes); a nyári időszámítás kezdetekor nem létező időpont az átállás pillanatára esik, az őszi átálláskor kétszer előforduló egyszer fut.
2. **Feladatfeldolgozó:** konfigurálható időközönként (alapértelmezés: 20 mp) megpróbálja megszerezni az applockot (BR-70), várakozás nélkül; ha foglalt, a következő körben próbálja újra (0.21). A zár birtokában a legrégebbi `Varakozik` feladatot `Fut` állapotba teszi (atomikus `UPDATE ... OUTPUT`), újravalidálja (FR-19), végrehajtja, majd lezárja. Így feladat nem marad `Fut` állapotban a zárra várva.
3. **Küldési folyamat (adatkörönként):**
   `időszak (BR-10)` → `KuldesLog` 1 → `leválogatás (BR-10a)` → `deperszonalizálás` → `állományok + napló` → `tar.gz` → `checksum` → `KuldesCsomag` → 2 → `UploadDocument` → 3. Az esti státuszlekérdezés (FR-03) külön feladat: → 0 / 50 / 6 / hiba → hibanapló → értesítés.
4. **Szívverés:** percenként `WorkerAllapot` frissítés. *Pontosítás (0.23):* a példány a gép neve (Dockerben a compose `hostname:`); a worker csak a saját oszlopait írja (a gateway-tanúsítvány és a kapcsolatteszt oszlopait nem); adatbázis-hiba a workert nem állítja le, csak `Warning`.
5. **Indulási ellenőrzések:** konfiguráció, környezet-végpont egyezés (NFR-05), séma-verzió, token lejárat, megszakadt küldések (BR-55).
6. **CLI (vészhelyzeti út UI nélkül):** `worker run-once <feladattípus> [--adatkor] [--dry-run]`. Ugyanazt a feladatfeldolgozót használja, és ugyanúgy naplóz a `KuldesFeladat`-ba (`KeroFelhasznalo = cli:<OS user>`).
7. **Health endpoint:** `GET /health` (csak belső port), Docker `HEALTHCHECK`-hez. *Pontosítás (0.23):* Kestrel (ASP.NET Core keretrendszer-hivatkozás), csak `127.0.0.1`-en, a `Health:Port` porton; `200`, ha az utolsó sikeres szívverés legfeljebb 3 perces, egyébként `503`. A konténerben nincs HTTP-kliens, ezért a `HEALTHCHECK` a `dotnet Iparker.Dwh.Worker.dll health` parancsot futtatja (0 egészséges, 1 nem).

---

## 10. Konfiguráció és titkok

Forrás: `appsettings.json` → `appsettings.{Environment}.json` → környezeti változók. Titok **soha** nem kerülhet a repóba (NFR-10).

| Kulcs | Példa / alapérték | Titok |
|---|---|---|
| `ConnectionStrings:Iparker` | `Server=...;Database=iparkerKKSzBProd;...;Encrypt=True` | ✓ |
| `Dwh:Kornyezet` | `TESZT` / `ELES` | |
| `Dwh:Endpoint` | 4. fejezet | |
| `Dwh:Token` | JWT | ✓ |
| `Dwh:TenantId` | GUID (NY-13) | |
| `Dwh:Pir` / `Dwh:Felado` | `735638` | |
| `Dwh:FajlVerzio` | `1.0` | |
| `Dwh:DeperszonVerzio` | `1.0.622.0` | |
| `Dwh:Feltoltes:MaxProbalkozas` | `5` | |
| `Dwh:Tls:CaKonyvtar` | `/etc/iparker-dwh/ca` (Docker kötet) / `C:\IparkerDwh\ca` | |
| `Dwh:FeltoltesIdokorlatMp` | `300` | |
| `Deperson:BaseUrl` | `http://deperson:5001` | |
| `Deperson:IdokorlatMp` | `120` | |
| `Utemezes:NapiKuldes` | `30 1 * * *` | |
| `Utemezes:StatuszLekerdezes` | `0 20 * * *` | |
| `Utemezes:Idozona` | `Europe/Budapest` | |
| `Feladat:LekerdezesiIdokozMp` | `20` | |
| `Csomagtar:MegorzesNap` | `365` | |
| `Health:Port` | `8080` (csak loopback, 0.23) | |
| `Ertesites:Smtp:Host` / `Port` / `Felado` | belső relay / `25` / `IPARKER@...` | |
| `Ertesites:Cimzettek:Uzemelteto` / `Szakrendszergazda` | `;`-vel elválasztott lista | |
| `Ertesites:TokenFigyelmeztetesNap` | `30,14,7` | |

- Linux Docker: titkok `env_file`-ból (`chmod 600`, repón kívül) vagy Docker secretből.
- Windows Service: a szolgáltatás környezeti változói vagy ACL-lel védett `appsettings.Production.json`.
- Konténerben a `TZ=Europe/Budapest` beállítása kötelező; a kód ettől függetlenül explicit időzónával számol (NFR-20).
- **Azonnali teendő (F0):** a régi repókban szereplő titkok (tokenek, teszt jelszó a `DWHService.cs`-ben, DB jelszó a `docker-compose.yml`-ben) rotálása.

---

## 11. Webes admin modul (IPARKER Blazor)

### 11.1 Elhelyezés

Új „Adatküldés” menü a meglévő Blazor alkalmazásban, saját jogosultsági szabályokkal (D-04). A modul a meglévő EF contextet bővíti a 8.2 táblákkal (csak olvasás + `KuldesFeladat` írás).

### 11.2 Oldalak

| Oldal | Tartalom | Művelet |
|---|---|---|
| **Áttekintés** | Adatkör-kártyák: utolsó sikeres időszak, aktuális állapot, hézag- vagy hibajelzés; worker szívverés; következő futás; token lejárat | gyorsgomb: Pótló küldés, Státusz frissítése |
| **Küldések** | Lista szűrőkkel (adatkör, státusz, időszak) | részletek |
| **Küldés részletei** | Metaadatok, állapot-idővonal (`KuldesLogEsemeny`), DWH hibanapló táblázatosan és nyersen, `ERRORS` bejegyzések, kapcsolódó feladatok | csomag letöltése; Státusz lekérdezése; (admin) Újraküldés, Lezárás, Lánc igazítása |
| **Feladatok** | Lista (típus, kérő, állapot, időpontok, eredmény) | Új feladat varázsló; visszavonás |
| **Új feladat varázsló** | 1. típus → 2. adatkör → 3. a rendszer által számolt időszak megjelenítése, figyelmeztetések → 4. indoklás (ha kötelező) → 5. megerősítés | |
| **Rendszer** (admin) | Környezet, verziók, nem titkos konfiguráció, utolsó kapcsolatteszt | Kapcsolatteszt |

UI szabályok:
- Csak az aktuális állapotban **érvényes** műveletek jelennek meg aktívként; az inaktívak mellett látszik az indok.
- A kockázatos műveletek (FR-13, 14, 15, 18) megerősítő párbeszédablakban az adatkör nevének begépelését kérik.
- Időpontok Europe/Budapest szerint jelennek meg.

### 11.3 Jogosultsági mátrix

Megvalósítás: Entra ID app role-ok vagy csoportok (NY-11) → ASP.NET Core policy-k: `DwhMegtekinto`, `DwhSzakrendszergazda`, `DwhAdmin`.

| Művelet | Szakrendszergazda | Admin |
|---|:---:|:---:|
| Áttekintés, küldések, feladatok, hibanaplók megtekintése | ✓ | ✓ |
| Csomag letöltése | ✓ | ✓ |
| Státusz lekérdezése (FR-10) | ✓ | ✓ |
| Pótló küldés (FR-11) | ✓ | ✓ |
| Dry-run, számolt időszakkal (FR-12) | ✓ | ✓ |
| Dry-run, tetszőleges időszakkal | | ✓ |
| Saját várakozó feladat visszavonása | ✓ | ✓ |
| Újraküldés (FR-13) | | ✓ |
| Lánc-újraindítás (FR-14) | | ✓ |
| Megszakadt küldés lezárása (FR-15) | | ✓ |
| Teljes tábla küldés (FR-18) | | ✓ |
| Lánc igazítása a DWH-hoz (FR-21) | | ✓ |
| Kapcsolatteszt, Rendszer oldal | | ✓ |

---

## 12. Nem-funkcionális követelmények

| ID | Terület | Követelmény |
|---|---|---|
| NFR-01 | Kompatibilitás | A csomag kibontott tartalma a sorrendtől eltekintve bájtra azonos a régi kliens kimenetével ugyanarra az időszakra és adatállapotra, a dokumentált szándékos eltérések kivételével: R-01 (több sor), BR-07a (mezőtisztítás), BR-08 (a szöveges mezők `Trim()`-elése azoknál a mezőknél is, amelyeket a régi kliens trim nélkül olvasott), BR-08a (rendezés), R-22 (bevásárlóközpont `kozter_nev`, `cim_kieg` deperszonalizálása), R-23 (`ntak_azon` értékek, az `uzlet` 55 oszlopa), R-24 (a régi kliens által nem küldhető sorok), BR-09a (fájljogosultság). Lásd 15.3. |
| NFR-02 | Kompatibilitás | A meglévő `KuldesLog` lánc megszakítás nélkül folytatható; az új kliens által írt rekordokat a régi kliens is értelmezni tudja (visszaállíthatóság). |
| NFR-05 | Biztonság | Környezet-végpont egyezés ellenőrzése induláskor (4. fejezet). |
| NFR-10 | Biztonság | Titok nincs a repóban, a naplóban és a hibaüzenetekben; a token naplózása tilos. |
| NFR-11 | Adatvédelem | Deperszonalizálás előtti nyers adat csak memóriában vagy ideiglenes, futás végén törölt munkakönyvtárban létezhet; naplóba nem kerülhet. Tesztadat csak szintetikus lehet (a mintacsomag valós személyes adatot tartalmaz, repóba nem tehető). |
| NFR-12 | Biztonság | TLS-validáció mindenhol bekapcsolva. |
| NFR-13 | Biztonság | A Deperson csak belső Docker-hálózaton érhető el; a worker health endpointja nincs publikálva. |
| NFR-14 | Biztonság | Legkisebb jogosultság: a worker DB-felhasználója a forrástáblákon csak `SELECT`, a küldési táblákon `SELECT/INSERT/UPDATE`; a webalkalmazásé a 8.2 táblákon csak `SELECT` + `KuldesFeladat` `INSERT/UPDATE`. |
| NFR-15 | Audit | Minden kézi művelet kérője, időpontja, indoklása és eredménye visszakereshető (`KuldesFeladat`, `KuldesLogEsemeny`). |
| NFR-20 | Idő | Minden üzleti dátumszámítás explicit Europe/Budapest időzónában történik, `TimeProvider` absztrakción keresztül (tesztelhetőség). |
| NFR-21 | Megbízhatóság | Worker-újraindulás után a félbeszakadt munka felismerhető (BR-55), adat nem duplikálódik a láncban. |
| NFR-22 | Megbízhatóság | A napi küldés feltöltése normál esetben 05:00-ig megtörténik. |
| NFR-23 | Megbízhatóság | Mellékes szolgáltatás (SMTP, értesítés) hibája soha nem szakíthatja meg a küldést; csak naplózódik, és a felület Rendszer oldalán jelzés jelenik meg (R-20). |
| NFR-30 | Naplózás | Strukturált napló a következő mezőkkel, ahol értelmezett: `KuldesLogId`, `KuldesFeladatId`, `Adatkor`, `FeladasAzonosito`, `DocumentId`. Konténerben konzolra (JSON), Windowson gördülő fájlba (14 nap). |
| NFR-31 | Megfigyelhetőség | Szívverés (DB) és `/health` endpoint. |
| NFR-40 | Karbantarthatóság | Spec-változásnál (új oszlop) elég a leírót módosítani; a 15.2 teszt jelzi az eltérést az xlsx-hez képest. |
| NFR-41 | Minőség | `Core` lefedettség ≥ 90% sor; minden üzleti szabályhoz (BR) van teszt. |
| NFR-42 | Hordozhatóság | Ugyanaz a worker build fut Windows Service-ként és Linux konténerben. |

---

## 13. Telepítés

### 13.1 Éles (Linux Docker)

- **Compose szolgáltatások:**
  - `iparker-web`: meglévő image, új verzió az admin modullal
  - `iparker-dwh-worker`: új image, `mcr.microsoft.com/dotnet/aspnet:10.0` alap (a `/health` miatt, 0.23), nem-root felhasználó, `hostname: iparker-dwh-worker`
  - `deperson`: 13.3
- **Hálózatok:** `frontend` (web, publikált 80/443 proxy mögött) és `backend` (worker, deperson; nincs publikált port).
- **Kimenő kapcsolatok:**

| Cél | Port | Komponens |
|---|---|---|
| SQL Server | 1433 | web, worker |
| `gw.kkszb.gov.hu` | 443 | worker |
| SMTP relay | 25 | worker |

- **Image registry:** NY-10. A meglévő GitHub Actions workflow mintájára build és push, pinelt verziócímkékkel.
- **Migráció:** `db/migrations` kézi futtatása kiadás előtt (DbUp konzol vagy SQL), a sémaverzió ellenőrzésével.

### 13.2 Teszt (átmenetileg Windows Server 2012 R2, véglegesen Linux Docker)

- **Átmeneti teszt host:** a meglévő Windows Server 2012 R2 gép, amelynek kimenő IP-címe a gatewaynél engedélyezett. Addig használjuk, amíg a végleges teszt host el nem készül, és az IP-címét nem engedélyezték (T-0.1).
  - Worker: `dotnet publish -r win-x64 --self-contained`, zip-csomagként kézzel telepítve, Windows Service-ként, a `deploy/windows` PowerShell-scriptjével (telepítés, frissítés, eltávolítás), dedikált szolgáltatásfiókkal (gMSA, ha elérhető). Self-hosted runner és automatikus telepítés ezen a gépen nincs.
  - Feltétel: x64; a .NET 10 a 2012 R2-t csak ESU (Extended Security Updates) mellett támogatja; VC++ 2015–2019 redistributable. Az ESU megléte: NY-09.
- **Végleges teszt host:** Linux, Docker, az éleshez azonos felépítéssel (13.1), az integrációs síkra (`gw.int-kkszb.gov.hu`) küld. Az automatikus telepítés (T-7.3a) erre készül.
- Webalkalmazás és Deperson a teszt környezetben: NY-09.

### 13.3 Deperson konténer

- A központi Linux csomag (.NET Core 2.x, self-contained) régi alapképet igényel (OpenSSL 1.x). Ezért szigorúan izolált hálózatban fut, publikált port nélkül, csak olvasható fájlrendszerrel, ahol lehetséges.
- A `appsettings.json` DB-beállításai szerint saját adatbázist használ (`ASP_Deperson`). **A deperszonalizálás eredményének stabilnak kell maradnia** (pl. adóazonosító CDV álnév), ezért a költöztetésnél a meglévő Deperson DB-t, kulcsokat és konfigurációt változatlanul át kell vinni (NY-06, kiemelt kockázat).
- Elfogadási feltétel: ugyanarra a bemenetre a régi és az új Deperson példány bájtra azonos kimenetet ad.

---

## 14. Üzemeltetés

### 14.1 Napi működés

- A worker 01:30-kor küld (a DWH 05:00 előtt várja), és 20:00-kor egyszer lekérdezi a függő küldések státuszát (D-17).
- Az üzemeltető reggel a küldés megtörténtét, a nap végén az esti lekérdezés eredményét ellenőrzi az Áttekintés oldalon vagy az értesítésekből.

### 14.2 Megfigyelés és riasztás

- FR-40 – FR-44 szerinti e-mailek.
- A DWH maga is küld tájékoztató e-mailt a feldolgozás eredményéről a nála nyilvántartott kapcsolattartóknak (általános spec 3.8). A kapcsolattartók listáját a költözéskor ellenőrizni kell.
- Docker healthcheck.
- A napló helye: konténerben `docker logs`, illetve a kötetre írt fájl; Windowson a telepítési könyvtár `logs` mappája.

### 14.3 Rendszeres feladatok

| Feladat | Gyakoriság | Felelős |
|---|---|---|
| DWH token megújítása | évente, a lejárat előtt legalább 30 nappal | üzemeltető |
| KKSzB gateway CA-tanúsítványok cseréje | a KKSzB értesítése szerint (eddig kb. félévente–évente); a régi és az új lánc egy ideig párhuzamosan maradhat a könyvtárban | üzemeltető |
| Titokrotáció (DB jelszó) | szabályzat szerint | üzemeltető |
| Image frissítés (biztonsági javítások) | havonta | üzemeltető |
| Csomagtár takarítás | automatikus, naponta | worker |
| Mentés | a DB-mentés része | DBA |

### 14.4 Hibaelhárítási forgatókönyvek (runbook)

| Helyzet | Teendő |
|---|---|
| Kimaradt napok (pl. a worker nem futott) | Áttekintés → „Pótló küldés”. Az időszakot a rendszer számolja; egy csomagban pótol (spec 1.2). |
| DWH 2xx hibakód | Küldés részletei → hibanapló áttekintése → forrásadat javítása a webes kliensben → „Pótló küldés”. |
| Figyelmeztetéses (6) befogadás | Hibanapló áttekintése; a lánc továbblép, teendő csak adatjavítás esetén van. |
| Megszakadt küldés (901) 2-es állapotból | Ha a worker a csomagnév alapján nem tudta tisztázni (BR-55): DWH support megkérdezése, hogy megérkezett-e a csomag. Ha nem → „Lezárás” (902), majd „Pótló küldés”. Ha igen → „Lánc igazítása” (FR-21) a DWH által közölt állapottal (szükség esetén `UzenetAzonosito` rögzítésével). |
| Bizonytalan (903) küldés, vagy 203 a DWH-tól | Általában nincs teendő: a worker automatikusan egyeztet (6.9a), és értesít az eredményről. Ha a lánc blokkolt maradt, a Küldés részletei oldalon látszik az ok; admin döntés: ha a DWH szerinti utolsó sikeres időszak ismert (pl. a 203-as üzenetből) → „Lánc igazítása” (FR-21); egyébként „Lezárás”, majd „Pótló küldés”. |
| Elcsúszott időszak (a kliens és a DWH szerinti utolsó sikeres időszak eltér) | A DWH szerinti időszak megállapítása (203-as üzenet, csomagnév szerinti lekérdezés vagy DWH support) → „Lánc igazítása” (FR-21): előnézet, ellenőrzés, végrehajtás. A folytatást a következő napi küldés végzi, vagy „Pótló küldés”. Kézi SQL-javítás nem szükséges. |
| 22 – hibás checksum | A `KuldesLog` láncának ellenőrzése (utolsó sikeres nem üres küldés checksumja). DWH supporttal egyeztetve „Lánc-újraindítás”, majd „Pótló küldés”. |
| 203 – hibás időintervallum | Az időszak-idővonalon a hézag vagy átfedés megkeresése; általában egy korábbi hibás csomag javítása hiányzik → „Pótló küldés” (BR-12). |
| 54 – karakterkódolás, 20/28 – szerkezet, sorvég | Programhiba (FR-07-nek ki kellett volna szűrnie): fejlesztői javítás, majd „Pótló küldés”. |
| 29 – egyediség, 58 – üres kulcsmező | Forrásadat-hiba: a hibanaplóban megjelölt rekordok javítása a webes kliensben, majd „Pótló küldés”. |
| 61 – elavult Deperson | Új Deperson verzió telepítése (központi kiadás), a `Dwh:DeperszonVerzio` frissítése, majd „Pótló küldés”. |
| SOAP fault „A csomag már létezik.” | BR-60b; ha a worker nem tudta tisztázni, admin döntés. |
| SOAP fault metaadat-hiba | A fault szövege megmondja a hibás mezőt; konfiguráció vagy programhiba javítása, majd „Pótló küldés”. |
| Deperson elérhetetlen | Konténer állapot és napló ellenőrzése, újraindítás, majd „Pótló küldés”. |
| Tanúsítványhiba a gateway felé (BR-65e) | A KKSzB új tanúsítványainak letöltése (`szeusz.gov.hu/szeusz/kkszb`, TANÚSÍTVÁNYOK), bemásolás a `Dwh:Tls:CaKonyvtar` könyvtárba, worker újraindítása, kapcsolatteszt, majd „Pótló küldés”. |
| Akadozó gateway (timeoutok, kapcsolatbontások) | Általában KKSzB/NISZ oldali hálózati zavar: a KKSzB támogatásnál vagy a NISZ értesítéseiben ellenőrizni. A worker automatikusan újrapróbál és egyeztet (6.9a); teendő csak blokkolt lánc esetén van. |
| Token lejárt / 401 | Új token igénylése, titok cseréje, worker újraindítása, „Pótló küldés”. |
| Checksum-hiba a DWH-tól | DWH supporttal egyeztetni; csak az ő kérésére „Lánc-újraindítás”. |
| Webes felület nem érhető el | CLI: `worker run-once PotloKuldes --adatkor UZLET` a worker gépen vagy konténerben. |

---

## 15. Tesztelési stratégia

### 15.1 Unit (Core)

Időszak-szabály (BR-10–13), állapotgép (minden megengedett és tiltott átmenet), checksum (BR-30–33, ismert vektorokkal), sor- és mezőformázás (BR-07, BR-08), napló (BR-09), csomag- és állománynév (BR-05, BR-06), státusz-szöveg értelmezése, hibanapló-értelmezés (BR-63), feladat-validáció (FR-19).

### 15.2 Spec-megfelelőség

Teszt olvassa az üzleti specifikáció xlsx „Állományok” fülét és a fieldMapping v1.3 xlsx-et, és összeveti az adatkör-leírókkal: oszlopnevek, sorrend, elsődleges kulcsok (az FR-07 egyediség-ellenőrzéséhez), adattípus és formátum (a BR-08 szerinti formázó kiválasztásához), deperszonalizációs leképezés. Az ismert, szándékos eltérések explicit kivétellistában szerepelnek.

A tesztek a spec-dokumentumok másolatát a repóban, `docs/spec/` alatt használják (verziószámmal a fájlnévben).

### 15.3 Golden / párhuzamos összevetés

- Ugyanarra a DB-állapotra és időszakra a régi kliens (vagy annak csomagkészítő része) és az új dry-run kimenete kibontva, állományonként összehasonlítva. Mivel az új kliens rendez (BR-08a), az összevetés a fejléc után rendezett sorhalmazokon történik.
- Elvárt eltérések: R-01 javítása (több sor a hat `datetime` táblában), mezőtisztítás (BR-07a), a szöveges mezők trimmelése (BR-08), a bevásárlóközpont `kozter_nev` és `cim_kieg` mezője (R-22), `ntak_azon` és az `uzlet` 55 oszlopa (R-23), a `bevasarlokp`, `kulonengedely`, `forg` sorai, amelyeknél a régi kliens elszállt (R-24), tar fájljogosultság. Ezeket a teszt sor, illetve mező szinten kimutatja és dokumentálja.
- Az átállás feltétele: **legalább 10 egymást követő éles napon** nincs nem várt eltérés (F4).

### 15.4 Integrációs

- Testcontainers MSSQL: séma-subset + szintetikus seed. Leválogatás a delta-határokon (23:59:59.997, 00:00:00).
- `KuldesLog` láncvezetés, applock.
- WireMock: Deperson (siker, 500, `ErrorCode`, lassú válasz); DWH SOAP fake (átmeneti hiba, fault, státuszsorozatok).

### 15.5 E2E

Teszt környezetben valós feltöltés az integrációs síkra (int-kkszb), mindkét adatkörre: üres, nem üres, ismételt küldés, lánc-újraindítás.

### 15.6 Átállási próba

Az éles DB másolatán az átállási lépések végigjátszása, a visszaállással együtt.

---

## 16. Átállási (migrációs) terv

| Fázis | Tartalom | Kilépési feltétel |
|---|---|---|
| **F0 Előkészítés** | Az új teszt és éles host kimenő IP-címének engedélyeztetése a KKSzB-nél (hosszú átfutású, ezért elsőként); az RFNY-kapcsolattartók és a tanúsítványcsere-értesítések útjának rendezése (NY-25); tokencsere 2027-01-08 előtt; titokrotáció; új repó; az aktuális WSDL beszerzése a KKSzB gateway-ről (NY-19); NY kérdések egyeztetése DWH supporttal; R-01 hatásának felmérése SQL-lel; ✅ `FolyamatStatusz` tartalmának lekérdezése; a teljes `KuldesLog` történet folytonossági vizsgálata (Melléklet D), a talált hézagok és beragadt rekordok tisztázása a DWH supporttal | tokenek érvényesek; kérdések döntve vagy ütemezve |
| **F1 Core + Infrastruktúra** | Leírók, formázás, checksum, állapotgép, SOAP kliens próbája (MTOM, fejlécek) az int-kkszb felé | unit + spec teszt zöld; egy kézi teszt-feltöltés sikeres |
| **F2 Worker** | Ütemező, feladatfeldolgozó, applock, CLI, szívverés, értesítések, migrációk | integrációs tesztek zöldek |
| **F3 Deperson költöztetés** | Konténer és adatbázis/kulcsok átvitele; kimenet-összevetés | bájtra azonos kimenet |
| **F4 Teszt környezet + párhuzamos futás** | Teszt (átmenetileg Windows 2012 R2, 13.2): valós küldés az integrációs síkra. Élesben: új worker **dry-run** módban, a régi küld; napi golden összevetés | 10 nap eltérés nélkül; E2E zöld |
| **F5 Admin UI** | Blazor modul, jogosultságok | felhasználói elfogadás (szakrendszergazda) |
| **F6 Éles átállás** | Linux Docker infra; régi Task Scheduler feladat letiltása; új worker éles módba; első 3 nap fokozott figyelése | 3 egymást követő sikeres (50/6) nap mindkét adatkörben |
| **F7 Lezárás** | R-01 adatpótlás (NY-08 szerint); régi kliens archiválása; dokumentáció véglegesítése | dokumentumok elfogadva |

**Visszaállás (F6 alatt):** az új worker leállítása, a régi Task Scheduler feladat újraengedélyezése. Mivel a lánc a közös `KuldesLog`-ban van, és az új kliens kompatibilis rekordokat ír (NFR-02), a régi kliens folytatni tudja. A 901, 902, 903, 999 és a katalógusból felvett DWH hibakódokat a régi kliens nem kezeli (az „egyéb” ágon leáll), ezért visszaállás előtt ilyen állapotú utolsó rekord nem maradhat.

---

## 17. Mérföldkövek (a TASKS.md alapja)

| M | Név | Fő feladatok |
|---|---|---|
| M0 | Előkészítés | tokencsere; titokrotáció; repó, CI váz; R-01 felmérés; NY-01…07 egyeztetés |
| M1 | Domain mag | adatkör-leírók (19 állomány, fieldMapping v1.3); formázók és mezőtisztítás; rendezés; napló; névadás és csomagverzió (BR-14); checksum (spec tesztvektorral); időszak; állapotgép (60 helyi, 901/902/903/999 új kódok); előellenőrzés (FR-07); spec-teszt |
| M2 | Integrációk | SQL leválogatás (BR-10a); Deperson kliens; tar.gz; SOAP kliens (+ MTOM-próba); csomagtár |
| M3 | Worker | host; ütemező; feladatfeldolgozó; applock; BR-55; automatikus egyeztetés (6.9a, regressziós esettel); fault-kezelés (BR-60a–c); CLI; szívverés; értesítések; health; DbUp migrációk (`DwhHibakod` feltöltéssel; `FolyamatStatusz` kiegészítése a hiányzó DWH kódokkal és 901/902/903/999) |
| M4 | Összevetés és teszt | golden teszt keretrendszer; Testcontainers; WireMock; E2E int-kkszb |
| M5 | Deperson | konténer; adat- és kulcsátvitel; kimenet-összevetés |
| M6 | Admin UI | EF bővítés; oldalak; varázsló; jogosultságok; környezetjelző |
| M7 | Telepítés | Dockerfile-ok; compose; Windows Service script; telepítési leírás |
| M8 | Átállás | párhuzamos futás; cutover; R-01 pótlás; archiválás; dokumentáció |

---

## 18. A régi kliens ismert hibái és kezelésük

| ID | Hiba (régi kliens) | Hatás | Kezelés az új kliensben |
|---|---|---|---|
| R-01 | `BETWEEN @tol AND @ig` éjféli `@ig`-gel; 6 táblában `datetime` az `UtolsoModDatuma` (Tulajdonos, Szakhathoz, Kulonengedely, Szutrend, Bevasarlokp, UzletKertevForm) | az időszak utolsó napjának módosításai soha nem kerülnek elküldésre | BR-10a; pótlás: FR-18 / NY-08 |
| R-02 | Hibás előző küldés kezelése állapotonként eltér (60: csak 50-től folytat; 210: nem igazít időszakot; többi: leáll) | átfedés vagy hézag a láncban, kézi javítás | BR-10, BR-12, 6.9 állapotgép |
| R-03 | Deperson HTTP-státusz nincs ellenőrizve | hibaoldal kerülhet a csomagba | BR-53d |
| R-04 | `CustomInspectorBehavior` bedrótozott éles endpointja | tesztkonfiguráció élesre küldhet | konfigurációból; NFR-05 |
| R-05 | TLS-validáció globálisan kikapcsolva | MITM kockázat | NFR-12 |
| R-06 | Titkok a repóban | jogosulatlan hozzáférés | NFR-10, F0 rotáció |
| R-07 | Interaktív mód: `args[0]` kivétel; `resetChain`/`resend` beégetett `false`; `Resend` nem használt | kézi időszak-küldés nem működik | kiváltja a feladat-alapú UI és CLI |
| R-08 | `KuldesLogRepository` NULL-értékekre kivételt dob | első vagy üres küldésnél összeomlás | nullable modell |
| R-09 | Pending-definíció eltér két helyen (0,3 vs. 0–5) | beragadt lánc 2-es állapotnál | BR-51, BR-55 |
| R-10 | `LastResponseXml` a requestet adja | félrevezető diagnosztika | – (nem viszi át) |
| R-11 | A lánc első eleménél előtag nélküli `MD5(tartalom)` a spec szerinti `MD5("d41d8…" ‖ tartalom)` helyett | csak új lánc indításakor; ott 22-es hiba | BR-31 |
| R-12 | Helyi feltöltési hiba 60-as kóddal, ami névleg ütközik a DWH 60-as hibakódjával | IPARKER-nél a DWH 60-as kódja nem fordul elő, így gyakorlati hatása nincs | BR-50a (a 60 megmarad helyi jelentésben) |
| R-16 | A `FolyamatStatusz` táblából hiányoznak a DWH ellenőrző hibakódjai (pl. 22, 54) | ha a DWH ilyet ad vissza, a régi kliens állapotfrissítése FK-hibával elszáll, a küldés hibás állapota nem rögzül. **Igazolt, de ritka:** az `ERRORS` táblában egyetlen előfordulás van (2020-06-04 11:48). | BR-50a2 |
| R-18 | Sikeres küldés után a következő futás `tol = utolsó ig + 1`, `ig = tegnap` időszakkal akkor is csomagot készít, ha `tol > ig` (pl. ugyanazon a napon második futás) | a DWH „Időszaktól nem lehet később, mint időszak ig” faulttal elutasítja, 60-as rekord keletkezik. **Igazolt:** `KuldesLog` 4749 (2020-06-04) | BR-10 (`tol > ig` esetén nincs teendő) |
| R-19 | Feltöltés közben megszakadt küldés örökre 2-es állapotban marad, és a régi kliens figyelmen kívül hagyja (a `GetLastKuldesLogByAdatkor` csak `UzenetAzonosito`-val rendelkező rekordot néz) | a lánc tovább halad, a rekord félrevezető. **Igazolt:** `KuldesLog` 4748 (2020-06-04 óta 2-es) | BR-55 |
| R-20 | Az értesítő e-mail küldése a csomagkészítés része: ha az SMTP relay nem érhető el, a `SendEmail` kivétele megszakítja a küldést | egy mellékes szolgáltatás kiesése leállítja az adatküldést. **Igazolt:** 2026-12-14-től a szállás adatkör emiatt nem küld (`ERRORS` 16521, 16523, 16526, 16529, 16533) | NFR-23: az értesítés hibája csak naplózódik, a küldést nem befolyásolja |
| R-21 | Feltöltési timeout vagy kapcsolatbontás után a kliens a küldést sikertelennek (60) jelöli, pedig a DWH megkaphatta | a lánc a kliens és a DWH között elcsúszik, a következő csomag átfedő lesz (203), és kézzel kell rendbe tenni. **Igazolt:** `KuldesLog` 10144 (2026-12-12): öt timeout/kapcsolatbontás után 60, a DWH 203-as üzenete szerint viszont ez az utolsó sikeres intervallum; a következő csomagot (10145) a DWH 203-mal és 210-zel elutasította. **Kézi javítás 2026-12-18-án:** 10144 → 50 (`UzenetAzonosito = KEZI-10144-DWH203`), 10145 → 60; mentés: `KuldesLog_Mentes_20261218`, napló: `ERRORS` 16535. A gateway 2026-12-18 04:00-kor még kapcsolatbontással válaszolt (`ERRORS` 16534) | 903-as „bizonytalan” állapot és automatikus egyeztetés (FR-08, BR-57, BR-58) |
| R-17 | Hibanaplózás küldés-azonosító nélkül: az `ERRORS` sorok egy részében `KuldesLogId = 0` (pl. az R-16 esete) | a hiba nem köthető a küldéshez, a felületen nem jelenne meg a küldés részleteinél | BR-64: minden hiba a `KuldesLog`-hoz kötve rögzül; ha még nincs küldés, `NULL` (soha nem 0), és a feladat eredményében (`KuldesFeladat.EredmenyUzenet`) is megjelenik |
| R-13 | uzlet/`uzem` `egyeb_uzem_azon` mező deperszonalizálás nélkül megy | a fieldMapping v1.3 szerint deperszonalizálandó adat tisztán kerül a DWH-ba | nem változik (kompatibilitás: a DWH-ban a mező értéke nem változhat váratlanul); átállás csak egyeztetett döntéssel: BR-04a, NY-07 |
| R-22 | uzlet/`bevasarlokp` fieldMapping: `kozter_nev\|v`, `cim_kieg\|v` (elírás, a v1.3 szerint `egyeb`); élesben is így van | a két mező deperszonalizálása bizonytalan (a Deperson a `v` eljárásra hibát ad vagy változatlanul átengedi) | javítva `egyeb`-re (BR-04). Ha a Deperson ezzel hibát ad vagy a DWH-ban gondot okoz, visszaállítható a régi értékre. |
| R-23 | Az `uzlet` állományból hiányzik az `ntak_azon` oszlop (54 oszlop a v3.1 55-öse helyett); a `szhely` állományban az `ntak_azon` üresen megy, pedig a DB-ben van | hiányos adat a DWH-ban; az `uzlet` oszlopszáma eltér a spectől | 55 oszlop, az `ntak_azon` a DB-ből (6.1) |
| R-24 | Nem létező oszlopra hivatkozik (`Bevasarlokp.hrsz`, `Kulonengedely.aktiv`), a `Forg.Ev` (`int`) mezőt dátumként olvassa | ha a táblában van módosult sor, a csomagkészítés kivétellel leáll, az adatkör aznap nem megy el | `bevasarlokp.hrsz` üresen, a fieldMappingben marad (BR-04); `kulonengedely.aktiv` = `1`; `forg.ev` évszám `yyyy` alakban (BR-08) |
| R-14 | Nincs mezőtisztítás (`\|`, sortörés) és rendezés | egy `\|`-t vagy sortörést tartalmazó szöveg elcsúsztatja az oszlopokat (20-as hiba); rendezési elvárás nem teljesül | BR-07a, BR-08a, FR-07 |
| R-15 | `KuldesSorszama` csak sikeres küldés megismétlésekor nő | ha egy elutasított csomag után ugyanarra az időszakra megy új csomag, a DWH „A csomag már létezik.” hibával elutasítja | BR-14 |

---

## 19. Nyitott kérdések

| ID | Kérdés | Kitől | Hatás |
|---|---|---|---|
| ~~NY-01~~ | **Lezárva:** kizárólag UTF-8 (általános spec 3.1.4). | – | BR-09b |
| NY-02 | *Részben lezárva* a hibakód-katalógus v4.1-gyel és a `FolyamatStatusz` tábla tartalmával. Nyitott: visszaad-e a DWH 6-os státuszt (vagy csak a régi kliens képezi), és milyen pontosan a `GetDocumentStatus` válaszszövegének formátuma; adhat-e vissza a katalógus 10–61 kódjai közül bármit. | DWH support | 6.9 |
| NY-03 | A DWH hibanapló formátuma: melyik oszlop a kód? | DWH support | BR-63 |
| NY-04 | Ismételt küldésnél melyik checksumra kell láncolni? | DWH support | BR-41 |
| NY-05 | *Részben lezárva:* azonos csomagnévre a DWH „A csomag már létezik.” faulttal válaszol (BR-60b). Nyitott: timeout utáni újrapróbáláskor ez biztosan azt jelenti-e, hogy az első kísérlet beérkezett és feldolgozásra kerül? | DWH support | BR-61, BR-60b |
| NY-06 | Deperson: futó verzió; a reperszonalizációs DB és a salt helye; a költöztetés módja úgy, hogy az álnevek ne változzanak. (A fontosságát az általános spec 3.2.2 megerősíti.) | üzemeltetés, ASP Keret | 13.3, BR-56d, kiemelt kockázat |
| NY-07 | *Részben lezárva* a fieldMapping v1.3-mal (az eljárásnevek rendben vannak). Az új kliens a régi leképezést küldi (BR-04, 2026-12-22). Nyitott: kell-e és mikor kell az `egyeb_uzem_azon` deperszonalizálására átállni; kell-e a korábban tisztán küldött értékeket a DWH-ban kezelni? Az M1-et nem blokkolja. | DWH support, adatvédelem | BR-04a, R-13 |
| NY-08 | R-01 pótlása: elfogadja-e a DWH a hat tábla teljes újraküldését delta csomagban? Milyen formában? | DWH support | FR-18 |
| NY-09 | Átmeneti teszt host (Windows Server 2012 R2): van-e ESU a gépen? Hol fut a teszt webalkalmazás és a Deperson, amíg a végleges (Linux Docker) teszt host el nem készül? | üzemeltetés | 4, 13.2 |
| NY-10 | Éles Linux host, image registry (privát?), SQL login, hálózati szabályok. Jelölt: az eszkozg által is használt LINVDOCK1T (teszt) / LINVDOCK1 (éles) Ubuntu Docker hostok (self-hosted runner, Azure Container Registry), vagy egy külön igényelt szerver; a döntés a felhasználónál. | felhasználó, üzemeltetés | 13.1 |
| NY-11 | Entra ID app role-ok vagy csoportok neve és tagjai | IT / szakrendszergazda | 11.3 |
| NY-12 | SMTP relay elérhető-e a Linux hostról; feladó cím | üzemeltetés | 7.4 |
| NY-13 | A `nseip:Tenant` azonosító környezetfüggő-e? | DWH support | 7.1 |
| NY-14 | Csomagok megőrzési ideje (adatvédelmi szempontból is) | adatvédelem | 8.2 |
| ~~NY-15~~ | **Lezárva (2026-12-21):** a repó `fphgov/IparkerClientV2`, **publikus**, hogy a kollégák is hozzáférjenek. Következmény: titok semmilyen formában nem kerülhet bele (NFR-10); a CI-ben gitleaks, a GitHubon secret scanning push protection kötelező. | – | 9.2 |
| NY-16 | Kell-e ősfeltöltés (`OS`) támogatása? | szakrendszergazda / DWH | 1.4 |
| NY-17 | A v2.5 interfész-spec és a v3.1 üzleti melléklet a legfrissebb? | DWH support | 6 |
| NY-18 | A webes kliens .NET 10-re emelésének ütemezése (a .NET 9 támogatása 2026 novemberében lejárt) | fejlesztés | F5 |
| NY-19 | Honnan érhető el az aktuális WSDL a KKSzB gateway-en, és támogatja-e a `GetDocumentStatusByFilename` műveletet? | DWH support / KKSzB | 7.1, BR-55, BR-60b |
| NY-20 | Elutasított csomag után a javítás a hibás csomag pontos időszakára `_n` verzióként menjen, vagy elfogadott a kibővített pótló időszak (utolsó sikeres + 1 → tegnap)? | DWH support | BR-12, BR-14 |
| NY-21 | Lekérdezhető-e a futó Deperson verziója (pl. végponton)? Mi a jelenleg elvárt legfrissebb verzió (a konfigurációban `1.0.622.0`)? | ASP Keret / üzemeltetés | BR-54d |
| NY-22 | A hibanaplóban szereplő „figyelmeztetés” és „hiba” megkülönböztetése: a katalógus H/F oszlopa csak a `DWHFileService` sorainál kitöltött. | DWH support | BR-63 |
| ~~NY-24~~ | **Lezárva:** a KKSzB levelei a teszt gateway szervertanúsítványának és CA-láncának cseréjéről szólnak (2025-12-10, 2026-12-21); ügyféltanúsítvány nem kell. A 2026-12-11 utáni éles kapcsolatbontásokat ezek nem okozhatták (a régi kliens nem ellenőriz tanúsítványt, és a levelek a teszt gateway-ről szólnak). Az ok nem tisztázott: a NISZ hálózati zavarról szóló értesítése 2026-11-09-i, egy hónappal korábbi. Lásd BR-65. | – | 7.1 |
| NY-25 | Kik a regisztrált RFNY-kapcsolattartók a teszt és az éles KKSzB-nél? A tanúsítványcsere-értesítéseknek az üzemeltetéshez is el kell jutniuk. Érkezett-e hasonló levél az éles (`*.kkszb.gov.hu`) tanúsítványról? | üzemeltetés | BR-65, 14.3 |
| NY-23 | A 9-es `AdatkorId` az **ADO szakrendszer `bevallas` adatköre** (`AdatkorTipus`: `9 bevallas ado`). 2020-ban sikeres küldése volt (`KuldesLog` 4752). A régi kliens jelenlegi kódja és WSDL-je nem tudja küldeni (az `adatkor` enumban nincs `BEVALLAS`), az adatbázisban viszont vannak hozzá táblák (`TermofoldBevallas`, `TermofoldAnalitika`, `TermofoldFekfes`, `EpitmenyBevallas*`, `Dokinfo`), és a fieldMapping v1.3 tartalmaz `ado/bevallas` leképezéseket (pl. `termfoldanalitika`, `epitmenybevallasbeteta`). A `KuldesLog` szerint 1375 küldés (1340 sikeres) történt, az utolsó időszak vége **2023-09-03**; azóta nincs küldés. Kérdések: szándékosan állt-e le (pl. a DWH már nem várja, vagy más küldi); mi küldte (a jelenlegi repó történetében nincs nyoma); kötelező-e még; ha igen, az új kliens hatókörébe kerül-e? | fejlesztés / szakrendszergazda / DWH support | 1.4, 6.1 |
| ~~NY-26~~ | **Lezárva (0.21):** a válaszforma a 7.2 szerint, szintetikus mintával igazolva (2027-01-01). | üzemeltetés | 7.2, BR-53d |

---

## 20. Döntések

| ID | Döntés | Indoklás |
|---|---|---|
| D-01 | A régi kliens helyett **újraírás, új repóban** | A frissítés szinte minden réteget érintene (WCF, App.config, ClickOnce, statikus segédosztályok); a szakmai rész kicsi; a régi közben változatlanul fut. |
| D-02 | .NET 10 LTS | aktuális LTS, Linux és Windows támogatás |
| D-03 | Worker + saját `KuldesFeladat` tábla (nem Hangfire); a UI csak DB-n keresztül vezérel | egyszerű, auditálható; a UI nem ismer titkot |
| D-04 | Admin UI a meglévő Blazor appban, külön jogosultsággal | meglévő auth, UI-keret és DB-hozzáférés |
| D-05 | Környezetenként külön telepítés, átkapcsolás nincs | megszünteti a „kódból élesre állítás” kockázatát |
| D-06 | Meglévő `KuldesLog`/`ERRORS` táblák és státuszkódok megtartása, csak bővítés | lánc folytatása, visszaállíthatóság |
| D-07 | Delta szűrés félig nyitott intervallummal | R-01 |
| D-08 | SOAP: generált `System.ServiceModel` kliens, tartalék: kézi `HttpClient` | 3 művelet; az MTOM-ot igazolni kell |
| D-09 | Dapper + SqlClient, nem EF (2026-12-21-én újra mérlegelve, megerősítve) | a fő munka leíróvezérelt szöveges export, változáskövetés nélkül; EF-fel a 19 forrástáblához entitás kellene, ami a webapp EF-modelljét duplázná vagy ahhoz kötne; az applock, az atomikus feladatfelvétel és a régi táblák amúgy is nyers SQL-t igényelnek. A migráció DbUp, mert a DB-n a webapp EF-contextje is osztozik |
| D-10 | Deklaratív, C#-ban leírt adatkör-leírók, xlsx-alapú megfelelőségi teszttel | típusbiztos, tesztelhető, spec-változás egy helyen |
| D-11 | Csomagok tárolása DB-ben (`KuldesCsomag`) | a webalkalmazás fájlmegosztás nélkül le tudja tölteni |
| D-12 | Ütemezés a workerben (Cronos), nem cron vagy Task Scheduler | platformfüggetlen, a UI-ban látható |
| D-13 | Séma-tulajdon a DWH repóban (DbUp) | egy gazdája van a küldési tábláknak |
| D-14 | A 60 marad helyi „Sikertelen feltöltés”; új helyi kódok 901, 902, 903, 999 | kompatibilis a meglévő adatokkal és a régi klienssel; a DWH 60-as kódja IPARKER-nél nem fordul elő; a 901–999 kódok nem ütköznek a DWH kódjaival |
| D-15 | Az adatkör-leírók a spec „vezérlőtábla” ajánlásának (általános spec 3. fejezet) kódbeli megfelelői | a spec paraméterezhető, vezérlőtábla-alapú leválogatást ajánl; a C# leíró ugyanezt adja típusbiztosan és tesztelhetően |
| D-16 | A domain-azonosítók magyarul, ékezet nélkül (`KuldesLog`, `IdoszakEleje`, `PotloKuldes`); a technikai keret angol | a DB-táblák és a DWH-spec magyar fogalmakat használ, így nincs fordítási réteg; a fogalmak jelentése a 2. fejezetben |
| D-17 | A küldés és a státuszlekérdezés külön ütemezett feladat: hajnali küldés (05:00 előtt), napi egy esti státuszlekérdezés, polling nélkül (2026-12-22, a régi kliens működése szerint) | a DWH feldolgozási ideje kiszámíthatatlan; a szoros követés felesleges hálózati terhelés, a napi ellenőrzés elég; ha a küldés este sem sikeres, a hibát a feladó oldalon kell javítani, és ez a következő napi küldéssel megtörténik |

---

## Mellékletek

- **A. Hivatkozott dokumentumok:** `H:\MUNKA\IPARKER\FRISS\`:
  - `asp2_0_dwh_interfesz_specifikacio_altalanos_v2.6.docx`
  - `asp2-0_dwh_interfesz_specifikacio_iparker_v2.5.docx`
  - `asp2-0_dwh_uzleti_specifikacio_iparker_601_melleklet_v3.1.xlsx`
  - `ASP2_DWH_Hibakodok_es_uzenetek_v4.1.xlsx`
  - `dwh_deperszon_muszaki_dokumentacio_fieldmappig_v1.3.xlsx`
  - `ASP2_0_DWH_SmokeService_hasznalata_v1.2.docx`
  - `wsdl_tartalom_elerhetosege.pdf`
  - mintacsomag (2018, ISO-8859 kódolású, valós személyes adatokkal: repóba nem tehető)
  - Deperson csomagok (`Deperszon/Linux_0.zip`, `Deperszon/windows_0.zip`)
  - nem releváns: `asp2-0_dwh_uzleti_specifikacio_gazd_2-1_melleklet_v3_9.xlsx` (GAZD szakrendszer)
- **B. Régi kód:**
  - `IparkerClient` repó (`github.com/fphgov/IparkerClient`). Kulcsfájlok: `BasePackage.cs`, `Package.cs`, `UzletPackage.cs`, `Document.cs`, `DWHService.cs`, `ClientMessageInspector.cs`, `Services/PackageDeliveryService.cs`, `Utility.cs`, `App.config`.
  - Webes kliens: `IPARKER` repó (`github.com/fphgov/IPARKER`). EF modell: `IPARKER.Persistence/iparkerKKSzBProdContext.cs`.
- **C. R-01 hatásfelmérő lekérdezés:**

```sql
SELECT 'Tulajdonos' AS tabla, COUNT(*) AS db FROM Tulajdonos x
 WHERE CAST(x.UtolsoModDatuma AS time) <> '00:00'
   AND EXISTS (SELECT 1 FROM KuldesLog k
                WHERE k.AdatkorId = 6 AND k.FolyamatStatuszId IN (6, 50)
                  AND k.IdoszakVege = CAST(x.UtolsoModDatuma AS date))
-- UNION ALL ugyanígy: Szakhathoz, Kulonengedely, Szutrend, Bevasarlokp, UzletKertevForm
```

- **D. Láncfolytonossági vizsgálat** (a sikeres küldések közötti hézagok és átfedések; az FR-30 hézagjelzésének alapja is):

```sql
WITH s AS (
    SELECT AdatkorId, Id, IdoszakEleje, IdoszakVege, KuldesSorszama, FolyamatStatuszId,
           LAG(IdoszakVege) OVER (PARTITION BY AdatkorId ORDER BY IdoszakEleje, KuldesSorszama, Id) AS ElozoIg
    FROM KuldesLog
    WHERE FolyamatStatuszId IN (6, 50)
)
SELECT AdatkorId, Id, IdoszakEleje, IdoszakVege, KuldesSorszama, ElozoIg,
       CASE WHEN IdoszakEleje > DATEADD(day, 1, ElozoIg) THEN 'HÉZAG'
            WHEN KuldesSorszama > 0 THEN 'ismételt küldés'
            ELSE 'ÁTFEDÉS' END AS Eltérés
FROM s
WHERE ElozoIg IS NOT NULL AND IdoszakEleje <> DATEADD(day, 1, ElozoIg)
ORDER BY AdatkorId, IdoszakEleje;

-- Beragadt (folyamatban maradt) küldések
SELECT Id, AdatkorId, IdoszakEleje, IdoszakVege, FolyamatStatuszId, FeladasIdopontja
FROM KuldesLog
WHERE FolyamatStatuszId IN (0, 1, 2, 3, 4, 5) AND KuldesIdopontja < DATEADD(day, -2, SYSDATETIME())
ORDER BY Id;
```
