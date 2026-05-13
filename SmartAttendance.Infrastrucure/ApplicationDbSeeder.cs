using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartAttendance.Infrastructure.Enums;
using SmartAttendance.Infrastructure.Models;

namespace SmartAttendance.Infrastructure
{
    public static class ApplicationDbSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            await context.Database.MigrateAsync();

            if (await context.AcademicYears.AnyAsync())
                return;

            // Helper to keep everything UTC
            static DateTime UtcDate(int y, int m, int d, int h = 0, int min = 0, int s = 0)
                => new DateTime(y, m, d, h, min, s, DateTimeKind.Utc);

            // 1. Academic Year
            var ay2024 = new AcademicYear
            {
                Id = 1,
                Year = "2024-2025",
                StartDate = UtcDate(2024, 10, 1),
                EndDate = UtcDate(2025, 7, 31),
                IsActive = true
            };

            // 2. Grade
            var grade1 = new Grade
            {
                Id = 1,
                Code = "G1",
                Name = "Grade 1",
                Level = 1
            };

            // 3. Classroom
            var class1A = new Classroom
            {
                Id = 1,
                Name = "1A",
                GradeId = grade1.Id
            };

            // 4. Student
            var student1 = new Student
            {
                Id = 1,
                FirstName = "Sok",
                LastName = "Dara",
                Phone = "012345678",
                Email = "student@example.com",
                Code = "ST001",
                Gender = Gender.Male,
                DateOfBirth = new DateOnly(2015, 5, 10),
                TelegramId = null,
                Address = "Phnom Penh",
                ProfileUrl = null,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            // 5. Student Enrollment
            var enrollment1 = new StudentEnrollment
            {
                Id = 1,
                StudentId = student1.Id,
                ClassroomId = class1A.Id,
                AcademicYearId = ay2024.Id,
                EnrolledDate = UtcDate(2024, 10, 1),
                EndDate = null,
                Status = EnrollmentStatus.Active,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await context.AcademicYears.AddAsync(ay2024);
            await context.Grades.AddAsync(grade1);
            await context.Classrooms.AddAsync(class1A);
            await context.Students.AddAsync(student1);
            await context.StudentEnrollments.AddAsync(enrollment1);

            // ---- Attendance seed (these were already UTC but keep for clarity) ----

            var morningCheckInUtc = UtcDate(2025, 1, 5, 0, 5, 0);   // 07:05 local
            var morningCheckOutUtc = UtcDate(2025, 1, 5, 4, 30, 0);  // 11:30 local
            var afternoonInUtc = UtcDate(2025, 1, 5, 6, 0, 0);   // 13:00 local
            var afternoonOutUtc = UtcDate(2025, 1, 5, 10, 30, 0); // 17:30 local
            var eveningInUtc = UtcDate(2025, 1, 5, 10, 45, 0); // 17:45 local
            var eveningOutUtc = UtcDate(2025, 1, 5, 14, 0, 0);  // 21:00 local

            var attendanceMorning = new AttendanceRecord
            {
                Id = 1,
                StudentEnrollmentId = enrollment1.Id,
                Shift = AttendanceShift.Morning,
                Status = AttendanceStatus.Present,
                Timestamp = morningCheckOutUtc,
                CheckInAt = morningCheckInUtc,
                CheckOutAt = morningCheckOutUtc
            };

            var attendanceAfternoon = new AttendanceRecord
            {
                Id = 2,
                StudentEnrollmentId = enrollment1.Id,
                Shift = AttendanceShift.Afternoon,
                Status = AttendanceStatus.Present,
                Timestamp = afternoonOutUtc,
                CheckInAt = afternoonInUtc,
                CheckOutAt = afternoonOutUtc
            };

            var attendanceEvening = new AttendanceRecord
            {
                Id = 3,
                StudentEnrollmentId = enrollment1.Id,
                Shift = AttendanceShift.Evening,
                Status = AttendanceStatus.Present,
                Timestamp = eveningOutUtc,
                CheckInAt = eveningInUtc,
                CheckOutAt = eveningOutUtc
            };

            await context.AttendanceRecords.AddRangeAsync(
                attendanceMorning,
                attendanceAfternoon,
                attendanceEvening
            );

            await context.SaveChangesAsync();
        }
    }

}
