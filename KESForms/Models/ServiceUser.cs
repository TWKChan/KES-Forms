using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using KESForms.Functions;

namespace KESForms.Models
{
    public class ServiceUser
    {
        public int Id { get; set; }
        [Required]
        public string Initials { get; set; }
        [DisplayName("First Name")]
        [Required]
        public string FirstName { get; set; }
        [Required]
        public string Surname { get; set; }
        [Required]
        [EmailValidation]
        public string Email { get; set; }
        [DisplayName("Active?")]
        public bool ActiveUser { get; set; }
        [DisplayName("Full Name")]
        [NotMapped]
        public string FullName { get { return FirstName + " " + Surname; } }
    }
}