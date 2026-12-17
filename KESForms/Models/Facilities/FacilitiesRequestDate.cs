using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel;

namespace KESForms.Models.Facilities
{
    public class FacilitiesRequestDate
    {
        public int Id { get; set; }
        [DisplayName("Start Date & Time")]
        public DateTime EventStartDateTime { get; set; }
        [DisplayName("Finish Date & Time")]
        public DateTime EventEndDateTime { get; set; }
        public FacilitiesRequest Request { get; set; }
        [DisplayName("Events")]
        public int Event { get; set; }
        public bool Cancelled { get; set; }
    }
}