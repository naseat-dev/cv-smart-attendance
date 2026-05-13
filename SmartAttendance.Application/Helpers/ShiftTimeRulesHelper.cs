using SmartAttendance.Application.Dtos.MasterData;
using SmartAttendance.Infrastructure.Enums;

namespace SmartAttendance.Application.Helpers
{
    public static class ShiftTimeRulesHelper
    {
        private static readonly List<ShiftConfigDto> Shifts = new()
        {
            new ShiftConfigDto
            {
                Shift = AttendanceShift.Morning,
                Start = new TimeSpan(7, 0, 0),     // 07:00
                End = new TimeSpan(12, 0, 0)       // 12:00
            },
            new ShiftConfigDto
            {
                Shift = AttendanceShift.Afternoon,
                Start = new TimeSpan(13, 0, 0),     // 13:00
                End = new TimeSpan(17, 30, 0)       // 17:30
            },
            new ShiftConfigDto
            {
                Shift = AttendanceShift.Evening,
                Start = new TimeSpan(17, 31, 0),    // 17:31
                End = new TimeSpan(21, 0, 0)        // 21:00
            }
        };

        public static AttendanceShift GetCurrentShift(DateTime now)
        {
            var t = now.AddHours(7).TimeOfDay;
            var match = Shifts.FirstOrDefault(s => t >= s.Start && t <= s.End);
            return match?.Shift ?? AttendanceShift.Morning; // default fallback
        }

        private static ShiftConfigDto GetShiftConfig(AttendanceShift shift)
        {
            return Shifts.First(s => s.Shift == shift);
        }

        /// <summary>
        /// Check if check-in is late.
        /// </summary>
        public static bool IsLate(DateTime checkIn, AttendanceShift shift, int lateAfterMinutes = 15)
        {
            var config = GetShiftConfig(shift);
            return checkIn.TimeOfDay > config.Start.Add(TimeSpan.FromMinutes(lateAfterMinutes));
        }

        /// <summary>
        /// Check if check-out is early.
        /// </summary>
        public static bool IsEarlyLeave(DateTime? checkOut, AttendanceShift shift, int beforeEndMinutes = 15)
        {
            if (checkOut is null) return false;

            var config = GetShiftConfig(shift);
            return checkOut.Value.TimeOfDay < config.End.Add(TimeSpan.FromMinutes(-beforeEndMinutes));
        }

        /// <summary>
        /// Converts DateTime to TimeOnly safely.
        /// </summary>
        public static TimeOnly ToTimeOnly(DateTime dt) => TimeOnly.FromDateTime(dt);
    }
}
