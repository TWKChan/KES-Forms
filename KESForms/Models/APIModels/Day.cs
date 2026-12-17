using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using Newtonsoft.Json;

namespace KESForms.Models.APIModels
{
    public class Day
    {
        [JsonProperty("@Id")]
        public int Id { get; set; }
        public string Name { get; set; }
        [JsonProperty("Day")]
        public int DayNumber { get; set; }
        public Periods Periods { get; set; }
    }
}