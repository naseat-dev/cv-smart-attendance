namespace SmartAttendance.Application.Dtos.MasterData
{
    public class GradeDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int Level { get; set; }
    }
}