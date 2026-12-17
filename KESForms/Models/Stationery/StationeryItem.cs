using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel;

namespace KESForms.Models.Stationery
{
    public class StationeryItem
    {
        public int Id { get; set; }
        public string Item { get; set; }
        public string Description { get; set; }
        public string URL { get; set; }
        public float Cost { get; set; }
        public Supplier Supplier { get; set; }
        public StationeryType Type { get; set; }
        [DisplayName("Pack Size")]
        public int PackSize { get; set; }
    }
}