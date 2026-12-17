using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel;

namespace KESForms.Models
{
    public class ServiceUsersRolesLink
    {
        public int Id { get; set; }
        public ServiceUser User { get; set; }
        public ServiceUserRole Role { get; set; }
        public bool Active { get; set; }
    }
}