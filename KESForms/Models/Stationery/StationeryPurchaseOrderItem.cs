using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel;

namespace KESForms.Models.Stationery
{
    public class StationeryPurchaseOrderItem
    {
        public StationeryItem Item { get; set; }
        [DisplayName("Pack Quantity")]
        public int PackQuantity { get; set; }
        [DisplayName("Order Quantity")]
        public int OrderQuanity { get; set; }
        public string Departments { get; set; }
        public Supplier Supplier { get; set; }
    }
}