using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace TTTA.Models
{
    public class StudentCourses
    {
        [Key]
        public long Id {get; set;}
        public long StudentId {get; set;}
        public long CourseId {get; set;}
        public DateOnly EnrolledAt {get; set;}
        public Courses Course {get; set;} = null!;
        public Students Student {get; set;} = null!;
    
    }
    
}