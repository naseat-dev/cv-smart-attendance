using Microsoft.EntityFrameworkCore;
using Npgsql;
using SmartAttendance.Application.Constants;
using SmartAttendance.Application.Dtos;
using SmartAttendance.Application.Dtos.ResponseResult;
using SmartAttendance.Application.Dtos.Student;
using SmartAttendance.Application.Mapper;
using SmartAttendance.Application.Services.AzureBlob;
using SmartAttendance.Application.Services.FaceRecognition;
using SmartAttendance.Infrastructure.Models;

namespace SmartAttendance.Application.Repositories.Student
{
    public class StudentRepository(
        AppDbContext dbContext,
        IFileStorageService fileStorageService,
        FaceRecognitionService faceRecognition)
        : IStudentRepository
    {
        private readonly AppDbContext _dbContext = dbContext;

        public async Task<ResponseResult<StudentReadDto>> GetByCodeAsync(string code)
        {
            try
            {
                var existStudent = await _dbContext.StudentEnrollments
                    .Include(s => s.Student)
                    .FirstOrDefaultAsync(s => s.Student.Code == code);
                if (existStudent == null)
                {
                    return await ResponseResult<StudentReadDto>.FailureAsync(MessageConstant.NotFound, 404);
                }

                var resultMapped = StudentMapper.MapDetail(existStudent);
                return await ResponseResult<StudentReadDto>.SuccessAsync(resultMapped, MessageConstant.RetrieveSuccess);
            }
            catch (Exception ex)
            {
                return await ResponseResult<StudentReadDto>.FailureAsync(
                    $"{MessageConstant.RetrieveFailure}:{ex.Message}", 500);
            }
        }

        public async Task<ResponseResult<bool>> DeleteAsync(int id)
        {
            try
            {
                var existStudent = await _dbContext.Students.FindAsync(id);
                if (existStudent == null)
                {
                    return await ResponseResult<bool>.SuccessAsync(MessageConstant.NotFound, 404);
                }

                _dbContext.Students.Remove(existStudent);
                var isDeleted = await _dbContext.SaveChangesAsync() > 0;
                return await ResponseResult<bool>.SuccessAsync(isDeleted, MessageConstant.DeleteSuccess);
            }
            catch (Exception ex)
            {
                return await ResponseResult<bool>.FailureAsync($"{MessageConstant.DeleteFailure} : {ex.Message}", 500);
            }
        }


        public async Task<PaginatedResult<StudentReadDto>> GetAllAsync(PaginatedFilterDto paginationFilter, StudentFilterDto filter)
        {
            try
            {
                var queryableResult = _dbContext.StudentEnrollments
                    .AsNoTracking()
                    .Include(s => s.Student)
                    .AsQueryable();

                if (!string.IsNullOrEmpty(filter.SearchText))
                {
                    var trim = filter.SearchText.ToLower().Trim();
                    queryableResult = (IOrderedQueryable<StudentEnrollment>)queryableResult
                        .Where(u =>
                            u.Student.FirstName.ToLower().Contains(trim) ||
                            u.Student.LastName.ToLower().Contains(trim) ||
                            u.Student.Code.ToLower().Contains(trim)
                        );
                }

                if (filter.ClassroomId.HasValue && filter.ClassroomId > 0)
                {
                    queryableResult = queryableResult.Where(s => s.ClassroomId == filter.ClassroomId);
                }

                var paginatedUserProfiles = await queryableResult.OrderByDescending(o => o.Id)
                    .ToPaginatedListAsync(paginationFilter.PageNumber, paginationFilter.PageSize, CancellationToken.None);

                var mappedUserProfiles = StudentMapper.Map(paginatedUserProfiles.Data!);

                return PaginatedResult<StudentReadDto>.ToPaginateResult(mappedUserProfiles,
                    paginatedUserProfiles.TotalCount, paginationFilter.PageNumber, paginationFilter.PageSize);
            }
            catch (Exception ex)
            {
                throw new ApplicationException($"An error occurred while retrieving the MiniApp data. Please try again later. {ex.Message}");
            }
        }

        public async Task<ResponseResult<StudentReadDto>> GetByIdAsync(int id)
        {
            try
            {
                var existStudent = await _dbContext.StudentEnrollments
                    .Include(s => s.Student)
                    .FirstOrDefaultAsync(s => s.Id == id);
                if (existStudent == null)
                {
                    return await ResponseResult<StudentReadDto>.FailureAsync(MessageConstant.NotFound, 404);
                }

                var resultMapped = StudentMapper.MapDetail(existStudent);
                return await ResponseResult<StudentReadDto>.SuccessAsync(resultMapped, MessageConstant.RetrieveSuccess);
            }
            catch (Exception ex)
            {
                return await ResponseResult<StudentReadDto>.FailureAsync($"{MessageConstant.RetrieveFailure}:{ex.Message}", 500);
            }
        }

        public async Task<ResponseResult<bool>> SaveAsync(StudentDto data, CancellationToken cancellationToken)
        {
            const long maxFileBytes = 5 * 1024 * 1024;

            try
            {
                data.Code = data.Code?.Trim() ?? string.Empty;
                if (string.IsNullOrWhiteSpace(data.Code))
                    return await ResponseResult<bool>.FailureAsync("Student code is required.", 400);

                var existing = await _dbContext.Students
                    .FirstOrDefaultAsync(s => s.Code == data.Code, cancellationToken);

                var isNew = existing == null;

                var entity = isNew ? StudentMapper.MapToEntity(data) : StudentMapper.Map(data, existing!);

                var duplicateCodeExists = await _dbContext.Students
                    .AsNoTracking()
                    .AnyAsync(s => s.Id != entity.Id && s.Code == data.Code, cancellationToken);
                if (duplicateCodeExists)
                    return await ResponseResult<bool>.FailureAsync("Student code already exists.", 409);

                var newEmbeddings = new List<float[]>();
                if (data.FaceImages is { Count: > 0 })
                {
                    var embeddingResult = await ExtractFaceEmbeddingsAsync(data.FaceImages, cancellationToken);
                    if (!embeddingResult.IsValid)
                    {
                        return await ResponseResult<bool>.FailureAsync(embeddingResult.ErrorMessage ?? "Face embeddings could not be created.", 400);
                    }

                    newEmbeddings = embeddingResult.Embeddings;
                }

                var uploadResult = await UploadStudentImagesAsync(data, maxFileBytes);
                if (!uploadResult.IsValid)
                {
                    return await ResponseResult<bool>.FailureAsync("Profile file exceeds 5 MB limit.");
                }
                if (!string.IsNullOrWhiteSpace(uploadResult.FirstUrl))
                    entity.ProfileUrl = uploadResult.FirstUrl;

                if (isNew)
                    _dbContext.Students.Add(entity);
                else
                    _dbContext.Students.Update(entity);

                var savedStudent = await _dbContext.SaveChangesAsync(cancellationToken) > 0;

                if (savedStudent && newEmbeddings.Count > 0)
                {
                    var oldEmbeddings = await _dbContext.FaceEmbeddings
                        .Where(e => e.StudentId == entity.Id)
                        .ToListAsync(cancellationToken);

                    if (oldEmbeddings.Count > 0)
                        _dbContext.FaceEmbeddings.RemoveRange(oldEmbeddings);

                    foreach (var emb in newEmbeddings)
                    {
                        var faceEmbedding = new FaceEmbedding
                        {
                            StudentId = entity.Id,
                            Embedding = emb,
                            CreatedAt = DateTime.UtcNow,
                            UpdatedAt = DateTime.UtcNow
                        };
                        _dbContext.FaceEmbeddings.Add(faceEmbedding);
                    }

                    if (newEmbeddings.Count > 0)
                    {
                        await _dbContext.SaveChangesAsync(cancellationToken);
                        var label = !string.IsNullOrWhiteSpace(entity.Code) ? entity.Code : $"{entity.FirstName} {entity.LastName}".Trim();
                        faceRecognition.UpdateStudentEmbeddings(entity.Id, label, newEmbeddings);
                    }
                }

                if (savedStudent && (data.FaceImages is { Count: > 0 } || data.ProfileImage is { Length: > 0 }))
                {
                    await RefreshRecognitionModelSafeAsync(cancellationToken);
                }

                return await ResponseResult<bool>.SuccessAsync(savedStudent, isNew ? MessageConstant.SaveSuccess : MessageConstant.UpdateSuccess);
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                if (pg.ConstraintName == "IX_Student_Code")
                    return await ResponseResult<bool>.FailureAsync("Student code already exists.", 409);

                var message = ex.InnerException?.Message ?? ex.Message;
                return await ResponseResult<bool>.FailureAsync($"{MessageConstant.SaveFailure} {message}", 500);
            }
            catch (Exception ex)
            {
                var message = ex.InnerException?.Message ?? ex.Message;
                return await ResponseResult<bool>.FailureAsync($"{MessageConstant.SaveFailure} {message}", 500);
            }
        }

        private async Task<(bool IsValid, string? ErrorMessage, List<float[]> Embeddings)> ExtractFaceEmbeddingsAsync(
            IReadOnlyCollection<byte[]> faceImages,
            CancellationToken cancellationToken)
        {
            if (faceRecognition.InitializeTask is not null)
            {
                try
                {
                    await faceRecognition.InitializeTask.WaitAsync(cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    return (false, $"Face recognition initialization failed: {ex.Message}", new List<float[]>());
                }
            }

            if (!faceRecognition.IsInitialized)
                return (false, "Face recognition service is not ready. Please try again after the model finishes loading.", new List<float[]>());

            var embeddings = new List<float[]>();
            foreach (var imgBytes in faceImages.Where(img => img is { Length: > 0 }).Take(5))
            {
                cancellationToken.ThrowIfCancellationRequested();

                var emb = faceRecognition.GetEmbeddingFromBytes(imgBytes);
                if (emb is { Length: > 0 })
                    embeddings.Add(emb);
            }

            if (embeddings.Count == 0)
                return (false, "No face embeddings were created. Make sure the photos contain a clear, detectable face.", embeddings);

            return (true, null, embeddings);
        }

        private async Task<(bool IsValid, string? FirstUrl)> UploadStudentImagesAsync(StudentDto data, long maxFileBytes)
        {
            var imagesToUpload = new List<byte[]>();
            if (data.FaceImages is { Count: > 0 })
            {
                imagesToUpload.AddRange(data.FaceImages.Where(img => img is { Length: > 0 }));
            }
            else if (data.ProfileImage is { Length: > 0 })
            {
                imagesToUpload.Add(data.ProfileImage);
            }

            if (imagesToUpload.Count == 0)
                return (true, null);

            var filePath = data.Code;
            string? firstUrl = null;

            foreach (var image in imagesToUpload)
            {
                if (image.Length > maxFileBytes)
                    return (false, null);

                await using var uploadStream = new MemoryStream(image);
                var fileName = $"{Guid.NewGuid()}.jpg";
                var photoUrl = await fileStorageService.UploadFileAsync(fileName, uploadStream, filePath);
                if (firstUrl == null)
                    firstUrl = photoUrl;
            }

            return (true, firstUrl);
        }

        private async Task RefreshRecognitionModelSafeAsync(CancellationToken cancellationToken)
        {
            try
            {
                await faceRecognition.RefreshModelAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Face recognition model refresh failed: {ex.Message}");
            }
        }
    }
}
