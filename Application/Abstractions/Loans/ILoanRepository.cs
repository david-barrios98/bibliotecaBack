

using Domain.Entities;

namespace Application.Abstractions.Loans
{
    public interface ILoanRepository
    {
        Task AddAsync(LoanEntity loan, CancellationToken ct);
        Task<LoanEntity?> GetByIdAsync(int id, CancellationToken ct);

        // Este método es el que valida la Regla 5.3
        Task<bool> HasActiveLoanAsync(int bookId, CancellationToken ct);
        Task<int?> GetAvailableCopyIdAsync(int bookId, CancellationToken ct);

        Task UpdateAsync(LoanEntity loan, CancellationToken ct);
    }
}
