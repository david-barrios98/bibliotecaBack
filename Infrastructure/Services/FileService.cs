using System;
using System.Collections.Generic;
using System.Text;
using Application.Common.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Infrastructure.Services
{
    public class FileService(IWebHostEnvironment environment, IHttpContextAccessor httpContextAccessor, IConfiguration configuration) : IFileService
    {
        public async Task<string> UploadFileAsync(IFormFile file, string folder)
        {
            // Raíz de archivos servidos por estáticos (típicamente "wwwroot"). No incluir "uploads/books" aquí:
            // el parámetro folder ya trae la ruta relativa (ej. "uploads/books").
            var baseFolder = configuration["FileSettings:UploadsFolder"] ?? "wwwroot";

            var rootPath = environment.ContentRootPath;
            var directoryPath = Path.Combine(rootPath, baseFolder, folder);

            if (!Directory.Exists(directoryPath))
                Directory.CreateDirectory(directoryPath);

            var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
            var filePath = Path.Combine(directoryPath, fileName);

            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(fileStream);
            }

            // Retornamos la ruta relativa para guardar en BD
            return Path.Combine(folder, fileName).Replace("\\", "/");
        }

        public string GetFullUrl(string? relativePath)
        {
            if (string.IsNullOrEmpty(relativePath)) return string.Empty;

            var request = httpContextAccessor.HttpContext?.Request;
            var baseUrl = $"{request?.Scheme}://{request?.Host}{request?.PathBase}";

            return $"{baseUrl}/{relativePath}";
        }
    }
}
