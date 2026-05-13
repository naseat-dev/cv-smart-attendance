
namespace SmartAttendance.Infrastructure.Enums
{
    public enum AutoAttendanceResult
    {
        None = 0,
        NotEnrolledOrError = 1,
        CheckInCreated = 2,
        CheckOutUpdated = 3,
        DuplicateIgnored = 4
    }
}
