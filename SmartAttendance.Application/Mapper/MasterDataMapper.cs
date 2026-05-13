using SmartAttendance.Application.Dtos.MasterData;
using SmartAttendance.Infrastructure.Models;

namespace SmartAttendance.Application.Mapper
{
    public static class MasterDataMapper
    {
        public static GradeDto Map(Grade entity)
        {
            return new GradeDto
            {
                Id = entity.Id,
                Code = entity.Code,
                Name = entity.Name,
                Level = entity.Level
            };
        }

        public static ClassroomDto Map(Classroom entity)
        {
            return new ClassroomDto
            {
                Id = entity.Id,
                Name = entity.Name,
                GradeId = entity.GradeId,
            };
        }

        public static AcademicYearDto Map(AcademicYear entity)
        {
            return new AcademicYearDto
            {
                Id = entity.Id,
                Year = entity.Year,
                StartDate = entity.StartDate,
                EndDate = entity.EndDate,
                IsActive = entity.IsActive
            };
        }
    }
}