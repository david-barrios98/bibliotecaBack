namespace Domain.Entities;

public class CountryEntity
{
    public int Id { get; set; }
    public string Code { get; set; } = null!; // Ej: CO, US
    public string Name { get; set; } = null!; // Ej: Colombia, United States

    // Auditoría / Soft delete
    public bool IsActive { get; set; } = true;
    public DateTime CreateDate { get; set; }
    public DateTime? UpdateDate { get; set; }
    public DateTime? DeleteDate { get; set; }

    public ICollection<AuthorEntity> Authors { get; set; } = new List<AuthorEntity>();
}

