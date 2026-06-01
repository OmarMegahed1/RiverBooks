using FastEndpoints;

using Microsoft.AspNetCore.Http;

namespace RiverBooks.Books.Endpoints;

internal class Create(IBookService bookService) :
  Endpoint<CreateBookRequest, BookDto>
{
  private readonly IBookService _bookService = bookService;

  public override void Configure()
  {
    Post("/books");
    AllowAnonymous();
  }

  public override async Task HandleAsync(CreateBookRequest request,
    CancellationToken ct)
  {
    var newBookDto = new BookDto(request.Id ?? Guid.NewGuid(),
      request.Title,
      request.Author,
      request.Price);

    if (!await _bookService.CreateBookAsync(newBookDto))
    {
      await SendAsync(newBookDto, StatusCodes.Status409Conflict, cancellation: ct);
      return;
    }

    await SendCreatedAtAsync<GetById>(new { newBookDto.Id },
      newBookDto);
  }
}
