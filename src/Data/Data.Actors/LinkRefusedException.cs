using Dilcore.Data.Actors.Abstractions;
using Orleans.Storage;

namespace Dilcore.Data.Actors;

/// <summary>A write that was refused for one of its links.</summary>
internal class LinkRefusedException : InconsistentStateException
{
    public LinkRefusedException(LinkRefusal refusal)
        : base("The records could not be linked.")
    {
        Refusal = refusal;
    }

    public LinkRefusal Refusal { get; }
}