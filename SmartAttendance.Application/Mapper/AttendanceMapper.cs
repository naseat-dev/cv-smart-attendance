using SmartAttendance.Application.Dtos.Student.Attendance;
using SmartAttendance.Application.Helpers;
using SmartAttendance.Infrastructure.Enums;
using SmartAttendance.Infrastructure.Models;

namespace SmartAttendance.Application.Mapper
{
    public static class AttendanceMapper
    {
        private static AttendanceRecordReadDto Map(AttendanceRecord entity)
        {
            return new AttendanceRecordReadDto
            {
                Id = entity.Id,
                StudentEnrollmentId = entity.StudentEnrollmentId,
                StudentName = $"{entity.StudentEnrollment.Student.FirstName} {entity.StudentEnrollment.Student.LastName}",
                ClassRoomName = entity.StudentEnrollment.Classroom.Name,
                AcademicYearName = entity.StudentEnrollment.AcademicYear.Year,
                Timestamp = entity.Timestamp,
                Shift = entity.Shift,
                Status = entity.Status
            };
        }

        public static List<AttendanceRecordReadDto> Map(IEnumerable<AttendanceRecord> entities)
        {
            return entities.Select(Map).ToList();
        }

        public static AttendanceRecord Map(AttendanceRecordDto dto)
        {
            return new AttendanceRecord
            {
                Id = dto.Id,
                StudentEnrollmentId = dto.StudentEnrollmentId,
                Timestamp = dto.Timestamp,
                Shift = dto.Shift,
                Status = dto.Status
            };
        }

        public static AttendanceRowDto MapRow(StudentEnrollment enrollment, AttendanceRecord? record, AttendanceShift? forcedShift = null)
        {
            var dto = new AttendanceRowDto
            {
                StudentCode = enrollment.Student.Code,
                StudentName = $"{enrollment.Student.FirstName} {enrollment.Student.LastName}",
                ClassroomName = enrollment.Classroom.Name,
                AcademicYearName = enrollment.AcademicYear.Year,
                IsPresent = record != null,
                IsAbsent = record == null
            };

            if (record != null)
            {
                dto.Shift = record.Shift;
                dto.CheckInAt = record.CheckInAt;
                dto.CheckOutAt = record.CheckOutAt;

                ApplyLateAndEarlyLeaveFlags(dto, record);
            }
            else if (forcedShift.HasValue)
            {
                dto.Shift = forcedShift.Value;
            }

            return dto;
        }

        public static AttendanceOverviewDto MapOverview(DateOnly date, AttendanceShift? shift, IReadOnlyCollection<AttendanceRowDto> rows, IReadOnlyCollection<AttendanceRecord> records)
        {
            var total = rows.Count;
            var present = rows.Count(r => r.IsPresent);
            var absent = rows.Count(r => r.IsAbsent || !r.IsPresent);

            var completed = records.Count(r => r.CheckOutAt != null);
            var checkInOnly = records.Count(r => r.CheckOutAt == null);

            return new AttendanceOverviewDto
            {
                Date = date,
                Shift = shift,
                TotalEnrollments = total,
                PresentCount = present,
                AbsentCount = absent,
                CompletedCount = completed,
                CheckInOnlyCount = checkInOnly
            };
        }
        private static void ApplyLateAndEarlyLeaveFlags(AttendanceRowDto dto, AttendanceRecord record)
        {
            dto.IsLate = ShiftTimeRulesHelper.IsLate(record.CheckInAt, record.Shift);
            dto.IsEarlyLeave = ShiftTimeRulesHelper.IsEarlyLeave(record.CheckOutAt, record.Shift);
        }

    }
}