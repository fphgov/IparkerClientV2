-- T-3.1, SPEC 6.9, BR-50a2, R-16: a FolyamatStatusz kiegészítése a DWH ellenőrző lépéseinek kódjaival (10-49, 51-59, 61)
-- és a helyi 901, 902, 903, 999 kódokkal. A meglévő sorok (0-6, 50, 60, 200-206, 210) nem változnak (D-06, NFR-02).
WITH Szamok AS (
    SELECT 10 AS Kod
    UNION ALL
    SELECT Kod + 1 FROM Szamok WHERE Kod < 61
),
Uj AS (
    SELECT Kod AS Id, CONCAT(N'DWH ellenőrzési hiba (', Kod, N')') AS Megnevezes
    FROM Szamok
    WHERE Kod NOT IN (50, 60)
    UNION ALL SELECT 901, N'Megszakadt'
    UNION ALL SELECT 902, N'Kézzel elvetve'
    UNION ALL SELECT 903, N'Bizonytalan kimenetel'
    UNION ALL SELECT 999, N'Ismeretlen DWH státusz'
)
INSERT INTO dbo.FolyamatStatusz (Id, Megnevezes)
SELECT u.Id, u.Megnevezes
FROM Uj u
WHERE NOT EXISTS (SELECT 1 FROM dbo.FolyamatStatusz f WHERE f.Id = u.Id);
