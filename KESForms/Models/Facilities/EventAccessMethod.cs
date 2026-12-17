using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel;

namespace KESForms.Models.Facilities
{
    public class EventAccessMethod
    {
        public int Id { get; set; }
        public AccessMethod AccessMethod { get; set; }
        [DisplayName("Time Open")]
        public TimeSpan AccessStartTime { get; set; }
        [DisplayName("Time Close")]
        public TimeSpan AccessEndTime { get; set; }
        public FacilitiesRequest Request { get; set; }
    }
}