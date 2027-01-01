namespace Iparker.Dwh.Core.Zarolas;

/// <summary>A küldési zár állandói (BR-70).</summary>
public static class KuldesiZar
{
    /// <summary>A zár erőforrásneve (<c>sp_getapplock @Resource</c>); a SPEC rögzíti, minden kliensnél azonos.</summary>
    public const string Eroforras = "IparkerDwh";
}
