using Application.Abstractions;
using Application.Abstractions.Books;
using Application.DTOs.Books;
using Domain.Entities;
using MediatR;

namespace Application.Features.Books.Commands;

public sealed record UpdateBookCopyCommand(int BookId, int CopyId, UpdateBookCopyRequestDto Request)
    : IRequest<BookCopyResponseDto>;

public sealed class UpdateBookCopyHandler(IBookRepository books, IUnitOfWork uow)
    : IRequestHandler<UpdateBookCopyCommand, BookCopyResponseDto>
{
    public async Task<BookCopyResponseDto> Handle(UpdateBookCopyCommand request, CancellationToken ct)
    {
        await uow.BeginAsync(ct);
        try
        {
            BookCopyEntity copy = await books.UpdateBookCopyAsync(
                request.BookId,
                request.CopyId,
                request.Request.CopyCode,
                ct);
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
