# Jegyzetek – felhasználói kézikönyv

A végleges `docs/felhasznaloi-kezikonyv.md` alapja (szakrendszergazdának és üzemeltetőnek). Szabályok: [`README.md`](README.md).

## 1. Bevezetés: mit csinál a rendszer
- Forrás: SPEC 1, 2 (fogalmak). (még nincs megvalósítási jegyzet)

## 2. Szerepkörök és jogosultságok
- Forrás: SPEC 3, 11.3. (még nincs megvalósítási jegyzet; T-6.2)

## 3. A küldés menete és az állapotok
- Forrás: SPEC 6.4–6.9 (időszak, üres csomag, állapotok, automatikus egyeztetés). Az állapotok érthető, felhasználói nyelvű leírása ide kerül.
- (T-0.13) A feltöltés után a küldés napközben „folyamatban” marad: a DWH-státuszt a rendszer csak este egyszer kérdezi le (SPEC D-17). Ha sürgős, a „Státusz lekérdezése” művelettel kézzel is lekérdezhető (FR-10).

## 4. Az Adatküldés felület
- Forrás: SPEC 11.2. Oldalanként: mit mutat, milyen műveletek érhetők el, képernyőképek. (T-6.3 – T-6.7)

## 5. Kézi műveletek
- Forrás: SPEC 5.2 (FR-10 – FR-18, FR-21). Műveletenként: mikor kell, ki indíthatja, mi történik, mire figyelni. (T-3.11, T-3.11a, T-6.5, T-6.5a)
- (T-0.13) **Lánc igazítása** (FR-21, BR-59d; csak admin): ha a kliens és a DWH szerint eltér az utolsó sikeres időszak. Lépései: a DWH szerinti időszak és forrása megadása, előnézet, ellenőrzés, végrehajtás indoklással. A kézi SQL-javítást és a mentőtáblát váltja ki (SPEC G3).
- (T-1.14) **Mikor nem indítható egy művelet** (FR-19, SPEC 0.11): a felület csak az érvényes műveleteket mutatja aktívként, az inaktív mellett ott az ok. A leggyakoribb okok: az adatkörnek futó vagy feldolgozásra váró küldése van (előbb a státuszt kell lekérdezni); bizonytalan kimenetelű vagy feltöltés közben megszakadt küldés vár egyeztetésre vagy admin döntésre (Lezárás, Lánc igazítása); a lánc naprakész (pótló küldés nem kell); még nincs sikeres küldés. A worker a végrehajtás előtt újra ellenőriz: ha közben megváltozott a helyzet, a feladat hibával zárul, az ok az eredményben látható. A teljes tábla küldése egyelőre nem érhető el (NY-08). Várakozó feladatot az indítója vagy egy admin visszavonhat (FR-17).

## 6. Értesítések
- Forrás: SPEC 5.4. (T-3.15)

## 7. Hibaelhárítás felhasználói szemmel
- Forrás: SPEC 14.4, BR-64a. Tipikus helyzetek és teendők.
- (T-0.13) Alapelv (SPEC G3): ami kódmódosítás nélkül javítható (kimaradt vagy elcsúszott időszak, beragadt állapot, forrásadat-hiba), az a felületről javítható; elcsúszott láncnál „Lánc igazítása”, utána „Pótló küldés” vagy a következő napi küldés.

## 8. Gyakori kérdések
- (a felhasználói elfogadás tapasztalataiból, T-6.8)
