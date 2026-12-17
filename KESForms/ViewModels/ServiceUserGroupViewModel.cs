using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using KESForms.Models;
using System.Web.Mvc;

namespace KESForms.ViewModels
{
    public class ServiceUserGroupViewModel
    {
        public ServiceUserGroup ServiceUserGroup { get; set; }
        public List<SelectListItem> ServiceUsers { get; set; }
        public List<string> ServiceUserId { get; set; }
    }
}