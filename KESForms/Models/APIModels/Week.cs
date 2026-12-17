using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using Newtonsoft.Json;

namespace KESForms.Models.APIModels
{
    public class Week
    {
        [JsonProperty("@Id")]
        public int Id { get; set; }
        public string Name { get; set; }
        public Days Days { get; set; }
    }
}