using Azure.Storage.Blobs;
using Microsoft.EntityFrameworkCore;
using SmartAttendance.Application.Repositories.MasterData;
using SmartAttendance.Application.Repositories.Student;
using SmartAttendance.Application.Repositories.Student.Attendance;
using SmartAttendance.Application.Services;
using SmartAttendance.Application.Services.AzureBlob;
using SmartAttendance.Application.Services.FaceRecognition;
using SmartAttendance.Infrastructure.Models;

namespace SmartAttendance.Portal.Extensions
{
    public static class ServiceCollectionExtensions
    {
        extension(IServiceCollection services)
        {
            public IServiceCollection AddServiceCollection(IConfiguration configuration)
            {
                services.ConfigureApplicationCookie(options =>
                {
                    options.Cookie.SameSite = SameSiteMode.None;
                    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                });
                services.AddServices(configuration);
                return services;
            }

            private void AddServices(IConfiguration configuration)
            {
                var storageMode = configuration["Storage:Mode"] ?? "Cloud";
                var useCloudStorage = string.Equals(storageMode, "Cloud", StringComparison.OrdinalIgnoreCase);
                var modelsContainerName = configuration["Storage:ModelsContainer"] ?? "models";
                var datasetContainerName = configuration["Storage:DatasetContainer"] ?? "dataset";
                var localModelsFolder = configuration["Storage:LocalModelsFolder"] ?? "models";
                var localDatasetFolder = configuration["Storage:LocalDatasetFolder"] ?? "dataset";
                var recognitionEngine = configuration["Recognition:Engine"] ?? "PcaSvm";

                if (useCloudStorage)
                {
                    services.AddSingleton(x =>
                    {
                        var config = x.GetRequiredService<IConfiguration>();
                        var connectionString = config.GetConnectionString("AzureBlobStorage");
                        if (string.IsNullOrWhiteSpace(connectionString))
                            throw new InvalidOperationException("Missing AzureBlobStorage connection string in Cloud mode.");
                        return new BlobServiceClient(connectionString);
                    });
                    services.AddSingleton<IFileStorageService, AzureBlobStorageService>();
                }
                else
                {
                    services.AddSingleton<IFileStorageService>(sp =>
                    {
                        var env = sp.GetRequiredService<IWebHostEnvironment>();
                        var datasetLocalDir = Path.Combine(env.ContentRootPath, localDatasetFolder);
                        return new LocalFileStorageService(datasetLocalDir);
                    });
                }

                services.AddDbContext<AppDbContext>((provider, options) =>
                {
                    var config = provider.GetRequiredService<IConfiguration>();
                    var connectionString = config.GetConnectionString("DefaultConnection");

                    options.UseNpgsql(
                        connectionString,
                        npgsqlOptions => { npgsqlOptions.MigrationsAssembly("SmartAttendance.Infrastructure"); }
                    );
                });

                services.AddScoped<TelegramBotService>();
                services.AddScoped<IMasterDataRepository, MasterDataRepository>();
                services.AddScoped<IStudentRepository, StudentRepository>();
                services.AddScoped<IAttendanceRepository, AttendanceRepository>();
                services.AddSingleton<FaceRecognitionService>(sp =>
                {
                    var env = sp.GetRequiredService<IWebHostEnvironment>();
                    var scopeFactory = sp.GetRequiredService<IServiceScopeFactory>();
                    BlobServiceClient? blobService = null;
                    if (useCloudStorage)
                        blobService = sp.GetRequiredService<BlobServiceClient>();

                    var modelsLocalDir = Path.Combine(env.ContentRootPath, localModelsFolder);
                    var datasetLocalDir = Path.Combine(env.ContentRootPath, localDatasetFolder);

                    return new FaceRecognitionService(
                        blobService,
                        modelsContainerName,
                        datasetContainerName,
                        modelsLocalDir,
                        datasetLocalDir,
                        useCloudStorage,
                        recognitionEngine,
                        scopeFactory);
                });
            }
        }
    }
}
