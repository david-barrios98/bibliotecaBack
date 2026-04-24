namespace Domain.Entities;

public class AuthorEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string? Email { get; set; }
    public DateTime BirthDate { get; set; }
    public int CountryId { get; set; }
    public CountryEntity Country { get; set; } = null!;
    public string? Biography { get; set; }

    // Auditoría / Soft delete
    public bool IsActive { get; set; } = true;
    public DateTime CreateDate { get; set; }
    public DateTime? UpdateDate { get; set; }
    public DateTime? DeleteDate { get; set; }

    public ICollection<BookEntity> Books { get; set; } = new List<BookEntity>();
}

