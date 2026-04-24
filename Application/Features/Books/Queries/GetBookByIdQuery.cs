using Application.DTOs.Books;
using MediatR;

namespace Application.Features.Books.Queries;

public record GetBookByIdQuery(int Id) : IRequest<BookDetailResponseDto?>;
