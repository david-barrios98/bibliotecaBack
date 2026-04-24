using Application.DTOs.Persons;
using MediatR;

namespace Application.Features.Persons.Commands;

public sealed record UpdatePersonCommand(int Id, UpdatePersonRequestDto Request) : IRequest<PersonResponseDto>;
