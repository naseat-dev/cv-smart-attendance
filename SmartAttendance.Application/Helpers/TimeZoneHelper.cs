namespace SmartAttendance.Application.Helpers
{
    public class TimeZoneHelper
    {
        private static readonly TimeZoneInfo CambodiaTimeZone =
            TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");

        public static DateTime ToLocalTime(DateTime utcTime)
        {
            if (utcTime.Kind != DateTimeKind.Utc)
                utcTime = DateTime.SpecifyKind(utcTime, DateTimeKind.Utc);

            return TimeZoneInfo.ConvertTimeFromUtc(utcTime, CambodiaTimeZone);
        }
    }
}
