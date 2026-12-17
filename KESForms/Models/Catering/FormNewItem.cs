using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace KESForms.Models.Catering
{
    public class FormNewItem
    {
        public string ItemDesc { get; set; }
        public int StaffNo { get; set; }
        public int PupilNo { get; set; }
        public float StaffCost { get; set; }
        public float PupilCost { get; set; }
        public bool Alcohol { get; set; }
    }
}