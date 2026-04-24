using System;
using System.Collections.Generic;
using System.Text;
using MediatR;

namespace Application.Features.Books.Commands
{
    public record DeleteBookCommand(int Id) : IRequest;
}
