using Orleans.Serialization.Cloning;

namespace Dilcore.Data.Actors.Abstractions.Serialization;

[RegisterCopier]
public sealed class RecordFieldSchemaCopier : IDeepCopier<RecordFieldSchema>
{
    public RecordFieldSchema DeepCopy(RecordFieldSchema input, CopyContext context)
    {
        return input;
    }
}