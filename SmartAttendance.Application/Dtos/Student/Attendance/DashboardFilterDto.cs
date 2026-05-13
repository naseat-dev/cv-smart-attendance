
using SmartAttendance.Infrastructure.Enums;

namespace SmartAttendance.Application.Dtos.Student.Attendance
{
    public  class DashboardFilterDto
    {
        public DateOnly DateRegister { get; set; }
        public int? ClassroomId { get; set; }
        public AttendanceShift? AttendanceShift { get; set; }
    }
}
