using Application.Abstractions;
using Application.Abstractions.Books;
using Application.DTOs.Books;
using Domain.Entities;
using MediatR;

namespace Application.Features.Books.Commands;

public sealed record AddBookCopyCommand(int BookId, AddBookCopyRequestDto Request) : IRequest<BookCopyResponseDto>;

public sealed class AddBookCopyHandler(IBookRepository books, IUnitOfWork uow)
    : IRequestHandler<AddBookCopyCommand, BookCopyResponseDto>
{
    public async Task<BookCopyResponseDto> Handle(AddBookCopyCommand request, CancellationToken ct)
    {
        await uow.BeginAsync(ct);
        try
        {
            BookCopyEntity copy = await books.AddBookCopyAsync(request.BookId, request.Request.CopyCode, ct);
            await uow.CommitAsync(ct);
            return new BookCopyResponseDto(copy.Id, copy.BookId, copy.CopyNumber, copy.CopyCode);
        }
        catch
        {
            await uow.RollbackAsync(ct);
            throw;
        }
    }
}
