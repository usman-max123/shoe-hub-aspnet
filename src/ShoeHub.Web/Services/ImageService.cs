using Microsoft.AspNetCore.Http;
using ShoeHub.Web.Configuration;

namespace ShoeHub.Web.Services;

public class ImageService : IImageService
{
    private const long MaxBytes = 2 * 1024 * 1024; // 2 MB
    private const string UploadPrefix = "/uploads/products/";
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

    private readonly string _productsFolder;

    public ImageService(StoragePaths paths)
    {
        _productsFolder = Path.Combine(paths.UploadsRoot, "products");
        Directory.CreateDirectory(_productsFolder);
    }

    public async Task<ServiceResult<string>> SaveProductImageAsync(IFormFile file)
    {
        if (file.Length == 0) return ServiceResult<string>.Fail("The selected image is empty.");
        if (file.Length > MaxBytes) return ServiceResult<string>.Fail("Image is too large. Maximum size is 2 MB.");

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension) || !file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            return ServiceResult<string>.Fail("Only JPG, PNG or WEBP images are allowed.");

        // Random file name: never trust the name sent by the browser.
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(_productsFolder, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        return ServiceResult<string>.Ok(UploadPrefix + fileName);
    }

    public void DeleteIfUploaded(string? webPath)
    {
        if (string.IsNullOrWhiteSpace(webPath) || !webPath.StartsWith(UploadPrefix, StringComparison.Ordinal)) return;

        // GetFileName strips any folder parts, which prevents path traversal.
        var fullPath = Path.Combine(_productsFolder, Path.GetFileName(webPath));
        if (File.Exists(fullPath)) File.Delete(fullPath);
    }
}
