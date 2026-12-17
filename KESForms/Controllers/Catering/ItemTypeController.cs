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
    [UserRolesAuthorisation("Admin","Finance","Sodexo")]
    public class ItemTypeController : Controller
    {
        private ApplicationDbContext _context;

        public ItemTypeController()
        {
            _context = new ApplicationDbContext();
        }

        protected override void Dispose(bool disposing)
        {
            _context.Dispose();
        }

        // GET: ItemType
        public ActionResult Index()
        {
            var itemTypes = _context.ItemTypes.ToList();
            return View(itemTypes);
        }

        public ActionResult Create()
        {
            var itemType = new ItemType();
            return View(itemType);
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Create(ItemType itemType)
        {
            if (ModelState.IsValid)
            {
                _context.ItemTypes.Add(itemType);
                _context.SaveChanges();
                return RedirectToAction("Index", "ItemType");
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }

        public ActionResult Edit(int id)
        {
            var itemType = _context.ItemTypes.SingleOrDefault(i => i.Id == id);
            if (itemType != null)
            {
                return View(itemType);
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Edit(ItemType itemType)
        {
            if (ModelState.IsValid)
            {
                _context.Set<ItemType>().AddOrUpdate(itemType);
                _context.SaveChanges();
                return RedirectToAction("Index", "ItemType");
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }

        public ActionResult Delete(int id)
        {
            var itemType = _context.ItemTypes.SingleOrDefault(i => i.Id == id);
            if (itemType != null)
            {
                return View(itemType);
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Delete(ItemType itemType)
        {
            var dbItemType = _context.ItemTypes.SingleOrDefault(i => i.Id == itemType.Id);
            if (dbItemType != null)
            {
                _context.ItemTypes.Remove(dbItemType);
                _context.SaveChanges();
                return RedirectToAction("Index", "ItemType");
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }
    }
}