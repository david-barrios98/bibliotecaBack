namespace Application.Validators.Books;

internal static class BookPublishedDateRules
{
    /// <summary>
    /// La fecha de publicación no puede ser posterior al instante actual (UTC).
    /// </summary>
    internal static bool IsNotAfterUtcNow(DateTime publishedDate)
    {
        var utc = publishedDate.Kind switch
        {
            DateTimeKind.Utc => publishedDate,
            DateTimeKind.Local => publishedDate.ToUniversalTime(),
            _ => DateTime.SpecifyKind(publishedDate, DateTimeKind.Utc)
        };

        return utc <= DateTime.UtcNow;
    }
}
