using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel;

namespace KESForms.Models.Stationery
{
    public class StationeryRequest
    {
        public int Id { get; set; }
        public string Reference { get; set; }
        public Budget Budget { get; set; }
        [DisplayName("Submitted By")]
        public ServiceUser SubmittedBy { get; set; }
        [DisplayName("Submission Date & Time")]
        public DateTime SubmissionDateTime { get; set; }
        public string Status { get; set; }
        public string RejectionReason { get; set; }
    }
}