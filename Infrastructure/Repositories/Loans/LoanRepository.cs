using Application.Abstractions.Loans;
using Domain.Entities;
using Infrastructure.Persistences;
using Microsoft.EntityFrameworkCore;
using System.Data;
using Microsoft.EntityFrameworkCore.Storage;
using System;

namespace Infrastructure.Repositories.Loans
{
    public class LoanRepository(AppDbContext context) : ILoanRepository
    {
        public async Task<bool> HasActiveLoanAsync(int bookId, CancellationToken ct)
        {
            // Retorna true si NO hay copias disponibles para el libro
            var availableCopyId = await GetAvailableCopyIdAsync(bookId, ct);
            return availableCopyId is null;
        }

        public async Task<int?> GetAvailableCopyIdAsync(int bookId, CancellationToken ct)
        {
            // Copia disponible = activa, del libro, y sin préstamo activo asociado (ReturnDate NULL).
            //
            // Concurrencia (SQL Server):
            // - Ejecutamos selección con hints UPDLOCK/READPAST/ROWLOCK dentro de la transacción actual
            //   para evitar que dos requests asignen la misma copia.
            //
            // Fallback (InMemory / otros providers): consulta EF.

            var provider = context.Database.ProviderName ?? "";
            var hasTx = context.Database.CurrentTransaction?.GetDbTransaction() is not null;

            if (provider.Contains("SqlServer", StringComparison.OrdinalIgnoreCase) && hasTx)
            {
                var conn = context.Database.GetDbConnection();
                if (conn.State != ConnectionState.Open)
                    await conn.OpenAsync(ct);

                await using var cmd = conn.CreateCommand();
                cmd.Transaction = context.Database.CurrentTransaction!.GetDbTransaction();
                cmd.CommandText = """
                                  SELECT TOP (1) bc.Id
                                  FROM BookCopies bc WITH (UPDLOCK, READPAST, ROWLOCK)
                                  WHERE bc.BookId = @BookId
                                    AND bc.IsActive = 1
                                    AND NOT EXISTS (
                                        SELECT 1
                                        FROM Loan l WITH (READPAST)
                                        WHERE l.BookCopyId = bc.Id
                                          AND l.IsActive = 1
                                          AND l.ReturnDate IS NULL
                                    )
                                  ORDER BY bc.CopyNumber ASC;
                                  """;

                var p = cmd.CreateParameter();
                p.ParameterName = "@BookId";
                p.Value = bookId;
                cmd.Parameters.Add(p);

                var scalar = await cmd.ExecuteScalarAsync(ct);
                return scalar is null || scalar is DBNull ? null : Convert.ToInt32(scalar);
            }

            return await context.BookCopyEntities
                .AsNoTracking()
                .Where(bc => bc.BookId == bookId && bc.IsActive)
                .Where(bc => !context.LoanEntities.Any(l =>
                    l.IsActive &&
                    l.ReturnDate == null &&
                    l.BookCopyId == bc.Id))
                .OrderBy(bc => bc.CopyNumber)
                .Select(bc => (int?)bc.Id)
                .FirstOrDefaultAsync(ct);
        }

        public async Task AddAsync(LoanEntity loan, CancellationToken ct)
        {
            // Siempre se envía PersonId (persona registrada). No insertar Person desde aquí.
            await context.LoanEntities.AddAsync(loan, ct);
        }

        public async Task UpdateAsync(LoanEntity loan, CancellationToken ct)
        {
            context.LoanEntities.Update(loan);
            await Task.CompletedTask;
        }

        public async Task<LoanEntity?> GetByIdAsync(int id, CancellationToken ct)
            => await context.LoanEntities.FirstOrDefaultAsync(x => x.Id == id && x.IsActive, ct);
    }
}
