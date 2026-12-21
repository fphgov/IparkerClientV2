# Dokumentációs jegyzetek

Ezekből a jegyzetekből készül a projekt végén (T-7.4 – T-7.6) a három végleges dokumentum. A jegyzetek **feladatonként bővülnek**: minden feladat a lezárásakor beírja ide, ami a dokumentációhoz kell (CLAUDE.md, „Munkamód”; TASKS.md, „Kész”).

| Jegyzet | Végleges dokumentum | Célközönség | Fő SPEC-forrás |
|---|---|---|---|
| [`rendszerterv.md`](rendszerterv.md) | `docs/rendszerterv.md` | fejlesztők, architektúra-felülvizsgálat | 5–12, 20 |
| [`telepites-uzemeltetes.md`](telepites-uzemeltetes.md) | `docs/telepites-uzemeltetes.md` | üzemeltetés | 4, 10, 12, 13, 14 |
| [`felhasznaloi-kezikonyv.md`](felhasznaloi-kezikonyv.md) | `docs/felhasznaloi-kezikonyv.md` | szakrendszergazda, üzemeltető | 3, 5, 6.4–6.9, 11, 14.4 |

## Szabályok

- A jegyzet **tény, nem próza**: mi készült, hol van, hogyan működik, mire kell figyelni. Egy pont egy-két mondat, a feladat azonosítójával: `(T-1.8)`.
- Ami a SPEC-ben már benne van, azt nem másoljuk: hivatkozunk rá (`SPEC BR-30`). A jegyzetbe az kerül, ami a megvalósításból derült ki: osztály- és fájlnevek, parancsok, konfigurációs példák, döntések részletei, buktatók, képernyők.
- A pontok a végleges dokumentum tervezett fejezetei alá kerülnek. Ha nincs megfelelő fejezet, új fejezet vehető fel.
- Titok és személyes adat ide sem kerülhet (a repó publikus).
- Ha egy jegyzet elavul (a kód megváltozott), a pontot javítani kell, nem újat írni mellé.
