# DWH spec-dokumentumok másolata

A spec-megfelelőségi tesztek bemenete (SPEC 15.2, BR-02, BR-04). A dokumentumok jegyzéke és rangsora: SPEC 1. fejezet és Melléklet A. Közzétételüket a felhasználó jóváhagyta (2026-12-22, T-0.7).

## Fájlok

| Fájl | Dokumentum | Verzió | Forrás dátuma | Felhasználás |
|---|---|---|---|---|
| `asp2-0_dwh_uzleti_specifikacio_iparker_601_melleklet_v3.1.xlsx` | Üzleti specifikáció (IPARKER) melléklet | v3.1 | 2026-07-08 (metaadat) | adatkör-leírók: oszlopnevek, sorrend, kulcsok, kódértékek (BR-01, BR-02) |
| `dwh_deperszon_muszaki_dokumentacio_fieldmappig_v1.3.xlsx` | DWH deperszon műszaki dokumentáció – fieldMapping | v1.3 | 2018-10-31 (metaadat) | deperszonalizációs leképezés (BR-04) |
| `ASP2_DWH_Hibakodok_es_uzenetek_v4.1.xlsx` | ASP2 DWH Hibakódok és üzenetek | v4.1 | 2023-05-12 (metaadat) | `DwhHibakod` feltöltése, `FolyamatStatusz` kiegészítése (BR-50a2) |

## Tisztítás (a repó publikus)

A másolatok **tisztítottak**, a cellatartalom (`sheetData`, `sharedStrings`, stílusok) bájtra azonos az eredetivel. Eltávolítva:

- szerző és utolsó módosító (`docProps/core.xml`);
- cellamegjegyzések (a szerzőjük neve miatt; a szövegük lent);
- nyomtatóbeállítások (belső nyomtatószerver-nevet tartalmaztak);
- a munkafüzet helyi abszolút útvonala (`x15ac:absPath`).

A tisztítás scriptje: [`xlsx_tisztitas.py`](xlsx_tisztitas.py) (`python docs/spec/xlsx_tisztitas.py <forrás.xlsx> <cél.xlsx>`). Új dokumentumverziónál ugyanígy kell eljárni, és ezt a táblát frissíteni.

**Az eltávolított megjegyzések** (`..._melleklet_v3.1.xlsx`):

| Lap | Cella | Oszlop | Megjegyzés |
|---|---|---|---|
| Csomagok | L2 | Fájlok száma a csomagban | „+1 mindenhol a csomagbéli naplófájl miatt” |
| Állományok | Q2 | Kódtípus ellenőrzés | „1 = Ellenőrizni kell, 0 = Nem kell ellenőrizni” |

## SHA-256

| Fájl | Eredeti | Repóbeli (tisztított) |
|---|---|---|
| `..._iparker_601_melleklet_v3.1.xlsx` | `6530a1cd6a2c888675064e171c59c5ce18266adc30b45350e72667017556c553` | `d2b291a0ec98fd370c85a84b17681ab7c62e533e0c8007b28c1c7a5ba6f7c68c` |
| `..._fieldmappig_v1.3.xlsx` | `23d75411da60cdccbfc4f93cc490268b80164a0ab07e1b1943c617ce3523c0b7` | `7275131be7c171ee53e89b1002bd8520899a11e6ec9daa3f9356b7d043eb36cd` |
| `ASP2_DWH_Hibakodok_es_uzenetek_v4.1.xlsx` | `f17c68fa09287e992baef67b8ed006497087725300ddae4120ef95084e059d62` | `2290475553598f3e68b0efc6a2c32595ab5d94e4172132df1dd00b293e48690e` |

## Ami nincs itt, és miért

- **Mintacsomag** (2018, `iparker_szallas_..._20180401_20180401`): valós személyes adatot tartalmaz (NFR-11).
- **docx- és pdf-specifikációk** (általános v2.6, IPARKER v2.5, SmokeService v1.2, WSDL-tájékoztató): teszt nem olvassa őket; a tartalmuk a SPEC-be be van dolgozva.
- **GAZD melléklet** (v3.9): más szakrendszeré.
- **Deperson csomagok**: futtatható program, nem specifikáció (M5).
