using System.Collections.Immutable;

namespace Dilcore.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DilcoreAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        ImmutableArray.Create(
            AsyncSuffixAnalyzer.Rule,
            NestingAnalyzer.Rule,
            MethodLengthAnalyzer.Rule,
            OneTypePerFileAnalyzer.Rule,
            LambdaAnalyzer.Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        AsyncSuffixAnalyzer.Register(context);
        NestingAnalyzer.Register(context);
        MethodLengthAnalyzer.Register(context);
        OneTypePerFileAnalyzer.Register(context);
        LambdaAnalyzer.Register(context);
    }
}
