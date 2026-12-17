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
    [UserRolesAuthorisation("Admin","Finance")]
    public class SupplierController : Controller
    {
        private ApplicationDbContext _context;

        public SupplierController()
        {
            _context = new ApplicationDbContext();
        }

        protected override void Dispose(bool disposing)
        {
            _context.Dispose();
        }

        // GET: Supplier
        public ActionResult Index()
        {
            var suppliers = _context.Suppliers.ToList();
            return View(suppliers);
        }

        public ActionResult Create()
        {
            var supplier = new Supplier() { Active = true };
            return View(supplier);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Supplier supplier)
        {
            if (ModelState.IsValid)
            {
                _context.Suppliers.Add(supplier);
                _context.SaveChanges();
                return RedirectToAction("Index", "Supplier");
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }

        public ActionResult Edit(int id)
        {
            var supplier = _context.Suppliers.SingleOrDefault(s => s.Id == id);
            if(supplier != null)
            {
                return View(supplier);
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(Supplier supplier)
        {
            if (ModelState.IsValid)
            {
                _context.Set<Supplier>().AddOrUpdate(supplier);
                _context.SaveChanges();
                return RedirectToAction("Index", "Supplier");
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }

        public ActionResult Delete(int id)
        {
            var supplier = _context.Suppliers.SingleOrDefault(s => s.Id == id);
            if (supplier != null)
            {
                return View(supplier);
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(Supplier supplier)
        {
            var supplierDb = _context.Suppliers.SingleOrDefault(s => s.Id == supplier.Id);
            if (supplierDb != null)
            {
                _context.Suppliers.Remove(supplierDb);
                _context.SaveChanges();
                return RedirectToAction("Index", "Supplier");
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }
    }
}