using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Orleans.Serialization;

namespace Dilcore.Data.Actors.Abstractions;

/// <summary>Lets grain calls carry a record as a <see cref="JObject"/>. Both ends of a call need it.</summary>
public static class RecordSerialization
{
    public static IServiceCollection AddRecordSerialization(this IServiceCollection services) =>
        services.AddSerializer(AddRecordJson);

    private static void AddRecordJson(ISerializerBuilder serializer) =>
        serializer.AddNewtonsoftJsonSerializer(IsRecord, CreateSettings());

    private static bool IsRecord(Type type) => type == typeof(JObject);

    // Text that looks like a date stays text, and numbers stay exact.
    private static JsonSerializerSettings CreateSettings() =>
        new() { DateParseHandling = DateParseHandling.None, FloatParseHandling = FloatParseHandling.Decimal };
}