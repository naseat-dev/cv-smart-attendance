using SmartAttendance.Infrastructure.Enums;

namespace SmartAttendance.Application.Dtos.Student.Attendance
{
    public class AttendanceOverviewDto
    {
        public DateOnly Date { get; set; }
        public AttendanceShift? Shift { get; set; }
        public int TotalEnrollments { get; set; }
        public int PresentCount { get; set; }
        public int AbsentCount { get; set; }
        public int CompletedCount { get; set; }
        public int CheckInOnlyCount { get; set; }
    }
}
