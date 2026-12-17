using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using KESForms.Models.Facilities;

namespace KESForms.ViewModels.Facilities
{
    public class FacilitiesAttachmentViewModel
    {
        public FacilitiesRequest Request { get; set; }
        public List<EventAccessMethod> EventAccessMethods { get; set; }
        public List<EventLocation> EventLocations { get; set; }
        public List<FacilitiesRequestDate> RequestDates { get; set; }
    }
}