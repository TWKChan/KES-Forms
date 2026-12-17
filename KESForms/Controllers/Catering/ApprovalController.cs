using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using KESForms.Models;
using KESForms.Models.Catering;
using System.Net;
using System.Data.Entity.Migrations;
using KESForms.Functions;

namespace KESForms.Controllers.Catering
{
    [UserRolesAuthorisation("Admin")]
    public class ApprovalController : Controller
    {
        private ApplicationDbContext _context;

        public ApprovalController()
        {
            _context = new ApplicationDbContext();
        }

        protected override void Dispose(bool disposing)
        {
            _context.Dispose();
        }

        // GET: Approval
        public ActionResult Index()
        {
            var approvals = _context.Approvals.ToList();
            return View(approvals);
        }

        public ActionResult Create()
        {
            var approval = new Approval();
            return View(approval);
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Create(Approval approval)
        {
            if (ModelState.IsValid)
            {
                _context.Approvals.Add(approval);
                _context.SaveChanges();
                return RedirectToAction("Index", "Approval");
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }

        public ActionResult Edit(int id)
        {
            var approval = _context.Approvals.SingleOrDefault(a => a.Id == id);
            if (approval != null)
            {
                return View(approval);
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Edit(Approval approval)
        {
            if (ModelState.IsValid)
            {
                _context.Set<Approval>().AddOrUpdate(approval);
                _context.SaveChanges();
                return RedirectToAction("Index", "Approval");
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }

        public ActionResult Delete(int id)
        {
            var approval = _context.Approvals.SingleOrDefault(a => a.Id == id);
            if (approval != null)
            {
                return View(approval);
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Delete(Approval approval)
        {
            var dbApproval = _context.Approvals.SingleOrDefault(a => a.Id == approval.Id);
            if (dbApproval != null)
            {
                _context.Approvals.Remove(dbApproval);
                _context.SaveChanges();
                return RedirectToAction("Index", "Approval");
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }
    }
}