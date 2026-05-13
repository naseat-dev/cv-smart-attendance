using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartAttendance.Infrastructure.Models
{
    [Table("Classroom")]
    public class Classroom
    {
        [Key] public int Id { get; set; }
        [StringLength(150)] public string Name { get; set; } = string.Empty;

        public int GradeId { get; set; }
        public Grade Grade { get; set; } = default!;
        public ICollection<StudentEnrollment> StudentEnrollments { get; set; } = new List<StudentEnrollment>();
    }
}