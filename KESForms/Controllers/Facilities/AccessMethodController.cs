using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using KESForms.Models;
using KESForms.Models.Facilities;
using System.Data.Entity.Migrations;
using KESForms.ViewModels;
using System.Data.Entity;
using KESForms.Functions;

namespace KESForms.Controllers
{
    [UserRolesAuthorisation("Admin","Facilities")]
    public class AccessMethodController : Controller
    {
        private ApplicationDbContext _context;

        public AccessMethodController()
        {
            _context = new ApplicationDbContext();
        }

        protected override void Dispose(bool disposing)
        {
            _context.Dispose();
        }

        // GET: AccessMethod
        public ActionResult Index()
        {
            var accessMethods = _context.AccessMethods
                .Include(a => a.AccessMethodType)
                .ToList();
            return View(accessMethods);
        }

        public ActionResult Create()
        {
            var newAccessMethod = new NewAccessMethodViewModel()
            {
                AccessMethod = new AccessMethod(),
                AccessMethodTypes = _context.AccessMethodTypes
                    .Select(a => new SelectListItem() { Text = a.Type, Value = a.Id.ToString() })
                    .ToList()
            };
            return View(newAccessMethod);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(FormCollection form)
        {
            var accessMethod = new AccessMethod()
            {
                Method = form["AccessMethod.Method"]
            };
            var accessMethodTypeId = Int32.Parse(form["AccessMethodTypeId"]);
            accessMethod.AccessMethodType = _context.AccessMethodTypes.Single(a => a.Id == accessMethodTypeId);
            _context.AccessMethods.Add(accessMethod);
            _context.SaveChanges();
            return RedirectToAction("Index", "AccessMethod");
        }

        public ActionResult Edit(int id)
        {
            var accessMethodDb = _context.AccessMethods
                .Include(a => a.AccessMethodType)
                .Single(a => a.Id == id);
            var accessMethodVM = new NewAccessMethodViewModel()
            {
                AccessMethod = accessMethodDb,
                AccessMethodTypes = _context.AccessMethodTypes
                    .Select(a => new SelectListItem() { Text = a.Type, Value = a.Id.ToString() })
                    .ToList(),
                AccessMethodTypeId = accessMethodDb.AccessMethodType.Id.ToString()
            };
            return View(accessMethodVM);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(FormCollection form)
        {
            var accessMethodId = Int32.Parse(form["AccessMethod.Id"]);
            var accessMethodDb = _context.AccessMethods.Single(a => a.Id == accessMethodId);
            accessMethodDb.Method = form["AccessMethod.Method"];
            var accessMethodTypeId = Int32.Parse(form["AccessMethodTypeId"]);
            var accessMethodTypeDb = _context.AccessMethodTypes.Single(a => a.Id == accessMethodTypeId);
            accessMethodDb.AccessMethodType = accessMethodTypeDb;
            _context.Set<AccessMethod>().AddOrUpdate(accessMethodDb);
            _context.SaveChanges();
            return RedirectToAction("Index", "AccessMethod");
        }

        public ActionResult Delete(int id)
        {
            var accessMethodDb = _context.AccessMethods
                .Include(a => a.AccessMethodType)
                .Single(a => a.Id == id);
            return View(accessMethodDb);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(AccessMethod accessMethod)
        {
            var accessMethodDb = _context.AccessMethods.Single(a => a.Id == accessMethod.Id);
            _context.AccessMethods.Remove(accessMethodDb);
            _context.SaveChanges();
            return RedirectToAction("Index", "AccessMethod");
        }
    }
}