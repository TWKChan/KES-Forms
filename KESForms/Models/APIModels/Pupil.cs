using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using Newtonsoft.Json;

namespace KESForms.Models.APIModels
{
    public class Pupil
    {
        [JsonProperty("@Id")]
        public int Id { get; set; }
        public string SchoolId { get; set; }
        public string UserName { get; set; }
        public string Forename { get; set; }
        public string Surname { get; set; }
        public string Preferredname { get; set; }
        public string AcademicHouse { get; set; }
        public string NCYear { get; set; }
        public string EmailAddress { get; set; }
    }
}