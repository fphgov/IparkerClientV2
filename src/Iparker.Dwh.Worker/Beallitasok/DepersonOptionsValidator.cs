using System.ComponentModel.DataAnnotations;
using Iparker.Dwh.Infrastructure.Deperszonalizalas;
using Microsoft.Extensions.Options;

namespace Iparker.Dwh.Worker.Beallitasok;

/// <summary>A <see cref="DepersonOptions"/> ellenőrzése (forrásgenerált).</summary>
[OptionsValidator]
public sealed partial class DepersonOptionsValidator : IValidateOptions<DepersonOptions>;
