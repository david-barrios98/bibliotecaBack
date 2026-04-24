using Application.Abstractions;
using Application.Abstractions.Books;
using Application.Common.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Hosting;

namespace Application.Features.Books.Commands
{
    public sealed class DeleteBookHandler(IBookRepository repo, IUnitOfWork uow, IWebHostEnvironment env)
        : IRequestHandler<DeleteBookCommand>
    {
        public async Task Handle(DeleteBookCommand request, CancellationToken ct)
        {
            var book = await repo.GetByIdAsync(request.Id, ct);
            if (book == null) throw new NotFoundAppException("Libro no encontrado");

            // 1. Borrar archivo físico si existe (sin WebRootPath no hay ruta física; no fallar)
            if (!string.IsNullOrEmpty(env.WebRootPath) &&
                !string.IsNullOrEmpty(book.CoverImagePath))
            {
                var filePath = Path.Combine(env.WebRootPath, book.CoverImagePath);
                if (File.Exists(filePath)) File.Delete(filePath);
            }

            // 2. Borrar de la base de datos
            await uow.BeginAsync(ct);
            try
            {
                await repo.DeleteAsync(book, ct);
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
