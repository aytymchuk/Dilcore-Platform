using AutoMapper;
using Dilcore.Domain.Abstractions;
using FluentResults;

namespace Dilcore.Blueprints.Actors.Storage;

internal interface IStateStorageHandler
{
    Task<Result<BaseDomain?>> ReadAsync(IServiceProvider services, IMapper mapper, Guid id);
    BaseDomain MapToDomain(IMapper mapper, object state);
    Task<Result<BaseDomain>> WriteAsync(IServiceProvider services, IMapper mapper, BaseDomain entity);
    Task<Result> DeleteAsync(IServiceProvider services, Guid id);
}
