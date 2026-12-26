# Dilcore.Analyzers

Roslyn analyzers that enforce Dilcore C# limits during build: `Async` suffixes, nesting depth, method length, one type per file, and lambda bodies. Production and test projects load this assembly as an analyzer from `Directory.Build.props`.

The project targets `netstandard2.0` so the compiler can load it. Terms: [../../GLOSSARY.md](../../GLOSSARY.md)

## Rules

- [Workflow](../../.rules/workflow.md)
- [Evaluation](../../.rules/evaluation.md)
- [Maintenance](../../.rules/maintenance.md)
- [Production](../../.rules/production.md)
