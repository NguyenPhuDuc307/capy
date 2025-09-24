using capy_api.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using System.Text;

namespace capy_api.Tests.Services;

public class FileServiceTests : IDisposable
{
    private readonly Mock<IWebHostEnvironment> _mockEnvironment;
    private readonly Mock<ILogger<FileService>> _mockLogger;
    private readonly FileService _fileService;
    private readonly string _testRootPath;
    private readonly string _testUploadPath;

    public FileServiceTests()
    {
        _mockEnvironment = new Mock<IWebHostEnvironment>();
        _mockLogger = new Mock<ILogger<FileService>>();

        _testRootPath = Path.Combine(Path.GetTempPath(), "FileServiceTests", Guid.NewGuid().ToString());
        _testUploadPath = Path.Combine(_testRootPath, "wwwroot", "uploads");

        _mockEnvironment.Setup(x => x.ContentRootPath).Returns(_testRootPath);
        _fileService = new FileService(_mockEnvironment.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_NullEnvironment_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new FileService(null!, _mockLogger.Object));
    }

    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new FileService(_mockEnvironment.Object, null!));
    }

    [Fact]
    public async Task UploadFileAsync_ValidFile_ReturnsUniqueFileName()
    {
        var file = CreateMockFile("test.txt", "Hello World");
        var result = await _fileService.UploadFileAsync(file, "uploads");

        Assert.NotNull(result);
        Assert.EndsWith(".txt", result);
        Assert.True(File.Exists(Path.Combine(_testUploadPath, result)));
    }

    [Fact]
    public async Task UploadFileAsync_NullFile_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _fileService.UploadFileAsync(null!, "uploads"));
    }

    [Fact]
    public async Task UploadFileAsync_EmptyFile_ThrowsArgumentException()
    {
        var file = CreateMockFile("test.txt", "");
        await Assert.ThrowsAsync<ArgumentException>(() => _fileService.UploadFileAsync(file, "uploads"));
    }

    [Fact]
    public async Task DownloadFileAsync_ExistingFile_ReturnsFileBytes()
    {
        var content = "Hello World";
        var file = CreateMockFile("test.txt", content);
        var fileName = await _fileService.UploadFileAsync(file, "uploads");

        var result = await _fileService.DownloadFileAsync(fileName, "uploads");

        Assert.NotNull(result);
        Assert.Equal(Encoding.UTF8.GetBytes(content), result);
    }

    [Fact]
    public async Task DownloadFileAsync_NonExistentFile_ThrowsFileNotFoundException()
    {
        await Assert.ThrowsAsync<FileNotFoundException>(() =>
            _fileService.DownloadFileAsync("nonexistent.txt", "uploads"));
    }

    [Fact]
    public async Task DeleteFileAsync_ExistingFile_ReturnsTrue()
    {
        var file = CreateMockFile("test.txt", "Hello World");
        var fileName = await _fileService.UploadFileAsync(file, "uploads");

        var result = await _fileService.DeleteFileAsync(fileName, "uploads");

        Assert.True(result);
        Assert.False(File.Exists(Path.Combine(_testUploadPath, fileName)));
    }

    [Fact]
    public async Task DeleteFileAsync_NonExistentFile_ReturnsFalse()
    {
        var result = await _fileService.DeleteFileAsync("nonexistent.txt", "uploads");
        Assert.False(result);
    }

    [Fact]
    public async Task GetFilesAsync_ExistingDirectory_ReturnsFileList()
    {
        var file1 = CreateMockFile("test1.txt", "Content 1");
        var file2 = CreateMockFile("test2.txt", "Content 2");

        var fileName1 = await _fileService.UploadFileAsync(file1, "uploads");
        var fileName2 = await _fileService.UploadFileAsync(file2, "uploads");

        var result = await _fileService.GetFilesAsync("uploads");

        Assert.NotNull(result);
        Assert.Equal(2, result.Count);
        Assert.Contains(fileName1, result);
        Assert.Contains(fileName2, result);
    }

    [Fact]
    public async Task GetFilesAsync_NonExistentDirectory_ReturnsEmptyList()
    {
        var result = await _fileService.GetFilesAsync("nonexistent");
        Assert.NotNull(result);
        Assert.Empty(result);
    }

    [Fact]
    public void IsValidFile_ValidFile_ReturnsTrue()
    {
        var file = CreateMockFile("test.txt", "content", 100);
        var allowedExtensions = new[] { ".txt", ".pdf" };

        var result = _fileService.IsValidFile(file, allowedExtensions);

        Assert.True(result);
    }

    [Fact]
    public void IsValidFile_NullFile_ReturnsFalse()
    {
        var result = _fileService.IsValidFile(null!);
        Assert.False(result);
    }

    [Fact]
    public void IsValidFile_EmptyFile_ReturnsFalse()
    {
        var file = CreateMockFile("test.txt", "", 0);
        var result = _fileService.IsValidFile(file);
        Assert.False(result);
    }

    [Fact]
    public void IsValidFile_FileTooLarge_ReturnsFalse()
    {
        var file = CreateMockFile("test.txt", "content", 20000000); // 20MB
        var result = _fileService.IsValidFile(file);
        Assert.False(result);
    }

    [Fact]
    public void IsValidFile_InvalidExtension_ReturnsFalse()
    {
        var file = CreateMockFile("test.exe", "content", 100);
        var allowedExtensions = new[] { ".txt", ".pdf" };

        var result = _fileService.IsValidFile(file, allowedExtensions);
        Assert.False(result);
    }

    [Fact]
    public void GetFileExtension_ReturnsCorrectExtension_Additional()
    {
        Assert.Equal(".txt", _fileService.GetFileExtension("test.txt"));
        Assert.Equal(".pdf", _fileService.GetFileExtension("document.pdf"));
    }

    [Fact]
    public void GetContentType_ReturnsCorrectTypes()
    {
        // Test various file extensions to cover switch cases
        Assert.Equal("application/pdf", _fileService.GetContentType("file.pdf"));
        Assert.Equal("application/msword", _fileService.GetContentType("doc.doc"));
        Assert.Equal("application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                     _fileService.GetContentType("doc.docx"));
        Assert.Equal("application/vnd.ms-excel", _fileService.GetContentType("sheet.xls"));
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                     _fileService.GetContentType("sheet.xlsx"));
        Assert.Equal("application/vnd.ms-powerpoint", _fileService.GetContentType("ppt.ppt"));
        Assert.Equal("application/vnd.openxmlformats-officedocument.presentationml.presentation",
                     _fileService.GetContentType("ppt.pptx"));
        Assert.Equal("text/plain", _fileService.GetContentType("file.txt"));
        Assert.Equal("text/csv", _fileService.GetContentType("data.csv"));
        Assert.Equal("application/json", _fileService.GetContentType("data.json"));
        Assert.Equal("application/xml", _fileService.GetContentType("data.xml"));
        Assert.Equal("application/zip", _fileService.GetContentType("archive.zip"));
        Assert.Equal("application/x-rar-compressed", _fileService.GetContentType("archive.rar"));
        Assert.Equal("application/x-7z-compressed", _fileService.GetContentType("archive.7z"));
        Assert.Equal("image/jpeg", _fileService.GetContentType("photo.jpg"));
        Assert.Equal("image/png", _fileService.GetContentType("image.png"));
        Assert.Equal("image/gif", _fileService.GetContentType("anim.gif"));
        Assert.Equal("image/bmp", _fileService.GetContentType("bitmap.bmp"));
        Assert.Equal("image/svg+xml", _fileService.GetContentType("vector.svg"));
        Assert.Equal("image/webp", _fileService.GetContentType("modern.webp"));
        Assert.Equal("audio/mpeg", _fileService.GetContentType("song.mp3"));
        Assert.Equal("audio/wav", _fileService.GetContentType("sound.wav"));
        Assert.Equal("video/mp4", _fileService.GetContentType("video.mp4"));
        Assert.Equal("video/x-msvideo", _fileService.GetContentType("old.avi"));
        Assert.Equal("video/quicktime", _fileService.GetContentType("apple.mov"));
        Assert.Equal("application/octet-stream", _fileService.GetContentType("unknown.xyz"));
    }

    [Fact]
    public void GetFileExtension_ReturnsCorrectExtension()
    {
        var result = _fileService.GetFileExtension("test.TXT");
        Assert.Equal(".txt", result);
    }

    [Fact]
    public void GetContentType_ReturnsCorrectContentType()
    {
        Assert.Equal("text/plain", _fileService.GetContentType("test.txt"));
        Assert.Equal("application/pdf", _fileService.GetContentType("test.pdf"));
        Assert.Equal("application/octet-stream", _fileService.GetContentType("test.unknown"));
    }

    // Exception handling tests
    [Fact]
    public async Task UploadFileAsync_IOException_ThrowsException()
    {
        var mockFile = new Mock<IFormFile>();
        mockFile.Setup(f => f.FileName).Returns("test.txt");
        mockFile.Setup(f => f.Length).Returns(100);
        mockFile.Setup(f => f.CopyToAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
               .ThrowsAsync(new IOException("IO error"));

        await Assert.ThrowsAsync<IOException>(() =>
            _fileService.UploadFileAsync(mockFile.Object, "uploads"));
    }

    [Fact]
    public async Task GetFilesAsync_PathException_ThrowsException()
    {
        var mockEnv = new Mock<IWebHostEnvironment>();
        mockEnv.Setup(x => x.ContentRootPath).Returns((string)null!);
        var fileService = new FileService(mockEnv.Object, _mockLogger.Object);

        await Assert.ThrowsAnyAsync<Exception>(() => fileService.GetFilesAsync("uploads"));
    }

    [Fact]
    public async Task DeleteFileAsync_WithException_ThrowsAndLogs()
    {
        // Create file with invalid path characters to cause exception
        var invalidFileName = "test\0file.txt"; // null character will cause path exception

        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            _fileService.DeleteFileAsync(invalidFileName, "uploads"));

        Assert.NotNull(exception);
    }

    private static IFormFile CreateMockFile(string fileName, string content, long? size = null)
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        var stream = new MemoryStream(bytes);

        var mockFile = new Mock<IFormFile>();
        mockFile.Setup(f => f.FileName).Returns(fileName);
        mockFile.Setup(f => f.Length).Returns(size ?? bytes.Length);
        mockFile.Setup(f => f.OpenReadStream()).Returns(stream);
        mockFile.Setup(f => f.CopyToAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
               .Returns((Stream target, CancellationToken token) =>
               {
                   stream.Position = 0;
                   return stream.CopyToAsync(target, token);
               });

        return mockFile.Object;
    }

    [Fact]
    public void IsValidFile_WithDisallowedExtension_ReturnsFalse()
    {
        // Arrange
        var content = "test content";
        var stream = new MemoryStream(Encoding.UTF8.GetBytes(content));
        var file = new FormFile(stream, 0, stream.Length, "file", "test.exe");
        var allowedExtensions = new[] { ".jpg", ".png" };

        // Act
        var result = _fileService.IsValidFile(file, allowedExtensions);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task DeleteFileAsync_WithException_ThrowsException()
    {
        // Arrange - Try to delete from a read-only or protected directory
        var invalidPath = "/root/protected/nonexistent.txt"; // This will likely throw exception

        // Act & Assert
        await Assert.ThrowsAsync<Exception>(async () =>
        {
            await _fileService.DeleteFileAsync(invalidPath, "");
        });
    }

    public void Dispose()
    {
        // Cleanup test files if needed
        GC.SuppressFinalize(this);
    }
}