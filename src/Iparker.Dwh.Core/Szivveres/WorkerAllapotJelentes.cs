namespace Iparker.Dwh.Core.Szivveres;

/// <summary>
/// A worker szívverésének tartalma (SPEC 8.2 <c>WorkerAllapot</c>, 9.4/4, FR-34): a példány saját oszlopai. A
/// gateway-tanúsítvány (BR-65d) és a kapcsolatteszt oszlopait más komponens írja, ezért itt nincsenek (0.23).
/// </summary>
/// <param name="Peldany">A példány neve (a gép neve; Dockerben a compose <c>hostname:</c>), legfeljebb 100 karakter.</param>
/// <param name="Kornyezet">A <c>Dwh:Kornyezet</c> értéke.</param>
/// <param name="Verzio">A worker verziója (<see cref="WorkerVerzio.Tisztit"/>).</param>
/// <param name="Indulas">A worker indulásának időpontja.</param>
/// <param name="Szivveres">A szívverés időpontja.</param>
/// <param name="KovetkezoNapiFutas">A következő ütemezett napi küldés; <c>null</c>, ha a cron kifejezésnek nincs több időpontja.</param>
/// <param name="TokenLejarat">A DWH token lejárata (FR-43).</param>
public sealed record WorkerAllapotJelentes(
    string Peldany,
    string Kornyezet,
    string Verzio,
    DateTimeOffset Indulas,
    DateTimeOffset Szivveres,
    DateTimeOffset? KovetkezoNapiFutas,
    DateTimeOffset TokenLejarat);
