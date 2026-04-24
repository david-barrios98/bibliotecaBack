using System.Reflection;

namespace Api.Extensions;

/// <summary>
/// Garantiza carpetas de contenido estático y subidas sin depender de que existan en el repo.
/// </summary>
public static class WebHostDirectoryExtensions
{
    /// <summary>
    /// Debe ejecutarse <b>antes</b> de <see cref="WebApplication.CreateBuilder(string[])"/>.
    /// El cargador de Static Web Assets crea un <see cref="Microsoft.Extensions.FileProviders.PhysicalFileProvider"/>
    /// sobre <c>wwwroot</c> y lanza si la carpeta no existe.
    /// </summary>
    public static void EnsureProjectWwwRootExists()
    {
        foreach (var start in EnumerateStartupRootCandidates())
        {
            var dir = start;
            for (var i = 0; i < 16 && !string.IsNullOrEmpty(dir); i++)
            {
                if (TryEnsureApiProjectAt(dir))
                    return;

                dir = Directory.GetParent(dir)?.FullName;
            }
        }

        // Publicación / Docker: raíz de trabajo de la app.
        EnsureWwwRootTree(Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"));
    }

    private static IEnumerable<string> EnumerateStartupRootCandidates()
    {
        var asm = Assembly.GetExecutingAssembly();
        if (!string.IsNullOrEmpty(asm.Location))
            yield return Path.GetDirectoryName(asm.Location)!;

        yield return AppContext.BaseDirectory;
        yield return Directory.GetCurrentDirectory();
    }

    /// <summary>
    /// Resuelve la carpeta del proyecto Api (directamente o como <c>…/Api/Api.csproj</c> cuando el ensamblado está en Test/bin).
    /// </summary>
    private static bool TryEnsureApiProjectAt(string directory)
    {
        if (File.Exists(Path.Combine(directory, "Api.csproj")))
        {
            EnsureWwwRootTree(directory);
            return true;
        }

        var nestedProject = Path.Combine(directory, "Api");
        if (File.Exists(Path.Combine(nestedProject, "Api.csproj")))
        {
            EnsureWwwRootTree(nestedProject);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Tras el build del host: asegura <c>wwwroot</c> bajo el content root del <see cref="IWebHostEnvironment"/> activo
    /// (p. ej. pruebas de integración con ContentRoot temporal).
    /// </summary>
    public static void EnsureWebContentDirectories(this IWebHostEnvironment env)
    {
        EnsureWwwRootTree(Path.Combine(env.ContentRootPath, "wwwroot"));
    }

    private static void EnsureWwwRootTree(string wwwrootOrProjectRoot)
    {
        var wwwroot = wwwrootOrProjectRoot.EndsWith("wwwroot", StringComparison.OrdinalIgnoreCase)
            ? wwwrootOrProjectRoot
            : Path.Combine(wwwrootOrProjectRoot, "wwwroot");

        Directory.CreateDirectory(wwwroot);
        Directory.CreateDirectory(Path.Combine(wwwroot, "uploads", "books"));
    }
}
