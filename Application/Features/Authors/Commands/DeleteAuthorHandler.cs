using Application.Abstractions;
using Application.Abstractions.Authors;
using Application.Common.Exceptions;
using MediatR;
using System;

namespace Application.Features.Authors.Commands
{
    public sealed class DeleteAuthorHandler(IAuthorRepository repo, IUnitOfWork uow)
        : IRequestHandler<DeleteAuthorCommand>
    {
        public async Task Handle(DeleteAuthorCommand request, CancellationToken ct)
        {
            var author = await repo.GetAuthorWithBooksAsync(request.Id, ct);

            if (author is null || !author.IsActive) throw new NotFoundAppException("Autor no existe");

            if (author.Books != null && author.Books.Any())
            {
                throw new ConflictAppException("No se puede eliminar un autor que tiene libros asociados.");
            }

            author.IsActive = false;
            author.DeleteDate = DateTime.UtcNow;

            await uow.BeginAsync(ct);
            try
            {
                await repo.UpdateAuthorAsync(author, ct);
                await uow.CommitAsync(ct);
            }
            catch
            {
                await uow.RollbackAsync(ct);
                throw;
            }
        }
    }
}
