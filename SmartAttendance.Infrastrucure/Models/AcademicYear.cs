using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartAttendance.Infrastructure.Models;

[Table("AcademicYear")]
public class AcademicYear
{
    [Required] [Key] public int Id { get; set; }
    [Required] [StringLength(10)] public string Year { get; set; } = string.Empty;
    [Required] public DateTime StartDate { get; set; }

    [Required] public DateTime EndDate { get; set; }

    public bool IsActive { get; set; } = false;

    public ICollection<StudentEnrollment> StudentEnrollments { get; set; } = new List<StudentEnrollment>();
}