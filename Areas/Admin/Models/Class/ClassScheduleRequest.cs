using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace TTTA.Areas.Admin.Models.Class
{
    public class ClassScheduleRequest
    {
        public long ClassId { get; set; }
        public long RoomId { get; set; }
        public string DayOfWeek { get; set; } = "";
        public TimeOnly StartTime { get; set; }
        public TimeOnly EndTime { get; set; }


    }
}