namespace RiverBooks.Books;

internal interface IBookService
{
  Task<List<BookDto>> ListBooksAsync();
  Task<BookDto?> GetBookByIdAsync(Guid id);
  Task<bool> CreateBookAsync(BookDto newBook);
  Task DeleteBookAsync(Guid id);
  Task<bool> UpdateBookPriceAsync(Guid bookId, decimal newPrice);
}
