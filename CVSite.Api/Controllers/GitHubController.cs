using CVSite.Service.Models;
using CVSite.Service.Services;
using Microsoft.AspNetCore.Mvc;
using Octokit;

namespace CVSite.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GitHubController : ControllerBase
{
    private readonly IGitHubService _gitHubService;

    public GitHubController(IGitHubService gitHubService)
    {
        _gitHubService = gitHubService;
    }

    [HttpGet("portfolio")]
    public async Task<ActionResult<List<RepositoryInfo>>> GetPortfolio()
    {
        try
        {
            var portfolio = await _gitHubService.GetPortfolioAsync();
            return Ok(portfolio);
        }
        catch (RateLimitExceededException)
        {
            return StatusCode(StatusCodes.Status429TooManyRequests, "GitHub rate limit exceeded");
        }
        catch (AuthorizationException)
        {
            return StatusCode(StatusCodes.Status401Unauthorized, "GitHub token is invalid or missing");
        }
    }

    [HttpGet("search")]
    public async Task<ActionResult<List<SearchResultItem>>> SearchRepositories(
        [FromQuery] string? name,
        [FromQuery] string? language,
        [FromQuery] string? user)
    {
        if (string.IsNullOrWhiteSpace(name) && string.IsNullOrWhiteSpace(language) && string.IsNullOrWhiteSpace(user))
        {
            return BadRequest("At least one search parameter is required");
        }

        try
        {
            var result = await _gitHubService.SearchRepositoriesAsync(name, language, user);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (RateLimitExceededException)
        {
            return StatusCode(StatusCodes.Status429TooManyRequests, "GitHub rate limit exceeded");
        }
    }
}
