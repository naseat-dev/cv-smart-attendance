using SmartAttendance.Infrastructure.BaseModels;
using SmartAttendance.Infrastructure.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartAttendance.Infrastructure.Models
{
    [Table("Student")]
    public class Student : BaseModel
    {
        [Key] public int Id { get; set; }
        [Required] [StringLength(100)] public string FirstName { get; set; } = string.Empty;
        [Required] [StringLength(100)] public string LastName { get; set; } = string.Empty;


        [StringLength(20)] public string Phone { get; set; } = string.Empty;

        [StringLength(200)] public string? Email { get; set; } = string.Empty;

        [StringLength(20)] [Required] public string Code { get; set; } = string.Empty;
        [Required] public Gender Gender { get; set; }
        [Required] public DateOnly DateOfBirth { get; set; }
        [StringLength(100)] public string? TelegramId { get; set; } = string.Empty;
        [StringLength(500)] public string? Address { get; set; } = string.Empty;

        [StringLength(500)] public string? ProfileUrl { get; set; }
        public ICollection<StudentEnrollment> StudentEnrollments { get; set; } = new List<StudentEnrollment>();

        public ICollection<FaceEmbedding> FaceEmbeddings { get; set; } = new List<FaceEmbedding>();
    }
}