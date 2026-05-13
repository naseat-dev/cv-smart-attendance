using SmartAttendance.Infrastructure.Enums;

namespace SmartAttendance.Application.Dtos.Student.Attendance
{
    public class AttendanceRecordReadDto
    {
        public int Id { get; set; }
        public int StudentEnrollmentId { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public string ClassRoomName { get; set; } = string.Empty;
        public string AcademicYearName { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
        public AttendanceShift Shift { get; set; }
        public AttendanceStatus Status { get; set; }
    }
}