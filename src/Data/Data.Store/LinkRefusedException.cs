using FluentResults;

namespace Dilcore.Data.Store;

/// <summary>Aborts a transaction with the reason it is answered with.</summary>
internal class LinkRefusedException : Exception
{
    public LinkRefusedException(IError error)
        : base(error.Message)
    {
        Error = error;
    }

    public IError Error { get; }
}