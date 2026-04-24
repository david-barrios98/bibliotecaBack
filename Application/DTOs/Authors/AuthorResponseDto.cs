using System.ComponentModel.DataAnnotations;


namespace Application.DTOs.Authors
{
    public class AuthorResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public DateTime BirthDate { get; set; }
        public int CountryId { get; set; }
        public string? CountryCode { get; set; }
        public string Country { get; set; } = string.Empty;
        public string? Biography { get; set; }
    }

    public class AuthorRequestDto
    {
        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string LastName { get; set; } = string.Empty;

        [EmailAddress, MaxLength(200)]
        public string? Email { get; set; }

        [Required]
        public DateTime BirthDate { get; set; }

        /// <summary>
        /// Id del país (lookup). Se obtiene desde <c>GET /api/v1.0/Country/List</c>.
        /// </summary>
        [Required]
        public int CountryId { get; set; }

        [MaxLength(500)]
        public string? Biography { get; set; }
    }
}
