using MediatR;

namespace RiverBooks.Payments.Tests.Fakes;

/// <summary>
/// Mediator stub that dispatches cross-module requests to a caller-supplied
/// responder (used for the Order lookup and User lookup seams) and records
/// published notifications.
/// </summary>
internal sealed class FakeMediator(Func<object, object> respondTo) : IMediator
{
  /// <summary>Notifications published through this mediator, in order.</summary>
  public List<object> PublishedNotifications { get; } = new();

  public Task<TResponse> Send<TResponse>(IRequest<TResponse> request,
    CancellationToken cancellationToken = default)
    => Task.FromResult((TResponse)respondTo(request));

  public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default)
    where TRequest : IRequest
    => throw new NotImplementedException();

  public Task<object?> Send(object request, CancellationToken cancellationToken = default)
    => Task.FromResult<object?>(respondTo(request));

  public Task Publish(object notification, CancellationToken cancellationToken = default)
  {
    PublishedNotifications.Add(notification);
    return Task.CompletedTask;
  }

  public Task Publish<TNotification>(TNotification notification,
    CancellationToken cancellationToken = default)
    where TNotification : INotification
  {
    PublishedNotifications.Add(notification);
    return Task.CompletedTask;
  }

  public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request,
    CancellationToken cancellationToken = default)
    => throw new NotImplementedException();

  public IAsyncEnumerable<object?> CreateStream(object request,
    CancellationToken cancellationToken = default)
    => throw new NotImplementedException();
}
