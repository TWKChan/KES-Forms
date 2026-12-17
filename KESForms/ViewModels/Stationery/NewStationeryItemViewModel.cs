using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using KESForms.Models.Stationery;
using System.Web.Mvc;

namespace KESForms.ViewModels.Stationery
{
    public class NewStationeryItemViewModel
    {
        public StationeryItem Item { get; set; }
        public List<SelectListItem> ItemTypes { get; set; }
        public string ItemTypeId { get; set; }
        public List<SelectListItem> Suppliers { get; set; }
        public string SupplierId { get; set; }
    }
}