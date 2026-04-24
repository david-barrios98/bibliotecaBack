using MediatR;

namespace Application.Features.Persons.Commands;

public sealed record DeletePersonCommand(int Id) : IRequest;
