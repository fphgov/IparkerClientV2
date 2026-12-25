namespace Iparker.Dwh.Infrastructure.Tests.Adatbazis;

/// <summary>A konténert használó tesztek gyűjteménye: a konténer csak akkor indul, ha ilyen teszt fut.</summary>
[CollectionDefinition(nameof(MsSqlGyujtemeny))]
public sealed class MsSqlGyujtemeny : ICollectionFixture<MsSqlFixture>;
