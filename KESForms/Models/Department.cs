using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel;

namespace KESForms.Models
{
    public class Department
    {
        public int Id { get; set; }
        public string Code { get; set; }
        public string Description { get; set; }
        [DisplayName("In Use?")]
        public bool InUse { get; set; }
    }
}