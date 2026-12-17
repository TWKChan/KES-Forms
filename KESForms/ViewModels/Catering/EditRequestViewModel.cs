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
    public class EditRequestViewModel
    {
        public CateringRequest Request { get; set; }
        public List<RequestItem> RequestItems { get; set; }
        public List<RequestNewItem> RequestNewItems { get; set; }
        public List<RequestDate> RequestDates { get; set; }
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
        public string NewRequestItems { get; set; }
        public string NewRequestDates { get; set; }
        public string NewRequestNewItems { get; set; }
        public string Role { get; set; }
        public List<AuditRequest> Audit { get; set; }
        public List<SelectListItem> Users { get; set; }
        public string UserId { get; set; }
        public bool BHIsFinance { get; set; }
    }
}