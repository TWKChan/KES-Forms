using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using KESForms.Models;
using KESForms.Models.Stationery;

namespace KESForms.ViewModels.Stationery
{
    public class StationeryRequestsViewModel
    {
        public List<StationeryRequest> StationeryRequests { get; set; }
        public List<ServiceUsersRolesLink> Roles { get; set; }
    }
}