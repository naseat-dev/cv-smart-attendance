using SmartAttendance.Infrastructure.Enums;

namespace SmartAttendance.Application.Dtos.Student.Attendance
{
    public class AttendanceRecordDto
    {
        public int Id { get; set; }
        public int StudentEnrollmentId { get; set; }
        public DateTime Timestamp { get; set; }
        public AttendanceShift Shift { get; set; }
        public AttendanceStatus Status { get; set; }
    }
}