using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using KESForms.Models;
using KESForms.ViewModels;
using Microsoft.AspNet.Identity;
using System.Data.Entity;
using System.Net.Mail;

namespace KESForms.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private ApplicationDbContext _context;

        public HomeController()
        {
            _context = new ApplicationDbContext();
        }

        protected override void Dispose(bool disposing)
        {
            _context.Dispose();
        }

        public ActionResult Index(string message)
        {
            ViewBag.Message = message;
            var username = User.Identity.GetUserName();
            if (_context.ServiceUsers.Any(u => u.Email == username))
            {
                var user = _context.ServiceUsers.Single(u => u.Email == username);
                if (_context.ServiceUsersRolesLinks.Any(r => r.User.Id == user.Id && r.Active == true))
                {
                    var rolesLinks = _context.ServiceUsersRolesLinks
                        .Include(r => r.Role)
                        .Include(r => r.User)
                        .Where(r => r.User.Id == user.Id && r.Active == true)
                        .ToList();
                    return View(rolesLinks);
                }
                else
                {
                    var rolesLinks = new List<ServiceUsersRolesLink>();
                    return View(rolesLinks);
                }
            }
            var request = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81", "");
            var emailUrl = new EmailUrlViewModel()
            {
                Email = username,
                Url = request + "Home/Index"
            };
            return RedirectToAction("Create", "User", emailUrl);
        }

        public ActionResult Catering()
        {
            var username = User.Identity.GetUserName();
            if (_context.ServiceUsers.Any(u => u.Email == username))
            {
                var user = _context.ServiceUsers.Single(u => u.Email == username);
                if (_context.ServiceUsersRolesLinks.Any(r => r.User.Id == user.Id && r.Active == true))
                {
                    var rolesLinks = _context.ServiceUsersRolesLinks
                        .Include(r => r.Role)
                        .Where(r => r.User.Id == user.Id && r.Active == true)
                        .ToList();
                    return View(rolesLinks);
                }
                else
                {
                    var rolesLinks = new List<ServiceUsersRolesLink>();
                    return View(rolesLinks);
                }
            }
            var request = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81", "");
            var emailUrl = new EmailUrlViewModel()
            {
                Email = username,
                Url = request + "Home/Index"
            };
            return RedirectToAction("Create", "User", emailUrl);
        }

        public ActionResult Facilities()
        {
            var username = User.Identity.GetUserName();
            if (_context.ServiceUsers.Any(u => u.Email == username))
            {
                var user = _context.ServiceUsers.Single(u => u.Email == username);
                if (_context.ServiceUsersRolesLinks.Any(r => r.User.Id == user.Id && r.Active == true))
                {
                    var rolesLinks = _context.ServiceUsersRolesLinks
                        .Include(r => r.Role)
                        .Where(r => r.User.Id == user.Id && r.Active == true)
                        .ToList();
                    return View(rolesLinks);
                }
                else
                {
                    var rolesLinks = new List<ServiceUsersRolesLink>();
                    return View(rolesLinks);
                }
            }
            var request = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81", "");
            var emailUrl = new EmailUrlViewModel()
            {
                Email = username,
                Url = request + "Home/Index"
            };
            return RedirectToAction("Create", "User", emailUrl);
        }

        public ActionResult Stationery()
        {
            var username = User.Identity.GetUserName();
            if (_context.ServiceUsers.Any(u => u.Email == username))
            {
                var user = _context.ServiceUsers.Single(u => u.Email == username);
                if (_context.ServiceUsersRolesLinks.Any(r => r.User.Id == user.Id && r.Active == true))
                {
                    var rolesLinks = _context.ServiceUsersRolesLinks
                        .Include(r => r.Role)
                        .Where(r => r.User.Id == user.Id && r.Active == true)
                        .ToList();
                    return View(rolesLinks);
                }
                else
                {
                    var rolesLinks = new List<ServiceUsersRolesLink>();
                    return View(rolesLinks);
                }
            }
            var request = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81", "");
            var emailUrl = new EmailUrlViewModel()
            {
                Email = username,
                Url = request + "Home/Index"
            };
            return RedirectToAction("Create", "User", emailUrl);
        }

        [AllowAnonymous]
        public ActionResult Error()
        {
            return View();
        }
    }
}