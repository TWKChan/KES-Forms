using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel;

namespace KESForms.Models
{
    public class ServiceUserRole
    {
        public int Id { get; set; }
        public string Role { get; set; }
        [DisplayName("In Use?")]
        public bool InUse { get; set; }
    }
}