using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace TTTA.Models
{
    public class Teacher_Class
    {
        [Key]
        public long Id {get; set;}
        public long TeacherId {get; set;}
        public long ClassId {get; set;}
        
    }
}