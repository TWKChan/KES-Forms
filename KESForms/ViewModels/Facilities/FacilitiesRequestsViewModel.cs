using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using KESForms.Models.Facilities;
using KESForms.Models;

namespace KESForms.ViewModels.Facilities
{
    public class FacilitiesRequestsViewModel
    {
        public List<FacilitiesRequest> Requests { get; set; }
        public List<FormRequestDate> Dates { get; set; }
        public List<ServiceUsersRolesLink> Roles { get; set; }
    }
}