# Jegyzetek – felhasználói kézikönyv

A végleges `docs/felhasznaloi-kezikonyv.md` alapja (szakrendszergazdának és üzemeltetőnek). Szabályok: [`README.md`](README.md).

## 1. Bevezetés: mit csinál a rendszer
- Forrás: SPEC 1, 2 (fogalmak). (még nincs megvalósítási jegyzet)

## 2. Szerepkörök és jogosultságok
- Forrás: SPEC 3, 11.3. (még nincs megvalósítási jegyzet; T-6.2)

## 3. A küldés menete és az állapotok
- Forrás: SPEC 6.4–6.9 (időszak, üres csomag, állapotok, automatikus egyeztetés). Az állapotok érthető, felhasználói nyelvű leírása ide kerül.
- (T-0.13) A feltöltés után a küldés napközben „folyamatban” marad: a DWH-státuszt a rendszer csak este egyszer kérdezi le (SPEC D-17). Ha sürgős, a „Státusz lekérdezése” művelettel kézzel is lekérdezhető (FR-10).
- **Ütemezett feladatok** (T-3.4): a napi küldést (01:30) és az esti státuszlekérdezést (20:00) a rendszer magától veszi fel a feladatok közé („Ütemezett” forrással), naponta egyszer. Ha a rendszer az időpontban nem futott, ugyanazon a napon az indulásakor pótolja. Ha egy ütemezett feladatot visszavonnak, aznap nem jön újra; a küldés kézzel (Pótló küldés) indítható.
- **Megszakadt küldés (901)** (T-3.3, BR-55): ha a worker leállt egy küldés közben, újraindításkor a küldés „Megszakadt” állapotot kap. Ha a feltöltés még nem kezdődött el, a következő küldés magától pótolja. Ha a feltöltés közben szakadt meg, nem tudható, megkapta-e a DWH a csomagot: a lánc a döntésig áll, a teendő a Lezárás vagy a Lánc igazítása (SPEC 14.4).
- **Egy küldés lépései** (T-3.6): a rendszer kiszámolja az időszakot (az utolsó sikeres küldés utáni naptól tegnapig), leválogatja a változásokat, a személyes adatokat deperszonalizálja, elkészíti és ellenőrzi az állományokat, becsomagolja és feltölti. Ha nincs változás, „üres” csomag megy (ez rendben van). Ha a csomag a DWH szabályait sértené, el sem megy: a küldés „Sikertelen feltöltés” (60) lesz, az üzenet megnevezi a DWH-hibakódot. Ha a feltöltés után nem jött válasz, az állapot „Bizonytalan” (903), ilyenkor a rendszer később egyezteti a DWH-val. Ha a DWH a csomag adatait (metaadatait) utasítja el, pl. „Hibás fájl név”, a küldés „Sikertelen feltöltés” (60) lesz, és az üzenet a DWH szövegét tartalmazza. (T-3.10, BR-60b) Ha egy válasz nélküli kísérlet után a DWH azt feleli, hogy „A csomag már létezik.”, a csomag valószínűleg megérkezett, de az állapota nem kérdezhető le. A küldés „Megszakadt” (901) lesz, és admin döntés kell: a DWH supporttól kell megkérdezni, beérkezett-e. Ha igen, a küldést egyeztetni kell, ha nem, le kell zárni. A napi feladat mindkét adatkört külön kezeli: az egyik hibája a másikat nem akadályozza, de a feladat ilyenkor „Hibás”.
- **Az esti státuszlekérdezés** (T-3.8, FR-03, FR-04): este (20:00) a rendszer minden feltöltött, még feldolgozásra váró küldésnél megkérdezi a DWH-t. „Sikeres” (50) vagy „figyelmeztetéssel sikeres” (6): a küldés rendben van. DWH-hibakód (pl. 210): a rendszer letölti és eltárolja a DWH hibanaplóját, a hibás időszakot pedig a következő napi küldés magától újra elküldi. Ha a DWH még dolgozik (0), a küldés folyamatban marad, és erről értesítés megy (FR-46; az e-mail a T-3.15-tel). Ha nincs függő küldés, az esti feladat „Kész” („nincs teendő”).
- **Reggel, küldés előtt** (T-3.8, BR-51): ha az előző küldés még folyamatban van, a napi küldés előbb egyszer lekérdezi a státuszát. Ha a küldés ezzel lezárult, a napi küldés rendben elindul; ha nem, az adatkör aznap kimarad, és az esti lekérdezés újra ránéz.
- **Automatikus egyeztetés** (T-3.9, FR-08): ha a DWH egy küldést „hibás időintervallum” (203) hibával utasít el, és megadja, szerinte melyik az utolsó sikeres időszak, a rendszer összeveti a saját nyilvántartásával. Ha egy korábban sikertelennek jelölt küldés pontosan ezt az időszakot fedte, az „Sikeres (DWH által igazolt)” lesz, az elutasított küldés „Elvetve”, és a következő napi küldés onnan folytatja a láncot. Naponta adatkörönként legfeljebb két ilyen javítás fut. Ha a helyzet nem egyértelmű, a rendszer nem javít, hanem jelez: ilyenkor lánc-igazítás kell (5. fejezet).

## 4. Az Adatküldés felület
- Forrás: SPEC 11.2. Oldalanként: mit mutat, milyen műveletek érhetők el, képernyőképek. (T-6.3 – T-6.7)

## 5. Kézi műveletek
- Forrás: SPEC 5.2 (FR-10 – FR-18, FR-21). Műveletenként: mikor kell, ki indíthatja, mi történik, mire figyelni. (T-3.11, T-3.11a, T-6.5, T-6.5a)
- (T-0.13) **Lánc igazítása** (FR-21, BR-59d; csak admin): ha a kliens és a DWH szerint eltér az utolsó sikeres időszak. Lépései: a DWH szerinti időszak és forrása megadása, előnézet, ellenőrzés, végrehajtás indoklással. A kézi SQL-javítást és a mentőtáblát váltja ki (SPEC G3).
- (T-1.14) **Mikor nem indítható egy művelet** (FR-19, SPEC 0.11): a felület csak az érvényes műveleteket mutatja aktívként, az inaktív mellett ott az ok. A leggyakoribb okok: az adatkörnek futó vagy feldolgozásra váró küldése van (előbb a státuszt kell lekérdezni); bizonytalan kimenetelű vagy feltöltés közben megszakadt küldés vár egyeztetésre vagy admin döntésre (Lezárás, Lánc igazítása); a lánc naprakész (pótló küldés nem kell); még nincs sikeres küldés. A worker a végrehajtás előtt újra ellenőriz: ha közben megváltozott a helyzet, a feladat hibával zárul, az ok az eredményben látható. A teljes tábla küldése egyelőre nem érhető el (NY-08). Várakozó feladatot az indítója vagy egy admin visszavonhat (FR-17).
- (T-3.5) **A kért művelet útja**: a kérés `Várakozik` állapotba kerül, a worker legfeljebb kb. 20 másodpercen belül felveszi (`Fut`), és a kérés sorrendjében, egyszerre egyet hajt végre. A vége `Kész` vagy `Hibás`, az eredmény szövegével; hibánál a szöveg az okot is megnevezi (pl. közben megváltozott a helyzet, a worker leállt). Amíg egy másik küldési művelet fut, a többi vár.
- (T-3.11) **Státusz lekérdezése** (FR-10; szakrendszergazda, admin): egy kiválasztott, feldolgozásra váró küldés, vagy az összes ilyen küldés DWH-státusza azonnal, az esti lekérdezés megvárása nélkül. Ugyanúgy jár el, mint az esti lekérdezés (hibánál a DWH hibanaplóját is letölti), de a „még mindig folyamatban” értesítés nem megy ki. Ha a küldés közben lezárult, a feladat „Hibás”, „nem függő” üzenettel: ilyenkor nincs teendő.
- (T-3.11) **Megszakadt küldés lezárása** (FR-15; csak admin, indoklással): egy „Megszakadt” (901) küldés „Kézzel elvetve” (902) lesz, és a lánc továbbléphet; a következő küldés ugyanazt az időszakot új sorszámmal küldi. Akkor kell, ha a DWH supporttól kiderült, hogy a csomag nem érkezett be. Ha a csomag beérkezett és sikeres, nem lezárás, hanem lánc igazítása kell. Az indoklás a küldés eseménynaplójában megmarad.
- (T-3.11) **Kapcsolatteszt** (FR-16; csak admin): ellenőrzi, hogy a rendszer eléri-e az adatbázist, a Depersont és a DWH-t (a DWH-nál egy státuszlekérdezéssel, amely semmit nem módosít). Az eredmény lépésenként a Rendszer oldalon látszik, időtartammal és okkal; a feladat „Kész”, ha mindhárom rendben van.

## 6. Értesítések
- Forrás: SPEC 5.4. (T-3.15)

## 7. Hibaelhárítás felhasználói szemmel
- Forrás: SPEC 14.4, BR-64a. Tipikus helyzetek és teendők.
- (T-0.13) Alapelv (SPEC G3): ami kódmódosítás nélkül javítható (kimaradt vagy elcsúszott időszak, beragadt állapot, forrásadat-hiba), az a felületről javítható; elcsúszott láncnál „Lánc igazítása”, utána „Pótló küldés” vagy a következő napi küldés.
- (T-1.15) Újrakezdési pont DWH-hibakód szerint (SPEC BR-64a, pontosítás 0.12): **tömörítés** – SOAP fault (metaadat), 13, 22, 34; **kiöntés** (állományok újra előállítása) – 20, 28, 31, 32, 33, 51, 54, 61; **napló előállítása** – 16, 17, 18, 19, 41; **leválogatás** (forrásadat) – 29, 52, 53, 58, 59, 60, 200–206, 210; nincs feladó oldali pont (DWH-oldali technikai hiba, DWH support) – 10, 11, 12, 14, 21, 23–27, 30, 35, 40. A worker minden esetben a leválogatástól építi újra a csomagot; a pont azt mutatja, hol kell a hiba okát keresni (forrásadat → webes kliens, utána „Pótló küldés”).
- (T-3.8, BR-60c) **„A DWH-nál nincs hibanapló”**: a DWH hibát jelzett (jellemzően 210), de hibanaplót nem ad hozzá. A küldés hibás marad; a hiba okát a DWH tájékoztató e-mailje tartalmazza, vagy a DWH supporttól kell megkérdezni. A javítás után a következő napi küldés újra elküldi az időszakot.

## 8. Gyakori kérdések
- (a felhasználói elfogadás tapasztalataiból, T-6.8)
