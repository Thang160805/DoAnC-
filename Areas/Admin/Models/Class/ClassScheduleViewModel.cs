using System;
using System.Collections.Generic;

namespace TTTA.Areas.Admin.Models.Class
{
    public class ClassScheduleViewModel
    {
        public long? SelectedClassId { get; set; }
        public List<ClassScheduleClassItemViewModel> Classes { get; set; } = new();
        public List<RoomClassItemViewModel> Rooms { get; set; } = new();
    }

    public class ClassScheduleClassItemViewModel
    {
        public long Id { get; set; }
        public string ClassName { get; set; } = "";
        public string CourseName { get; set; } = "";
        public string Status { get; set; } = "";
        public int MaxStudents { get; set; }
        public DateOnly StartDate { get; set; }
        public List<string> Teachers { get; set; } = new();
    }

    public class RoomClassItemViewModel
    {
        public long Id { get; set; }
        public string RoomCode { get; set; } = "";
    }
}
