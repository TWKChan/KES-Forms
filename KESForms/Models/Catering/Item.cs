using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel;

namespace KESForms.Models.Catering
{
    public class Item
    {
        public int Id { get; set; }
        public string Description { get; set; }
        [DisplayName("Type")]
        public ItemType ItemType { get; set; }
        [DisplayName("Staff Price")]
        [DisplayFormat(DataFormatString = "{0:C}")]
        public float StaffPrice { get; set; }
        [DisplayName("Pupil Price")]
        [DisplayFormat(DataFormatString = "{0:C}")]
        public float PupilPrice { get; set; }
        public string Notes { get; set; }
        public bool Active { get; set; }
    }
}