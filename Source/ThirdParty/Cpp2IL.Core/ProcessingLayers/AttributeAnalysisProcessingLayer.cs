using System;
using System.Linq;
using Cpp2IL.Core.Api;
using Cpp2IL.Core.Model.Contexts;

namespace Cpp2IL.Core.ProcessingLayers;

public class AttributeAnalysisProcessingLayer : Cpp2IlProcessingLayer
{
    public override string Name => "CustomAttribute Analyzer";
    public override string Id => "attributeanalyzer";

    private static int skippedAttributeTargets;

    public override void Process(ApplicationAnalysisContext appContext, Action<int, int>? progressCallback = null)
    {
        skippedAttributeTargets = 0;
        var total = appContext.Assemblies.Count + appContext.AllTypes.Select(t => 1 + t.Events.Count + t.Fields.Count + t.Methods.Count + t.Properties.Count).Sum();

        var count = 0;
        foreach (var a in appContext.Assemblies)
        {
            AnalyzeAndRaise(a, ref count, total, progressCallback);
            AnalyzeAndRaise(a.ManifestModule, ref count, total, progressCallback);
        }

        //TODO look into making this parallel
        foreach (var type in appContext.AllTypes)
        {
            AnalyzeAndRaise(type, ref count, total, progressCallback);
            type.Events.ForEach(e => AnalyzeAndRaise(e, ref count, total, progressCallback));
            type.Fields.ForEach(f => AnalyzeAndRaise(f, ref count, total, progressCallback));
            type.Methods.ForEach(m =>
            {
                AnalyzeAndRaise(m, ref count, total, progressCallback);
                m.Parameters.ForEach(p => AnalyzeAndRaise(p, ref count, total, progressCallback));
            });
            type.Properties.ForEach(p => AnalyzeAndRaise(p, ref count, total, progressCallback));
        }

        if (skippedAttributeTargets > 0)
            Cpp2IL.Core.Logging.Logger.WarnNewline($"\tSkipped custom attributes on {skippedAttributeTargets} objects that could not be read.", "CA Restore");
    }

    private static void AnalyzeAndRaise(HasCustomAttributes toAnalyze, ref int count, int total, Action<int, int>? progressCallback)
    {
        // AssetRipper: a bad attribute (seen on some Unity 5.x builds) is skipped instead of aborting the whole import.
        try
        {
            toAnalyze.AnalyzeCustomAttributeData();
        }
        catch (Exception e)
        {
            skippedAttributeTargets++;
            Cpp2IL.Core.Logging.Logger.WarnNewline($"\tSkipping unreadable custom attributes: {e.Message}", "CA Restore");
        }

        count++;
        progressCallback?.Invoke(count, total);
    }
}
