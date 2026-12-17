using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using KESForms.Models;
using KESForms.Models.Catering;
using KESForms.ViewModels;
using System.Data.Entity.Migrations;
using System.Net;
using System.Data.Entity;
using KESForms.Functions;

namespace KESForms.Controllers.Catering
{
    [UserRolesAuthorisation("Admin","Finance","Sodexo","Holroyd Howe")]
    public class ItemController : Controller
    {
        private ApplicationDbContext _context;

        public ItemController()
        {
            _context = new ApplicationDbContext();
        }

        protected override void Dispose(bool disposing)
        {
            _context.Dispose();
        }

        // GET: Item
        public ActionResult Index()
        {
            var items = _context.Items.Include(i => i.ItemType).ToList();
            return View(items);
        }

        public ActionResult Create()
        {
            var item = new Item();
            var itemTypes = _context.ItemTypes.Select(i => new SelectListItem { Text = i.Description, Value = i.Id.ToString() }).ToList();
            var itemItemType = new ItemItemTypeViewModel()
            {
                Item = item,
                ItemTypes = itemTypes
            };
            return View(itemItemType);
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Create(FormCollection form)
        {
            var item = new Item();
            if (form["ItemTypeId"] != null)
            {
                item.Description = form["Item.Description"];
                var itemTypeId = Int32.Parse(form["ItemTypeId"]);
                item.ItemType = _context.ItemTypes.Single(i => i.Id == itemTypeId);
                var pupilPrice = Single.Parse(form["Item.PupilPrice"].Replace("£", ""));
                item.PupilPrice = pupilPrice;
                var staffPrice = Single.Parse(form["Item.StaffPrice"].Replace("£", ""));
                item.StaffPrice = staffPrice;
                item.Notes = form["Item.Notes"];
                item.Active = true;
            }
            else
            {
                item.Description = form["Item.Description"];
                var pupilPrice = Single.Parse(form["Item.PupilPrice"]);
                item.PupilPrice = pupilPrice;
                var staffPrice = Single.Parse(form["Item.StaffPrice"]);
                item.StaffPrice = staffPrice;
                item.Notes = form["Item.Notes"];
                item.Active = true;
            }
            if (ModelState.IsValid)
            {
                _context.Items.Add(item);
                _context.SaveChanges();
                return RedirectToAction("Index", "Item");
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }

        public ActionResult Edit(int id)
        {
            var item = _context.Items
                .Include(i => i.ItemType)
                .SingleOrDefault(i => i.Id == id);
            if (item != null)
            {
                var itemTypes = _context.ItemTypes.Select(i => new SelectListItem { Text = i.Description, Value = i.Id.ToString() }).ToList();
                itemTypes.SingleOrDefault(t => t.Value == item.ItemType.Id.ToString()).Selected = true;
                var itemItemType = new ItemItemTypeViewModel()
                {
                    Item = item,
                    ItemTypes = itemTypes
                };
                return View(itemItemType);
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Edit(FormCollection form)
        {
            var itemId = Int32.Parse(form["Item.Id"]);
            var item = _context.Items.SingleOrDefault(i => i.Id == itemId);
            if (item != null)
            {
                if (form["ItemTypeId"].Length > 0)
                {
                    item.Description = form["Item.Description"];
                    var itemTypeId = Int32.Parse(form["ItemTypeId"]);
                    item.ItemType = _context.ItemTypes.Single(i => i.Id == itemTypeId);
                    var pupilPrice = Single.Parse(form["Item.PupilPrice"].Replace("£", ""));
                    item.PupilPrice = pupilPrice;
                    var staffPrice = Single.Parse(form["Item.StaffPrice"].Replace("£", ""));
                    item.StaffPrice = staffPrice;
                    item.Notes = form["Item.Notes"];
                    item.Active = bool.Parse(form["Item.Active"].Replace("true,false", "true"));
                }
                else
                {
                    item.Description = form["Item.Description"];
                    var pupilPrice = Single.Parse(form["Item.PupilPrice"].Replace("£", ""));
                    item.PupilPrice = pupilPrice;
                    var staffPrice = Single.Parse(form["Item.StaffPrice"].Replace("£", ""));
                    item.StaffPrice = staffPrice;
                    item.Notes = form["Item.Notes"];
                    item.Active = bool.Parse(form["Item.Active"].Replace("true,false", "true"));
                }
                if (ModelState.IsValid)
                {
                    _context.Set<Item>().AddOrUpdate(item);
                    _context.SaveChanges();
                    return RedirectToAction("Index", "Item");
                }
                else
                {
                    return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
                }
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }

        public ActionResult Delete(int id)
        {
            var item = _context.Items.Include(i => i.ItemType).SingleOrDefault(i => i.Id == id);
            if (item != null)
            {
                return View(item);
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Delete(Item item)
        {
            var dbItem = _context.Items.SingleOrDefault(i => i.Id == item.Id);
            if (dbItem != null)
            {
                _context.Items.Remove(dbItem);
                _context.SaveChanges();
                return RedirectToAction("Index", "Item");
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }
    }
}