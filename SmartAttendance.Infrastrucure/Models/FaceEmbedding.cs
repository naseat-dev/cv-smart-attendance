using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using SmartAttendance.Infrastructure.BaseModels;

namespace SmartAttendance.Infrastructure.Models
{
    [Table("FaceEmbedding")]
    public class FaceEmbedding : BaseModel
    {
        [Key] public int Id { get; set; }

        [Required] public int StudentId { get; set; }
        public Student Student { get; set; }
        [Column(TypeName = "real[]")] public float[] Embedding { get; set; } = Array.Empty<float>();
    }
}