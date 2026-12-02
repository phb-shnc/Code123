using Code123.Models;
using Microsoft.EntityFrameworkCore;

namespace Code123.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Learning DB Sets
        public DbSet<LearningPathModel> LearningPaths { get; set; } = null!;
        public DbSet<UnitModel> Units { get; set; } = null!;
        public DbSet<LessonModel> Lessons { get; set; } = null!;
        public DbSet<ExerciseQuestionModel> ExerciseQuestions { get; set; } = null!;
        public DbSet<StudentProgressModel> StudentProgress { get; set; } = null!;
        public DbSet<StudentPointHistoryModel> StudentPointHistory { get; set; } = null!;
        public DbSet<StudentLearningPathEnrollmentModel> StudentLearningPathEnrollments { get; set; } = null!;

        // Registration & Identity DB Sets
        public DbSet<User> Users => Set<User>();
        public DbSet<Role> Roles => Set<Role>();
        public DbSet<UserRole> UserRoles => Set<UserRole>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Learning Path Configuration
            modelBuilder.Entity<LearningPathModel>(entity =>
            {
                entity.ToTable("LearningPaths");

                entity.Property(path => path.Level)
                    .HasMaxLength(20);

                entity.Property(path => path.Status)
                    .HasMaxLength(20);

                entity.Property(path => path.DisplayOrder)
                    .HasDefaultValue(1);

                entity.Property(path => path.CreatedAt)
                    .HasDefaultValueSql("SYSUTCDATETIME()");

                entity.HasMany(path => path.UnitsModel)
                    .WithOne(unit => unit.LearningPathsModel)
                    .HasForeignKey(unit => unit.LearningPathId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Unit Configuration
            modelBuilder.Entity<UnitModel>(entity =>
            {
                entity.ToTable("Units");

                entity.HasMany(unit => unit.LessonsModel)
                    .WithOne(lesson => lesson.UnitsModel)
                    .HasForeignKey(lesson => lesson.UnitId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Lesson Configuration
            modelBuilder.Entity<LessonModel>(entity =>
            {
                entity.ToTable("Lessons", table =>
                    table.HasCheckConstraint(
                        "CK_Lessons_Content",
                        "DATALENGTH([Content]) <= 100000"));

                entity.HasMany(lesson => lesson.ExerciseQuestions)
                    .WithOne(question => question.LessonsModel)
                    .HasForeignKey(question => question.LessonId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Exercise Question Configuration
            modelBuilder.Entity<ExerciseQuestionModel>(entity =>
            {
                entity.ToTable("ExerciseQuestions");
            });

            // User Configuration
            modelBuilder.Entity<User>(entity =>
            {
                entity.ToTable("Users");

                entity.Property(u => u.Name)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(u => u.Username)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(u => u.Email)
                    .IsRequired()
                    .HasMaxLength(200);

                entity.Property(u => u.PasswordHash)
                    .IsRequired();

                entity.HasIndex(u => u.Username)
                    .IsUnique();

                entity.HasIndex(u => u.Email)
                    .IsUnique();
            });

            // Role Configuration
            modelBuilder.Entity<Role>(entity =>
            {
                entity.ToTable("Roles");

                entity.Property(r => r.RoleName)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.HasIndex(r => r.RoleName)
                    .IsUnique();
            });

            // User Role Configuration
            modelBuilder.Entity<UserRole>(entity =>
            {
                entity.HasKey(ur => new { ur.UserId, ur.RoleId });

                entity.HasOne(ur => ur.User)
                    .WithMany(u => u.UserRoles)
                    .HasForeignKey(ur => ur.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(ur => ur.Role)
                    .WithMany(r => r.UserRoles)
                    .HasForeignKey(ur => ur.RoleId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Default Roles
            modelBuilder.Entity<Role>().HasData(
                new Role { Id = 1, RoleName = "Student" },
                new Role { Id = 2, RoleName = "Admin" }
            );

            // Student Progress Configuration
            modelBuilder.Entity<StudentProgressModel>(entity =>
            {
                entity.ToTable("StudentProgress");

                entity.Property(p => p.Status)
                    .IsRequired()
                    .HasMaxLength(20)
                    .HasDefaultValue("Locked");

                entity.Property(p => p.HighestScore)
                    .HasDefaultValue(0);

                entity.HasIndex(p => new { p.UserId, p.LessonId })
                    .IsUnique();

                entity.HasOne(p => p.User)
                    .WithMany(u => u.StudentProgress)
                    .HasForeignKey(p => p.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(p => p.Lesson)
                    .WithMany(l => l.StudentProgress)
                    .HasForeignKey(p => p.LessonId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Student Point History Configuration
            modelBuilder.Entity<StudentPointHistoryModel>(entity =>
            {
                entity.ToTable("StudentPointHistory");

                entity.Property(p => p.Points)
                    .IsRequired();

                entity.Property(p => p.ActivityType)
                    .IsRequired()
                    .HasMaxLength(20);

                entity.Property(p => p.EarnedAt)
                    .HasDefaultValueSql("SYSUTCDATETIME()");

                entity.HasOne(p => p.User)
                    .WithMany()
                    .HasForeignKey(p => p.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(p => p.Lesson)
                    .WithMany()
                    .HasForeignKey(p => p.LessonId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(p => new { p.UserId, p.EarnedAt });
            });

            // Student Learning Path Enrollment Configuration
            modelBuilder.Entity<StudentLearningPathEnrollmentModel>(entity =>
            {
                entity.ToTable("StudentLearningPathEnrollments");

                entity.HasIndex(e => new { e.UserId, e.LearningPathId })
                    .IsUnique();

                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.LearningPath)
                    .WithMany()
                    .HasForeignKey(e => e.LearningPathId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}