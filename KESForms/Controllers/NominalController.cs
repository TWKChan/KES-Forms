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
    [UserRolesAuthorisation("Admin", "Finance")]
    public class NominalController : Controller
    {
        private ApplicationDbContext _context;

        public NominalController()
        {
            _context = new ApplicationDbContext();
        }

        protected override void Dispose(bool disposing)
        {
            _context.Dispose();
        }

        // GET: Nominal
        public ActionResult Index()
        {
            var nominals = _context.Nominals
                .ToList();
            return View(nominals);
        }

        public ActionResult Create()
        {
            var nominal = new Nominal();
            return View(nominal);
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Create(Nominal nominal)
        {
            if (ModelState.IsValid)
            {
                _context.Nominals.Add(nominal);
                _context.SaveChanges();
                return RedirectToAction("Index", "Nominal");
            }
            else
            {
                return RedirectToAction("Create", "Nominal");
            }
        }

        [HttpGet]
        public ActionResult Edit(int id)
        {
            var nominal = _context.Nominals.SingleOrDefault(n => n.Id == id);
            if (nominal != null)
                return View(nominal);
            else
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Edit(Nominal nominal)
        {
            if (ModelState.IsValid)
            {
                _context.Set<Nominal>().AddOrUpdate(nominal);
                _context.SaveChanges();
                return RedirectToAction("Index", "Nominal");
            }
            return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
        }

        [HttpGet]
        public ActionResult Delete(int id)
        {
            var nominal = _context.Nominals.SingleOrDefault(n => n.Id == id);
            if (nominal != null)
                return View(nominal);
            else
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Delete(Nominal nominal)
        {
            if (ModelState.IsValid && nominal != null)
            {
                var dbNominal = _context.Nominals.Find(nominal.Id);
                _context.Nominals.Remove(dbNominal);
                _context.SaveChanges();
                return RedirectToAction("Index", "Nominal");
            }
            return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
        }
    }
}