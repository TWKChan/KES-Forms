using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using KESForms.Models.Catering;
using System.Web.Mvc;

namespace KESForms.ViewModels
{
    public class ItemItemTypeViewModel
    {
        public Item Item { get; set; }
        public string ItemTypeId { get; set; }
        public List<SelectListItem> ItemTypes { get; set; }
    }
}