using Application.DTOs.Authors;
using MediatR;

namespace Application.Features.Authors.Queries
{
    public record GetAuthorByIdQuery(int Id) : IRequest<AuthorResponseDto?>;
}
