using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using KESForms.Models.Stationery;

namespace KESForms.ViewModels.Stationery
{
    public class StationeryPurchaseOrderItemsViewModel
    {
        public List<StationeryPurchaseOrderItem> Items { get; set; }
        public DateTime StartDateTime { get; set; }
        public DateTime EndDateTime { get; set; }
    }
}