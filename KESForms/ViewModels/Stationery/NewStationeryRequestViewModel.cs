using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using KESForms.Models;
using KESForms.Models.Stationery;
using System.Web.Mvc;


namespace KESForms.ViewModels.Stationery
{
    public class NewStationeryRequestViewModel
    {
        public StationeryRequest Request { get; set; }
        public List<SelectListItem> Budgets { get; set; }
        public string BudgetId { get; set; }
        public List<SelectListItem> Items { get; set; }
        public string ItemId { get; set; }
        public List<SelectListItem> ItemTypes { get; set; }
        public string ItemTypeId { get; set; }
        public List<StationeryItem> ItemList { get; set; }
        public string RequestItems { get; set; }
        public string NewItems { get; set; }
        public List<string> Roles { get; set; }
        public bool BudgetHolder { get; set; }
        public string RejectionReason { get; set; }
        public ServiceUser User { get; set; }
        public List<StationeryAudit> Audits { get; set; }
    }
}