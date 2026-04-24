using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistences;


public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    #region DbSets 
    public DbSet<BookEntity> BooksEntities => Set<BookEntity>();
    public DbSet<BookCopyEntity> BookCopyEntities => Set<BookCopyEntity>();
    public DbSet<AuthorEntity> AuthorEntities => Set<AuthorEntity>();
    public DbSet<LoanEntity> LoanEntities => Set<LoanEntity>();
    public DbSet<CountryEntity> CountryEntities => Set<CountryEntity>();
    public DbSet<GenderEntity> GenderEntities => Set<GenderEntity>();
    public DbSet<PersonEntity> PersonEntities => Set<PersonEntity>();
    public DbSet<UserEntity> UserEntities => Set<UserEntity>();

    #endregion

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Configure UserEntity (solo administración)
        modelBuilder.Entity<UserEntity>(e =>
        {
            e.ToTable("Users");
            e.HasKey(x => x.Id);
            e.Property(x => x.Username).HasMaxLength(100).IsRequired();
            e.Property(x => x.PasswordHash).HasMaxLength(300).IsRequired();
            e.Property(x => x.Role).HasMaxLength(50).IsRequired();

            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.Property(x => x.CreateDate).HasDefaultValueSql("GETUTCDATE()");
            e.Property(x => x.UpdateDate);
            e.Property(x => x.DeleteDate);

            e.HasIndex(x => x.Username).IsUnique();
        });

        // Configure BookCopyEntity
        modelBuilder.Entity<BookCopyEntity>(e =>
        {
            e.ToTable("BookCopies");
            e.HasKey(x => x.Id);

            e.Property(x => x.CopyNumber).IsRequired();
            e.Property(x => x.CopyCode).HasMaxLength(50).IsRequired();

            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.Property(x => x.CreateDate).HasDefaultValueSql("GETUTCDATE()");
            e.Property(x => x.UpdateDate);
            e.Property(x => x.DeleteDate);

            e.HasOne(x => x.Book).WithMany(x => x.Copies).HasForeignKey(x => x.BookId);
            e.HasIndex(x => new { x.BookId, x.CopyNumber }).IsUnique();
            e.HasIndex(x => new { x.BookId, x.CopyCode })
                .IsUnique()
                .HasDatabaseName("UX_BookCopy_BookId_CopyCode");
            e.HasIndex(x => x.BookId);
        });

        // Configure PersonEntity
        modelBuilder.Entity<PersonEntity>(e =>
        {
            e.ToTable("Persons");
            e.HasKey(x => x.Id);
            e.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
            e.Property(x => x.LastName).HasMaxLength(100).IsRequired();
            e.Property(x => x.Address).HasMaxLength(200);
            e.Property(x => x.Email).HasMaxLength(150);
            e.Property(x => x.Phone).HasMaxLength(50);

            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.Property(x => x.CreateDate).HasDefaultValueSql("GETUTCDATE()");
            e.Property(x => x.UpdateDate);
            e.Property(x => x.DeleteDate);

            e.HasIndex(x => x.Email).HasFilter("[Email] IS NOT NULL").IsUnique();
        });

        // Configure CountryEntity
        modelBuilder.Entity<CountryEntity>(e =>
        {
            e.ToTable("Countries");
            e.HasKey(x => x.Id);
            e.Property(x => x.Code).HasMaxLength(10).IsRequired();
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();

            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.Property(x => x.CreateDate).HasDefaultValueSql("GETUTCDATE()");
            e.Property(x => x.UpdateDate);
            e.Property(x => x.DeleteDate);

            e.HasIndex(x => x.Code).IsUnique();
        });

        // Configure GenderEntity
        modelBuilder.Entity<GenderEntity>(e =>
        {
            e.ToTable("Genders");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();

            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.Property(x => x.CreateDate).HasDefaultValueSql("GETUTCDATE()");
            e.Property(x => x.UpdateDate);
            e.Property(x => x.DeleteDate);

            e.HasIndex(x => x.Name).IsUnique();
        });

        // Configure BookEntity
        modelBuilder.Entity<BookEntity>(e =>
        {
            e.ToTable("Books");
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.NumberOfPages).IsRequired();
            e.Property(x => x.PublishedDate).IsRequired();
            e.Property(x => x.CoverImagePath).HasMaxLength(400);
            e.HasOne(x => x.Author).WithMany(x => x.Books).HasForeignKey(x => x.AuthorId);
            e.HasIndex(x => x.AuthorId);
            e.ToTable(t => t.HasCheckConstraint("CK_Books_NumberOfPages_Positive", "[NumberOfPages] > 0"));

            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.Property(x => x.CreateDate).HasDefaultValueSql("GETUTCDATE()");
            e.Property(x => x.UpdateDate);
            e.Property(x => x.DeleteDate);

            e.HasOne(x => x.Gender).WithMany(x => x.Books).HasForeignKey(x => x.GenderId);
            e.HasIndex(x => x.GenderId);
        });

        // Configure AuthorEntity
        modelBuilder.Entity<AuthorEntity>(e =>
        {
            e.ToTable("Author");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.LastName).HasMaxLength(100).IsRequired();
            e.Property(x => x.Email).HasMaxLength(200);
            e.Property(x => x.BirthDate).IsRequired();
            e.Property(x => x.Biography)
                .HasMaxLength(500); 

            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.Property(x => x.CreateDate).HasDefaultValueSql("GETUTCDATE()");
            e.Property(x => x.UpdateDate);
            e.Property(x => x.DeleteDate);

            e.HasOne(x => x.Country).WithMany(x => x.Authors).HasForeignKey(x => x.CountryId);
            e.HasIndex(x => x.CountryId);

            // --- Relación y Requerimientos de Índices ---
            e.HasMany(x => x.Books)
                .WithOne(x => x.Author)
                .HasForeignKey(x => x.AuthorId)
                .OnDelete(DeleteBehavior.Restrict); // Evita borrado en cascada si tiene libros

            // Índice solicitado: Author (LastName, Name)
            e.HasIndex(x => new { x.LastName, x.Name })
                .HasDatabaseName("IX_Author_LastName_Name");

            // Opción C (prueba): Email único (permitiendo NULLs)
            e.HasIndex(x => x.Email)
                .IsUnique()
                .HasFilter("[Email] IS NOT NULL")
                .HasDatabaseName("UX_Author_Email");
        });

        modelBuilder.Entity<LoanEntity>(e => {
            e.ToTable("Loan");
            e.HasOne(x => x.Book).WithMany(x => x.Loans).HasForeignKey(x => x.BookId);
            e.HasOne(x => x.Person).WithMany(x => x.Loans).HasForeignKey(x => x.PersonId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.BookCopy).WithMany(x => x.Loans).HasForeignKey(x => x.BookCopyId)
                .OnDelete(DeleteBehavior.Restrict);

            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.Property(x => x.CreateDate).HasDefaultValueSql("GETUTCDATE()");
            e.Property(x => x.UpdateDate);
            e.Property(x => x.DeleteDate);

            e.HasIndex(x => x.BookId);
            e.HasIndex(x => x.PersonId);
            e.HasIndex(x => x.BookCopyId);

            // Garantía de concurrencia: una copia no puede tener 2 préstamos activos simultáneamente.
            // (Activa = IsActive=1 y ReturnDate IS NULL)
            e.HasIndex(x => x.BookCopyId)
                .IsUnique()
                .HasFilter("[BookCopyId] IS NOT NULL AND [IsActive] = 1 AND [ReturnDate] IS NULL")
                .HasDatabaseName("UX_Loan_Active_BookCopyId");
        });
    }
}
