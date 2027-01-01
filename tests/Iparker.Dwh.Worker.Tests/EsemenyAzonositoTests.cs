using System.Reflection;
using Iparker.Dwh.Infrastructure.Ertesites;
using Iparker.Dwh.Worker.Feldolgozas;

namespace Iparker.Dwh.Worker.Tests;

/// <summary>
/// A naplóesemények azonosítói stabilak és egyediek (NFR-30): a riasztás az azonosítóra épül, ezért két esemény nem
/// kaphatja ugyanazt a számot.
/// </summary>
public sealed class EsemenyAzonositoTests
{
    [Fact]
    public void NFR30_az_esemenyazonositok_a_worker_es_az_infrastructure_osszes_esemenyosztalyaban_egyediek()
    {
        var azonositok = new[] { typeof(KuldesEsemenyek).Assembly, typeof(ErtesitesEsemenyek).Assembly }
            .SelectMany(a => a.GetTypes())
            .Where(t => t.Name.EndsWith("Esemenyek", StringComparison.Ordinal))
            .SelectMany(t => t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                .Where(f => f is { IsLiteral: true, FieldType: var tipus } && tipus == typeof(int))
                .Select(f => (Osztaly: t.Name, Nev: f.Name, Ertek: (int)f.GetRawConstantValue()!)))
            .ToList();

        Assert.True(azonositok.Count > 40, $"Kevés eseményazonosító került elő ({azonositok.Count}); változott az elnevezés?");
        var utkozesek = azonositok
            .GroupBy(a => a.Ertek)
            .Where(g => g.Count() > 1)
            .Select(g => $"{g.Key}: {string.Join(", ", g.Select(a => a.Osztaly + "." + a.Nev))}")
            .ToList();
        Assert.Empty(utkozesek);
    }
}
