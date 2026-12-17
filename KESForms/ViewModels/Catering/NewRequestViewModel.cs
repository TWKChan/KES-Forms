using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using KESForms.Models;
using KESForms.Models.Catering;
using System.Web.Mvc;
using System.ComponentModel;

namespace KESForms.ViewModels
{
    public class NewRequestViewModel
    {
        public CateringRequest Request { get; set; }
        public string NominalId { get; set; }
        public List<SelectListItem> Nominals { get; set; }
        public string DepartmentId { get; set; }
        public List<SelectListItem> Departments { get; set; }
        public string BudgetId { get; set; }
        public List<SelectListItem> Budgets { get; set; }
        public string ItemId { get; set; }
        public List<SelectListItem> Items { get; set; }
        [DisplayName("Charge To:")]
        public List<Budget> BudgetList { get; set; }
        public List<Item> ItemList { get; set; }
        public string RequestItems { get; set; }
        public string RequestDates { get; set; }
        public string RequestNewItems { get; set; }
        public RequestDate RequestDate { get; set; }
        public List<RequestDate> RequestDatesList { get; set; }
    }
}