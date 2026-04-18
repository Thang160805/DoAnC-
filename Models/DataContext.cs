using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using TTTA.Areas.Admin.Models;

namespace TTTA.Models
{
    public class DataContext:DbContext
    {
        public DataContext(DbContextOptions<DataContext> options) 
            : base(options) { }
        public DbSet<Users> Users { get; set; }
        public DbSet<Teachers> Teachers { get; set; }
        public DbSet<Students> Students { get; set; }
        public DbSet<Parents> Parents { get; set; }
        public DbSet<Courses> Courses { get; set; }
        public DbSet<Classes> Classes { get; set; }
        public DbSet<Teacher_Class> Teacher_Class { get; set; }
        public DbSet<StudentCourses> StudentCourses { get; set; }
        public DbSet<Enrollments> Enrollments { get; set; }
        public DbSet<Classrooms> Classrooms { get; set; }
        public DbSet<Schedules> Schedules { get; set; }
        public DbSet<CourseSchedules> CourseSchedules { get; set; }
    
    }
}
