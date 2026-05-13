using SmartAttendance.Application.Dtos.MasterData;

namespace SmartAttendance.Application.Repositories.MasterData
{
    public interface IMasterDataRepository
    {
        Task<IEnumerable<GradeDto>> GetAllGradesAsync();
        Task<IEnumerable<ClassroomDto>> GetAllClassroomsAsync();
        Task<IEnumerable<AcademicYearDto>> GetAllAcademicYearsAsync();
    }
}