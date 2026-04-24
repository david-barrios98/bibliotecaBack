using System;
using System.Collections.Generic;
using System.Text;
using Application.DTOs.Books;
using MediatR;

namespace Application.Features.Books.Commands
{
    public record UpdateBookCommand(int Id, UpdateBookRequestDto Request) : IRequest;
}
