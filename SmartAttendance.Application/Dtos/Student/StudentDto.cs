using System.ComponentModel.DataAnnotations;
using SmartAttendance.Infrastructure.Enums;

namespace SmartAttendance.Application.Dtos.Student
{
    public class StudentDto
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Code is required")]
        public string Code { get; set; } = string.Empty;

        [Required] public string FirstName { get; set; } = string.Empty;
        [Required] public string LastName { get; set; } = string.Empty;
        [Required] public Gender Gender { get; set; }
        public string? Phone { get; set; } = string.Empty;
        public string? Email { get; set; }
        [Required] public DateOnly DateOfBirth { get; set; }
        public string? Address { get; set; }
        public byte[]? ProfileImage { get; set; }
        public List<byte[]>? FaceImages { get; set; }

        [Required] public int ClassroomId { get; set; }
        [Required] public int AcademicYearId { get; set; }
    }
}