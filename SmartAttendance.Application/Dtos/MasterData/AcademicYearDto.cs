namespace SmartAttendance.Application.Dtos.MasterData
{
    public class AcademicYearDto
    {
        public int Id { get; set; }
        public string Year { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public bool IsActive { get; set; } = false;
    }
}