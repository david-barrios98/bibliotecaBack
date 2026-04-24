using System;
using System.Collections.Generic;
using System.Text;
using Application.DTOs.Authors;
using MediatR;

namespace Application.Features.Authors.Commands
{
    public record UpdateAuthorCommand(int Id, AuthorRequestDto Request) : IRequest;
}
