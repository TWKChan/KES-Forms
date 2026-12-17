using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace KESForms.Models.Stationery
{
    public class StationeryRequestItem
    {
        public int Id { get; set; }
        public StationeryItem Item { get; set; }
        public int Quantity { get; set; }
        public string Notes { get; set; }
        public StationeryRequest Request { get; set; }
    }
}