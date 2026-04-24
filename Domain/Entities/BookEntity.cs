namespace Domain.Entities;

public class BookEntity
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public int NumberOfPages { get; set; }
    public DateTime PublishedDate { get; set; }
    public int GenderId { get; set; }
    public GenderEntity Gender { get; set; } = null!;
    public string? CoverImagePath { get; set; } // Ruta relativa: uploads/books/archivo.jpg
    public int AuthorId { get; set; }
    public AuthorEntity Author { get; set; } = null!;

    // Auditoría / Soft delete
    public bool IsActive { get; set; } = true;
    public DateTime CreateDate { get; set; }
    public DateTime? UpdateDate { get; set; }
    public DateTime? DeleteDate { get; set; }

    public ICollection<BookCopyEntity> Copies { get; set; } = new List<BookCopyEntity>();
    public ICollection<LoanEntity> Loans { get; set; } = new List<LoanEntity>();
}

