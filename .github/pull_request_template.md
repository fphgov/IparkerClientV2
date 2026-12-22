## Feladat

- **Feladat-ID (OpenProject):** #
- **T-azonosító:** T-
- **Érintett szabályok** (BR, FR, NFR, D, NY):

## Összefoglaló

<!-- Mi változott és miért; a döntések a SPEC-ben, a feladat állapota a TASKS.md-ben. -->

## Ellenőrzőlista

- [ ] `dotnet build`, `dotnet test`, `dotnet format --verify-no-changes` zöld
- [ ] minden érintett BR-hez van teszt, a tesztnévben az azonosítóval (NFR-41)
- [ ] `docs/TASKS.md` frissítve (Munkanapló, Állapot)
- [ ] `docs/jegyzetek/` frissítve (rendszerterv, telepítés-üzemeltetés, kézikönyv)
- [ ] SPEC-módosítás csak jóváhagyással
- [ ] nincs titok és nincs valós (személyes) adat a változásban, a tesztekben és a naplóüzenetekben (NFR-10, NFR-11)
- [ ] új NuGet-csomag csak egyeztetve, verzió a `Directory.Packages.props`-ban
