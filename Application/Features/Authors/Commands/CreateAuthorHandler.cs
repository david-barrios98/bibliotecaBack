using Application.DTOs.Authors;
using Application.Abstractions;
using Application.Abstractions.Authors;
using Application.Abstractions.Lookups;
using Application.Common.Exceptions;
using Domain.Entities;
using MediatR;
using System;

namespace Application.Features.Authors.Commands;

public sealed class CreateAuthorHandler(
    IAuthorRepository repo,
    ILookupRepository lookups,
    IUnitOfWork uow) : IRequestHandler<CreateAuthorCommand, AuthorResponseDto>
{
    public async Task<AuthorResponseDto> Handle(CreateAuthorCommand request, CancellationToken ct)
    {
        var country = await lookups.GetCountryByIdAsync(request.Request.CountryId, ct);
        if (country is null)
            throw new NotFoundAppException("País no encontrado.");

        var entity = new AuthorEntity
        {
            Name = request.Request.Name,
            LastName = request.Request.LastName,
            Email = request.Request.Email,
            BirthDate = request.Request.BirthDate,
            CountryId = country.Id,
            Biography = request.Request.Biography,
            IsActive = true,
            CreateDate = DateTime.UtcNow
        };

        await uow.BeginAsync(ct);
        try
        {
            await repo.AddAuthorAsync(entity, ct);
            await uow.CommitAsync(ct);
        }
        catch
        {
            await uow.RollbackAsync(ct);
            throw;
        }

        return new AuthorResponseDto
        {
            Id = entity.Id,
            Name = entity.Name,
            LastName = entity.LastName,
            Email = entity.Email,
            BirthDate = entity.BirthDate,
            Country = country.Name,
            Biography = entity.Biography 
        };
    }
}

