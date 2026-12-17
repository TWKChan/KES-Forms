using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace KESForms.Models.Facilities
{
    public class EventLocation
    {
        public int Id { get; set; }
        public string Location { get; set; }
        public string Layout { get; set; }
        public string Notes { get; set; }
        public FacilitiesRequest Request { get; set; }
        public string Draw { get; set; }
    }
}