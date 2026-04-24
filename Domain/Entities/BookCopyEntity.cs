namespace Domain.Entities;

/// <summary>
/// Representa un ejemplar/copia física disponible para préstamo.
/// Un libro puede tener N copias.
/// </summary>
public class BookCopyEntity
{
    public int Id { get; set; }

    public int BookId { get; set; }
    public BookEntity Book { get; set; } = null!;

    /// <summary>
    /// Número correlativo por libro (1..N). Útil para trazabilidad.
    /// </summary>
    public int CopyNumber { get; set; }

    /// <summary>
    /// Código visible obligatorio por ejemplar (ej. BC-0001). Único entre ejemplares activos del mismo libro.
    /// </summary>
    public string CopyCode { get; set; } = string.Empty;

    // Auditoría / Soft delete
    public bool IsActive { get; set; } = true;
    public DateTime CreateDate { get; set; }
    public DateTime? UpdateDate { get; set; }
    public DateTime? DeleteDate { get; set; }

    public ICollection<LoanEntity> Loans { get; set; } = new List<LoanEntity>();
}

