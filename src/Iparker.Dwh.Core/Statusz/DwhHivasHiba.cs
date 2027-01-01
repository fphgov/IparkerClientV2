using Iparker.Dwh.Core.Hibakezeles;

namespace Iparker.Dwh.Core.Statusz;

/// <summary>Egy státusz- vagy hibanapló-lekérdezés sikertelen kísérlete (BR-60).</summary>
/// <param name="Jelleg">A hiba jellege; az újrapróbálás ebből dönt (BR-60, BR-62).</param>
/// <param name="HttpStatusz">A HTTP-státusz, <see cref="HibaJelleg.HttpStatusz"/> jellegnél.</param>
/// <param name="Ok">A hiba oka; személyes adatot és titkot nem tartalmaz.</param>
public sealed record DwhHivasHiba(HibaJelleg Jelleg, int? HttpStatusz, string Ok);
