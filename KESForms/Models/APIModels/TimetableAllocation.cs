using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using Newtonsoft.Json;

namespace KESForms.Models.APIModels
{
    public class TimetableAllocation
    {
        [JsonProperty("@Id")]
        public int Id { get; set; }
        public int ISOWeek { get; set; }
        public int ISOYear { get; set; }
        public int TimetableWeekId { get; set; }
    }
}