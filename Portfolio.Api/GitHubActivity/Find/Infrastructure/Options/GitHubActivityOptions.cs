using System.ComponentModel.DataAnnotations;

namespace Portfolio.Api.GitHubActivity.Find.Infrastructure.Options;

public record GitHubActivityOptions
{
    public const string SectionName = "GitHubActivity";

    [Required]
    public string Username { get; init; } = string.Empty;

    public string Token { get; init; } = string.Empty;

    [Required]
    public string Endpoint { get; init; } = string.Empty;

    [Required]
    public string UserAgent { get; init; } = string.Empty;

    [Range(1, 12)]
    public int Months { get; init; } = 6;

    [Range(1, 1440)]
    public int CacheMinutes { get; init; } = 60;
}
