using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace Iparker.Dwh.Worker.Beallitasok;

/// <summary>A <see cref="DwhOptions"/> ellenőrzése (forrásgenerált).</summary>
[OptionsValidator]
public sealed partial class DwhOptionsValidator : IValidateOptions<DwhOptions>;
