using System;
using System.Collections.Generic;
using System.Text;
using Application.Abstractions.Authors;
using Application.DTOs.Authors;
using MediatR;

namespace Application.Features.Authors.Queries
{
    public sealed class GetAuthorByIdHandler(IAuthorQueries queries)
        : IRequestHandler<GetAuthorByIdQuery, AuthorResponseDto?>
    {
        public async Task<AuthorResponseDto?> Handle(GetAuthorByIdQuery request, CancellationToken ct)
        {
            var entity = await queries.GetAuthorByIdAsync(request.Id, ct);

            if (entity is null) return null;

            return new AuthorResponseDto
            {
                Id = entity.Id,
                Name = entity.Name,
                LastName = entity.LastName,
                Email = entity.Email,
                BirthDate = entity.BirthDate,
                CountryId = entity.CountryId,
                CountryCode = entity.Country?.Code,
                Country = entity.Country?.Name ?? string.Empty,
                Biography = entity.Biography
            };
        }
    }
}
