using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using KESForms.Models;
using KESForms.ViewModels;
using System.Data.Entity;
using System.Net;
using System.Data.Entity.Migrations;
using KESForms.Functions;

namespace KESForms.Controllers
{
    [UserRolesAuthorisation("Admin","Finance")]
    public class BudgetController : Controller
    {
        private ApplicationDbContext _context;

        public BudgetController()
        {
            _context = new ApplicationDbContext();
        }

        protected override void Dispose(bool disposing)
        {
            _context.Dispose();
        }

        // GET: Budget
        public ActionResult Index()
        {
            var budgets = _context.Budgets
                .Include(b => b.Nominal)
                .Include(b => b.Department)
                .Include(b => b.BudgetHolder)
                .Where(b => b.Nominal.InUse == true && (b.Department == null | b.Department.InUse == true))
                .ToList();
            return View(budgets);
        }

        [HttpGet]
        public ActionResult Create()
        {
            var lists = new BudgetNominalDepartmentBudgetHolderViewModel()
            {
                Nominals = _context.Nominals.Where(n => n.InUse == true).Select(n => new SelectListItem { Text = n.Code + " " + n.Description, Value = n.Id.ToString() }).ToList(),
                Departments = _context.Departments.Where(d => d.InUse == true).Select(d => new SelectListItem { Text = d.Code + " " + d.Description, Value = d.Id.ToString() }).ToList(),
                BudgetHolders = _context.ServiceUsers.Select(u => new SelectListItem { Text = u.Initials + " (" + u.FirstName + " " + u.Surname + ")", Value = u.Id.ToString() }).ToList(),
                AllowedUsers = _context.ServiceUsers.Select(u => new SelectListItem { Text = u.Initials + " (" + u.FirstName + " " + u.Surname + ")", Value = u.Id.ToString() }).ToList()
            };
            return View(lists);
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Create(BudgetNominalDepartmentBudgetHolderViewModel lists)
        {
            if (lists.NominalId != null && lists.BudgetHolderId != null)
            {
                Budget budget;
                if (lists.DepartmentId != null)
                {
                    var nominalId = Int32.Parse(lists.NominalId);
                    var departmentId = Int32.Parse(lists.DepartmentId);
                    var budgetId = Int32.Parse(lists.BudgetHolderId);
                    budget = new Budget()
                    {
                        Nominal = _context.Nominals.SingleOrDefault(n => n.Id == nominalId),
                        Department = _context.Departments.SingleOrDefault(d => d.Id == departmentId),
                        BudgetHolder = _context.ServiceUsers.SingleOrDefault(u => u.Id == budgetId),
                        InUse = lists.InUse
                    };
                }
                else
                {
                    var nominalId = Int32.Parse(lists.NominalId);
                    var budgetId = Int32.Parse(lists.BudgetHolderId);
                    budget = new Budget()
                    {
                        Nominal = _context.Nominals.SingleOrDefault(n => n.Id == nominalId),
                        BudgetHolder = _context.ServiceUsers.SingleOrDefault(u => u.Id == budgetId),
                        InUse = lists.InUse
                    };
                }
                if (lists.Restricted)
                {
                    budget.Restricted = lists.Restricted;
                }
                else
                {
                    budget.Restricted = lists.Restricted;
                }
                if (ModelState.IsValid)
                {
                    var budgetDb = _context.Budgets.Add(budget);
                    _context.SaveChanges();
                    if (lists.Restricted && lists.AllowedUsersIds != null)
                    {
                        foreach(var userIdString in lists.AllowedUsersIds)
                        {
                            int someInt;
                            var canInt = Int32.TryParse(userIdString, out someInt);
                            if (canInt)
                            {
                                var userId = Int32.Parse(userIdString);
                                var user = _context.ServiceUsers.Single(u => u.Id == userId);
                                var budgetRestriction = new BudgetRestiction()
                                {
                                    Budget = budgetDb,
                                    User = user
                                };
                                _context.BudgetRestictions.Add(budgetRestriction);
                                _context.SaveChanges();
                            }
                        }
                    }
                    return RedirectToAction("Index", "Budget");
                }
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            else
            {
                lists.Nominals = _context.Nominals.Where(n => n.InUse == true).Select(n => new SelectListItem { Text = n.Code + " " + n.Description, Value = n.Id.ToString() }).ToList();
                lists.Departments = _context.Departments.Where(d => d.InUse == true).Select(d => new SelectListItem { Text = d.Code + " " + d.Description, Value = d.Id.ToString() }).ToList();
                lists.BudgetHolders = _context.ServiceUsers.Select(u => new SelectListItem { Text = u.Initials + " (" + u.FirstName + " " + u.Surname + ")", Value = u.Id.ToString() }).ToList();
                lists.AllowedUsers = _context.ServiceUsers.Select(u => new SelectListItem { Text = u.Initials + " (" + u.FirstName + " " + u.Surname + ")", Value = u.Id.ToString() }).ToList();
                return View(lists);
            }
        }

        public ActionResult Edit(int id)
        {
            var budget = _context.Budgets
                .Include(b => b.Nominal)
                .Include(b => b.Department)
                .Include(b => b.BudgetHolder)
                .SingleOrDefault(b => b.Id == id);
            var budgetRestrictions = _context.BudgetRestictions
                .Include(r => r.Budget)
                .Include(r => r.User)
                .Where(r => r.Budget.Id == id)
                .ToList();
            if (budget != null)
            {
                if (budget.Department != null)
                {
                    var lists = new BudgetNominalDepartmentBudgetHolderViewModel()
                    {
                        BudgetId = budget.Id,
                        NominalId = budget.Nominal.Id.ToString(),
                        DepartmentId = budget.Department.Id.ToString(),
                        BudgetHolderId = budget.BudgetHolder.Id.ToString(),
                        InUse = budget.InUse,
                        Nominals = _context.Nominals.Where(n => n.InUse == true).Select(n => new SelectListItem { Text = n.Code + " " + n.Description, Value = n.Id.ToString() }).ToList(),
                        Departments = _context.Departments.Where(d => d.InUse == true).Select(d => new SelectListItem { Text = d.Code + " " + d.Description, Value = d.Id.ToString() }).ToList(),
                        BudgetHolders = _context.ServiceUsers.Select(u => new SelectListItem { Text = u.Initials + " (" + u.FirstName + " " + u.Surname + ")", Value = u.Id.ToString() }).ToList(),
                        AllowedUsers = _context.ServiceUsers.Select(u => new SelectListItem { Text = u.Initials + " (" + u.FirstName + " " + u.Surname + ")", Value = u.Id.ToString() }).ToList(),
                        AllowedUsersIds = budgetRestrictions.Select(r => r.User.Id.ToString()).ToList(),
                        Restricted = budget.Restricted
                    };
                    lists.Nominals.Where(n => n.Value == lists.NominalId).First().Selected = true;
                    lists.Departments.Where(n => n.Value == lists.DepartmentId).First().Selected = true;
                    lists.BudgetHolders.Where(n => n.Value == lists.BudgetHolderId).First().Selected = true;
                    return View(lists);
                }
                else
                {
                    var lists = new BudgetNominalDepartmentBudgetHolderViewModel()
                    {
                        BudgetId = budget.Id,
                        NominalId = budget.Nominal.Id.ToString(),
                        BudgetHolderId = budget.BudgetHolder.Id.ToString(),
                        InUse = budget.InUse,
                        Nominals = _context.Nominals.Where(n => n.InUse == true).Select(n => new SelectListItem { Text = n.Code + " " + n.Description, Value = n.Id.ToString() }).ToList(),
                        Departments = _context.Departments.Where(d => d.InUse == true).Select(d => new SelectListItem { Text = d.Code + " " + d.Description, Value = d.Id.ToString() }).ToList(),
                        BudgetHolders = _context.ServiceUsers.Select(u => new SelectListItem { Text = u.Initials + " (" + u.FirstName + " " + u.Surname + ")", Value = u.Id.ToString() }).ToList(),
                        AllowedUsers = _context.ServiceUsers.Select(u => new SelectListItem { Text = u.Initials + " (" + u.FirstName + " " + u.Surname + ")", Value = u.Id.ToString() }).ToList(),
                        AllowedUsersIds = budgetRestrictions.Select(r => r.User.Id.ToString()).ToList(),
                        Restricted = budget.Restricted
                    };
                    lists.Nominals.Where(n => n.Value == lists.NominalId).First().Selected = true;
                    lists.BudgetHolders.Where(n => n.Value == lists.BudgetHolderId).First().Selected = true;
                    return View(lists);
                }
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Edit(BudgetNominalDepartmentBudgetHolderViewModel lists)
        {
            var dbBudget = _context.Budgets
                .Include(b => b.Nominal)
                .Include(b => b.Department)
                .Include(b => b.BudgetHolder)
                .SingleOrDefault(b => b.Id == lists.BudgetId);
            var nominalId = Int32.Parse(lists.NominalId);
            int? departmentId;
            var restrictionChange = dbBudget.Restricted != lists.Restricted;
            var dbBudgetRestrictions = _context.BudgetRestictions
                .Include(r => r.Budget)
                .Include(r => r.User)
                .Where(r => r.Budget.Id == dbBudget.Id)
                .ToList();
            if (dbBudget.Restricted && restrictionChange)
            {
                foreach (var restriction in dbBudgetRestrictions)
                {
                    _context.BudgetRestictions.Remove(restriction);
                    _context.SaveChanges();
                }
                dbBudget.Restricted = lists.Restricted;
            }
            else if (restrictionChange)
            {
                if (lists.AllowedUsersIds != null)
                {
                    foreach (var userIdString in lists.AllowedUsersIds)
                    {
                        int someInt;
                        var canInt = Int32.TryParse(userIdString, out someInt);
                        if (canInt)
                        {
                            var userId = Int32.Parse(userIdString);
                            var user = _context.ServiceUsers.Single(u => u.Id == userId);
                            var budgetRestriction = new BudgetRestiction()
                            {
                                Budget = dbBudget,
                                User = user
                            };
                            _context.BudgetRestictions.Add(budgetRestriction);
                            _context.SaveChanges();
                        }
                    }
                }
                dbBudget.Restricted = lists.Restricted;
            }
            else if (dbBudget.Restricted)
            {
                var budgetRestrictions = new List<BudgetRestiction>();
                var userChange = false;
                foreach (var userIdString in lists.AllowedUsersIds)
                {
                    int someInt;
                    var canInt = Int32.TryParse(userIdString, out someInt);
                    if (canInt)
                    {
                        var userId = Int32.Parse(userIdString);
                        var user = _context.ServiceUsers.Single(u => u.Id == userId);
                        var budgetRestriction = new BudgetRestiction()
                        {
                            Budget = dbBudget,
                            User = user
                        };
                        budgetRestrictions.Add(budgetRestriction);
                        if (!dbBudgetRestrictions.Any(r => budgetRestriction.Budget.Id == r.Budget.Id && budgetRestriction.User.Id == user.Id))
                        {
                            userChange = true;
                        }
                    }
                }
                if(userChange | dbBudgetRestrictions.Count() != budgetRestrictions.Count())
                {
                    foreach (var restriction in dbBudgetRestrictions)
                    {
                        _context.BudgetRestictions.Remove(restriction);
                        _context.SaveChanges();
                    }
                    foreach (var restriction in budgetRestrictions)
                    {
                        _context.BudgetRestictions.Add(restriction);
                        _context.SaveChanges();
                    }
                }
            }
            if (lists.DepartmentId != null)
            {
                departmentId = Int32.Parse(lists.DepartmentId);
            }
            else
            {
                departmentId = null;
            }
            var budgetId = Int32.Parse(lists.BudgetHolderId);
            if (departmentId != null)
            {
                dbBudget.Nominal = _context.Nominals.SingleOrDefault(n => n.Id == nominalId);
                dbBudget.Department = _context.Departments.SingleOrDefault(d => d.Id == departmentId);
                dbBudget.BudgetHolder = _context.ServiceUsers.SingleOrDefault(u => u.Id == budgetId);
                dbBudget.InUse = lists.InUse;
            }
            else
            {
                dbBudget.Nominal = _context.Nominals.SingleOrDefault(n => n.Id == nominalId);
                dbBudget.BudgetHolder = _context.ServiceUsers.SingleOrDefault(u => u.Id == budgetId);
                dbBudget.InUse = lists.InUse;
            }
            if (_context.Budgets.Any(b => b.Id == lists.BudgetId))
            {
                _context.Set<Budget>().AddOrUpdate(dbBudget);
                _context.SaveChanges();
                return RedirectToAction("Index", "Budget");
            }
            return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
        }

        public ActionResult Delete(int id)
        {
            var budget = _context.Budgets
                .Include(b => b.Nominal)
                .Include(b => b.Department)
                .Include(b => b.BudgetHolder)
                .SingleOrDefault(b => b.Id == id);
            if (budget != null)
            {
                return View(budget);
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Delete(Budget budget)
        {
            if (budget != null && _context.Budgets.Any(b => b.Id == budget.Id))
            {
                var dbBudget = _context.Budgets.Find(budget.Id);
                _context.Budgets.Remove(dbBudget);
                _context.SaveChanges();
                return RedirectToAction("Index", "Budget");
            }
            return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
        }
    }
}