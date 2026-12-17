using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using KESForms.Models;
using System.Web.Mvc;

namespace KESForms.ViewModels
{
    public class ServiceUserUrlViewModel
    {
        public ServiceUser User { get; set; }
        public string Url { get; set; }
        public List<string> SelectedRoles { get; set; }
        public List<SelectListItem> Roles { get; set; }
        public List<ServiceUsersRolesLink> UserRoles { get; set; }
        public bool HasPassword { get; set; }
        public bool Delete { get; set; }
    }
}