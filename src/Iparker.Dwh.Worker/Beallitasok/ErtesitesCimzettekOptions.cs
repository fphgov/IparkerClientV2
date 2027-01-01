using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Iparker.Dwh.Infrastructure.Ertesites;
using Microsoft.Extensions.Options;

namespace Iparker.Dwh.Worker.Beallitasok;

/// <summary>A címzettek (SPEC 10: <c>Ertesites:Cimzettek:*</c>), <c>;</c>-vel elválasztott listák; lehetnek üresek.</summary>
public sealed class ErtesitesCimzettekOptions
{
    /// <summary>Az üzemeltetők.</summary>
    public string? Uzemelteto { get; set; }

    /// <summary>A szakrendszergazdák.</summary>
    public string? Szakrendszergazda { get; set; }
}
