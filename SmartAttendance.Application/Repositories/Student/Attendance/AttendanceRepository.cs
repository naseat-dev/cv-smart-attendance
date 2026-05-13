using Microsoft.EntityFrameworkCore;
using SmartAttendance.Application.Dtos;
using SmartAttendance.Application.Dtos.ResponseResult;
using SmartAttendance.Application.Dtos.Student.Attendance;
using SmartAttendance.Application.Helpers;
using SmartAttendance.Application.Mapper;
using SmartAttendance.Infrastructure.Enums;
using SmartAttendance.Infrastructure.Models;

namespace SmartAttendance.Application.Repositories.Student.Attendance
{
    public class AttendanceRepository : IAttendanceRepository
    {
        private readonly AppDbContext _dbContext;

        public AttendanceRepository(AppDbContext context)
        {
            _dbContext = context;
        }

        public async Task<PaginatedResult<AttendanceRecordReadDto>> GetPagedAsync(
            PaginatedFilterDto paginationFilter,
            AttendanceFilterDto filter)
        {
            try
            {
                var queryable = _dbContext.AttendanceRecords
                    .Include(a => a.StudentEnrollment)
                    .ThenInclude(e => e.Student)
                    .Include(a => a.StudentEnrollment)
                    .ThenInclude(e => e.Classroom)
                    .Include(a => a.StudentEnrollment)
                    .ThenInclude(e => e.AcademicYear)
                    .AsNoTracking()
                    .AsQueryable();

                if (!string.IsNullOrWhiteSpace(filter.StudentCode))
                {
                    queryable = queryable.Where(a =>
                        a.StudentEnrollment.Student.Code == filter.StudentCode);
                }

                var paginated = await queryable
                    .OrderByDescending(a => a.Timestamp)
                    .ToPaginatedListAsync(
                        paginationFilter.PageNumber,
                        paginationFilter.PageSize,
                        CancellationToken.None);

                var mapped = AttendanceMapper.Map(paginated.Data!);

                return PaginatedResult<AttendanceRecordReadDto>.ToPaginateResult(
                    mapped,
                    paginated.TotalCount,
                    paginationFilter.PageNumber,
                    paginationFilter.PageSize);
            }
            catch (Exception ex)
            {
                throw new ApplicationException($"An error occurred while retrieving attendance records. Please try again later. {ex.Message}");
            }
        }

        public async Task AddAsync(AttendanceRecordDto dto)
        {
            if (dto == null) throw new ArgumentNullException(nameof(dto));

            var entity = AttendanceMapper.Map(dto);
            await _dbContext.AttendanceRecords.AddAsync(entity);
            await _dbContext.SaveChangesAsync();
        }

        public async Task UpdateAsync(AttendanceRecordDto dto)
        {
            if (dto == null) throw new ArgumentNullException(nameof(dto));

            var existing = await _dbContext.AttendanceRecords.FindAsync(dto.Id);
            if (existing == null)
                throw new InvalidOperationException("Attendance record not found.");

            existing.StudentEnrollmentId = dto.StudentEnrollmentId;
            existing.Timestamp = dto.Timestamp;
            existing.Shift = dto.Shift;
            existing.Status = dto.Status;

            _dbContext.AttendanceRecords.Update(existing);
            await _dbContext.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var entity = await _dbContext.AttendanceRecords.FindAsync(id);
            if (entity != null)
            {
                _dbContext.AttendanceRecords.Remove(entity);
                await _dbContext.SaveChangesAsync();
            }
        }

        public async Task AddRangeAsync(List<AttendanceRecordDto> dtos)
        {
            if (dtos.Count == 0) return;

            var entities = dtos.Select(AttendanceMapper.Map);
            await _dbContext.AttendanceRecords.AddRangeAsync(entities);
            await _dbContext.SaveChangesAsync();
        }

        public async Task<AutoAttendanceResultInfoDto> RecordAutoAsync(string studentCode, DateTime timestamp,
            CancellationToken cancellationToken = default)
        {
            var result = new AutoAttendanceResultInfoDto()
            {
                Result = AutoAttendanceResult.NotEnrolledOrError,
                StudentCode = studentCode,
                Timestamp = timestamp
            };

            if (string.IsNullOrWhiteSpace(studentCode))
                return result;

            var shift = ShiftTimeRulesHelper.GetCurrentShift(timestamp);

            var enrollment = await _dbContext.StudentEnrollments
                .Include(e => e.Student)
                .Include(e => e.Classroom)
                .Include(e => e.AcademicYear)
                .Where(e => e.Student.Code == studentCode)
                .OrderByDescending(e => e.AcademicYearId)
                .FirstOrDefaultAsync(cancellationToken);

            if (enrollment == null)
                return result;

            result.StudentName = $"{enrollment.Student.FirstName} {enrollment.Student.LastName}";
            result.ClassroomName = enrollment.Classroom.Name;
            result.AcademicYearName = enrollment.AcademicYear.Year;
            result.Shift = shift;

            var day = timestamp.Date;

            var record = await _dbContext.AttendanceRecords
                .FirstOrDefaultAsync(a =>
                        a.StudentEnrollmentId == enrollment.Id &&
                        a.Shift == shift &&
                        a.Timestamp.Date == day,
                    cancellationToken);

            var minGap = TimeSpan.FromSeconds(30);

            if (record == null)
            {
                record = new AttendanceRecord
                {
                    StudentEnrollmentId = enrollment.Id,
                    Timestamp = timestamp,
                    Shift = shift,
                    Status = AttendanceStatus.Present,
                    CheckInAt = timestamp,
                    CheckOutAt = null
                };

                await _dbContext.AttendanceRecords.AddAsync(record, cancellationToken);
                await _dbContext.SaveChangesAsync(cancellationToken);

                result.Result = AutoAttendanceResult.CheckInCreated;
                result.CheckInAt = record.CheckInAt;
                result.CheckOutAt = record.CheckOutAt;
                return result;
            }

            if (record.CheckOutAt.HasValue)
            {
                if (timestamp - record.CheckOutAt.Value < minGap || timestamp <= record.CheckOutAt.Value)
                {
                    result.Result = AutoAttendanceResult.DuplicateIgnored;
                    result.CheckInAt = record.CheckInAt;
                    result.CheckOutAt = record.CheckOutAt;
                    return result;
                }
            }
            else
            {
                if (timestamp - record.CheckInAt < minGap)
                {
                    result.Result = AutoAttendanceResult.DuplicateIgnored;
                    result.CheckInAt = record.CheckInAt;
                    result.CheckOutAt = record.CheckOutAt;
                    return result;
                }
            }

            record.CheckOutAt = timestamp;
            await _dbContext.SaveChangesAsync(cancellationToken);

            result.Result = AutoAttendanceResult.CheckOutUpdated;
            result.CheckInAt = record.CheckInAt;
            result.CheckOutAt = record.CheckOutAt;

            return result;
        }

        public async Task<AttendanceDashboardResultDto> GetDashboardAsync(DashboardFilterDto filter, CancellationToken cancellationToken = default)
        {
            var date = filter.DateRegister;
            var localStart = new DateTime(date.Year, date.Month, date.Day, 0, 0, 0, DateTimeKind.Unspecified);
            var localEnd = localStart.AddDays(1);

            var tz = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
            var utcStart = TimeZoneInfo.ConvertTimeToUtc(localStart, tz);
            var utcEnd = TimeZoneInfo.ConvertTimeToUtc(localEnd, tz);

            var query = _dbContext.StudentEnrollments
                .Include(e => e.Student)
                .Include(e => e.Classroom)
                .Include(e => e.AcademicYear)
                .AsQueryable();

            if (filter.ClassroomId.HasValue && filter.ClassroomId > 0)
            {
                query = query.Where(e => e.ClassroomId == filter.ClassroomId);
            }

            var enrollments = await query.ToListAsync(cancellationToken);
   
            var enrollmentIds = enrollments.Select(e => e.Id).ToList();

            var recordsQuery = _dbContext.AttendanceRecords
                .Where(a =>
                    enrollmentIds.Contains(a.StudentEnrollmentId) &&
                    a.Timestamp >= utcStart &&
                    a.Timestamp < utcEnd);

            if (filter.AttendanceShift.HasValue)
            {
                recordsQuery = recordsQuery.Where(a => a.Shift == filter.AttendanceShift.Value);
            }

            if (filter.ClassroomId.HasValue && filter.ClassroomId > 0)
                recordsQuery = recordsQuery.Where(a => a.StudentEnrollment.ClassroomId == filter.ClassroomId);

            var records = await recordsQuery.ToListAsync(cancellationToken);

            var recordByEnrollment = records
                .GroupBy(r => r.StudentEnrollmentId)
                .ToDictionary(g => g.Key, g => g.First());

            var rows = new List<AttendanceRowDto>(enrollments.Count);

            foreach (var e in enrollments)
            {
                recordByEnrollment.TryGetValue(e.Id, out var record);

                if (record == null && filter.AttendanceShift == null)
                {
                    continue;
                }

                var row = AttendanceMapper.MapRow(e, record, filter.AttendanceShift);
                rows.Add(row);
            }

            var overview = AttendanceMapper.MapOverview(date, filter.AttendanceShift, rows, records);

            return new AttendanceDashboardResultDto
            {
                Overview = overview,
                Rows = rows
                    .OrderBy(r => r.ClassroomName)
                    .ThenBy(r => r.StudentName)
                    .ToList()
            };
        }

    }
}