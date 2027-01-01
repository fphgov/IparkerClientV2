using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Iparker.Dwh.Infrastructure.Ertesites;
using Microsoft.Extensions.Options;

namespace Iparker.Dwh.Worker.Beallitasok;

/// <summary>Az <see cref="ErtesitesOptions"/> ellenőrzése (forrásgenerált).</summary>
[OptionsValidator]
public sealed partial class ErtesitesOptionsValidator : IValidateOptions<ErtesitesOptions>;
