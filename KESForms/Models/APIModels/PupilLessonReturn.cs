using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace KESForms.Models.APIModels
{
    public class PupilLessonReturn
    {
        public string Pupil { get; set; }
        public string TeacherInitials { get; set; }
        public string TeacherFirstName { get; set; }
        public string TeacherEmail { get; set; }
        public string SetCode { get; set; }
        public string Period { get; set; }
        public string PeriodStart { get; set; }
        public string PeriodEnd { get; set; }
    }
}