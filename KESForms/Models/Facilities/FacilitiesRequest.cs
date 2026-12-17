using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel;

namespace KESForms.Models.Facilities
{
    public class FacilitiesRequest
    {
        public int Id { get; set; }
        [DisplayName("Name of Function")]
        public string Event { get; set; }
        [DisplayName("Start Date & Time")]
        public DateTime? EventStartDateTime { get; set; }
        [DisplayName("Finish Date & Time")]
        public DateTime? EventEndDateTime { get; set; }
        [DisplayName("Approximate Number of Attendees")]
        public int Attendees { get; set; }
        [DisplayName("Number of People Involved")]
        public int NoOfOrganisers { get; set; }
        [DisplayName("Date & Time for YOUR Own Set Up")]
        public DateTime? OrganisingDateTime { get; set; }
        [DisplayName("Staff Assistance Required?")]
        public bool StaffRequired { get; set; }
        [DisplayName("Group have access code")]
        public bool GroupAccessCode { get; set; }
        [DisplayName("Vehicle Parking Required?")]
        public bool VehicleParking { get; set; }
        [DisplayName("Vehicle Parking Details")]
        public string ParkingDetails { get; set; }
        [DisplayName("Areas to be Used")]
        public string Areas { get; set; }
        [DisplayName("Special Equipment Required")]
        public string SpecialEquipment { get; set; }
        [DisplayName("Any Other Comments")]
        public string Comments { get; set; }
        [DisplayName("Submitted By")]
        public ServiceUser SubmittedBy { get; set; }
        [DisplayName("Submitted Date & Time")]
        public DateTime SubmissionDateTime { get; set; }
        [DisplayName("Cancelled?")]
        public bool Cancelled { get; set; }
        [DisplayName("Draft?")]
        public bool Draft { get; set; }
        [DisplayName("Has Attachment?")]
        public bool HasAttachment { get; set; }
    }
}