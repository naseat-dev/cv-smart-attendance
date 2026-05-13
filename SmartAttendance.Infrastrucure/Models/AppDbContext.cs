using Microsoft.EntityFrameworkCore;

namespace SmartAttendance.Infrastructure.Models
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Student> Students { get; set; }
        public DbSet<AcademicYear> AcademicYears { get; set; }
        public DbSet<Classroom> Classrooms { get; set; }
        public DbSet<Grade> Grades { get; set; }
        public DbSet<StudentEnrollment> StudentEnrollments { get; set; }

        public DbSet<AttendanceRecord> AttendanceRecords { get; set; }
        public DbSet<FaceEmbedding> FaceEmbeddings { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<FaceEmbedding>()
                .Property(f => f.Embedding)
                .HasColumnType("real[]");
            modelBuilder.Entity<FaceEmbedding>()
                .Ignore(e => e.CreatedAt)
                .Ignore(e => e.UpdatedAt);
            // ------------------------------
            // Student
            // ------------------------------
            modelBuilder.Entity<Student>(entity =>
            {
                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd();

                // Unique student code
                entity.HasIndex(s => s.Code)
                    .IsUnique();

                // Store Gender as string
                entity.Property(s => s.Gender)
                    .HasConversion<string>();
            });

            // -------------------------
            // Classroom
            // -------------------------
            modelBuilder.Entity<Classroom>(entity =>
            {
                entity.Property(c => c.Id)
                    .ValueGeneratedOnAdd();
                // 1 Grade -> Many Classrooms
                entity.HasOne(c => c.Grade)
                    .WithMany(g => g.Classrooms)
                    .HasForeignKey(c => c.GradeId)
                    .OnDelete(DeleteBehavior.Cascade)
                    .HasConstraintName("FK_Classroom_Grade");
            });

            // ------------------------------
            // StudentEnrollment
            // ------------------------------
            modelBuilder.Entity<StudentEnrollment>(entity =>
            {
                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd();

                entity.HasOne(e => e.Student)
                    .WithMany(s => s.StudentEnrollments)
                    .HasForeignKey(e => e.StudentId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Classroom)
                    .WithMany(c => c.StudentEnrollments)
                    .HasForeignKey(e => e.ClassroomId);

                entity.HasOne(e => e.AcademicYear)
                    .WithMany(y => y.StudentEnrollments)
                    .HasForeignKey(e => e.AcademicYearId);

                // Prevent duplicate enrollment
                entity.HasIndex(e => new { e.StudentId, e.ClassroomId, e.AcademicYearId })
                    .IsUnique();
            });

            // ------------------------------
            // AttendanceRecord (link to Enrollment)
            // ------------------------------
            modelBuilder.Entity<AttendanceRecord>(entity =>
            {
                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd();

                entity.HasOne(a => a.StudentEnrollment)
                    .WithMany(e => e.AttendanceRecords)
                    .HasForeignKey(a => a.StudentEnrollmentId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // ------------------------------
            // FaceEmbedding
            // ------------------------------
            modelBuilder.Entity<FaceEmbedding>(entity =>
            {
                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd();
                entity.HasOne(f => f.Student)
                    .WithMany(s => s.FaceEmbeddings)
                    .HasForeignKey(f => f.StudentId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}