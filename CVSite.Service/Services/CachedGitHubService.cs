using CVSite.Service.Models;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace CVSite.Service.Services;

public class CachedGitHubService : IGitHubService
{
    private const string PortfolioCacheKey = "portfolio";

    private readonly IGitHubService _inner;
    private readonly IMemoryCache _cache;
    private readonly GitHubOptions _options;

    public CachedGitHubService(IGitHubService inner, IMemoryCache cache, IOptions<GitHubOptions> options)
    {
        _inner = inner;
        _cache = cache;
        _options = options.Value;
    }

    public async Task<List<RepositoryInfo>> GetPortfolioAsync()
    {
        if (_cache.TryGetValue(PortfolioCacheKey, out CachedPortfolio? cached) && cached != null)
        {
            var lastActivity = await _inner.GetLastUserActivityAsync();

            if (lastActivity == null || lastActivity <= cached.FetchedAt)
            {
                return cached.Repositories;
            }

            _cache.Remove(PortfolioCacheKey);
        }

        var fetchedAt = DateTimeOffset.UtcNow;
        var repositories = await _inner.GetPortfolioAsync();

        var cacheOptions = new MemoryCacheEntryOptions()
            .SetAbsoluteExpiration(TimeSpan.FromMinutes(_options.CacheMinutes));

        _cache.Set(PortfolioCacheKey, new CachedPortfolio(repositories, fetchedAt), cacheOptions);

        return repositories;
    }

    public Task<List<SearchResultItem>> SearchRepositoriesAsync(string? repoName, string? language, string? userName)
    {
        return _inner.SearchRepositoriesAsync(repoName, language, userName);
    }

    public Task<DateTimeOffset?> GetLastUserActivityAsync()
    {
        return _inner.GetLastUserActivityAsync();
    }

    private record CachedPortfolio(List<RepositoryInfo> Repositories, DateTimeOffset FetchedAt);
}
