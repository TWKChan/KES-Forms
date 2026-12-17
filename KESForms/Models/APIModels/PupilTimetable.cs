using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using Newtonsoft.Json;

namespace KESForms.Models.APIModels
{
    public class PupilTimetable
    {
        [JsonProperty("@Id")]
        public int Id { get; set; }
        public PupilPeriods Periods { get; set; }
    }
}