using FastEndpoints;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace RiverBooks.OrderProcessing.Endpoints;

/// <summary>
/// Used for testing only
/// </summary>
internal class FlushCache : EndpointWithoutRequest
{
  private readonly IDatabase _db;
  private readonly ILogger<FlushCache> _logger;

  public FlushCache(IDatabase db, ILogger<FlushCache> logger)
  {
    _db = db;
    _logger = logger;
  }

  public override void Configure()
  {
    Post("/flushcache");
    Roles("Staff");
  }

  public override async Task HandleAsync(
    CancellationToken ct = default)
  {
    await _db.ExecuteAsync("FLUSHDB");
    _logger.LogWarning("FLUSHED CACHE FOR {db}", "REDIS");
  }
}


