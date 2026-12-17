using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace KESForms.Models.Facilities
{
    public class FormRequestDate
    {
        public int Id { get; set; }
        public DateTime? Date { get; set; }
        public long Ticks { get; set; }
    }
}