namespace SmartAttendance.Application.Dtos.Student.Attendance
{
    public class AttendanceDashboardResultDto
    {
        public AttendanceOverviewDto Overview { get; set; } = default!;
        public List<AttendanceRowDto> Rows { get; set; } = new();
    }
}
