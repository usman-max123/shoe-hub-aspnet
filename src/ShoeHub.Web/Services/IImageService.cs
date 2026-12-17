using Microsoft.AspNetCore.Http;

namespace ShoeHub.Web.Services;

public interface IImageService
{
    /// <summary>Validates and saves an uploaded product image. Returns the public web path (e.g. /uploads/products/abc.png).</summary>
    Task<ServiceResult<string>> SaveProductImageAsync(IFormFile file);

    /// <summary>Deletes an uploaded image from disk (ignores the built-in /images/... files).</summary>
    void DeleteIfUploaded(string? webPath);
}
