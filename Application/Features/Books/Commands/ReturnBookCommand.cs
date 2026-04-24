using System;
using System.Collections.Generic;
using System.Text;
using Application.Common.Results;
using MediatR;

namespace Application.Features.Books.Commands
{
    public record ReturnBookCommand(int Id) : IRequest<Result>;
}
