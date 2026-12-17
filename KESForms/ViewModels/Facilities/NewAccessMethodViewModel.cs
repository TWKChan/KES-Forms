using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using KESForms.Models.Facilities;

namespace KESForms.ViewModels
{
    public class NewAccessMethodViewModel
    {
        public AccessMethod AccessMethod { get; set; }
        public List<SelectListItem> AccessMethodTypes { get; set; }
        public string AccessMethodTypeId { get; set; }
    }
}