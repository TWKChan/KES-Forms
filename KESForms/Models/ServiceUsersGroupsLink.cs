using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace KESForms.Models
{
    public class ServiceUsersGroupsLink
    {
        public int Id { get; set; }
        public ServiceUserGroup ServiceUserGroup { get; set; }
        public ServiceUser ServiceUser { get; set; }
    }
}