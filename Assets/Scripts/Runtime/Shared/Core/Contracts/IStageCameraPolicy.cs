namespace YunaLegend.Shared.Core
{
    /// <summary>
    /// Pure framing policy contract for desktop and mobile camera adaptation.
    /// </summary>
    public interface IStageCameraPolicy<in TContext, out TResult>
    {
        TResult Evaluate(TContext context);
    }
}
