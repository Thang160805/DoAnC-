using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace TTTA.Areas.Admin.Models.Course
{
    public class CourseRequest
    {
        public string CourseCode {get; set;} = "";
        public string CourseName {get; set;} = "";
        public string Description {get; set;} = "";
        public string Level {get; set;} = "";
        public int Duration {get; set;}
        public long Price {get; set;}
        public int MaxStudents {get; set;}
        public int MinStudents {get; set;}
    
    }
}