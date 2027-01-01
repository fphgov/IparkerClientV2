# Deperson válaszminták (NY-26, SPEC 7.2, 0.21)

Felvétel: 2027-01-01, a teszt hostról, a valós Deperson szolgáltatásról. **Csak szintetikus adat**: a `szhely`
állomány fejléce két kitalált sorral.

| Eset | Kérés | Válasz |
|---|---|---|
| `1-siker` | fejléc + 2 sor, a leíró `fieldMapping`-jével | 200 `text/csv`, BOM nélkül, `\n`, egy záró `\n` |
| `2-csak-fejlec` | csak a fejlécsor | 400 `application/json`, `ErrorCode` 2202 |
| `3-hiba` | `fieldMapping=szhely_nev\|nincsilyeneljaras` | 400 `application/json`, `ErrorCode` 2001 |

A `*.keres.txt` a küldött törzs, a `*.valasz.bin` a válasz törzse bájtra pontosan. A fájlok nem módosíthatók
(`.gitattributes`: `binary`), mert a sorvég és a BOM a vizsgálat tárgya.
