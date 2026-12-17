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
    public class DepartmentController : Controller
    {
        private ApplicationDbContext _context;

        public DepartmentController()
        {
            _context = new ApplicationDbContext();
        }

        protected override void Dispose(bool disposing)
        {
            _context.Dispose();
        }

        // GET: Department
        public ActionResult Index()
        {
            var departments = _context.Departments
                .ToList();
            return View(departments);
        }

        public ActionResult Create()
        {
            var department = new Department();
            return View(department);
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Create(Department department)
        {
            if (ModelState.IsValid)
            {
                _context.Departments.Add(department);
                _context.SaveChanges();
                return RedirectToAction("Index", "Department");
            }
            else
            {
                return RedirectToAction("Create", "Department");
            }
        }

        [HttpGet]
        public ActionResult Edit(int id)
        {
            var department = _context.Departments.SingleOrDefault(d => d.Id == id);
            if (department != null)
                return View(department);
            else
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Edit(Department department)
        {
            if (ModelState.IsValid)
            {
                _context.Set<Department>().AddOrUpdate(department);
                _context.SaveChanges();
                return RedirectToAction("Index", "Department");
            }
            return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
        }

        [HttpGet]
        public ActionResult Delete(int id)
        {
            var department = _context.Departments.SingleOrDefault(u => u.Id == id);
            if (department != null)
                return View(department);
            else
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Delete(Department department)
        {
            if (ModelState.IsValid && department != null)
            {
                var dbDepartment = _context.Departments.Find(department.Id);
                _context.Departments.Remove(dbDepartment);
                _context.SaveChanges();
                return RedirectToAction("Index", "Department");
            }
            return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
        }
    }
}