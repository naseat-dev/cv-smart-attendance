using SmartAttendance.Infrastructure.Enums;

namespace SmartAttendance.Application.Dtos.Student.Attendance
{
    public class AttendanceRowDto
    {
        public string StudentCode { get; set; } = default!;
        public string StudentName { get; set; } = default!;
        public string? ClassroomName { get; set; }
        public string? AcademicYearName { get; set; }
        public AttendanceShift Shift { get; set; }
        public DateTime? CheckInAt { get; set; }
        public DateTime? CheckOutAt { get; set; }
        public bool IsPresent { get; set; }
        public bool IsAbsent { get; set; }
        public bool IsLate { get; set; }
        public bool IsEarlyLeave { get; set; }
    }
}
