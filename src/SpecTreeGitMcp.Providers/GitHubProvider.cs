using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

using SpecTreeGitMcp.Git;

namespace SpecTreeGitMcp.Providers;

/// <summary>
/// GitHub REST provider. Auth: token from an environment variable (default GITHUB_TOKEN).
/// Owner/repo are resolved from the repo alias's origin remote. dryRun reports the
/// request that would be sent without performing HTTP.
/// </summary>
public sealed class GitHubProvider : IGitProvider
{
    public const string DefaultApiBase = "https://api.github.com";
    public const string DefaultTokenEnvVar = "GITHUB_TOKEN";

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private static readonly string[] RemoteGetUrlArgs = ["remote", "get-url", "origin"];
    private static readonly Regex HttpsRemote = new(@"^https://github\.com/([^/]+)/([^/]+?)(?:\.git)?/?$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex SshRemote = new(@"^git@github\.com:([^/]+)/([^/]+?)(?:\.git)?$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private readonly HttpClient _http;
    private readonly GitOperations _git;
    private readonly string _apiBase;
    private readonly string _tokenEnvVar;

    public GitHubProvider(HttpClient http, GitOperations git, string apiBase = DefaultApiBase, string tokenEnvVar = DefaultTokenEnvVar)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(git);
        ArgumentException.ThrowIfNullOrWhiteSpace(apiBase);
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenEnvVar);
        _http = http;
        _git = git;
        _apiBase = apiBase.TrimEnd('/');
        _tokenEnvVar = tokenEnvVar;
    }

    public string Kind => "github";

    public static bool TryParseOwnerRepo(string remoteUrl, out string owner, out string repo)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(remoteUrl);
        var https = HttpsRemote.Match(remoteUrl);
        if (https.Success)
        {
            owner = https.Groups[1].Value;
            repo = https.Groups[2].Value;
            return true;
        }

        var ssh = SshRemote.Match(remoteUrl);
        if (ssh.Success)
        {
            owner = ssh.Groups[1].Value;
            repo = ssh.Groups[2].Value;
            return true;
        }

        owner = string.Empty;
        repo = string.Empty;
        return false;
    }

    public async Task<PrInfo> CreatePullRequestAsync(string repo, string headBranch, string baseBranch, string title, string body, bool dryRun, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        ArgumentException.ThrowIfNullOrWhiteSpace(headBranch);
        ArgumentException.ThrowIfNullOrWhiteSpace(baseBranch);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        var (owner, repoName) = await ResolveOwnerRepoAsync(repo, cancellationToken).ConfigureAwait(false);
        var payload = new { title, head = headBranch, @base = baseBranch, body = body ?? string.Empty, draft = false };
        if (dryRun)
        {
            return new PrInfo(0, title, "dry-run", $"{_apiBase}/repos/{owner}/{repoName}/pulls (POST, head={headBranch}, base={baseBranch})", headBranch, baseBranch);
        }

        using var request = NewRequest(HttpMethod.Post, $"/repos/{owner}/{repoName}/pulls");
        request.Content = JsonContent.Create(payload, options: JsonOptions);
        using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"GitHub PR create failed: {(int)response.StatusCode} {response.ReasonPhrase}: {Truncate(json)}");
        }

        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        return new PrInfo(
            root.GetProperty("number").GetInt32(),
            root.GetProperty("title").GetString() ?? title,
            root.GetProperty("state").GetString() ?? "open",
            root.GetProperty("html_url").GetString() ?? string.Empty,
            root.GetProperty("head").GetProperty("ref").GetString() ?? headBranch,
            root.GetProperty("base").GetProperty("ref").GetString() ?? baseBranch);
    }

    public async Task<IReadOnlyList<PrInfo>> ListPullRequestsAsync(string repo, string state, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        ArgumentException.ThrowIfNullOrWhiteSpace(state);
        var (owner, repoName) = await ResolveOwnerRepoAsync(repo, cancellationToken).ConfigureAwait(false);
        using var request = NewRequest(HttpMethod.Get, $"/repos/{owner}/{repoName}/pulls?state={Uri.EscapeDataString(state)}&per_page=30");
        using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"GitHub PR list failed: {(int)response.StatusCode} {response.ReasonPhrase}: {Truncate(json)}");
        }

        using var doc = JsonDocument.Parse(json);
        var list = new List<PrInfo>();
        foreach (var item in doc.RootElement.EnumerateArray())
        {
            list.Add(new PrInfo(
                item.GetProperty("number").GetInt32(),
                item.GetProperty("title").GetString() ?? string.Empty,
                item.GetProperty("state").GetString() ?? string.Empty,
                item.GetProperty("html_url").GetString() ?? string.Empty,
                item.GetProperty("head").GetProperty("ref").GetString() ?? string.Empty,
                item.GetProperty("base").GetProperty("ref").GetString() ?? string.Empty));
        }

        return list;
    }

    public async Task<IReadOnlyList<CheckInfo>> GetPullRequestChecksAsync(string repo, int prNumber, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repo);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(prNumber);

        var (owner, repoName) = await ResolveOwnerRepoAsync(repo, cancellationToken).ConfigureAwait(false);
        using var request = NewRequest(HttpMethod.Get, $"/repos/{owner}/{repoName}/pulls/{prNumber}/check-runs?per_page=30");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"GitHub check-runs failed: {(int)response.StatusCode} {response.ReasonPhrase}: {Truncate(json)}");
        }

        using var doc = JsonDocument.Parse(json);
        var list = new List<CheckInfo>();
        foreach (var item in doc.RootElement.GetProperty("check_runs").EnumerateArray())
        {
            list.Add(new CheckInfo(
                item.GetProperty("name").GetString() ?? string.Empty,
                item.GetProperty("status").GetString() ?? string.Empty,
                item.TryGetProperty("conclusion", out var c) && c.ValueKind == JsonValueKind.String ? c.GetString() : null,
                item.GetProperty("html_url").GetString() ?? string.Empty));
        }

        return list;
    }

    private async Task<(string Owner, string Repo)> ResolveOwnerRepoAsync(string repo, CancellationToken cancellationToken)
    {
        var remote = await _git.RunRawAsync(repo, RemoteGetUrlArgs, cancellationToken).ConfigureAwait(false);
        if (!remote.Success || string.IsNullOrWhiteSpace(remote.StdOut))
        {
            throw new InvalidOperationException($"repo '{repo}' has no origin remote with a URL");
        }

        if (!TryParseOwnerRepo(remote.StdOut.Trim(), out var owner, out var repoName))
        {
            throw new InvalidOperationException($"origin remote is not a GitHub URL: {remote.StdOut.Trim()}");
        }

        return (owner, repoName);
    }

    private HttpRequestMessage NewRequest(HttpMethod method, string path)
    {
        var token = Environment.GetEnvironmentVariable(_tokenEnvVar);
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new InvalidOperationException($"environment variable {_tokenEnvVar} is not set; cannot authenticate to GitHub");
        }

        var request = new HttpRequestMessage(method, $"{_apiBase}{path}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue("spectree-git-mcp", "0.7.0"));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        request.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
        return request;
    }

    private static string Truncate(string text) => text.Length <= 400 ? text : text[..400] + "...";
}