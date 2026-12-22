# Kész feladatok

A `docs/TASKS.md` lezárt feladatai, a merge után ide átmozgatva (TASKS.md, „Szabályok” → Archiválás). Feladatonként: a sor a TASKS.md-ből, és legfeljebb néhány mondatos megjegyzés (mi készült el, a döntések, a nyitott pontok és hova kerültek).

| Feladat | Feladat-ID | Megjegyzés |
|---|---|---|
| T-0.12 | – | `FolyamatStatusz` tartalma lekérdezve (2026-12-18), a SPEC 6.9-be bevezetve. |
| T-0.3 | – | 👤 A `fphgov/IparkerClientV2` repó létrehozva, publikus (NY-15); secret scanning, non-provider patterns és push protection bekapcsolva; `.gitignore`, `.gitattributes`, `README.md`; első commit `cfbcd26` (2026-12-21). |
| T-0.4 | #38335 | Solution-váz (`.slnx`, `global.json`, `Directory.Build.props`, CPM, `.editorconfig`, StyleCop, `BannedSymbols.txt`, MinVer), a három üres projekt és a `Core.Tests` architektúra-teszttel (8 teszt). Döntés: az `Infrastructure.Tests` a T-2.1-gyel, a `Golden.Tests` a T-4.2-vel jön létre (üres xUnit v3 projekttel a `dotnet test` 8-as kóddal bukik). Elkészült a `docs/jegyzetek/` (a végső dokumentáció alapja). PR #1. |
| T-0.13 | #38336 | SPEC v0.4 bevezetve: D-17 (hajnali küldés, napi egy esti státuszlekérdezés, polling nélkül), G3 alapelv, FR-21 / BR-59d `LancIgazitas`, FR-46; TASKS: T-3.8, T-3.15 módosítva, új T-3.11a, T-6.5a; jegyzetek frissítve. Új átadási mechanizmus: CLAUDE.md „Session indítása”, TASKS.md „Állapot (átadás)”. PR #2. |
| T-0.5 | #38337 | CI (`.github/workflows/ci.yml`): `build-test` (locked restore, Release build, format, teszt lefedettséggel, ReportGenerator-összesítő, NFR-41 kapu a Core-ra ≥ 90%) és `gitleaks` (teljes előzmény, `--redact`); Dependabot (NuGet, .NET SDK, Actions); PR-sablon; NuGet lock fájlok. Döntések: a gitleaks rögzített image-dzsel fut, mert a `gitleaks-action` szervezeti repóban licencet kér; az NFR-41 kapu üres Core-nál figyelmeztetéssel átenged; az actionök SHA-ra rögzítve. Nyitott: ágvédelem (👤). PR #3. |
