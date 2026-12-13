using CVSite.Service.Models;

namespace CVSite.Service.Services;

public interface IGitHubService
{
    Task<List<RepositoryInfo>> GetPortfolioAsync();
    Task<List<SearchResultItem>> SearchRepositoriesAsync(string? repoName, string? language, string? userName);
    Task<DateTimeOffset?> GetLastUserActivityAsync();
}
