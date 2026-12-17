using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using KESForms.Models;
using System.Net;
using System.Data.Entity.Migrations;
using KESForms.Functions;

namespace KESForms.Controllers
{
    [UserRolesAuthorisation("Admin")]
    public class RolesController : Controller
    {
        private ApplicationDbContext _context;

        public RolesController()
        {
            _context = new ApplicationDbContext();
        }

        protected override void Dispose(bool disposing)
        {
            _context.Dispose();
        }

        // GET: Roles
        public ActionResult Index()
        {
            var roles = _context.ServiceUserRoles
                .ToList();
            return View(roles);
        }

        public ActionResult Create()
        {
            var role = new ServiceUserRole();
            return View(role);
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Create(FormCollection form)
        {
            var role = new ServiceUserRole()
            {
                Role = form["Role"],
                InUse = bool.Parse(form["InUse"].Replace("true,false", "true"))
            };
            if (ModelState.IsValid)
            {
                _context.ServiceUserRoles.Add(role);
                _context.SaveChanges();
                return RedirectToAction("Index", "Roles");
            }
            else
            {
                return RedirectToAction("Create", "Roles");
            }
        }

        [HttpGet]
        public ActionResult Edit(int id)
        {
            var role = _context.ServiceUserRoles.SingleOrDefault(r => r.Id == id);
            if (role != null)
                return View(role);
            else
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Edit(FormCollection form)
        {
            var roleId = Int32.Parse(form["Id"]);
            var role = _context.ServiceUserRoles.SingleOrDefault(r => r.Id == roleId);
            role.Role = form["Role"];
            role.InUse = bool.Parse(form["InUse"].Replace("true,false", "true"));
            if (role != null)
            {
                _context.Set<ServiceUserRole>().AddOrUpdate(role);
                _context.SaveChanges();
                return RedirectToAction("Index", "Roles");
            }
            return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
        }

        [HttpGet]
        public ActionResult Delete(int id)
        {
            var role = _context.ServiceUserRoles.SingleOrDefault(r => r.Id == id);
            if (role != null)
                return View(role);
            else
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Delete(FormCollection form)
        {
            var roleId = Int32.Parse(form["Id"]);
            var role = _context.ServiceUserRoles.SingleOrDefault(r => r.Id == roleId);
            if (role != null)
            {
                _context.ServiceUserRoles.Remove(role);
                _context.SaveChanges();
                return RedirectToAction("Index", "Roles");
            }
            return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
        }
    }
}