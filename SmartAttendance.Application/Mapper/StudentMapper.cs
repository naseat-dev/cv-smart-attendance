using SmartAttendance.Application.Dtos.Student;
using SmartAttendance.Infrastructure.Enums;
using SmartAttendance.Infrastructure.Models;

namespace SmartAttendance.Application.Mapper
{
    public static class StudentMapper
    {
        public static List<StudentReadDto> Map(List<StudentEnrollment> students)
        {
            if (students.Count == 0)
                return new List<StudentReadDto>();

            var list = new List<StudentReadDto>();

            foreach (var s in students)
            {
                list.Add(new StudentReadDto
                {
                    Id = s.Id,
                    DateOfBirth = s.Student.DateOfBirth,
                    Gender = s.Student.Gender,
                    FirstName = s.Student.FirstName,
                    LastName = s.Student.LastName,
                    CreatedAt = s.CreatedAt,
                    Address = s.Student.Address,
                    Code = s.Student.Code,
                    Email = s.Student.Email,
                    Phone = s.Student.Phone
                });
            }

            return list;
        }

        public static StudentReadDto MapDetail(StudentEnrollment s)
        {
            return new StudentReadDto
            {
                Id = s.Id,
                FirstName = s.Student.FirstName.Trim(),
                LastName = s.Student.LastName.Trim(),
                DateOfBirth = s.Student.DateOfBirth,
                Gender = s.Student.Gender,
                Email = s.Student.Email,
                Address = s.Student.Address,
                ClassroomId = s.ClassroomId,
                AcademicYearId = s.AcademicYearId,
                Code = s.Student.Code,
                Phone = s.Student.Phone
            };
        }

        public static Student MapToEntity(StudentDto dto)
        {
            var student = new Student
            {
                LastName = dto.LastName.Trim(),
                FirstName = dto.FirstName.Trim(),
                Code = dto.Code.Trim(),
                Gender = dto.Gender,
                DateOfBirth = dto.DateOfBirth,
                Phone = dto.Phone?.Trim() ?? string.Empty,
                Email = dto.Email,
                Address = dto.Address,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                StudentEnrollments = new List<StudentEnrollment>()
            };

            if (dto.ClassroomId > 0 && dto.AcademicYearId > 0)
            {
                var enrollment = new StudentEnrollment
                {
                    Student = student,
                    ClassroomId = dto.ClassroomId,
                    AcademicYearId = dto.AcademicYearId,
                    Status = EnrollmentStatus.Active,
                    EnrolledDate = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                };

                student.StudentEnrollments.Add(enrollment);
            }

            return student;
        }

        public static Student Map(StudentDto dto, Student existing)
        {
            existing.FirstName = dto.FirstName.Trim();
            existing.LastName = dto.LastName.Trim();
            existing.Code = dto.Code.Trim();
            existing.Phone = dto.Phone.Trim();
            existing.Email = dto.Email?.Trim();
            existing.Address = dto.Address?.Trim();

            existing.Gender = dto.Gender;
            existing.DateOfBirth = dto.DateOfBirth;

            existing.UpdatedAt = DateTime.UtcNow;

            if (dto.ClassroomId > 0 && dto.AcademicYearId > 0)
            {
                var currentEnrollment = existing.StudentEnrollments
                    .OrderByDescending(e => e.CreatedAt)
                    .FirstOrDefault();

                if (currentEnrollment == null ||
                    currentEnrollment.ClassroomId != dto.ClassroomId ||
                    currentEnrollment.AcademicYearId != dto.AcademicYearId)
                {
                    existing.StudentEnrollments.Add(new StudentEnrollment
                    {
                        ClassroomId = dto.ClassroomId,
                        AcademicYearId = dto.AcademicYearId,
                        Status = EnrollmentStatus.Active,
                        EnrolledDate = DateTime.UtcNow,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });
                }
            }

            return existing;
        }

    }
}
