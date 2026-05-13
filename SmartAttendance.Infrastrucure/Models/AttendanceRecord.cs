using SmartAttendance.Infrastructure.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartAttendance.Infrastructure.Models
{
    [Table("AttendanceRecord")]
    public class AttendanceRecord
    {
        [Key] public int Id { get; set; }

        [Required] public int StudentEnrollmentId { get; set; }

        public StudentEnrollment StudentEnrollment { get; set; } = null!;

        [Required] public AttendanceShift Shift { get; set; }

        [Required] public AttendanceStatus Status { get; set; }
        public DateTime CheckInAt { get; set; }
        public DateTime? CheckOutAt { get; set; }

        [Required] 
        public DateTime Timestamp { get; set; }
    }
}