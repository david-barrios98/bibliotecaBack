namespace Application.DTOs.Reports;

public class AuthorBookReportDto
{
    public int AuthorId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public int BookCount { get; set; }
    public int CopyCount { get; set; }
    public int TotalPages { get; set; }
    public double AvgPages { get; set; }
}

