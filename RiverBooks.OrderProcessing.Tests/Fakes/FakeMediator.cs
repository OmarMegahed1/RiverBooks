using MediatR;

namespace RiverBooks.OrderProcessing.Tests.Fakes;

internal sealed class FakeMediator(Func<object, object> respondTo) : IMediator
{
  public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    => Task.FromResult((TResponse)respondTo(request));

  public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default)
    where TRequest : IRequest
    => throw new NotImplementedException();

  public Task<object?> Send(object request, CancellationToken cancellationToken = default)
    => Task.FromResult<object?>(respondTo(request));

  public Task Publish(object notification, CancellationToken cancellationToken = default)
    => throw new NotImplementedException();

  public Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default)
    where TNotification : INotification
    => throw new NotImplementedException();

  public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request,
    CancellationToken cancellationToken = default)
    => throw new NotImplementedException();

  public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default)
    => throw new NotImplementedException();
}
