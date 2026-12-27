using Microsoft.AspNetCore.Authentication;

namespace Dilcore.Authentication.Http.Extensions;

internal sealed class SelectorSchemeConfigurator(TokenIssuerSchemeSelector selector)
{
    public void Configure(PolicySchemeOptions options)
    {
        options.ForwardDefaultSelector = selector.Select;
    }
}