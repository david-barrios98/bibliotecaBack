using Application.DTOs.Books;
using MediatR;

namespace Application.Features.Books.Commands;

public record CreateBookCommand(CreateBookRequestDto Request) : IRequest<BookResponseDto>;

