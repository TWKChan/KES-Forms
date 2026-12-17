using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using KESForms.Models;
using KESForms.Models.Stationery;
using System.Net;
using System.Data.Entity.Migrations;
using System.Data.Entity;
using KESForms.ViewModels.Stationery;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using KESForms.Functions;

namespace KESForms.Controllers.Stationery
{
    [UserRolesAuthorisation("Admin", "Stationery")]
    public class StationeryItemController : Controller
    {
        private ApplicationDbContext _context;

        public StationeryItemController()
        {
            _context = new ApplicationDbContext();
        }

        protected override void Dispose(bool disposing)
        {
            _context.Dispose();
        }

        // GET: StationeryItem
        public ActionResult Index(string message)
        {
            var stationeryitems = _context.StationeryItems
                .Include(s => s.Type)
                .Include(s => s.Supplier)
                .ToList();
            ViewBag.Message = message;
            return View(stationeryitems);
        }

        public ActionResult Create()
        {
            var stationeryitemvm = new NewStationeryItemViewModel()
            {
                Item = new StationeryItem(),
                ItemTypes = _context.StationeryTypes.Select(t => new SelectListItem() { Text = t.Type + " - " + t.Description, Value = t.Id.ToString() }).ToList(),
                Suppliers = _context.Suppliers.Select(s => new SelectListItem() { Text = s.Name, Value = s.Id.ToString() }).ToList()
            };
            return View(stationeryitemvm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(FormCollection form)
        {
            var itemTypeId = Int32.Parse(form["ItemTypeId"]);
            var supplierId = Int32.Parse(form["SupplierId"]);
            var item = new StationeryItem()
            {
                Item = form["Item.Item"],
                Description = form["Item.Description"],
                URL = form["Item.URL"],
                Cost = Single.Parse(form["Item.Cost"]),
                Type = _context.StationeryTypes.Single(t => t.Id == itemTypeId),
                Supplier = _context.Suppliers.Single(s => s.Id == supplierId)
            };
            _context.StationeryItems.Add(item);
            _context.SaveChanges();
            return RedirectToAction("Index", "StationeryItem");
        }

        public ActionResult Edit(int id)
        {
            var stationeryitem = _context.StationeryItems
                .Include(i => i.Type)
                .Include(i => i.Supplier)
                .SingleOrDefault(s => s.Id == id);
            if (stationeryitem != null)
            {
                var stationeryitemvm = new NewStationeryItemViewModel()
                {
                    Item = stationeryitem,
                    ItemTypeId = stationeryitem.Type != null ? stationeryitem.Type.Id.ToString() : "",
                    ItemTypes = _context.StationeryTypes.Select(t => new SelectListItem() { Text = t.Type + " - " + t.Description, Value = t.Id.ToString() }).ToList(),
                    SupplierId = stationeryitem.Supplier != null ? stationeryitem.Supplier.Id.ToString() : "",
                    Suppliers = _context.Suppliers.Select(s => new SelectListItem() { Text = s.Name, Value = s.Id.ToString() }).ToList()
                };
                return View(stationeryitemvm);
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(FormCollection form)
        {
            var itemId = Int32.Parse(form["Item.Id"]);
            var stationeryitem = _context.StationeryItems
                .Include(i => i.Type)
                .Include(i => i.Supplier)
                .SingleOrDefault(i => i.Id == itemId);
            if (stationeryitem != null)
            {
                var itemTypeId = Int32.Parse(form["ItemTypeId"]);
                var supplierId = Int32.Parse(form["SupplierId"]);
                stationeryitem.Item = form["Item.Item"];
                stationeryitem.Description = form["Item.Description"];
                stationeryitem.Type = _context.StationeryTypes.Single(t => t.Id == itemTypeId);
                stationeryitem.Supplier = _context.Suppliers.Single(s => s.Id == supplierId);
                stationeryitem.Cost = Single.Parse(form["Item.Cost"]);
                stationeryitem.URL = form["Item.URL"];
                _context.Set<StationeryItem>().AddOrUpdate(stationeryitem);
                _context.SaveChanges();
                return RedirectToAction("Index", "StationeryItem");
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }

        public ActionResult Delete(int id)
        {
            var stationeryitem = _context.StationeryItems
                .Include(i => i.Type)
                .Include(i => i.Supplier)
                .SingleOrDefault(s => s.Id == id);
            if (stationeryitem != null)
            {
                return View(stationeryitem);
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(StationeryItem stationeryitem)
        {
            var stationeryitemDb = _context.StationeryItems.SingleOrDefault(s => s.Id == stationeryitem.Id);
            if (stationeryitemDb != null)
            {
                _context.StationeryItems.Remove(stationeryitemDb);
                _context.SaveChanges();
                return RedirectToAction("Index", "StationeryItem");
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }

        public ActionResult ImportStationeryItems(HttpPostedFileBase file)
        {
            var message = "";
            try
            {
                if (file.ContentLength > 0)
                {
                    using (var sdoc = SpreadsheetDocument.Open(file.InputStream, false))
                    {
                        var wb = sdoc.WorkbookPart;
                        var ws = wb.WorksheetParts.First();
                        var sd = ws.Worksheet.Elements<SheetData>().First();

                        var stringTable = new SharedStringTable();

                        if(wb.SharedStringTablePart != null)
                        {
                            stringTable = wb.SharedStringTablePart.SharedStringTable;
                        }

                        foreach (var row in sd.Elements<Row>())
                        {
                            if (row.RowIndex != 1)
                            {
                                if (Int32.TryParse(GetCellValue(stringTable, row.Elements<Cell>().ElementAt<Cell>(0)), out int id))
                                {
                                    if(row.Elements<Cell>().ToList().Count != 8)
                                    {
                                        throw new Exception();
                                    }
                                    var item = _context.StationeryItems.Single(i => i.Id == id);
                                    var cellType = GetCellValue(stringTable, row.Elements<Cell>().ElementAt<Cell>(4));
                                    var type = _context.StationeryTypes.SingleOrDefault(t => t.Type == cellType);
                                    if (type != null)
                                    {
                                        item.Type = type;
                                    }
                                    else
                                    {
                                        var newType = new StationeryType()
                                        {
                                            Type = cellType
                                        };
                                        var newTypeDb = _context.StationeryTypes.Add(newType);
                                        _context.SaveChanges();
                                        item.Type = newTypeDb;
                                    }
                                    var cellSupplier = GetCellValue(stringTable, row.Elements<Cell>().ElementAt<Cell>(5));
                                    var supplier = _context.Suppliers.SingleOrDefault(s => s.Name == cellSupplier);
                                    if (supplier != null)
                                    {
                                        item.Supplier = supplier;
                                    }
                                    else
                                    {
                                        var newSupplier = new Supplier()
                                        {
                                            Name = cellSupplier,
                                            Active = true
                                        };
                                        var newSupplierDb = _context.Suppliers.Add(newSupplier);
                                        _context.SaveChanges();
                                        item.Supplier = newSupplierDb;
                                    }
                                    item.Item = GetCellValue(stringTable, row.Elements<Cell>().ElementAt<Cell>(1));
                                    item.Description = GetCellValue(stringTable, row.Elements<Cell>().ElementAt<Cell>(2));
                                    item.URL = GetCellValue(stringTable, row.Elements<Cell>().ElementAt<Cell>(3));
                                    item.Cost = Single.TryParse(GetCellValue(stringTable, row.Elements<Cell>().ElementAt<Cell>(6)), out float cost) ? cost : 0f;
                                    item.PackSize = Int32.TryParse(GetCellValue(stringTable, row.Elements<Cell>().ElementAt<Cell>(7)), out int packSize) ? packSize : 0;
                                    _context.SaveChanges();
                                }
                                else
                                {
                                    if (row.Elements<Cell>().ToList().Count != 7)
                                    {
                                        throw new Exception();
                                    }
                                    var item = new StationeryItem();
                                    var cellType = GetCellValue(stringTable, row.Elements<Cell>().ElementAt<Cell>(3));
                                    var type = _context.StationeryTypes.SingleOrDefault(t => t.Type == cellType);
                                    if (type != null)
                                    {
                                        item.Type = type;
                                    }
                                    else
                                    {
                                        var newType = new StationeryType()
                                        {
                                            Type = cellType
                                        };
                                        var newTypeDb = _context.StationeryTypes.Add(newType);
                                        _context.SaveChanges();
                                        item.Type = newTypeDb;
                                    }
                                    var cellSupplier = GetCellValue(stringTable, row.Elements<Cell>().ElementAt<Cell>(4));
                                    var supplier = _context.Suppliers.SingleOrDefault(s => s.Name == cellSupplier);
                                    if (supplier != null)
                                    {
                                        item.Supplier = supplier;
                                    }
                                    else
                                    {
                                        var newSupplier = new Supplier()
                                        {
                                            Name = cellSupplier,
                                            Active = true
                                        };
                                        var newSupplierDb = _context.Suppliers.Add(newSupplier);
                                        _context.SaveChanges();
                                        item.Supplier = newSupplierDb;
                                    }
                                    item.Item = GetCellValue(stringTable, row.Elements<Cell>().ElementAt<Cell>(0));
                                    item.Description = GetCellValue(stringTable, row.Elements<Cell>().ElementAt<Cell>(1));
                                    item.URL = GetCellValue(stringTable, row.Elements<Cell>().ElementAt<Cell>(2));
                                    item.Cost = Single.TryParse(GetCellValue(stringTable, row.Elements<Cell>().ElementAt<Cell>(5)), out float cost) ? cost : 0f;
                                    item.PackSize = Int32.TryParse(GetCellValue(stringTable, row.Elements<Cell>().ElementAt<Cell>(6)), out int packSize) ? packSize : 0;
                                    _context.StationeryItems.Add(item);
                                    _context.SaveChanges();
                                }
                            }
                        }
                    }
                }
                else
                {
                    message += "Error";
                }
            }
            catch
            {
                message += "Error";
            }
            return RedirectToAction("Index", "StationeryItem", new { message = message });
        }

        public static string GetCellValue(SharedStringTable sharedStringTable, Cell cell)
        {
            string value = cell.CellValue.InnerText;

            if (cell.DataType != null
                && cell.DataType.Value == CellValues.SharedString)
            {
                return sharedStringTable.ChildElements[Int32.Parse(value)].InnerText;
            }
            else
            {
                return value;
            }
        }
    }
}