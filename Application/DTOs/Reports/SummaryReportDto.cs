using System;
using System.Collections.Generic;
using System.Text;

namespace Application.DTOs.Reports
{
    public class SummaryReportDto
    {
        public IEnumerable<TopAuthorDto> TopAuthorsByPages { get; set; } = [];
        public IEnumerable<AuthorNoBooksDto> AuthorsWithoutBooks { get; set; } = [];
        public double AveragePagesPerBook { get; set; }
        public IEnumerable<AuthorBookCountDto> BooksCountByAuthor { get; set; } = [];
    }
    public class TopAuthorDto
    {
        public string AuthorName { get; set; } = string.Empty;
        public int TotalPages { get; set; }
    }
    public class AuthorNoBooksDto
    {
        public string AuthorName { get; set; } = string.Empty;
    }
    public class AuthorBookCountDto
    {
        public string AuthorName { get; set; } = string.Empty;
        public int BookCount { get; set; }
    }
}
