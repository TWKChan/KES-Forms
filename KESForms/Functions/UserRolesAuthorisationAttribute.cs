using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using KESForms.Models;
using Microsoft.AspNet.Identity;

namespace KESForms.Functions
{
    public class UserRolesAuthorisationAttribute : AuthorizeAttribute
    {
        private ApplicationDbContext _context;
        private readonly string[] allowedroles;

        public UserRolesAuthorisationAttribute(params string[] roles)
        {
            _context = new ApplicationDbContext();
            this.allowedroles = roles;
        }

        protected override bool AuthorizeCore(HttpContextBase httpContext)
        {
            bool authorize = false;
            var username = HttpContext.Current.User.Identity.GetUserName();
            foreach (var role in allowedroles)
            {
                var user = _context.ServiceUsersRolesLinks.Where(r => r.User.Email == username && r.Role.Role == role && r.Active == true).ToList();
                if (user.Count > 0)
                {
                    authorize = true;
                }
            }
            return authorize;
        }

        protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            filterContext.Result = new HttpUnauthorizedResult();
        }
    }
}