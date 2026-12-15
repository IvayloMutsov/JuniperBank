using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace JuniperBank.Mvc.ImageService;

public enum ImageCategory
{
    Avatars,      // PUBLIC  -> wwwroot/uploads/Avatars   (served as /uploads/Avatars/xxx.png)
    IdDocuments   // PRIVATE -> App_Data/uploads/IdDocuments (never in wwwroot)
}

public interface IImageService
{
    Task<string> SaveAsync(IFormFile file, ImageCategory category, CancellationToken ct = default);
    string? GetPublicUrl(string? relativePath);                       // for <img src>
    (Stream Stream, string ContentType)? OpenPrivate(string relativePath); // for authorized download actions
    void Delete(string? relativePath);
}

public class ImageService : IImageService
{
    private const long MaxBytes = 2 * 1024 * 1024; // 2 MB
    private static readonly Dictionary<string, string> AllowedTypes = new()
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp",
        [".svg"] = "image/svg+xml"
    };

    private readonly string _publicRoot;   // MVC wwwroot/uploads
    private readonly string _privateRoot;  // MVC App_Data/uploads

    public ImageService(IWebHostEnvironment env)
    {
        _publicRoot  = Path.Combine(env.WebRootPath, "uploads");          // wwwroot exists in MVC, not in the API
        _privateRoot = Path.Combine(env.ContentRootPath, "App_Data", "uploads");
    }

    private string RootFor(ImageCategory c) => c == ImageCategory.IdDocuments ? _privateRoot : _publicRoot;

    public async Task<string> SaveAsync(IFormFile file, ImageCategory category, CancellationToken ct = default)
    {
        if (file is null) return "/images/default-avatar.svg";
        if (file.Length == 0) throw new InvalidOperationException("No file uploaded.");
        if (file.Length > MaxBytes) throw new InvalidOperationException("Image is larger than 2 MB.");

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedTypes.ContainsKey(ext)) throw new InvalidOperationException("Only JPG, PNG or WebP allowed.");

        // Check the real file signature, not the name or Content-Type header.
        await using var input = file.OpenReadStream();
        var header = new byte[12];
        if (await input.ReadAsync(header, ct) < 12 || !HasValidSignature(header, ext))
            throw new InvalidOperationException("File content does not match an image.");
        input.Position = 0;

        var fileName = $"{Guid.NewGuid():N}{ext}"; // random name: no collisions, no ../ tricks
        var folder = Path.Combine(RootFor(category), category.ToString());
        Directory.CreateDirectory(folder);

        await using var output = File.Create(Path.Combine(folder, fileName));
        await input.CopyToAsync(output, ct);

        return $"{category}/{fileName}"; // send THIS string to the API to store in the database
    }

    public string? GetPublicUrl(string? relativePath) =>
        string.IsNullOrWhiteSpace(relativePath) || relativePath.StartsWith("IdDocuments")
            ? null : $"/uploads/{relativePath}";

    public (Stream Stream, string ContentType)? OpenPrivate(string relativePath)
    {
        var full = SafePath(_privateRoot, relativePath);
        if (full is null || !File.Exists(full)) return null;
        return (File.OpenRead(full), AllowedTypes[Path.GetExtension(full).ToLowerInvariant()]);
    }

    public void Delete(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath)) return;
        var root = relativePath.StartsWith("IdDocuments") ? _privateRoot : _publicRoot;
        var full = SafePath(root, relativePath);
        if (full is not null && File.Exists(full)) File.Delete(full);
    }

    private static string? SafePath(string root, string relativePath)
    {
        var full = Path.GetFullPath(Path.Combine(root, relativePath));
        return full.StartsWith(Path.GetFullPath(root) + Path.DirectorySeparatorChar) ? full : null; // blocks ../ traversal
    }

    private static bool HasValidSignature(byte[] h, string ext) => ext switch
    {
        ".jpg" or ".jpeg" =>
            h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF,

        ".png" =>
            h[0] == 0x89 && h[1] == 0x50 &&
            h[2] == 0x4E && h[3] == 0x47,

        ".webp" =>
            h[0] == 'R' && h[1] == 'I' &&
            h[2] == 'F' && h[3] == 'F' &&
            h[8] == 'W' && h[9] == 'E' &&
            h[10] == 'B' && h[11] == 'P',

        ".svg" => false,

        _ => false
    };
}
