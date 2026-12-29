using Dilcore.MediatR.Abstractions;

namespace Dilcore.WebApp.Bff.Features.Blueprints.ListBases;

internal sealed record ListBasesQuery : IQuery<BaseChoicesResponse>;