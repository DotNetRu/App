using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DotNetRu.FeedService;

internal interface IFeedSource
{
    string Version { get; }
    Task<IReadOnlyList<FeedPost>> GetPostsAsync(CancellationToken cancellationToken);
}

internal sealed record StoredFeed(DateTimeOffset UpdatedAt, IReadOnlyList<FeedPost> Posts)
{
    public string? Source { get; init; }
    [JsonIgnore] public string? ETag { get; init; }
}

internal interface IFeedStorage
{
    Task<StoredFeed?> ReadAsync(CancellationToken cancellationToken);
    Task WriteAsync(StoredFeed feed, string? expectedETag, CancellationToken cancellationToken);
}

internal sealed class InMemoryFeedStorage : IFeedStorage
{
    private StoredFeed? current;

    public Task<StoredFeed?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(current);

    public Task WriteAsync(StoredFeed feed, string? expectedETag, CancellationToken cancellationToken)
    {
        current = feed;
        return Task.CompletedTask;
    }
}

internal sealed class FeedCache(IFeedStorage storage, IFeedSource source, TimeProvider clock, ILogger<FeedCache> logger)
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private DateTimeOffset retryAfter;
    private StoredFeed? lastGood;

    public string Source => source.Version;

    public async Task<(StoredFeed? Feed, string Status)> GetAsync(CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            if (clock.GetUtcNow() < retryAfter)
            {
                return PreviousResult();
            }

            var stored = await storage.ReadAsync(cancellationToken);
            if (IsUsable(stored))
            {
                lastGood = stored;
                if (clock.GetUtcNow() - stored!.UpdatedAt < TimeSpan.FromHours(1))
                {
                    return (stored, "HIT");
                }
            }

            var posts = await source.GetPostsAsync(cancellationToken);
            if (posts.Count == 0)
            {
                logger.LogWarning("Skipping an empty feed from {Source}", Source);
                return Fallback();
            }

            var next = new StoredFeed(clock.GetUtcNow(), posts) { Source = Source };
            try
            {
                await storage.WriteAsync(next, stored?.ETag, cancellationToken);
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.PreconditionFailed)
            {
                // Another instance refreshed the same object first.
                var winner = await storage.ReadAsync(cancellationToken);
                if (!IsUsable(winner))
                {
                    return Fallback();
                }

                lastGood = winner;
                return (winner, "HIT");
            }

            lastGood = next;
            return (next, stored is null ? "MISS" : "REFRESH");
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested &&
            ex is HttpRequestException or OperationCanceledException or JsonException or IOException)
        {
            logger.LogWarning("Feed refresh failed with {Error} ({Status})",
                ex.GetType().Name, (ex as HttpRequestException)?.StatusCode);
            return Fallback();
        }
        finally
        {
            gate.Release();
        }
    }

    private bool IsUsable(StoredFeed? feed) => feed is { Posts.Count: > 0 } && feed.Source == Source;

    private (StoredFeed? Feed, string Status) Fallback()
    {
        retryAfter = clock.GetUtcNow().AddSeconds(30);
        return PreviousResult();
    }

    private (StoredFeed? Feed, string Status) PreviousResult() =>
        IsUsable(lastGood) ? (lastGood, "STALE") : (null, "ERROR");
}
