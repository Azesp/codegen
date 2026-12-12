#nullable enable
using System.ComponentModel.DataAnnotations;

public sealed class Model {
    public required string? Label { get; init; }
    [Range(0, 300)]
    public int Timeout { get; init; } = 30;
    public string? Region { get; init; } = "default";
    public string Endpoint { get; init; } = "local";
}
