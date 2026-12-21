# IparkerClientV2 – IPARKER DWH adatküldő

Az IPARKER szakrendszer napi adatátadása az ASP2 adattárháznak (DWH), a KKSzB gateway SOAP interfészén keresztül, két adatkörre (szálláshely, üzlet).

Ez a repó a régi .NET Framework kliens ([`fphgov/IparkerClient`](https://github.com/fphgov/IparkerClient)) **újraírása** .NET 10-en: háttérszolgáltatás (worker), amely ütemezetten és a webes admin modulból kért feladatok alapján küld, a hibás vagy kimaradt küldéseket pedig szabályozott, webről indítható műveletekkel javítja.

**Állapot:** tervezés kész, a fejlesztés az M0 mérföldkőnél tart (lásd [`docs/TASKS.md`](docs/TASKS.md)).

## Dokumentáció

| Dokumentum | Tartalom |
|---|---|
| [`docs/SPEC.md`](docs/SPEC.md) | Specifikáció: követelmények, üzleti szabályok, adatmodell, architektúra, döntések, nyitott kérdések. **Ez az irányadó.** |
| [`docs/TASKS.md`](docs/TASKS.md) | Feladatlista mérföldkövenként, munkanapló |
| [`docs/tasks-done.md`](docs/tasks-done.md) | Lezárt feladatok |
| [`CLAUDE.md`](CLAUDE.md) | Fejlesztési szabályok és konvenciók (Claude Code-hoz, de embereknek is érvényes) |

Tervezett: rendszerterv, telepítési és üzemeltetési leírás, felhasználói kézikönyv (`docs/`).

## Felépítés

| Komponens | Feladat | Futtatás |
|---|---|---|
| `Iparker.Dwh.Worker` | ütemezett és kézi küldés, státuszkövetés, értesítések | éles: Linux Docker · teszt: Windows Service |
| Webes admin modul | küldések, hibák, feladatok kezelése | a meglévő [`fphgov/IPARKER`](https://github.com/fphgov/IPARKER) Blazor alkalmazásban |
| ASP.Deperson | deperszonalizálás (központi szoftver) | Docker, csak belső hálózaton |

Technika: .NET 10, Dapper + SQL Server, DbUp, WCF-kliens (`System.ServiceModel.Http`), Cronos, Serilog, xUnit + Testcontainers.

## Közreműködés

- **A repó publikus.** Token, jelszó, kapcsolati karakterlánc vagy személyes adat **soha** nem kerülhet bele, a git-előzményekbe sem. Fejlesztéshez `dotnet user-secrets`. A repón be van kapcsolva a secret scanning és a push protection; ha mégis bekerül egy titok, a commit törlése nem elég: a titkot azonnal cserélni kell.
- Tesztadat csak szintetikus lehet.
- A DWH gateway IP-szűrést alkalmaz: fejlesztői gépről nem hívható, a tesztek fake szolgáltatással futnak.
- Minden feladat külön ágon készül: `task/<FeladatId>-<T-azonosító>-<rövid-név>`, PR-rel a `master`-be (részletek: `docs/TASKS.md`, „Szabályok”).
