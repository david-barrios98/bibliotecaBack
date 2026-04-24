using Application.DTOs.Reports;

namespace Application.Abstractions.Reports;

public interface IReportQueries
{
    Task<List<AuthorBookReportDto>> GetAuthorsBookSummaryAsync(CancellationToken ct);
    Task<SummaryReportDto> GetSummaryAsync(CancellationToken ct);
}

