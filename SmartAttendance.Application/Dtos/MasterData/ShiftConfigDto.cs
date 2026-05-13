using SmartAttendance.Infrastructure.Enums;
namespace SmartAttendance.Application.Dtos.MasterData
{
    public class ShiftConfigDto
    {
        public AttendanceShift Shift { get; set; }
        public TimeSpan Start { get; set; }
        public TimeSpan End { get; set; }
    }
}
