using AutoMapper;
using Dilcore.Domain.Abstractions;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;

namespace Dilcore.Blueprints.Actors.Storage;

internal sealed class StateStorageHandler<TState, TDomain, TRepository>
    : IStateStorageHandler
    where TDomain : BaseDomain
    where TRepository : notnull
{
    private readonly Func<TRepository, Guid, Task<Result<TDomain?>>> _read;
    private readonly Func<TRepository, TDomain, Task<Result<TDomain>>> _write;
    private readonly Func<TRepository, Guid, Task<Result>>? _delete;

    public StateStorageHandler(
        Func<TRepository, Guid, Task<Result<TDomain?>>> read,
        Func<TRepository, TDomain, Task<Result<TDomain>>> write,
        Func<TRepository, Guid, Task<Result>>? delete = null)
    {
        _read = read;
        _write = write;
        _delete = delete;
    }

    public async Task<Result<BaseDomain?>> ReadAsync(IServiceProvider services, IMapper mapper, Guid id)
    {
        var repository = services.GetRequiredService<TRepository>();
        var result = await _read(repository, id);

        return result.IsSuccess
            ? Result.Ok<BaseDomain?>(result.Value)
            : Result.Fail<BaseDomain?>(result.Errors);
    }

    public BaseDomain MapToDomain(IMapper mapper, object state) =>
        mapper.Map<TDomain>((TState)state);

    public async Task<Result<BaseDomain>> WriteAsync(IServiceProvider services, IMapper mapper, BaseDomain entity)
    {
        var repository = services.GetRequiredService<TRepository>();
        var result = await _write(repository, (TDomain)entity);

        return result.IsSuccess
            ? Result.Ok<BaseDomain>(result.Value)
            : Result.Fail<BaseDomain>(result.Errors);
    }

    public async Task<Result> DeleteAsync(IServiceProvider services, Guid id)
    {
        if (_delete is null)
        {
            return Result.Fail($"Delete not configured for {typeof(TState).Name}.");
        }

        var repository = services.GetRequiredService<TRepository>();
        return await _delete(repository, id);
    }
}
