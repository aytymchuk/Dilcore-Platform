namespace Dilcore.Blueprints.Actors;

/// <summary>Reloads saved state when a single-entity write fails so in-memory state stays aligned with storage.</summary>
public partial class EntityDefinitionGrain
{
    private async Task WriteOrReloadAsync()
    {
        try
        {
            await _state.WriteStateAsync();
        }
        catch (Exception)
        {
            await ReloadStateAsync();
            throw;
        }
    }

    private async Task WriteCreateOrResetAsync()
    {
        try
        {
            await _state.WriteStateAsync();
        }
        catch (Exception)
        {
            _state.State = new EntityDefinitionState();
            await ReloadStateAsync();
            throw;
        }
    }

    private async Task ReloadStateAsync()
    {
        try
        {
            await _state.ReadStateAsync();
        }
        catch (Exception ex)
        {
            _logger.LogEntityDefinitionReloadFailed(ex, this.GetPrimaryKey());
            DeactivateOnIdle();
        }
    }
}