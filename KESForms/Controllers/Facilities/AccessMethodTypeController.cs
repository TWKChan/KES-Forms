using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using KESForms.Models;
using KESForms.Models.Facilities;
using System.Net;
using System.Data.Entity.Migrations;
using KESForms.Functions;

namespace KESForms.Controllers
{
    [UserRolesAuthorisation("Admin", "Facilities")]
    public class AccessMethodTypeController : Controller
    {
        private ApplicationDbContext _context;

        public AccessMethodTypeController()
        {
            _context = new ApplicationDbContext();
        }

        protected override void Dispose(bool disposing)
        {
            _context.Dispose();
        }

        // GET: AccessMethodType
        public ActionResult Index()
        {
            var accessMethodTypes = _context.AccessMethodTypes.ToList();
            return View(accessMethodTypes);
        }

        public ActionResult Create()
        {
            var accessMethodType = new AccessMethodType();
            return View(accessMethodType);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(AccessMethodType accessMethodType)
        {
            if (ModelState.IsValid)
            {
                _context.AccessMethodTypes.Add(accessMethodType);
                _context.SaveChanges();
                return RedirectToAction("Index", "AccessMethodType");
            }
            return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
        }

        public ActionResult Edit(int id)
        {
            var accessMethodTypeDb = _context.AccessMethodTypes.Single(a => a.Id == id);
            return View(accessMethodTypeDb);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(AccessMethodType accessMethodType)
        {
            var accessMethodTypeDb = _context.AccessMethodTypes.Single(a => a.Id == accessMethodType.Id);
            accessMethodTypeDb.Type = accessMethodType.Type;
            _context.Set<AccessMethodType>().AddOrUpdate(accessMethodTypeDb);
            _context.SaveChanges();
            return RedirectToAction("Index", "AccessMethodType");
        }

        public ActionResult Delete(int id)
        {
            var accessMethodTypeDb = _context.AccessMethodTypes.Single(a => a.Id == id);
            return View(accessMethodTypeDb);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(AccessMethodType accessMethodType)
        {
            var accessMethodTypeDb = _context.AccessMethodTypes.Single(a => a.Id == accessMethodType.Id);
            _context.AccessMethodTypes.Remove(accessMethodTypeDb);
            _context.SaveChanges();
            return RedirectToAction("Index", "AccessMethodType");
        }
    }
}