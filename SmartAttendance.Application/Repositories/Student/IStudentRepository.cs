using SmartAttendance.Application.Dtos;
using SmartAttendance.Application.Dtos.ResponseResult;
using SmartAttendance.Application.Dtos.Student;

namespace SmartAttendance.Application.Repositories.Student
{
    public interface IStudentRepository
    {
        Task<PaginatedResult<StudentReadDto>> GetAllAsync(PaginatedFilterDto paginationFilter, StudentFilterDto filter);
        Task<ResponseResult<bool>> SaveAsync(StudentDto data, CancellationToken cancellation);
        Task<ResponseResult<StudentReadDto>> GetByIdAsync(int id);
        Task<ResponseResult<StudentReadDto>> GetByCodeAsync(string code);
        Task<ResponseResult<bool>> DeleteAsync(int id);
    }
}