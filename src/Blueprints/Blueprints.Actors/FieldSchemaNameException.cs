namespace Dilcore.Blueprints.Actors;

/// <summary>A field for which no schema name can be made.</summary>
internal class FieldSchemaNameException : ArgumentException
{
    public FieldSchemaNameException(string path, ArgumentException cause)
        : base(cause.Message, cause)
    {
        Path = path;
    }

    public string Path { get; }
}