
namespace Application.DTOs.Loans
{
    public class LoanResponseDto
    {
        public int Id { get; set; }
        public int BookId { get; set; }
        public string BookTitle { get; set; } = string.Empty;
        public int PersonId { get; set; }
        public int? BookCopyId { get; set; }
        public int? CopyNumber { get; set; }
        public string? CopyCode { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public DateTime LoanDate { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime? ReturnDate { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    /// <summary>Crea préstamo referenciando una persona ya registrada (endpoint POST Person).</summary>
    public sealed class CreateLoanRequestDto
    {
        public int BookId { get; set; }

        /// <summary>Id de la persona prestataria (tabla Persons).</summary>
        public int PersonId { get; set; }

        public DateTime LoanDate { get; set; }
        public DateTime DueDate { get; set; }
    }

}
