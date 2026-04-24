namespace Domain.Entities;

public class LoanEntity
{
    public int Id { get; set; }
    public int BookId { get; set; }
    public BookEntity Book { get; set; } = null!;
    public int? BookCopyId { get; set; }
    public BookCopyEntity? BookCopy { get; set; }
    public int PersonId { get; set; }
    public PersonEntity Person { get; set; } = null!;
    public DateTime LoanDate { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? ReturnDate { get; set; }
    public string Status { get; set; } = "Active"; // Active o Returned

    // Auditoría / Soft delete
    public bool IsActive { get; set; } = true;
    public DateTime CreateDate { get; set; }
    public DateTime? UpdateDate { get; set; }
    public DateTime? DeleteDate { get; set; }
}
