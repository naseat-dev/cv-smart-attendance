using SmartAttendance.Infrastructure.Enums;

namespace SmartAttendance.Application.Dtos.Student.Attendance
{
    public class AutoAttendanceResultInfoDto
    {
        public AutoAttendanceResult Result { get; set; }

        public string StudentCode { get; set; } = default!;
        public string? StudentName { get; set; }
        public string? ClassroomName { get; set; }
        public string? AcademicYearName { get; set; }
        public AttendanceShift Shift { get; set; }
        public DateTime Timestamp { get; set; }
        public DateTime? CheckInAt { get; set; }
        public DateTime? CheckOutAt { get; set; }
    }
}
