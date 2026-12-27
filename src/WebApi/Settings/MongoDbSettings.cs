namespace Dilcore.WebApi.Settings;

/// <summary>
/// Configuration settings for MongoDB.
/// </summary>
public class MongoDbSettings
{
    /// <summary>
    /// MongoDB connection string.
    /// </summary>
    public string ConnectionString { get; set; } = string.Empty;
}