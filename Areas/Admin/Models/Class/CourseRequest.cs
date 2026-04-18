using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace TTTA.Areas.Admin.Models.Class
{
    public class CourseRequest
    {
        public long? CourseId {get; set;}
        public long? ClassId {get; set;}
        public List<long> StudentIds {get; set;} = new List<long>();
    }
}
