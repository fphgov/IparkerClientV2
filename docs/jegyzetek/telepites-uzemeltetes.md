# Jegyzetek – telepítési és üzemeltetési leírás

A végleges `docs/telepites-uzemeltetes.md` alapja. Szabályok: [`README.md`](README.md).

## 1. Környezetek és architektúra
- Forrás: SPEC 4, 13. Az éles host még nincs eldöntve (NY-10: LINVDOCK1T/LINVDOCK1 vagy új szerver).

## 2. Előfeltételek
- **Build** (T-0.4): .NET SDK 10.0.100 vagy újabb 10.0-s feature band (`global.json`). Futtatáshoz a .NET 10 runtime (a Docker image ezt tartalmazza, T-7.1).
- **Hálózat**: a gateway csak engedélyezett forrás-IP-ről fogad (SPEC 7.1; T-0.1).

## 3. Telepítés – éles (Linux Docker)
- Forrás: SPEC 13.1. (még nincs megvalósítási jegyzet; T-7.1, T-7.3)

## 4. Telepítés – teszt (Windows Server 2022)
- Forrás: SPEC 13.2. (még nincs megvalósítási jegyzet; T-7.2)

## 5. CI/CD
- Forrás: TASKS T-0.5, T-7.3a. (még nincs megvalósítási jegyzet)

## 6. Konfiguráció és titkok
- Forrás: SPEC 10.
- **A repó publikus** (T-0.3): titok kizárólag a szerveren (`env_file`, Docker secret, szolgáltatás környezeti változója) vagy GitHub Environment secretben lehet. A repón be van kapcsolva a secret scanning, a non-provider patterns és a push protection. Ha titok mégis bekerül a gitbe, a commit törlése nem elég: a titkot azonnal cserélni kell.

## 7. Adatbázis-migráció
- Forrás: SPEC 8.3, 13.1. (még nincs megvalósítási jegyzet; T-3.1)

## 8. Napi működés, megfigyelés
- Forrás: SPEC 14.1, 14.2. (még nincs megvalósítási jegyzet)

## 9. Rendszeres feladatok
- Forrás: SPEC 14.3 (tokencsere, CA-csere, titokrotáció, image-frissítés).

## 10. Hibaelhárítás (runbook)
- Forrás: SPEC 14.4. (még nincs megvalósítási jegyzet)

## 11. Verziók és visszaállás
- **Verziószám** (T-0.4): git tagből (`vX.Y.Z`, MinVer); kiadáskor tag kell.
- Visszaállás: SPEC 16 (régi kliens újraengedélyezése).
