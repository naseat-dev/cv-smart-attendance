namespace SmartAttendance.Application.Services.AzureBlob
{
    public interface IFileStorageService
    {
        Task<string> UploadFileAsync(string fileName, Stream fileStream, string? filePath = null);
        Task<Stream> DownloadFileAsync(string fileName);
        Task DeleteFileAsync(string fileName);
        Task<bool> FileExistsAsync(string fileName);
    }
}