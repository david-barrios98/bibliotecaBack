using Application.DTOs.Persons;
using MediatR;

namespace Application.Features.Persons.Commands;

public sealed record CreatePersonCommand(CreatePersonRequestDto Request) : IRequest<PersonResponseDto>;
