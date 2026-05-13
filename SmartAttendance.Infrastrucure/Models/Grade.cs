using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartAttendance.Infrastructure.Models
{
    [Table("Grade")]
    public class Grade
    {
        [Key] public int Id { get; set; }
        [StringLength(20)] public string Code { get; set; } = string.Empty;
        [StringLength(50)] [Required] public string Name { get; set; } = string.Empty;
        [Required] public int Level { get; set; }
        public ICollection<Classroom> Classrooms { get; set; } = new List<Classroom>();
    }
}