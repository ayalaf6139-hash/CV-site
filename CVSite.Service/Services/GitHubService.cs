using CVSite.Service.Models;
using Microsoft.Extensions.Options;
using Octokit;

namespace CVSite.Service.Services;

public class GitHubService : IGitHubService
{
    private readonly GitHubClient _client;
    private readonly GitHubOptions _options;

    public GitHubService(IOptions<GitHubOptions> options)
    {
        _options = options.Value;
        _client = new GitHubClient(new ProductHeaderValue("CVSite"));

        if (!string.IsNullOrWhiteSpace(_options.Token))
        {
            _client.Credentials = new Credentials(_options.Token);
        }
    }

    public async Task<List<RepositoryInfo>> GetPortfolioAsync()
    {
        var repositories = await _client.Repository.GetAllForUser(_options.UserName);
        var tasks = repositories.Select(BuildRepositoryInfoAsync);
        var result = await Task.WhenAll(tasks);
        return result.OrderByDescending(r => r.LastCommitDate ?? r.UpdatedAt).ToList();
    }

    private async Task<RepositoryInfo> BuildRepositoryInfoAsync(Repository repo)
    {
        var languagesTask = GetLanguagesAsync(repo.Id);
        var lastCommitTask = GetLastCommitAsync(repo.Id);
        var pullRequestsTask = GetPullRequestsCountAsync(repo.Id);

        await Task.WhenAll(languagesTask, lastCommitTask, pullRequestsTask);

        var lastCommit = lastCommitTask.Result;

        return new RepositoryInfo
        {
            Id = repo.Id,
            Name = repo.Name,
            Description = repo.Description,
            HtmlUrl = repo.HtmlUrl,
            Homepage = string.IsNullOrWhiteSpace(repo.Homepage) ? null : repo.Homepage,
            Languages = languagesTask.Result,
            LastCommitDate = lastCommit?.Commit.Committer.Date,
            LastCommitMessage = lastCommit?.Commit.Message,
            Stars = repo.StargazersCount,
            Forks = repo.ForksCount,
            PullRequestsCount = pullRequestsTask.Result,
            CreatedAt = repo.CreatedAt,
            UpdatedAt = repo.UpdatedAt
        };
    }

    private async Task<Dictionary<string, long>> GetLanguagesAsync(long repoId)
    {
        var languages = await _client.Repository.GetAllLanguages(repoId);
        return languages.ToDictionary(l => l.Name, l => l.NumberOfBytes);
    }

    private async Task<GitHubCommit?> GetLastCommitAsync(long repoId)
    {
        try
        {
            var commits = await _client.Repository.Commit.GetAll(repoId, new ApiOptions { PageSize = 1, PageCount = 1 });
            return commits.FirstOrDefault();
        }
        catch (ApiException)
        {
            return null;
        }
    }

    private async Task<int> GetPullRequestsCountAsync(long repoId)
    {
        var request = new PullRequestRequest { State = ItemStateFilter.All };
        var pullRequests = await _client.PullRequest.GetAllForRepository(repoId, request);
        return pullRequests.Count;
    }

    public async Task<List<SearchResultItem>> SearchRepositoriesAsync(string? repoName, string? language, string? userName)
    {
        var request = string.IsNullOrWhiteSpace(repoName)
            ? new SearchRepositoriesRequest()
            : new SearchRepositoriesRequest(repoName) { In = new[] { InQualifier.Name } };

        if (!string.IsNullOrWhiteSpace(language))
        {
            request.Language = ParseLanguage(language);
        }

        if (!string.IsNullOrWhiteSpace(userName))
        {
            request.User = userName;
        }

        request.SortField = RepoSearchSort.Stars;
        request.Order = SortDirection.Descending;
        request.PerPage = 50;

        var result = await _client.Search.SearchRepo(request);

        return result.Items.Select(r => new SearchResultItem
        {
            Name = r.Name,
            FullName = r.FullName,
            Owner = r.Owner.Login,
            Description = r.Description,
            Language = r.Language,
            Stars = r.StargazersCount,
            HtmlUrl = r.HtmlUrl,
            UpdatedAt = r.UpdatedAt
        }).ToList();
    }

    private static Language ParseLanguage(string language)
    {
        var normalized = language.Trim()
            .Replace("#", "Sharp")
            .Replace("++", "PlusPlus")
            .Replace(" ", string.Empty)
            .Replace("-", string.Empty);

        if (Enum.TryParse<Language>(normalized, true, out var parsed))
        {
            return parsed;
        }

        throw new ArgumentException($"Unknown language: {language}");
    }

    public async Task<DateTimeOffset?> GetLastUserActivityAsync()
    {
        var events = await _client.Activity.Events.GetAllUserPerformed(
            _options.UserName,
            new ApiOptions { PageSize = 1, PageCount = 1 });

        return events.FirstOrDefault()?.CreatedAt;
    }
}
