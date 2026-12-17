using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel;

namespace KESForms.Models.Catering
{
    public class CateringRequest
    {
        public int Id { get; set; }
        [DisplayName("Request Reference")]
        public string Event { get; set; }
        [DisplayName("Start Date & Time")]
        public DateTime? EventStartDateTime { get; set; }
        [DisplayName("End Date & Time")]
        public DateTime? EventEndDateTime { get; set; }
        [DisplayName("Location")]
        public string EventLocation { get; set; }
        [DisplayName("Holroyd Howe Staff Required for Event?")]
        public bool LabourRequired { get; set; }
        [DisplayName("Total Staff Required Cost")]
        public float StaffCost { get; set; }
        [DisplayName("Staff Required Breakdown Details")]
        public string StaffLabourRequirements { get; set; }
        public string Notes { get; set; }
        [DisplayName("Replacing Hot Meal?")]
        public bool ReplacingHotMeal { get; set; }
        [DisplayName("Number of Pupils on Hot Meals")]
        public int PupilsHotMeals { get; set; }
        public Budget Budget { get; set; }
        [DisplayName("Approval Status")]
        public Approval Approval { get; set; }
        [DisplayName("Submitted By")]
        public ServiceUser SubmittedBy { get; set; }
        [DisplayName("Submission Date & Time")]
        public DateTime SubmissionDateTime { get; set; }
        [DisplayName("Rejection Reason")]
        public string RejectionNotes { get; set; }
        [DisplayName("GP Budget")]
        public string BudgetNotes { get; set; }
        [DisplayName("Pupils Attending")]
        public int PupilsAttending { get; set; }
        [DisplayName("Staff/Adults Attending")]
        public int StaffAttending { get; set; }
    }
}