using Microsoft.EntityFrameworkCore;

namespace RiverBooks.Books;

internal class BookService : IBookService
{
  private readonly IBookRepository _bookRepository;

  public BookService(IBookRepository bookRepository)
  {
    _bookRepository = bookRepository;
  }

  public async Task<bool> CreateBookAsync(BookDto newBook)
  {
    if (await _bookRepository.GetByIdAsync(newBook.Id) is not null)
      return false;

    var book = new Book(newBook.Id, newBook.Title, newBook.Author, newBook.Price);

    await _bookRepository.AddAsync(book);
    try
    {
      await _bookRepository.SaveChangesAsync();
    }
    catch (DbUpdateException)
    {
      return false;
    }

    return true;
  }

  public async Task DeleteBookAsync(Guid id)
  {
    var bookToDelete = await _bookRepository.GetByIdAsync(id);

    if (bookToDelete is not null)
    {
      await _bookRepository.DeleteAsync(bookToDelete);
      await _bookRepository.SaveChangesAsync();
    }
  }

  public async Task<BookDto?> GetBookByIdAsync(Guid id)
  {
    var book = await _bookRepository.GetByIdAsync(id);

    if (book is null) return null;

    return new BookDto(book.Id, book.Title, book.Author, book.Price);
  }

  public async Task<List<BookDto>> ListBooksAsync()
  {
    var books = (await _bookRepository.ListAsync())
      .Select(book => new BookDto(book.Id, book.Title, book.Author, book.Price))
      .ToList();

    return books;
  }

  public async Task<bool> UpdateBookPriceAsync(Guid bookId, decimal newPrice)
  {
    // validate the price

    var book = await _bookRepository.GetByIdAsync(bookId);

    if (book is null) return false;

    book.UpdatePrice(newPrice);
    await _bookRepository.SaveChangesAsync();
    return true;
  }
}
