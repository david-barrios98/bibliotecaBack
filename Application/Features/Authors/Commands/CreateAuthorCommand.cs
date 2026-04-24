using Application.DTOs.Authors;
using MediatR;

namespace Application.Features.Authors.Commands;

public record CreateAuthorCommand(AuthorRequestDto Request) : IRequest<AuthorResponseDto>;

