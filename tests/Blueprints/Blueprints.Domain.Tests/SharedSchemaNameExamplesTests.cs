using System.Text.Json;

namespace Dilcore.Blueprints.Domain.Tests;

/// <summary>The React app repeats these rules, and its tests read the same examples.</summary>
[TestFixture]
public class SharedSchemaNameExamplesTests
{
    private static SchemaNameExampleSet Examples { get; } = Read();

    private static IEnumerable<SchemaNameExample> Generated => Examples.Generated;

    private static IEnumerable<SchemaNameValidity> Validity => Examples.Validity;

    [TestCaseSource(nameof(Generated))]
    public void Generate_SharedExample_AgreesWithTheApp(SchemaNameExample example)
    {
        // Act
        var generated = GenerateOrNull(example.Name);

        // Assert
        generated.ShouldBe(example.SchemaName);
    }

    [TestCaseSource(nameof(Validity))]
    public void IsValid_SharedExample_AgreesWithTheApp(SchemaNameValidity example)
    {
        // Act & Assert
        SchemaNameGenerator.IsValid(example.SchemaName).ShouldBe(example.IsValid);
    }

    private static string? GenerateOrNull(string name)
    {
        try
        {
            return SchemaNameGenerator.Generate(name);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static SchemaNameExampleSet Read()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "schemaNameExamples.json");

        return JsonSerializer.Deserialize<SchemaNameExampleSet>(File.ReadAllText(path), JsonSerializerOptions.Web)!;
    }
}