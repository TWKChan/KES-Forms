using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using Newtonsoft.Json;

namespace KESForms.Models.APIModels
{
    public class PupilPeriod
    {
        [JsonProperty("@Id")]
        public int Id { get; set; }
        [JsonProperty("@SetId")]
        public int SetId { get; set; }
        [JsonProperty("@TeacherId")]
        public int TeacherId { get; set; }
        [JsonProperty("@SubjectId")]
        public int SubjectId { get; set; }
        [JsonProperty("@RoomId")]
        public int RoomId { get; set; }
    }
}