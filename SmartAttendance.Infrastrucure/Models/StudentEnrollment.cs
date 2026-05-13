using SmartAttendance.Infrastructure.BaseModels;
using SmartAttendance.Infrastructure.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartAttendance.Infrastructure.Models
{
    [Table("StudentEnrollment")]
    public class StudentEnrollment : BaseModel
    {
        [Key] public int Id { get; set; }

        [Required] public int StudentId { get; set; }
        public Student Student { get; set; }

        [Required] public int ClassroomId { get; set; }
        public Classroom Classroom { get; set; }

        [Required] public int AcademicYearId { get; set; }
        public AcademicYear AcademicYear { get; set; }

        public DateTime EnrolledDate { get; set; } = DateTime.UtcNow;
        public DateTime? EndDate { get; set; }
        public EnrollmentStatus Status { get; set; } = EnrollmentStatus.Active;

        public ICollection<AttendanceRecord> AttendanceRecords { get; set; } = new List<AttendanceRecord>();
    }
}