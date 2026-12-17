using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel;

namespace KESForms.Models.Catering
{
    public class RequestNewItem
    {
        public int Id { get; set; }
        public CateringRequest Request { get; set; }
        public String Description { get; set; }
        [DisplayName("Pupil Number")]
        public int PupilNumber { get; set; }
        [DisplayName("Staff Number")]
        public int StaffNumber { get; set; }
        public float PupilPrice { get; set; }
        public float StaffPrice { get; set; }
        public float Cost { get { return ((PupilPrice * PupilNumber) + (StaffPrice * StaffNumber)); } }
        [DisplayName("Needs Further Authorisation?")]
        public bool FurtherAuthorisation { get; set; }
    }
}