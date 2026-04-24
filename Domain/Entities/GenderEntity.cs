namespace Domain.Entities;

/// <summary>
/// Lookup de género/categoría de libro (en el proyecto actual se utiliza el término "Gender").
/// </summary>
public class GenderEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = null!; // Ej: Ficción, Técnico, Software

    // Auditoría / Soft delete
    public bool IsActive { get; set; } = true;
    public DateTime CreateDate { get; set; }
    public DateTime? UpdateDate { get; set; }
    public DateTime? DeleteDate { get; set; }

    public ICollection<BookEntity> Books { get; set; } = new List<BookEntity>();
}

