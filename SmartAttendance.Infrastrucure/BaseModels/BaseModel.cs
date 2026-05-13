using System.ComponentModel.DataAnnotations;

namespace SmartAttendance.Infrastructure.BaseModels
{
    public class BaseModel
    {
        [Required] public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}