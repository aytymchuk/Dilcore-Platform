using System.Diagnostics.CodeAnalysis;

namespace Dilcore.Data.Domain;

[SuppressMessage("Naming", "CA1720:Identifier contains type name", Justification = "Matches canonical Dilcore field type vocabulary.")]
public enum RecordFieldType
{
    String,
    Number,
    Boolean,
    DateTime,
    Identifier,
    Object,
    Array,
    File
}