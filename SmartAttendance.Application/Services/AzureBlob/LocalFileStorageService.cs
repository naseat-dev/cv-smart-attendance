namespace SmartAttendance.Application.Services.AzureBlob
{
    public class LocalFileStorageService : IFileStorageService
    {
        private readonly string _rootDirectory;

        public LocalFileStorageService(string rootDirectory)
        {
            _rootDirectory = Path.GetFullPath(rootDirectory);
            Directory.CreateDirectory(_rootDirectory);
        }

        public async Task<string> UploadFileAsync(string fileName, Stream fileStream, string? filePath = null)
        {
            var safeSubPath = NormalizeSubPath(filePath);
            var fullDirectory = Path.Combine(_rootDirectory, safeSubPath);
            Directory.CreateDirectory(fullDirectory);

            var fullPath = Path.Combine(fullDirectory, fileName);
            await using var output = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None);
            await fileStream.CopyToAsync(output);

            var relativePath = Path.GetRelativePath(_rootDirectory, fullPath).Replace('\\', '/');
            return relativePath;
        }

        public Task<Stream> DownloadFileAsync(string fileName)
        {
            var fullPath = ResolvePath(fileName);
            Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            return Task.FromResult(stream);
        }

        public Task DeleteFileAsync(string fileName)
        {
            var fullPath = ResolvePath(fileName);
            if (File.Exists(fullPath))
                File.Delete(fullPath);

            return Task.CompletedTask;
        }

        public Task<bool> FileExistsAsync(string fileName)
        {
            var fullPath = ResolvePath(fileName);
            return Task.FromResult(File.Exists(fullPath));
        }

        private string ResolvePath(string fileNameOrPath)
        {
            if (string.IsNullOrWhiteSpace(fileNameOrPath))
                throw new ArgumentException("File path cannot be empty.", nameof(fileNameOrPath));

            var normalized = fileNameOrPath.Replace('\\', '/');
            var relative = Path.IsPathRooted(normalized)
                ? Path.GetRelativePath(_rootDirectory, normalized)
                : normalized;

            var combined = Path.Combine(_rootDirectory, relative.Replace('/', Path.DirectorySeparatorChar));
            var fullPath = Path.GetFullPath(combined);

            if (!fullPath.StartsWith(_rootDirectory, StringComparison.Ordinal))
                throw new InvalidOperationException("Invalid path outside local storage root.");

            return fullPath;
        }

        private static string NormalizeSubPath(string? filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                return string.Empty;

            var normalized = filePath.Replace('\\', '/').Trim('/');
            if (normalized.Contains("..", StringComparison.Ordinal))
                throw new InvalidOperationException("Invalid path traversal in file path.");

            return normalized.Replace('/', Path.DirectorySeparatorChar);
        }
    }
}
