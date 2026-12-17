using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using KESForms.Models.Catering;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel;
using KESForms.Models;

namespace KESForms.ViewModels
{
    public class RequestTotalViewModel
    {
        public CateringRequest Request { get; set; }
        [DisplayName("Items Cost")]
        [DisplayFormat(DataFormatString = "{0:C}")]
        public float ItemsCost { get; set; }
        [DisplayName("Labour Cost")]
        [DisplayFormat(DataFormatString = "{0:C}")]
        public float LabourCost { get; set; }
        [DisplayName("Total Cost")]
        [DisplayFormat(DataFormatString = "{0:C}")]
        public float TotalCost { get; set; }
        public string Role { get; set; }
        public ServiceUser User { get; set; }
        public string NextDate { get; set; }
        public DateTime EventDate { get; set; }
    }
}