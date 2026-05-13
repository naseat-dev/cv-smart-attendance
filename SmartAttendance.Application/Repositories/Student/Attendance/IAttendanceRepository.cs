using SmartAttendance.Application.Dtos;
using SmartAttendance.Application.Dtos.ResponseResult;
using SmartAttendance.Application.Dtos.Student.Attendance;
using SmartAttendance.Infrastructure.Enums;

namespace SmartAttendance.Application.Repositories.Student.Attendance
{
    public interface IAttendanceRepository
    {
        Task<PaginatedResult<AttendanceRecordReadDto>> GetPagedAsync(PaginatedFilterDto pagination,
            AttendanceFilterDto filter);

        Task AddAsync(AttendanceRecordDto entity);
        Task UpdateAsync(AttendanceRecordDto entity);
        Task DeleteAsync(int id);
        Task AddRangeAsync(List<AttendanceRecordDto> records);

        Task<AutoAttendanceResultInfoDto> RecordAutoAsync(string studentCode, DateTime timestamp,
            CancellationToken cancellationToken = default);

        Task<AttendanceDashboardResultDto> GetDashboardAsync(DashboardFilterDto filter, CancellationToken cancellationToken = default);
    }
}