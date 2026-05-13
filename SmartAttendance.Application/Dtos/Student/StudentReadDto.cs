using SmartAttendance.Infrastructure.Enums;

namespace SmartAttendance.Application.Dtos.Student
{
    public class StudentReadDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public Gender Gender { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public DateOnly DateOfBirth { get; set; }
        public string? Address { get; set; }
        public DateTime CreatedAt { get; set; }

        public int AcademicYearId { get; set; }
        public int ClassroomId { get; set; }
    }
}