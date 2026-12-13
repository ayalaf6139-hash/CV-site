namespace CVSite.Service.Models;

public class RepositoryInfo
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string HtmlUrl { get; set; } = string.Empty;
    public string? Homepage { get; set; }
    public Dictionary<string, long> Languages { get; set; } = new();
    public DateTimeOffset? LastCommitDate { get; set; }
    public string? LastCommitMessage { get; set; }
    public int Stars { get; set; }
    public int Forks { get; set; }
    public int PullRequestsCount { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
