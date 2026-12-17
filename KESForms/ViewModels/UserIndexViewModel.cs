using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using KESForms.Models;

namespace KESForms.ViewModels
{
    public class UserIndexViewModel
    {
        public ServiceUser ServiceUser { get; set; }
        public bool Delete { get; set; }
    }
}