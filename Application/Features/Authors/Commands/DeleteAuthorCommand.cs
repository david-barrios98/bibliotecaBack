using System;
using System.Collections.Generic;
using System.Text;
using MediatR;

namespace Application.Features.Authors.Commands
{
    public record DeleteAuthorCommand(int Id) : IRequest;
}
