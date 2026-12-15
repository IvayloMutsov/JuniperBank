
using JuniperBank.Mvc.ImageService;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Moq;
using NUnit.Framework;
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

[TestFixture]
public class ImageServiceTests
{
    private ImageService _imageService = null!;
    private Mock<IWebHostEnvironment> _environment = null!;

    private string _tempRoot = null!;
    private string _webRoot = null!;
    private string _contentRoot = null!;

    [SetUp]
    public void Setup()
    {
        _tempRoot = Path.Combine(
            Path.GetTempPath(),
            Guid.NewGuid().ToString());

        _webRoot = Path.Combine(_tempRoot, "wwwroot");
        _contentRoot = Path.Combine(_tempRoot, "content");

        Directory.CreateDirectory(_webRoot);
        Directory.CreateDirectory(_contentRoot);

        _environment = new Mock<IWebHostEnvironment>();

        _environment.SetupGet(x => x.WebRootPath)
            .Returns(_webRoot);

        _environment.SetupGet(x => x.ContentRootPath)
            .Returns(_contentRoot);

        _imageService = new ImageService(_environment.Object);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, true);
        }
    }

    // Helper method to create uploaded files
    private static IFormFile CreateFormFile(
        byte[] content,
        string fileName,
        string contentType = "image/jpeg")
    {
        var stream = new MemoryStream(content);

        return new FormFile(
            stream,
            0,
            content.Length,
            "file",
            fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }

    private static byte[] ValidJpeg()
    {
        return new byte[]
        {
            0xFF, 0xD8, 0xFF, 0xE0,
            0x00, 0x10, 0x4A, 0x46,
            0x49, 0x46, 0x00, 0x01
        };
    }

    private static byte[] ValidPng()
    {
        return new byte[]
        {
            0x89, 0x50, 0x4E, 0x47,
            0x0D, 0x0A, 0x1A, 0x0A,
            0x00, 0x00, 0x00, 0x00
        };
    }

    private static byte[] ValidWebp()
    {
        return new byte[]
        {
            (byte)'R', (byte)'I', (byte)'F', (byte)'F',
            0x00, 0x00, 0x00, 0x00,
            (byte)'W', (byte)'E', (byte)'B', (byte)'P'
        };
    }

    private ImageCategory PublicCategory()
    {
        return Enum.GetValues<ImageCategory>()
            .First(x => x != ImageCategory.IdDocuments);
    }

    [Test]
    public async Task SaveAsync_ValidJpeg_SavesFileSuccessfully()
    {
        // Arrange
        var file = CreateFormFile(
            ValidJpeg(), "photo.jpg");

        var category = PublicCategory();

        // Act
        var result = await _imageService.SaveAsync(file, category);

        // Assert
        Assert.That(result, Does.StartWith(category + "/"));
        Assert.That(result, Does.EndWith(".jpg"));

        var savedFile = Path.Combine(
            _webRoot,
            "uploads",
            result.Replace('/', Path.DirectorySeparatorChar));

        Assert.That(File.Exists(savedFile), Is.True);
    }

    [Test]
    public async Task SaveAsync_NullFile_ReturnsDefaultAvatarPath()
    {
        // Arrange
        IFormFile? file = null;

        // Act
        var result = await _imageService.SaveAsync(
            file!, PublicCategory());

        // Assert
        Assert.That(
            result,
            Is.EqualTo("/images/default-avatar.svg"));
    }

    [Test]
    public void SaveAsync_EmptyFile_ThrowsInvalidOperationException()
    {
        // Arrange
        var file = CreateFormFile(
            Array.Empty<byte>(), "empty.jpg");

        // Act & Assert
        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _imageService.SaveAsync(
                file, PublicCategory()));

        Assert.That(exception!.Message, Is.EqualTo("No file uploaded."));
    }

    [Test]
    public void SaveAsync_FileLargerThan2MB_ThrowsException()
    {
        // Arrange
        var content = new byte[2 * 1024 * 1024 + 1];

        var file = CreateFormFile(content, "large.jpg");

        // Act & Assert
        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _imageService.SaveAsync(
                file, PublicCategory()));

        Assert.That(
            exception!.Message,
            Is.EqualTo("Image is larger than 2 MB."));
    }

    [TestCase("document.pdf")]
    [TestCase("image.gif")]
    [TestCase("image.bmp")]
    public void SaveAsync_UnsupportedExtension_ThrowsException(
    string fileName)
    {
        // Arrange
        var file = CreateFormFile(
            ValidJpeg(), fileName);

        // Act & Assert
        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _imageService.SaveAsync(
                file, PublicCategory()));

        Assert.That(
            exception!.Message,
            Is.EqualTo("Only JPG, PNG or WebP allowed."));
    }

    [Test]
    public void SaveAsync_InvalidImageSignature_ThrowsException()
    {
        // Arrange
        var invalidContent = Encoding.UTF8.GetBytes(
            "This is not an image!");

        var file = CreateFormFile(
            invalidContent, "photo.jpg");

        // Act & Assert
        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _imageService.SaveAsync(
                file, PublicCategory()));

        Assert.That(
            exception!.Message,
            Is.EqualTo("File content does not match an image."));
    }

    [Test]
    public void SaveAsync_ShortFileHeader_ThrowsException()
    {
        // Arrange
        var content = new byte[] { 0xFF, 0xD8, 0xFF };

        var file = CreateFormFile(content, "photo.jpg");

        // Act & Assert
        Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _imageService.SaveAsync(
                file, PublicCategory()));
    }

    [Test]
    public async Task SaveAsync_IdDocument_SavesInPrivateDirectory()
    {
        // Arrange
        var file = CreateFormFile(
            ValidJpeg(), "identity.jpg");

        // Act
        var result = await _imageService.SaveAsync(
            file, ImageCategory.IdDocuments);

        // Assert
        Assert.That(result, Does.StartWith("IdDocuments/"));

        var savedFile = Path.Combine(
            _contentRoot,
            "App_Data",
            "uploads",
            result.Replace('/', Path.DirectorySeparatorChar));

        Assert.That(File.Exists(savedFile), Is.True);

        Assert.That(
            File.Exists(Path.Combine(
                _webRoot,
                "uploads",
                result.Replace('/', Path.DirectorySeparatorChar))),
            Is.False);
    }

    [Test]
    public void GetPublicUrl_IdDocument_ReturnsNull()
    {
        // Act
        var result = _imageService.GetPublicUrl(
            "IdDocuments/identity.jpg");

        // Assert
        Assert.That(result, Is.Null);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void GetPublicUrl_EmptyPath_ReturnsNull(string? path)
    {
        // Act
        var result = _imageService.GetPublicUrl(path);

        // Assert
        Assert.That(result, Is.Null);
    }

    private string CreatePrivateImage()
    {
        var folder = Path.Combine(
            _contentRoot,
            "App_Data",
            "uploads",
            "IdDocuments");

        Directory.CreateDirectory(folder);

        var filePath = Path.Combine(folder, "test.jpg");

        File.WriteAllBytes(filePath, ValidJpeg());

        return "IdDocuments/test.jpg";
    }

    [Test]
    public void OpenPrivate_ExistingImage_ReturnsStream()
    {
        // Arrange
        var relativePath = CreatePrivateImage();

        // Act
        var result = _imageService.OpenPrivate(relativePath);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Value.Stream, Is.Not.Null);
        Assert.That(
            result.Value.ContentType,
            Is.EqualTo("image/jpeg"));

        result.Value.Stream.Dispose();
    }

    [Test]
    public void OpenPrivate_NonExistingImage_ReturnsNull()
    {
        // Act
        var result = _imageService.OpenPrivate(
            "IdDocuments/missing.jpg");

        // Assert
        Assert.That(result, Is.Null);
    }

    [Test]
    public void OpenPrivate_PathTraversal_ReturnsNull()
    {
        // Act
        var result = _imageService.OpenPrivate(
            "../../some-secret-file.jpg");

        // Assert
        Assert.That(result, Is.Null);
    }

    [Test]
    public void Delete_ExistingPrivateImage_DeletesFile()
    {
        // Arrange
        var relativePath = CreatePrivateImage();

        var fullPath = Path.Combine(
            _contentRoot,
            "App_Data",
            "uploads",
            "IdDocuments",
            "test.jpg");

        Assert.That(File.Exists(fullPath), Is.True);

        // Act
        _imageService.Delete(relativePath);

        // Assert
        Assert.That(File.Exists(fullPath), Is.False);
    }

    [Test]
    public void Delete_ExistingPublicImage_DeletesFile()
    {
        // Arrange
        var category = PublicCategory();

        var folder = Path.Combine(
            _webRoot,
            "uploads",
            category.ToString());

        Directory.CreateDirectory(folder);

        var filePath = Path.Combine(folder, "test.jpg");

        File.WriteAllBytes(filePath, ValidJpeg());

        var relativePath = $"{category}/test.jpg";

        // Act
        _imageService.Delete(relativePath);

        // Assert
        Assert.That(File.Exists(filePath), Is.False);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void Delete_EmptyPath_DoesNothing(string? path)
    {
        // Act
        Assert.DoesNotThrow(() => _imageService.Delete(path));
    }

    [TestCase("photo.jpg")]
    [TestCase("photo.jpeg")]
    [TestCase("photo.png")]
    [TestCase("photo.webp")]
    public async Task SaveAsync_ValidImageFormats_SavesSuccessfully(
    string fileName)
    {
        // Arrange
        var content = Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => ValidJpeg(),
            ".png" => ValidPng(),
            ".webp" => ValidWebp(),
            ".svg" => Encoding.UTF8.GetBytes(
                "<svg xmlns=\"http://www.w3.org/2000/svg\" " +
                "width=\"100\" height=\"100\"></svg>"),
            _ => throw new ArgumentException()
        };

        var file = CreateFormFile(content, fileName);

        // Act
        var result = await _imageService.SaveAsync(
            file, PublicCategory());

        // Assert
        Assert.That(result, Does.EndWith(
            Path.GetExtension(fileName)));
    }

    [Test]
    public async Task SaveAsync_WrongContentTypeButValidSignature_SavesFile()
    {
        // Arrange
        var file = CreateFormFile(
            ValidJpeg(),
            "photo.jpg",
            "application/pdf");

        // Act
        var result = await _imageService.SaveAsync(
            file, PublicCategory());

        // Assert
        Assert.That(result, Does.EndWith(".jpg"));
    }
}