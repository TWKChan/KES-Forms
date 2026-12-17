using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using Newtonsoft.Json;

namespace KESForms.Models.APIModels
{
    public class Period
    {
        [JsonProperty("@Id")]
        public int Id { get; set; }
        public string Name { get; set; }
        public string ShortName { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
    }
}