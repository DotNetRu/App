using System.Net;
using DotNetRu.FeedService;
using DotNetRu.FeedService.Tests;
using Microsoft.Extensions.Logging.Abstractions;

await StorageChecks.RunAsync();
Console.WriteLine("OK  Object Storage HTTP, IAM, JSON, access failures and conditional writes");

await VkFeedChecks.RunAsync();
Console.WriteLine("OK  VK wall requests, mobile post mapping and fallback on incomplete refresh");

var clock = new TestClock();
var data = new InMemoryFeedStorage();
var source = new TestFeed();
FeedCache Open(IFeedStorage storage) => new(storage, source, clock, NullLogger<FeedCache>.Instance);
var cache = Open(data);

var first = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => cache.GetAsync(default)));
Check(first.Count(x => x.Status == "MISS") == 1 && first.Count(x => x.Status == "HIT") == 9, "first fill");
Check(source.Calls == 1 && first[0].Feed!.Posts.Any(p => p.CommunityGroupId == "DotNetRu"), "single refresh");
clock.Advance(TimeSpan.FromMinutes(59));
Check((await Open(data).GetAsync(default)).Status == "HIT", "reuse after restart");
clock.Advance(TimeSpan.FromMinutes(1));
var refreshed = await cache.GetAsync(default);
Check(refreshed.Status == "REFRESH" && source.Calls == 2, "one-hour expiry");
Console.WriteLine("OK  Concurrent readers, cold start and one-hour expiry");

clock.Advance(TimeSpan.FromHours(1));
source.Empty = true;
var stale = await cache.GetAsync(default);
Check(stale.Status == "STALE" && stale.Feed == refreshed.Feed, "empty upstream");
source.Fail = true;
clock.Advance(TimeSpan.FromSeconds(20));
Check((await cache.GetAsync(default)).Status == "STALE" && source.Calls == 3, "retry cooldown");
clock.Advance(TimeSpan.FromSeconds(11));
Check((await cache.GetAsync(default)).Feed == refreshed.Feed && source.Calls == 4, "retry despite incoming requests");
Check((await Open(data).GetAsync(default)).Feed == refreshed.Feed, "failed upstream after restart");
Check((await Open(new InMemoryFeedStorage()).GetAsync(default)).Feed == null, "error with no cache");
source.Version = "different-source";
Check((await Open(data).GetAsync(default)).Feed == null, "do not serve mock posts from the real source");
source.Empty = source.Fail = false;
clock.Advance(TimeSpan.FromSeconds(31));
Check((await cache.GetAsync(default)).Status == "REFRESH", "recovery");
Console.WriteLine("OK  Empty and failed sources, retry delay, source isolation and recovery");

var race = new CompetingWriter((await data.ReadAsync(default))!);
var result = await Open(race).GetAsync(default);
Check(result.Status == "HIT" && result.Feed == race.Winner, "lost ETag race");
Console.WriteLine("OK  Concurrent instances accept the winning write");

static void Check(bool condition, string name)
{
    if (!condition)
    {
        throw new InvalidOperationException(name);
    }
}

internal sealed class TestClock : TimeProvider
{
    private DateTimeOffset now = DateTimeOffset.UnixEpoch;
    public override DateTimeOffset GetUtcNow() => now;
    public void Advance(TimeSpan span) => now += span;
}

internal sealed class TestFeed : IFeedSource
{
    public int Calls { get; private set; }
    public bool Empty { get; set; }
    public bool Fail { get; set; }
    public string Version { get; set; } = "test";

    public async Task<IReadOnlyList<FeedPost>> GetPostsAsync(CancellationToken cancellationToken)
    {
        Calls++;
        await Task.Yield();
        if (Fail)
        {
            throw new HttpRequestException("Simulated outage");
        }

        return Empty ? [] : await new MockVkFeed().GetPostsAsync(cancellationToken);
    }
}

internal sealed class CompetingWriter(StoredFeed winner) : IFeedStorage
{
    public StoredFeed Winner { get; } = winner with { ETag = "winner" };
    private bool written;

    public Task<StoredFeed?> ReadAsync(CancellationToken cancellationToken) =>
        Task.FromResult(written ? Winner : null);

    public Task WriteAsync(StoredFeed feed, string? expectedETag, CancellationToken cancellationToken)
    {
        written = true;
        throw new HttpRequestException("Lost race", null, HttpStatusCode.PreconditionFailed);
    }
}
