using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using Newtonsoft.Json;

namespace KESForms.Models.APIModels
{
    public class StaffMember
    {
        [JsonProperty("@Id")]
        public int Id { get; set; }
        public string Initials { get; set; }
        public string Title { get; set; }
        public string Forename { get; set; }
        public string Surname { get; set; }
        public string PreferredName { get; set; }
        public string SchoolEmailAddress { get; set; }
    }
}