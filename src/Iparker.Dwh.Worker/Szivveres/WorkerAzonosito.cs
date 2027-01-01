using System.Reflection;
using Iparker.Dwh.Core.Szivveres;

namespace Iparker.Dwh.Worker.Szivveres;

/// <summary>A futó worker azonosítói: a gép neve és a verzió (SPEC 8.2 <c>WorkerAllapot</c>, <c>KuldesFeladat.WorkerPeldany</c>).</summary>
internal static class WorkerAzonosito
{
    /// <summary>A példány neve: a gép neve; Dockerben a compose <c>hostname:</c> értéke (0.23).</summary>
    public static string Gepnev { get; } = Environment.MachineName;

    /// <summary>A worker verziója a build-metaadat nélkül (MinVer).</summary>
    public static string Verzio { get; } =
        WorkerVerzio.Tisztit(typeof(WorkerAzonosito).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion);
}
