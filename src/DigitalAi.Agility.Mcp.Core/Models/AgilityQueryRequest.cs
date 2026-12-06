using System.Text.Json.Serialization;

namespace DigitalAi.Agility.Mcp.Core.Models;

/// <summary>
/// Represents a Digital.ai Agility query.v1 JSON payload.
/// </summary>
public sealed class AgilityQueryRequest
{
    [JsonPropertyName("from")]
    public required string From { get; init; }

    [JsonPropertyName("select")]
    public required List<string> Select { get; init; }

    [JsonPropertyName("where")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, object?>? Where { get; init; }

    [JsonPropertyName("filter")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? Filter { get; init; }

    [JsonPropertyName("sort")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? Sort { get; init; }

    [JsonPropertyName("find")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Find { get; init; }

    [JsonPropertyName("findin")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? FindIn { get; init; }

    [JsonPropertyName("page")]
    public required AgilityQueryPage Page { get; init; }
}

public sealed class AgilityQueryPage
{
    [JsonPropertyName("size")]
    public int Size { get; init; } = 25;

    [JsonPropertyName("start")]
    public int Start { get; init; } = 0;
}
