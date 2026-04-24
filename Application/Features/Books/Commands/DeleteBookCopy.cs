using Application.Abstractions;
using Application.Abstractions.Books;
using MediatR;

namespace Application.Features.Books.Commands;

public sealed record DeleteBookCopyCommand(int BookId, int CopyId) : IRequest;

public sealed class DeleteBookCopyHandler(IBookRepository books, IUnitOfWork uow) : IRequestHandler<DeleteBookCopyCommand>
{
    public async Task Handle(DeleteBookCopyCommand request, CancellationToken ct)
    {
        await uow.BeginAsync(ct);
        try
        {
            await books.DeleteBookCopyAsync(request.BookId, request.CopyId, ct);
            await uow.CommitAsync(ct);
        }
        catch
        {
            await uow.RollbackAsync(ct);
            throw;
        }
    }
}
