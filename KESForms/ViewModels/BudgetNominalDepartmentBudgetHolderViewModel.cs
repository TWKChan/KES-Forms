using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using KESForms.Models;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace KESForms.ViewModels
{
    public class BudgetNominalDepartmentBudgetHolderViewModel
    {
        public int BudgetId { get; set; }
        public Nominal Nominal { get; set; }
        public Department Department { get; set; }
        [DisplayName("Budget Holder")]
        public ServiceUser BudgetHolder { get; set; }
        [DisplayName("In Use?")]
        public bool InUse { get; set; }
        [Required(AllowEmptyStrings = false, ErrorMessage = "Nominal is required")]
        public string NominalId { get; set; }
        public List<SelectListItem> Nominals { get; set; }
        public string DepartmentId { get; set; }
        public List<SelectListItem> Departments { get; set; }
        [Required(AllowEmptyStrings = false, ErrorMessage = "Budget Holder is required")]
        public string BudgetHolderId { get; set; }
        public List<SelectListItem> BudgetHolders { get; set; }
        [DisplayName("Restricted?")]
        public bool Restricted { get; set; }
        public List<string> AllowedUsersIds { get; set; }
        [DisplayName("Allowed Users")]
        public List<SelectListItem> AllowedUsers { get; set; }
    }
}