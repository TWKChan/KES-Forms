using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using KESForms.Models;
using KESForms.Functions;
using KESForms.ViewModels;
using System.Data.Entity;
using System.Data.Entity.Migrations;

namespace KESForms.Controllers
{
    [UserRolesAuthorisation("Admin")]
    public class UserGroupController : Controller
    {
        private ApplicationDbContext _context;

        public UserGroupController()
        {
            _context = new ApplicationDbContext();
        }

        protected override void Dispose(bool disposing)
        {
            _context.Dispose();
        }

        // GET: UserGroup
        public ActionResult Index()
        {
            var groups = _context.ServiceUserGroups.ToList();
            return View(groups);
        }

        public ActionResult Create()
        {
            var users = _context.ServiceUsers
                .Select(u => new SelectListItem() { Text = u.Initials + " (" + u.FirstName + " " + u.Surname + ")", Value = u.Id.ToString() })
                .ToList();
            var usergroupvm = new ServiceUserGroupViewModel()
            {
                ServiceUsers = users
            };
            return View(usergroupvm);
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Create(FormCollection form)
        {
            var userGroup = new ServiceUserGroup()
            {
                Name = form["ServiceUserGroup.Name"],
                Description = form["ServiceUserGroup.Description"]
            };
            var userGroupDb = _context.ServiceUserGroups.Add(userGroup);
            _context.SaveChanges();
            var userIds = form["ServiceUserId"].Split(',');
            foreach(var userIdstring in userIds)
            {
                int userId;
                var userIdIsInt = Int32.TryParse(userIdstring, out userId);
                if (userIdIsInt)
                {
                    var user = _context.ServiceUsers.FirstOrDefault(u => u.Id == userId);
                    var userGroupLink = new ServiceUsersGroupsLink()
                    {
                        ServiceUserGroup = userGroupDb,
                        ServiceUser = user
                    };
                    _context.ServiceUsersGroupsLinks.Add(userGroupLink);
                    _context.SaveChanges();
                }
            }
            return RedirectToAction("Index", "UserGroup");
        }

        public ActionResult Edit(int id)
        {
            var userGroup = _context.ServiceUserGroups
                .FirstOrDefault(g => g.Id == id);
            var users = _context.ServiceUsers
                .Select(u => new SelectListItem() { Text = u.Initials + " (" + u.FirstName + " " + u.Surname + ")", Value = u.Id.ToString() })
                .ToList();
            var userGroupsvm = new ServiceUserGroupViewModel()
            {
                ServiceUserGroup = userGroup,
                ServiceUsers = users,
                ServiceUserId = _context.ServiceUsersGroupsLinks
                    .Include(g => g.ServiceUserGroup)
                    .Include(g => g.ServiceUser)
                    .Where(g => g.ServiceUserGroup.Id == id)
                    .Select(g => g.ServiceUser.Id.ToString())
                    .ToList()
            };
            return View(userGroupsvm);
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Edit(FormCollection form)
        {
            int id;
            var groupId = Int32.TryParse(form["ServiceUserGroup.Id"], out id);
            var userGroupDb = _context.ServiceUserGroups
                .FirstOrDefault(g => g.Id == id);
            userGroupDb.Name = form["ServiceUserGroup.Name"];
            userGroupDb.Description = form["ServiceUserGroup.Description"];
            _context.Set<ServiceUserGroup>().AddOrUpdate(userGroupDb);
            _context.SaveChanges();
            var userGroupLinksDb = _context.ServiceUsersGroupsLinks
                .Include(l => l.ServiceUserGroup)
                .Include(l => l.ServiceUser)
                .Where(l => l.ServiceUserGroup.Id == id)
                .ToList();
            var serviceUsersGroupsLinks = new List<ServiceUsersGroupsLink>();
            var userChange = false;
            var formUserList = form["ServiceUserId"].Split(',');
            foreach (var userIdString in formUserList)
            {
                int someInt;
                var canInt = Int32.TryParse(userIdString, out someInt);
                if (canInt)
                {
                    var userId = Int32.Parse(userIdString);
                    var user = _context.ServiceUsers.Single(u => u.Id == userId);
                    var serviceUsersGroupsLink = new ServiceUsersGroupsLink()
                    {
                        ServiceUserGroup = userGroupDb,
                        ServiceUser = user
                    };
                    serviceUsersGroupsLinks.Add(serviceUsersGroupsLink);
                    if (!userGroupLinksDb.Any(r => serviceUsersGroupsLink.ServiceUserGroup.Id == r.ServiceUserGroup.Id && r.ServiceUser.Id == user.Id))
                    {
                        userChange = true;
                    }
                }
            }
            if (userChange | userGroupLinksDb.Count() != serviceUsersGroupsLinks.Count())
            {
                foreach (var restriction in userGroupLinksDb)
                {
                    _context.ServiceUsersGroupsLinks.Remove(restriction);
                    _context.SaveChanges();
                }
                foreach (var restriction in serviceUsersGroupsLinks)
                {
                    _context.ServiceUsersGroupsLinks.Add(restriction);
                    _context.SaveChanges();
                }
            }
            return RedirectToAction("Index", "UserGroup");
        }

        public ActionResult Delete(int id)
        {
            var userGroup = _context.ServiceUserGroups
                .FirstOrDefault(g => g.Id == id);
            var users = _context.ServiceUsers
                .Select(u => new SelectListItem() { Text = u.Initials + " (" + u.FirstName + " " + u.Surname + ")", Value = u.Id.ToString() })
                .ToList();
            var userGroupsvm = new ServiceUserGroupViewModel()
            {
                ServiceUserGroup = userGroup,
                ServiceUsers = users,
                ServiceUserId = _context.ServiceUsersGroupsLinks
                    .Include(g => g.ServiceUserGroup)
                    .Include(g => g.ServiceUser)
                    .Where(g => g.ServiceUserGroup.Id == id)
                    .Select(g => g.ServiceUser.Id.ToString())
                    .ToList()
            };
            return View(userGroupsvm);
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Delete(FormCollection form)
        {
            int id;
            var groupId = Int32.TryParse(form["ServiceUserGroup.Id"], out id);
            var userGroupDb = _context.ServiceUserGroups
                .FirstOrDefault(g => g.Id == id);
            var userGroupLinksDb = _context.ServiceUsersGroupsLinks
                .Include(l => l.ServiceUserGroup)
                .Include(l => l.ServiceUser)
                .Where(l => l.ServiceUserGroup.Id == id)
                .ToList();
            foreach (var restriction in userGroupLinksDb)
            {
                _context.ServiceUsersGroupsLinks.Remove(restriction);
                _context.SaveChanges();
            }
            _context.ServiceUserGroups.Remove(userGroupDb);
            _context.SaveChanges();
            return RedirectToAction("Index", "UserGroup");
        }
    }
}