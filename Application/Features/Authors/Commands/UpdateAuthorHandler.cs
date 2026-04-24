using Application.Abstractions;
using Application.Abstractions.Authors;
using Application.Abstractions.Lookups;
using Application.Common.Exceptions;
using MediatR;
using System;

namespace Application.Features.Authors.Commands
{
    public sealed class UpdateAuthorHandler(IAuthorRepository repo, ILookupRepository lookups, IUnitOfWork uow)
        : IRequestHandler<UpdateAuthorCommand>
    {
        public async Task Handle(UpdateAuthorCommand request, CancellationToken ct)
        {
            var author = await repo.GetByIdAsync(request.Id, ct);
            if (author is null || !author.IsActive)
                throw new NotFoundAppException("Autor no encontrado");

            var country = await lookups.GetCountryByIdAsync(request.Request.CountryId, ct);
            if (country is null)
                throw new NotFoundAppException("País no encontrado.");

            author.Name = request.Request.Name;
            author.LastName = request.Request.LastName;
            author.Email = request.Request.Email;
            author.BirthDate = request.Request.BirthDate;
            author.CountryId = country.Id;
            author.Biography = request.Request.Biography;
            author.UpdateDate = DateTime.UtcNow;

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
