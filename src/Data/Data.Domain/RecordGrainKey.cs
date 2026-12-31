using Dilcore.MultiTenant.Abstractions;

namespace Dilcore.Data.Domain;

public readonly record struct RecordGrainKey(Guid TenantId, string EntitySchemaName, Guid RecordId)
{
    private const char Separator = '|';
    private const int ComponentCount = 3;

    public static string Format(Guid tenantId, string entitySchemaName, Guid recordId)
    {
        var tenantPart = TenantGrainKey.Format(tenantId);
        EnsureSchemaName(entitySchemaName);
        EnsureRecordId(recordId);

        return $"{tenantPart}{Separator}{entitySchemaName}{Separator}{recordId:D}";
    }

    public static RecordGrainKey Parse(string? rawKey)
    {
        if (!TryParse(rawKey, out var parsed))
        {
            throw new InvalidOperationException("Grain key is missing valid record identity components.");
        }

        return parsed;
    }

    public static bool TryParse(string? rawKey, out RecordGrainKey key)
    {
        key = default;
        if (string.IsNullOrWhiteSpace(rawKey))
        {
            return false;
        }

        var parts = rawKey.Split(Separator);
        if (parts.Length != ComponentCount)
        {
            return false;
        }

        return TryParseParts(parts, out key);
    }

    private static bool TryParseParts(string[] parts, out RecordGrainKey key)
    {
        key = default;
        var hasTenant = TenantGrainKey.TryParseTenantId(parts[0], out var tenantId);
        var hasSchema = !string.IsNullOrWhiteSpace(parts[1]);
        var hasRecord = TryParseRecordId(parts[2], out var recordId);
        if (!hasTenant || !hasSchema || !hasRecord)
        {
            return false;
        }

        key = new RecordGrainKey(tenantId, parts[1], recordId);
        return true;
    }

    private static bool TryParseRecordId(string rawRecordId, out Guid recordId)
    {
        return Guid.TryParseExact(rawRecordId, "D", out recordId) && recordId != Guid.Empty;
    }

    private static void EnsureSchemaName(string entitySchemaName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entitySchemaName);
        if (entitySchemaName.Contains(Separator))
        {
            throw new ArgumentException("Entity schema name must not contain the grain key separator.", nameof(entitySchemaName));
        }
    }

    private static void EnsureRecordId(Guid recordId)
    {
        if (recordId == Guid.Empty)
        {
            throw new ArgumentException("Record id is required for a record grain key.", nameof(recordId));
        }
    }
}