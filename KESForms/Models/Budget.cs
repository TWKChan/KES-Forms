using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel;

namespace KESForms.Models
{
    public class Budget
    {
        public int Id { get; set; }
        public Nominal Nominal { get; set; }
        public Department Department { get; set; }
        [DisplayName("Budget Holder")]
        public ServiceUser BudgetHolder { get; set; }
        [DisplayName("In Use?")]
        public bool InUse { get; set; }
        [DisplayName("Restricted?")]
        public bool Restricted { get; set; }
    }
}