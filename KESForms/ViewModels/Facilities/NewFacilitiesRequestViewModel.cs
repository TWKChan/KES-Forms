using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using KESForms.Models.Facilities;
using System.Web.Mvc;

namespace KESForms.ViewModels
{
    public class NewFacilitiesRequestViewModel
    {
        public FacilitiesRequest Request { get; set; }
        public string AccessMethodId { get; set; }
        public List<SelectListItem> AccessMethods { get; set; }
        public string RoomId { get; set; }
        public List<SelectListItem> Rooms { get; set; }
        public string AccessItems { get; set; }
        public string RoomItems { get; set; }
        public EventAccessMethod Access { get; set; }
        public string RequestDates { get; set; }
        public FacilitiesRequestDate RequestDate { get; set; }
        public List<FacilitiesRequestDate> RequestDatesList { get; set; }
    }
}