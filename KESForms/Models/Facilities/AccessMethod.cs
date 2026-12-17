using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel;

namespace KESForms.Models.Facilities
{
    public class AccessMethod
    {
        public int Id { get; set; }
        [DisplayName("Access Method")]
        public string Method { get; set; }
        [DisplayName("Access Type")]
        public AccessMethodType AccessMethodType { get; set; }
    }
}