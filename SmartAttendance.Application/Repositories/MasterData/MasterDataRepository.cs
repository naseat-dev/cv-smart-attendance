using Microsoft.EntityFrameworkCore;
using SmartAttendance.Application.Dtos.MasterData;
using SmartAttendance.Application.Mapper;
using SmartAttendance.Infrastructure.Models;

namespace SmartAttendance.Application.Repositories.MasterData
{
    public class MasterDataRepository : IMasterDataRepository
    {
        private readonly AppDbContext _dbContext;

        public MasterDataRepository(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<IEnumerable<GradeDto>> GetAllGradesAsync()
        {
            var grades = await _dbContext.Grades
                .AsNoTracking()
                .OrderBy(g => g.Level)
                .ToListAsync();

            return grades.Select(MasterDataMapper.Map);
        }

        public async Task<IEnumerable<ClassroomDto>> GetAllClassroomsAsync()
        {
            var classrooms = await _dbContext.Classrooms
                .Include(c => c.Grade)
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .ToListAsync();

            return classrooms.Select(MasterDataMapper.Map);
        }

        public async Task<IEnumerable<AcademicYearDto>> GetAllAcademicYearsAsync()
        {
            var years = await _dbContext.AcademicYears
                .AsNoTracking()
                .OrderByDescending(y => y.StartDate)
                .ToListAsync();

            return years.Select(MasterDataMapper.Map);
        }
    }
}