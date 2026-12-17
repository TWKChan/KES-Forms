using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using KESForms.Models;
using KESForms.Models.Stationery;
using System.Net;
using System.Data.Entity.Migrations;
using KESForms.Functions;

namespace KESForms.Controllers.Stationery
{
    [UserRolesAuthorisation("Admin", "Stationery")]
    public class StationeryTypeController : Controller
    {
        private ApplicationDbContext _context;

        public StationeryTypeController()
        {
            _context = new ApplicationDbContext();
        }

        protected override void Dispose(bool disposing)
        {
            _context.Dispose();
        }

        // GET: StationeryType
        public ActionResult Index()
        {
            var stationerytypes = _context.StationeryTypes.ToList();
            return View(stationerytypes);
        }

        public ActionResult Create()
        {
            var stationerytype = new StationeryType();
            return View(stationerytype);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(StationeryType stationerytype)
        {
            if (ModelState.IsValid)
            {
                _context.StationeryTypes.Add(stationerytype);
                _context.SaveChanges();
                return RedirectToAction("Index", "StationeryType");
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }

        public ActionResult Edit(int id)
        {
            var stationerytype = _context.StationeryTypes.SingleOrDefault(s => s.Id == id);
            if (stationerytype != null)
            {
                return View(stationerytype);
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(StationeryType stationerytype)
        {
            if (ModelState.IsValid)
            {
                _context.Set<StationeryType>().AddOrUpdate(stationerytype);
                _context.SaveChanges();
                return RedirectToAction("Index", "StationeryType");
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }

        public ActionResult Delete(int id)
        {
            var stationerytype = _context.StationeryTypes.SingleOrDefault(s => s.Id == id);
            if (stationerytype != null)
            {
                return View(stationerytype);
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(StationeryType stationerytype)
        {
            var stationerytypeDb = _context.StationeryTypes.SingleOrDefault(s => s.Id == stationerytype.Id);
            if (stationerytypeDb != null)
            {
                _context.StationeryTypes.Remove(stationerytypeDb);
                _context.SaveChanges();
                return RedirectToAction("Index", "StationeryType");
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }
    }
}