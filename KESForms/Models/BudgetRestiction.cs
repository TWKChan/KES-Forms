using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel;

namespace KESForms.Models
{
    public class BudgetRestiction
    {
        public int Id { get; set; }
        public Budget Budget { get; set; }
        public ServiceUser User { get; set; }
    }
}