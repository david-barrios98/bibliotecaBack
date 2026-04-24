using Application.Abstractions;
using Application.Abstractions.Books;
using Application.Abstractions.Loans;
using Application.Abstractions.Persons;
using Application.Common.Results;
using Application.DTOs.Loans;
using Domain.Entities;
using MediatR;

namespace Application.Features.Loans.Commands;

public sealed class CreateLoanHandler(
    ILoanRepository loanRepo,
    IBookQueries bookRepo,
    IPersonRepository personRepo,
    IUnitOfWork uow) : IRequestHandler<CreateLoanCommand, Result<LoanResponseDto>>
{
    public async Task<Result<LoanResponseDto>> Handle(CreateLoanCommand request, CancellationToken ct)
    {
        var bookExists = await bookRepo.GetBookByIdAsync(request.BookId, ct);
        if (bookExists == null)
            return Result<LoanResponseDto>.NotFound($"El libro con ID {request.BookId} no existe.");

        var person = await personRepo.GetByIdAsync(request.PersonId, ct);
        if (person is null)
            return Result<LoanResponseDto>.NotFound($"La persona con ID {request.PersonId} no existe o está inactiva.");

        if (request.LoanDate > request.DueDate)
            return Result<LoanResponseDto>.Conflict("La fecha de préstamo no puede ser posterior a la fecha de entrega.");

        LoanEntity? persisted = null;

        await uow.BeginAsync(ct);
        try
        {
            var copyId = await loanRepo.GetAvailableCopyIdAsync(request.BookId, ct);
            if (copyId is null)
                return Result<LoanResponseDto>.Conflict("No hay copias disponibles para préstamo de este libro.");

            persisted = new LoanEntity
            {
                BookId = request.BookId,
                BookCopyId = copyId,
                PersonId = person.Id,
                LoanDate = request.LoanDate,
                DueDate = request.DueDate,
                Status = "Active",
                ReturnDate = null,
                IsActive = true,
                CreateDate = DateTime.UtcNow
            };

            await loanRepo.AddAsync(persisted, ct);
            await uow.CommitAsync(ct);
        }
        catch
        {
            await uow.RollbackAsync(ct);
            throw;
        }

        return Result<LoanResponseDto>.Ok(new LoanResponseDto
        {
            Id = persisted!.Id,
            BookId = persisted.BookId,
            PersonId = persisted.PersonId,
            BookCopyId = persisted.BookCopyId,
            FirstName = person.FirstName,
            LastName = person.LastName,
            Status = persisted.Status,
            ReturnDate = persisted.ReturnDate,
            BookTitle = bookExists.Title,
            DueDate = persisted.DueDate,
            LoanDate = persisted.LoanDate
        });
    }
}
