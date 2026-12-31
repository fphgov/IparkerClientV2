# Jegyzetek – telepítési és üzemeltetési leírás

A végleges `docs/telepites-uzemeltetes.md` alapja. Szabályok: [`README.md`](README.md).

## 1. Környezetek és architektúra
- Forrás: SPEC 4, 13. Az éles host még nincs eldöntve (NY-10: LINVDOCK1T/LINVDOCK1 vagy új szerver).

## 2. Előfeltételek
- **Build** (T-0.4): .NET SDK 10.0.100 vagy újabb 10.0-s feature band (`global.json`). Futtatáshoz a .NET 10 runtime (a Docker image ezt tartalmazza, T-7.1).
- **Hálózat**: a gateway csak engedélyezett forrás-IP-ről fogad (SPEC 7.1; T-0.1).

## 3. Telepítés – éles (Linux Docker)
- Forrás: SPEC 13.1. (a Dockerfile és a compose: T-7.1, T-7.3)
- **Konténer mód** (T-3.2, NFR-42): ugyanaz a build, mint a Windows-szolgáltatásé; a `mcr.microsoft.com/dotnet/runtime:10.0` képen fut nem-root felhasználóval (`app`, UID 1654), `TZ=Europe/Budapest` mellett. `docker stop` (SIGTERM) után rendben leáll, 0-s kóddal; hibás konfigurációnál 2-es kóddal (a konténer újraindítási szabálya ezt ne pörgesse végtelenül: a hiba a konfigurációban van).

## 4. Telepítés – teszt (Windows Server 2022)
- Forrás: SPEC 13.2. (a telepítő script: T-7.2)
- **Windows Service mód** (T-3.2): szolgáltatásnév `IparkerDwh`. A szolgáltatásként futó worker a program könyvtárából olvassa az `appsettings.json`-t. Kézi próba (rendszergazdai PowerShell; a konfigurációt a szolgáltatás környezeti változói vagy ACL-lel védett `appsettings.Production.json` adja, SPEC 10):
  ```powershell
  dotnet publish src/Iparker.Dwh.Worker -c Release -r win-x64 --self-contained -o C:\IparkerDwh\app
  sc.exe create IparkerDwh binPath= "C:\IparkerDwh\app\Iparker.Dwh.Worker.exe" start= demand
  sc.exe start IparkerDwh; sc.exe query IparkerDwh
  sc.exe stop IparkerDwh; sc.exe delete IparkerDwh
  ```
  A `publish -r win-x64` a fejlesztői munkakönyvtár `packages.lock.json` fájljait módosítja (RID-szakasz); utána `dotnet restore --force-evaluate`, különben a CI `--locked-mode` restore-ja elbukik (rendszerterv 10.).
  Hibás konfigurációnál a szolgáltatás nem indul el: az `sc.exe query` `STOPPED` állapotot és `WIN32_EXIT_CODE 1067`-et mutat (a worker 2-es kilépési kódja), az ok az Eseménynaplóban olvasható (Application, forrás: `Iparker.Dwh.Worker`, EventId 1001, szekciónként egy bejegyzés a hibás kulcsokkal). Sikertelen indulási ellenőrzésnél (T-3.3: CA-könyvtár, adatbázis, sémaverzió) ugyanígy 1067, a worker kilépési kódja 3, az Eseménynaplóban EventId 1002 az ellenőrzés nevével és az okkal. A `sc.exe create` rendszergazdai konzolt igényel (különben „OpenSCManager FAILED 5”).

## 5. CI/CD
- Forrás: TASKS T-0.5, T-7.3a.
- **CI** (T-0.5): `.github/workflows/ci.yml`, PR-en és push-on a `master`-re, kézzel is indítható; jogosultság `contents: read`. Két job:
  - `build-test` (`ubuntu-latest`, Docker a Testcontainershez): `dotnet restore --locked-mode`, `dotnet build -c Release`, `dotnet format --verify-no-changes`, `dotnet test` lefedettséggel; lefedettségi összesítő a futás summary-jában, a `test-results` artifact (TRX, Cobertura, HTML) 14 napig; NFR-41 kapu.
  - `gitleaks`: a teljes git-előzmény titokkeresése a `zricethezav/gitleaks` image-dzsel (verzió és digest rögzítve), `--redact` kapcsolóval. A `gitleaks-action` szervezeti repóban licencet kérne, ezért nem azt használjuk.
- **Rögzített actionök** (T-0.5): minden `uses:` commit-SHA-ra mutat (mellette kommentben a verzió); kézzel ne írjuk át taggé.
- **Dependabot** (T-0.5): `.github/dependabot.yml` – NuGet (CPM, lock fájlokkal), .NET SDK (`global.json`), GitHub Actions; hétfőnként 06:00, csoportosítva. A PR-eket a CI ellenőrzi, merge kézzel.
- **Ágvédelem** (T-0.5, 👤, beállítva 2026-12-22): `master-vedelem` branch ruleset a default ágra (Settings → Rules → Rulesets). Tiltja a törlést és a force pusht; csak PR-ral lehet merge-elni (0 kötelező jóváhagyás); kötelező a `build-test` és a `gitleaks`, és az ágnak naprakésznek kell lennie a `master`-hez képest. Megkerülni csak a Repository admin szerepkör tudja (vészhelyzetre).

## 6. Konfiguráció és titkok
- Forrás: SPEC 10.
- **A repó publikus** (T-0.3): titok kizárólag a szerveren (`env_file`, Docker secret, szolgáltatás környezeti változója) vagy GitHub Environment secretben lehet. A repón be van kapcsolva a secret scanning, a non-provider patterns és a push protection. Ha titok mégis bekerül a gitbe, a commit törlése nem elég: a titkot azonnal cserélni kell.
- **Források és titkok** (T-3.2): `appsettings.json` (a program könyvtárában, csak nem titkos alapértékek) → `appsettings.{Environment}.json` (`DOTNET_ENVIRONMENT`, élesben `Production`) → környezeti változók (a `:` helyett `__`, pl. `Dwh__Token`, `ConnectionStrings__Iparker`). Kötelező, alapérték nélkül: `ConnectionStrings:Iparker`, `Dwh:Kornyezet` (`TESZT`/`ELES`), `Dwh:Endpoint` (https; a környezethez tartozó host, lásd lent), `Dwh:Token` (JWT), `Dwh:TenantId` (GUID), `Dwh:Tls:CaKonyvtar`, `Deperson:BaseUrl`, `Ertesites:Smtp:Host`, `Ertesites:Smtp:Felado`. Fejlesztéskor a titkok `dotnet user-secrets`-ben (`--project src/Iparker.Dwh.Worker`).
- **Induláskori konfigurációs hiba** (T-3.2): a worker nem indul, kilépési kód 2, és szekciónként egy `crit` napló (1001): „A worker nem indul: hibás konfiguráció (<Options>): <kulcs>: <szabály> …”. Az üzenet értéket nem tartalmaz; a megnevezett kulcsot kell javítani.
- **Környezet és endpoint** (T-3.3, NFR-05): `ELES` mellett csak `https://gw.kkszb.gov.hu/...`, `TESZT` mellett csak `https://gw.int-kkszb.gov.hu/...` lehet az endpoint; eltérésnél a worker nem indul (1001, kód 2: „Dwh:Kornyezet és Dwh:Endpoint eltér”). Kivétel csak fejlesztői gépen (`DOTNET_ENVIRONMENT=Development`): `TESZT` mellett loopback cím (WireMock-os fake). Szerveren a `Development` környezet tilos.
- **Token** (T-3.3, FR-43): a `Dwh:Token` JWT kell legyen, a lejáratát (`exp`) a worker induláskor kiolvassa. Lejárt tokennél a worker elindul, de `Error` naplót ír (1003); a `Ertesites:TokenFigyelmeztetesNap` legnagyobb értékén (alap 30 nap) belül `Warning` (1004). Nem JWT alakú token: nem indul (1001).
- **Időzóna** (T-1.9): a worker minden üzleti dátumot a `Utemezes:Idozona` (alapértelmezés `Europe/Budapest`) szerint számol, a gép időzónájától függetlenül. Windows Server 2012 R2-n nincs ICU, ott az IANA-azonosító (`Europe/Budapest`) feloldása nem biztos; a Worker zóna-betöltésének (T-3.x) erre tartalék kell (`Central Europe Standard Time`), és a telepítéskor ellenőrizni kell (T-7.2). Ugyanez a zóna adja a DB-időbélyegeket is (helyi idő, SPEC 8, 0.14): rossz zónánál a `KuldesIdopontja`, az `ERRORDATE` és az eseménynapló ideje is elcsúszik.
- **Deperson** (T-2.3): `Deperson:BaseUrl` (abszolút http(s) cím, pl. `http://deperson:5001`) és `Deperson:IdokorlatMp` (alap 120). Egy állomány deperszonalizálása ennyi ideig várhat; ha a nagy (pl. teljes táblás) állományoknál kevés, növelni kell. Időtúllépés és elérhetetlenség átmeneti hiba (BR-60 szerinti újrapróbálás), az `ErrorCode`, az eltérő fejléc vagy sorszám nem átmeneti: a küldés hibás, csomag nem készül (BR-53d).
- **Gateway CA-könyvtár** (T-2.7, BR-65b, BR-65c): `Dwh:Tls:CaKonyvtar` (Docker: kötetként csatolt könyvtár; Windows: a telepítési könyvtár alatt). A KKSzB által kiadott gyökér- és köztes tanúsítványok változatlanul bemásolhatók: `.crt`, `.cer`, `.pem`, PEM vagy DER. Legalább egy gyökér kell; a régi és az új lánc egyszerre is lehet benne. A többi fájl (pl. `.txt`) kimarad. Csere után a workert újra kell indítani. Visszavonás-ellenőrzés (CRL/OCSP) nincs, a szervernek nem kell kifelé elérnie a CA-k végpontjait.
- **Értesítések** (T-2.11, SPEC 7.4): `Ertesites:Smtp:Host`, `Ertesites:Smtp:Port` (alap 25), `Ertesites:Smtp:Felado`; `Ertesites:Cimzettek:Uzemelteto` és `Ertesites:Cimzettek:Szakrendszergazda` `;`-vel elválasztott címlista (lehet üres; hibás cím esetén a worker nem indul). Belső relay, hitelesítés és TLS nélkül; egy küldés legfeljebb 15 mp. A relay elérhetősége a Linux hostról: NY-12.

## 7. Adatbázis-migráció
- Forrás: SPEC 8.3, 13.1.
- **A migráció** (T-3.1, D-13): a küldési táblák scriptjei (`db/migrations`) a worker programjába vannak beágyazva. Élesben a worker **nem migrál magától**: kiadás előtt kézzel kell futtatni (a worker `migrate` parancsa, T-3.13), induláskor a worker csak ellenőrzi, hogy minden script lefutott-e (T-3.3): ha nem, nem indul (1002 „Sémaverzió”, kilépési kód 3), és a naplóban szerepel a várt verzió és a hiányzó scriptek listája. Ugyanez a hiba, ha az adatbázis induláskor nem érhető el (az ok a beágyazott kivételben).
- A lefutott scripteket a `dbo.DwhMigracioNaplo` tábla tartja nyilván (`ScriptName`, `Applied`); a várt verzió az utolsó script neve. Ellenőrzés: `SELECT ScriptName, Applied FROM dbo.DwhMigracioNaplo ORDER BY ScriptName;`
- A scriptek újrafuttathatók, és a meglévő táblák szerkezetét nem módosítják (D-06): a `KuldesLog`, `ERRORS` és `AdatkorTipus` változatlan, a `FolyamatStatusz` csak új sorokat kap (a régi kliens ezeket is értelmezi). Új táblák: `KuldesFeladat`, `KuldesLogEsemeny`, `KuldesCsomag`, `DwhHibanaplo`, `DwhHibakod`, `WorkerAllapot`.
- A migrációhoz a felhasználónak `CREATE TABLE`, `ALTER` (FK, index) és `INSERT` jog kell az IPARKER adatbázisban; a worker napi működéséhez ez nem kell (→ T-7.2, jogosultságok).
- Visszaállás a régi kliensre (SPEC 16): a migrált séma mellett a régi kliens változatlanul fut; az új táblákat nem kell törölni.

## 8. Napi működés, megfigyelés
- Forrás: SPEC 14.1, 14.2.
- **Napi ritmus** (T-0.13, SPEC D-17): küldés 01:30-kor (`Utemezes:NapiKuldes`; a DWH 05:00 előtt várja), státuszlekérdezés egyszer, 20:00-kor (`Utemezes:StatuszLekerdezes`, `0 20 * * *`). Reggel azt kell ellenőrizni, hogy a küldés megtörtént-e (riasztás: FR-42, 05:00), este az esti lekérdezés eredményét (FR-46, ha a küldés még folyamatban van). Napközben a státusz nem változik a felületen, csak kézi lekérdezésre (FR-10).
- **Ütemezés** (T-3.4, SPEC 9.4/1, 0.19): a `Utemezes:NapiKuldes` és a `Utemezes:StatuszLekerdezes` ötmezős cron kifejezés (perc óra nap hónap hét napja, pl. `30 1 * * *`), a `Utemezes:Idozona` szerint (nyári időszámításnál is helyi idő). Hibás kifejezésnél a worker nem indul (1001). Az esedékes időpontban a worker egy `NapiKuldes` / `StatuszLekerdezes` feladatot ír a `KuldesFeladat` táblába (`Forras = Utemezett`), naponta típusonként legfeljebb egyet; újraindítás nem duplikál. Ha a worker az időpontban nem futott (pl. 01:30-kor leállt, 03:00-kor indul), induláskor aznap pótolja (`Warning` 1104); korábbi napot nem, azt a következő küldés lefedi. Ha egy ütemezett feladatot a felületen visszavonnak, aznap nem jön újra.

## 9. Rendszeres feladatok
- Forrás: SPEC 14.3 (tokencsere, CA-csere, titokrotáció, image-frissítés).

## 10. Hibaelhárítás (runbook)
- Forrás: SPEC 14.4.
- **Deperson-hiba a bevásárlóközpont állománynál** (T-1.1, R-22): az új kliens a `kozter_nev` és `cim_kieg` mezőt `egyeb` eljárással küldi (a régi `v` helyett). Ha a Deperson emiatt hibát ad, vagy a DWH jelez, a régi érték visszaállítható: `src/Iparker.Dwh.Core/Adatkorok/UzletLeirok.cs`, `Bevasarlokp()`, a két oszlop `deperszon` paramétere (kódmódosítás és kiadás kell, a spec-teszt kivétellistájába is fel kell venni).
- **Deperson-hiba a naplóban** (T-2.3): a hibaüzenet csak az okot, az állományt, a HTTP-státuszt és az `ErrorCode` értékét tartalmazza, a válasz törzsét nem (BR-52d). A részletekhez a Deperson saját naplóját kell megnézni.
- **Nem indult el a napi küldés / az esti lekérdezés** (T-3.4): `SELECT Id, Tipus, Allapot, KeresIdopontja FROM KuldesFeladat WHERE Forras = 'Utemezett' ORDER BY Id DESC;` Ha nincs aznapi sor: a worker futott-e az időpontban (szolgáltatás állapota, 1101 a naplóban), és az ütemező nem jelzett-e adatbázis-hibát (1105, percenként újrapróbál) vagy kimaradást (1106, `Error`: a nap elmúlt). Pótló küldés kézzel indítható (`PotloKuldes`, FR-11), státusz kézzel kérhető (FR-10). Ha van sor, de `Varakozik`: a feladatfeldolgozó (T-3.5) nem vette fel.
- **Tanúsítványhiba a gateway felé** (T-2.7, BR-65e): az üzenet megnevezi az okot. „Ismeretlen gyökér: …”: a megnevezett CA (és ha kell, a köztes) hiányzik a CA-könyvtárból, le kell tölteni (`szeusz.gov.hu/szeusz/kkszb`, TANÚSÍTVÁNYOK), bemásolni, újraindítani. „Lejárt vagy még nem érvényes …”: a gateway vagy a lánc tanúsítványa, vagy a szerver órája rossz. „Névhiba …”: rossz `Dwh:Endpoint` host. Indításkori hiba („nem létezik”, „nincs gyökértanúsítvány”, „nem olvasható”): a könyvtár csatolása vagy tartalma rossz. A validáció kikapcsolása tilos.
- **A küldési zár foglalt** (T-2.10, BR-70): egyszerre egy küldés futhat; a zár az IPARKER adatbázisban `IparkerDwh` néven él (`sp_getapplock`). Ki tartja: `SELECT l.request_session_id, s.host_name, s.program_name, s.login_time FROM sys.dm_tran_locks l JOIN sys.dm_exec_sessions s ON s.session_id = l.request_session_id WHERE l.resource_type = 'APPLICATION' AND l.resource_database_id = DB_ID();` (a `resource_description` tartalmazza az erőforrásnév hash-ét). A zár a tartó munkamenettel együtt megszűnik (a worker leállítása vagy a kapcsolat bontása elengedi); kézi `KILL` csak akkor, ha a munkamenet bizonyosan beragadt, és nem fut küldés. A régi kliens nem ismeri a zárat (BR-71): az átállás alatt az ütemezéssel kell elkerülni az átfedést.
- **Nem mennek ki az értesítések** (T-2.11, NFR-23): a küldés ettől nem áll le (R-20 nem ismétlődhet). A naplóban a 2101-es esemény (`Error`) mutatja a relay hostját, portját és az okot: „kapcsolódási hiba” → a relay nem érhető el (tűzfal, cím, port; A-6, NY-12); „címzett elutasítva” → a relay nem fogadja a címet vagy a feladót; „időtúllépés” → a relay nem válaszol 15 mp-en belül. A 2102 (`Warning`): a csoporthoz nincs beállított cím.
- **A worker nem indul, 1002** (T-3.3): az üzenet megnevezi az ellenőrzést. „CA-könyvtár”: lásd a tanúsítványhibát. „Sémaverzió”, hiányzó scriptek: migrálni kell (`migrate`, 7. fejezet), majd újraindítani. „Sémaverzió”, az adatbázis nem érhető el: kapcsolati karakterlánc, hálózat, SQL-jogosultság. „Megszakadt küldések”: adatbázis- vagy zárhiba a felismerés közben, a beágyazott kivétel mutatja.
- **Megszakadt küldés induláskor** (T-3.3, BR-55): az 1-es vagy 2-es állapotban maradt küldések a worker indulásakor 901-et kapnak (eseménynapló: `[MegszakadtFelismeres]`), a félbemaradt `Fut` feladatok `Hibas`-t. 1006 (`Warning`, 1-esből): nincs teendő, a következő küldés folytatódik. **1009 (`Error`, 2-esből): admin döntés kell** – a SPEC 14.4 „Megszakadt küldés (901) 2-es állapotból” sora szerint (DWH support, majd Lezárás vagy Lánc igazítása). 1008: a küldési zárat más tartotta, a felismerés kimaradt (a zár tartója: lásd a zárnál). 1010: a küldés állapota közben megváltozott – fut-e párhuzamosan a régi kliens (BR-71)?
- **Régi, beragadt 2-es rekordok** (T-3.3, R-19): az új worker első indulásakor az összes régi 1-es és 2-es rekord (pl. a 4748) 901-et kap, és a 2-esből lett 901 a SPEC 5.2 „Blokkoló küldés” szabálya szerint blokkolja az adatkör láncot módosító feladatait. Átállás előtt a T-0.9 szerint tisztázni kell őket (Melléklet D lekérdezése).

## 11. Verziók és visszaállás
- **Verziószám** (T-0.4): git tagből (`vX.Y.Z`, MinVer); kiadáskor tag kell.
- Visszaállás: SPEC 16 (régi kliens újraengedélyezése).
