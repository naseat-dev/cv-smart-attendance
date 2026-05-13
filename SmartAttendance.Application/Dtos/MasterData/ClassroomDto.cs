namespace SmartAttendance.Application.Dtos.MasterData
{
    public class ClassroomDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;

        public int GradeId { get; set; }
        public GradeDto Grade { get; set; } = default!;
    }
}