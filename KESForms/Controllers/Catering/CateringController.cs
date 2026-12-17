using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using KESForms.Models;
using KESForms.Models.Catering;
using KESForms.Models.Facilities;
using KESForms.ViewModels;
using Microsoft.AspNet.Identity;
using System.Data.Entity;
using Newtonsoft.Json;
using System.Net.Mail;
using System.Data.Entity.Migrations;
using KESForms.Functions;
using System.IO;
using KESForms.ViewModels.Catering;

namespace KESForms.Controllers.Catering
{
    // For processing Catering Requests
    [Authorize]
    public class CateringController : Controller
    {
        // Database variable
        private ApplicationDbContext _context;

        public CateringController()
        {
            _context = new ApplicationDbContext();
        }

        // Clearing database variable
        protected override void Dispose(bool disposing)
        {
            _context.Dispose();
        }

        // Get relevant Catering Requests for Catering home page
        public ActionResult Index(string message)
        {
            //var timer = System.Diagnostics.Stopwatch.StartNew();

            // For using the 'Authorise' link on the catering home page
            if (message == "Email")
            {
                ViewBag.Message = "Authorisation Email has been sent.";
            }
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            ViewBag.UserId = user.Id;
            var roleLinks = _context.ServiceUsersRolesLinks
                .Include(r => r.User)
                .Include(r => r.Role)
                .Where(r => r.User.Id == user.Id && r.Active == true);
            var requestItems = new List<RequestItem>();
            var role = "";
            var drafts = new List<CateringRequest>();
            var datesTable = new List<RequestDate>();
            var date = new List<FormRequestDate>();

            ViewBag.SubmitRole = false;

            //System.Diagnostics.Debug.WriteLine(
            //    "Checkpoint 1: " + timer.ElapsedMilliseconds + " ms");
            // Different roles return different requests
            // Gets normal items, bespoke items and draft requests  
            if (roleLinks.Any(r => r.Role.Role == "Admin"))
            {
                // all requests
                var orders = _context.RequestItems
                    .AsNoTracking()
                    .Include(r => r.Item)
                    .Include(r => r.Request)
                    .Include(r => r.Request.SubmittedBy)
                    .Include(r => r.Request.Approval)
                    .Include(r => r.Request.Budget)
                    .Include(r => r.Request.Budget.BudgetHolder)
                    .Include(r => r.Request.Budget.Nominal)
                    .Include(r => r.Request.Budget.Department)
                    .Where(r => r.Request.Approval.Level != "Draft")
                    .ToList();

                //System.Diagnostics.Debug.WriteLine(
                //    "Controller (Admin) - Orders: " + timer.ElapsedMilliseconds + " ms");

                var newPreOrders = _context.RequestNewItems
                    .AsNoTracking()
                    .Include(r => r.Request)
                    .Include(r => r.Request.SubmittedBy)
                    .Include(r => r.Request.Approval)
                    .Include(r => r.Request.Budget)
                    .Include(r => r.Request.Budget.BudgetHolder)
                    .Include(r => r.Request.Budget.Nominal)
                    .Include(r => r.Request.Budget.Department)
                    .Where(r => r.Request.Approval.Level != "Draft")
                    .ToList();

                //System.Diagnostics.Debug.WriteLine(
                //    "Controller (Admin) - New Orders: " + timer.ElapsedMilliseconds + " ms");

                if (newPreOrders.Count() > 0)
                {
                    var newOrders = newPreOrders
                        .Select(r => new RequestItem { Item = new Item { Description = r.Description, PupilPrice = r.PupilPrice, StaffPrice = r.StaffPrice }, 
                                                                PupilPrice = r.PupilPrice, 
                                                                StaffPrice = r.StaffPrice, 
                                                                PupilNumber = r.PupilNumber, 
                                                                StaffNumber = r.StaffNumber, 
                                                                Request = r.Request 
                                                    }
                        ).ToList();
                    orders.AddRange(newOrders);
                }
                requestItems.AddRange(orders);
                drafts.AddRange(_context.CateringRequests
                    .AsNoTracking()
                    .Include(r => r.SubmittedBy)
                    .Include(r => r.Approval)
                    .Include(r => r.Budget)
                    .Include(r => r.Budget.BudgetHolder)
                    .Include(r => r.Budget.Nominal)
                    .Include(r => r.Budget.Department)
                    .Where(r => r.Approval.Level == "Draft")
                    .ToList());
                role += "Admin";
                //System.Diagnostics.Debug.WriteLine(
                //    "Checkpoint 2 (Admin) Draft: " + timer.ElapsedMilliseconds + " ms");
            }
            else if (roleLinks.Any(r => r.Role.Role == "Sodexo"| r.Role.Role == "Holroyd Howe"))
            {
                // Requests at certain approval levels or their own requests
                DateTime RecDT = DateTime.Now.AddMonths(-12);
                var orders = _context.RequestItems
                    .AsNoTracking()
                    .Include(r => r.Item)
                    .Include(r => r.Request)
                    .Include(r => r.Request.SubmittedBy)
                    .Include(r => r.Request.Approval)
                    .Include(r => r.Request.Budget)
                    .Include(r => r.Request.Budget.BudgetHolder)
                    .Include(r => r.Request.Budget.Nominal)
                    .Include(r => r.Request.Budget.Department)
                    .Where(r => r.Request.SubmittedBy.Id == user.Id | 
                            r.Request.Budget.BudgetHolder.Id == user.Id | 
                            (r.Request.Approval.Level != "Not Approved" && r.Request.Approval.Level != "Cancelled" && r.Request.Approval.Level != "Draft" && r.Request.Approval.Level != "Fully Approved") | 
                            (r.Request.Approval.Level == "Fully Approved"  && r.Request.SubmissionDateTime > RecDT )
                            ).ToList();
                //.Where(r => r.Request.SubmittedBy.Id == user.Id | r.Request.Budget.BudgetHolder.Id == user.Id | (r.Request.Approval.Level != "Not Approved" && r.Request.Approval.Level != "Cancelled" && r.Request.Approval.Level != "Draft"))

                var newPreOrders = _context.RequestNewItems
                    .AsNoTracking()
                    .Include(r => r.Request)
                    .Include(r => r.Request.SubmittedBy)
                    .Include(r => r.Request.Approval)
                    .Include(r => r.Request.Budget)
                    .Include(r => r.Request.Budget.BudgetHolder)
                    .Include(r => r.Request.Budget.Nominal)
                    .Include(r => r.Request.Budget.Department)
                    .Where(r => r.Request.SubmittedBy.Id == user.Id | 
                                r.Request.Budget.BudgetHolder.Id == user.Id | 
                                (r.Request.Approval.Level != "Not Approved" && r.Request.Approval.Level != "Cancelled" && r.Request.Approval.Level != "Draft" && r.Request.Approval.Level != "Fully Approved") | 
                                (r.Request.Approval.Level == "Fully Approved" && r.Request.EventStartDateTime.Value > RecDT) 
                           ).ToList();
                if (newPreOrders.Count() > 0)
                {
                    var newOrders = newPreOrders
                        .Select(r => new RequestItem { Item = new Item {Description = r.Description, PupilPrice = r.PupilPrice, StaffPrice = r.StaffPrice }, 
                                                              PupilPrice = r.PupilPrice, 
                                                              StaffPrice = r.StaffPrice, 
                                                              PupilNumber = r.PupilNumber, 
                                                              StaffNumber = r.StaffNumber, 
                                                              Request = r.Request 
                                                     }
                                ).ToList();
                    orders.AddRange(newOrders);
                }
                requestItems.AddRange(orders);
                drafts.AddRange(_context.CateringRequests
                    .AsNoTracking()
                    .Include(r => r.SubmittedBy)
                    .Include(r => r.Approval)
                    .Include(r => r.Budget)
                    .Include(r => r.Budget.BudgetHolder)
                    .Include(r => r.Budget.Nominal)
                    .Include(r => r.Budget.Department)
                    .Where(r => r.Approval.Level == "Draft" && r.SubmittedBy.Id == user.Id)
                    .ToList());
                // role += "Sodexo";
                role += "Holroyd Howe";
            }
            else if (roleLinks.Any(r => r.Role.Role == "Finance"))
            {
                // Requests at certain approval levels or their own requests
                var orders = _context.RequestItems
                    .AsNoTracking()
                    .Include(r => r.Item)
                    .Include(r => r.Request)
                    .Include(r => r.Request.SubmittedBy)
                    .Include(r => r.Request.Approval)
                    .Include(r => r.Request.Budget)
                    .Include(r => r.Request.Budget.BudgetHolder)
                    .Include(r => r.Request.Budget.Nominal)
                    .Include(r => r.Request.Budget.Department)
                    .Where(r => r.Request.Approval.Level != "Draft")
                    .ToList();
                var newPreOrders = _context.RequestNewItems
                    .AsNoTracking()
                    .Include(r => r.Request)
                    .Include(r => r.Request.SubmittedBy)
                    .Include(r => r.Request.Approval)
                    .Include(r => r.Request.Budget)
                    .Include(r => r.Request.Budget.BudgetHolder)
                    .Include(r => r.Request.Budget.Nominal)
                    .Include(r => r.Request.Budget.Department)
                    .Where(r => r.Request.Approval.Level != "Draft")
                    .ToList();
                if (newPreOrders.Count() > 0)
                {
                    var newOrders = newPreOrders
                        .Select(r => new RequestItem { Item = new Item { Description = r.Description, PupilPrice = r.PupilPrice, StaffPrice = r.StaffPrice }, 
                                                        PupilPrice = r.PupilPrice, 
                                                        StaffPrice = r.StaffPrice, 
                                                        PupilNumber = r.PupilNumber, 
                                                        StaffNumber = r.StaffNumber, 
                                                        Request = r.Request 
                                                      }
                        ).ToList();
                    orders.AddRange(newOrders);
                }
                requestItems.AddRange(orders);
                drafts.AddRange(_context.CateringRequests
                    .AsNoTracking()
                    .Include(r => r.SubmittedBy)
                    .Include(r => r.Approval)
                    .Include(r => r.Budget)
                    .Include(r => r.Budget.BudgetHolder)
                    .Include(r => r.Budget.Nominal)
                    .Include(r => r.Budget.Department)
                    .Where(r => r.Approval.Level == "Draft" && r.SubmittedBy.Id == user.Id)
                    .ToList());
                role += "Finance";
            }
            else if (roleLinks.Any(r => r.Role.Role == "Bursar"))
            {
                // Requests at certain approval levels or their own requests
                var orders = _context.RequestItems
                    .AsNoTracking()
                    .Include(r => r.Item)
                    .Include(r => r.Request)
                    .Include(r => r.Request.SubmittedBy)
                    .Include(r => r.Request.Approval)
                    .Include(r => r.Request.Budget)
                    .Include(r => r.Request.Budget.BudgetHolder)
                    .Include(r => r.Request.Budget.Nominal)
                    .Include(r => r.Request.Budget.Department)
                    .Where(r => r.Request.Approval.Level != "Draft")
                    .Where(r => r.Request.SubmittedBy.Id == user.Id | 
                            r.Request.Budget.BudgetHolder.Id == user.Id | 
                            r.Request.Approval.Level == "Finance Approved" | 
                            r.Request.Approval.Level == "Fully Approved"
                            ).ToList();
                var newPreOrders = _context.RequestNewItems
                    .AsNoTracking()
                    .Include(r => r.Request)
                    .Include(r => r.Request.SubmittedBy)
                    .Include(r => r.Request.Approval)
                    .Include(r => r.Request.Budget)
                    .Include(r => r.Request.Budget.BudgetHolder)
                    .Include(r => r.Request.Budget.Nominal)
                    .Include(r => r.Request.Budget.Department)
                    .Where(r => r.Request.Approval.Level != "Draft")
                    .Where(r => r.Request.SubmittedBy.Id == user.Id | 
                                r.Request.Budget.BudgetHolder.Id == user.Id | 
                                r.Request.Approval.Level == "Finance Approved" | 
                                r.Request.Approval.Level == "Fully Approved"
                           ).ToList();
                if (newPreOrders.Count() > 0)
                {
                    var newOrders = newPreOrders
                        .Select(r => new RequestItem { Item = new Item { Description = r.Description, PupilPrice = r.PupilPrice, StaffPrice = r.StaffPrice }, 
                                                        PupilPrice = r.PupilPrice, 
                                                        StaffPrice = r.StaffPrice, 
                                                        PupilNumber = r.PupilNumber, 
                                                        StaffNumber = r.StaffNumber, 
                                                        Request = r.Request 
                                                        }
                        ).ToList();
                    orders.AddRange(newOrders);
                }
                requestItems.AddRange(orders);
                drafts.AddRange(_context.CateringRequests
                    .AsNoTracking()
                    .Include(r => r.SubmittedBy)
                    .Include(r => r.Approval)
                    .Include(r => r.Budget)
                    .Include(r => r.Budget.BudgetHolder)
                    .Include(r => r.Budget.Nominal)
                    .Include(r => r.Budget.Department)
                    .Where(r => r.Approval.Level == "Draft" && r.SubmittedBy.Id == user.Id)
                    .ToList());
                role += "Bursar";
            }
            else
            {
                var orders = _context.RequestItems
                    .Include(r => r.Item)
                    .Include(r => r.Request)
                    .Include(r => r.Request.SubmittedBy)
                    .Include(r => r.Request.Approval)
                    .Include(r => r.Request.Budget)
                    .Include(r => r.Request.Budget.BudgetHolder)
                    .Include(r => r.Request.Budget.Nominal)
                    .Include(r => r.Request.Budget.Department)
                    .Where(r => r.Request.Approval.Level != "Draft")
                    .Where(r => r.Request.SubmittedBy.Id == user.Id | r.Request.Budget.BudgetHolder.Id == user.Id)
                    .ToList();
                var newPreOrders = _context.RequestNewItems
                    .Include(r => r.Request)
                    .Include(r => r.Request.SubmittedBy)
                    .Include(r => r.Request.Approval)
                    .Include(r => r.Request.Budget)
                    .Include(r => r.Request.Budget.BudgetHolder)
                    .Include(r => r.Request.Budget.Nominal)
                    .Include(r => r.Request.Budget.Department)
                    .Where(r => r.Request.Approval.Level != "Draft")
                    .Where(r => r.Request.SubmittedBy.Id == user.Id | r.Request.Budget.BudgetHolder.Id == user.Id)
                    .ToList();
                if (newPreOrders.Count() > 0)
                {
                    var newOrders = newPreOrders
                        .Select(r => new RequestItem { Item = new Item { Description = r.Description, PupilPrice = r.PupilPrice, StaffPrice = r.StaffPrice }, 
                                                        PupilPrice = r.PupilPrice, 
                                                        StaffPrice = r.StaffPrice, 
                                                        PupilNumber = r.PupilNumber, 
                                                        StaffNumber = r.StaffNumber, 
                                                        Request = r.Request 
                                                      }
                        ).ToList();
                    orders.AddRange(newOrders);
                }
                /*var userGroups = _context.ServiceUsersGroupsLinks
                    .Include(g => g.ServiceUserGroup)
                    .Include(g => g.ServiceUser)
                    .Where(g => g.ServiceUser.Id == user.Id)
                    .GroupBy(g => g.ServiceUserGroup)
                    .Select(g => g.Key)
                    .ToList();
                var allGroups = _context.ServiceUsersGroupsLinks
                    .Include(g => g.ServiceUserGroup)
                    .Include(g => g.ServiceUser)
                    .ToList();
                var gQuery = from g in allGroups
                             join u in userGroups
                             on g.ServiceUserGroup.Id equals u.Id
                             select g;
                var groups = gQuery.ToList();*/
                // Get the IDs of groups the current user belongs to
                var userGroupIds = _context.ServiceUsersGroupsLinks
                    .AsNoTracking()
                    .Where(g => g.ServiceUser.Id == user.Id)
                    .Select(g => g.ServiceUserGroup.Id)
                    .Distinct()
                    .ToList();

                // Get the IDs of users belonging to those groups
                var groupUserIds = _context.ServiceUsersGroupsLinks
                    .AsNoTracking()
                    .Where(g => userGroupIds.Contains(g.ServiceUserGroup.Id))
                    .Select(g => g.ServiceUser.Id)
                    .Distinct()
                    .ToList();
                var allOrders = _context.RequestItems
                    .Include(r => r.Item)
                    .Include(r => r.Request)
                    .Include(r => r.Request.SubmittedBy)
                    .Include(r => r.Request.Approval)
                    .Include(r => r.Request.Budget)
                    .Include(r => r.Request.Budget.BudgetHolder)
                    .Include(r => r.Request.Budget.Nominal)
                    .Include(r => r.Request.Budget.Department)
                    //.Where(r => r.Request.SubmittedBy.Id != user.Id)
                    .Where(r => r.Request.SubmittedBy.Id != user.Id &&
                            groupUserIds.Contains(r.Request.SubmittedBy.Id))
                    .ToList();
                /*var oQuery = from o in allOrders
                             join g in groups
                             on o.Request.SubmittedBy.Id equals g.ServiceUser.Id
                             select o;*/
                var oQuery = allOrders;
                if (oQuery.Count() > 0)
                {
                    orders.AddRange(oQuery.ToList());
                }
                var allNewPreOrders = _context.RequestNewItems
                    .Include(r => r.Request)
                    .Include(r => r.Request.SubmittedBy)
                    .Include(r => r.Request.Approval)
                    .Include(r => r.Request.Budget)
                    .Include(r => r.Request.Budget.BudgetHolder)
                    .Include(r => r.Request.Budget.Nominal)
                    .Include(r => r.Request.Budget.Department)
                    .Where(r => r.Request.Approval.Level != "Draft")
                    //.Where(r => r.Request.SubmittedBy.Id != user.Id)
                    .Where(r => r.Request.SubmittedBy.Id != user.Id &&
                            groupUserIds.Contains(r.Request.SubmittedBy.Id))
                    .ToList();
                /*var nQuery = from n in allNewPreOrders
                             join g in groups
                             on n.Request.SubmittedBy.Id equals g.ServiceUser.Id
                             select n;*/
                var nQuery = allNewPreOrders;
                if (nQuery.Count() > 0)
                {
                    var newOrders = nQuery
                        .Select(r => new RequestItem { Item = new Item { Description = r.Description, PupilPrice = r.PupilPrice, StaffPrice = r.StaffPrice }, 
                                                        PupilPrice = r.PupilPrice, 
                                                        StaffPrice = r.StaffPrice, 
                                                        PupilNumber = r.PupilNumber, 
                                                        StaffNumber = r.StaffNumber, 
                                                        Request = r.Request 
                                                      }
                        ).ToList();
                    orders.AddRange(newOrders);
                }
                ViewBag.SubmitRole = oQuery.Count() + nQuery.Count() > 0 ? true : false;
                requestItems.AddRange(orders);
                drafts.AddRange(_context.CateringRequests
                    .Include(r => r.SubmittedBy)
                    .Include(r => r.Approval)
                    .Include(r => r.Budget)
                    .Include(r => r.Budget.BudgetHolder)
                    .Include(r => r.Budget.Nominal)
                    .Include(r => r.Budget.Department)
                    .Where(r => r.Approval.Level == "Draft" && r.SubmittedBy.Id == user.Id)
                    .ToList());
                role += "User";
            }

            datesTable.AddRange(_context.RequestDates
                    .Include(d => d.Request)
                    .Where(d => d.EventStartDateTime >= DateTime.Now)
                    .ToList()
                    );
            date.AddRange(requestItems
                .Where(r => datesTable.Any(d => d.Request.Id == r.Request.Id))
                .ToList()
                .Select(r => new FormRequestDate
                {
                    Id = r.Request.Id,
                    Date = datesTable.Where(d => d.Request.Id == r.Request.Id).Select(d => d.EventStartDateTime).Min(),
                    Ticks = datesTable.Where(d => d.Request.Id == r.Request.Id).Select(d => d.EventStartDateTime).Min().Ticks
                })
                .ToList()
                );
            //System.Diagnostics.Debug.WriteLine(
            //    "Checkpoint (Get Dates) : " + timer.ElapsedMilliseconds + " ms");
            // Group items by request and order by approval level

            //20261217 TWKC - Optimization
            var cateringRequests = new List<RequestTotalViewModel>();
            var sortList = new List<string>()
            {
                "Draft", "Finance Approved", "Sodexo Approved", 
                "Holroyd Howe Approved", "Budget Holder Approved", "Submitted", 
                "Not Approved", "Fully Approved", "Cancelled"
            };
            var dates = _context.RequestDates
                .Include(d => d.Request)
                .ToList();
            var packedLunchRequestIds = new HashSet<int>(
                _context.RequestItems
                    .Where(i => i.Item.Description == "Packed Lunch")
                    .Select(i => i.Request.Id)
                    .Distinct()
                    .ToList()
            );
            /*
            cateringRequests.AddRange(
                    requestItems
                        .GroupBy(r => r.Request)
                        .Select(r => new RequestTotalViewModel(){Request = r.Key, TotalCost = (r.Sum(s => s.Cost) + r.Key.StaffCost - (_context.RequestItems.Include(i => i.Item).Include(i => i.Request).Where(i => i.Request.Id == r.Key.Id).Any(i => i.Item.Description == "Packed Lunch") && r.Key.ReplacingHotMeal ? r.Key.PupilsHotMeals * 1.36f : 0)) * dates.Where(d => d.Request.Id == r.Key.Id).Count(), Role = role, User = user, NextDate = dates.Where(d => d.EventStartDateTime >= DateTime.Now).FirstOrDefault(d => d.Request.Id == r.Key.Id) == null ? "No" : "Yes"})                        .ToList()
            */
            cateringRequests.AddRange(
                requestItems
                    //.GroupBy(r => r.Request)
                    .GroupBy(r => r.Request.Id)
                    .Select(r =>
                    {
                        //var request = r.Key;
                        var request = r.First().Request;

                        var itemCost = r.Sum(i => i.Cost);
                        var staffCost = request.StaffCost;

                        var hasPackedLunch =
                            packedLunchRequestIds.Contains(request.Id);

                        var hotMealAdjustment =
                            hasPackedLunch && request.ReplacingHotMeal
                                ? request.PupilsHotMeals * 1.36f
                                : 0;

                        var dateCount = dates.Count(d =>
                            d.Request.Id == request.Id);

                        var hasFutureDate = dates.Any(d =>
                            d.Request.Id == request.Id &&
                            d.EventStartDateTime >= DateTime.Now);

                        return new RequestTotalViewModel
                        {
                            Request = request,
                            TotalCost = (itemCost + staffCost - hotMealAdjustment)
                                        * dateCount,
                            Role = role,
                            User = user,
                            NextDate = hasFutureDate ? "Yes" : "No"
                        };
                    })
                    .ToList()
            );
            cateringRequests.AddRange(
                    drafts.Where(d => cateringRequests.All(r => r.Request.Id != d.Id))
                        .Select(r => new RequestTotalViewModel() { 
                                Request = r, 
                                TotalCost = 0, 
                                Role = role, 
                                User = user, 
                                NextDate = dates
                                            .Where(d => d.EventStartDateTime >= DateTime.Now)
                                            .FirstOrDefault(d => d.Request.Id == r.Id) == null ? "No" : "Yes"
                                        }
                                )
                        .ToList()
                    );

            var vm = new CateringHomeOrdersViewModel()
            {
                Requests = cateringRequests
                        .OrderByDescending(r => r.Request.SubmissionDateTime)
                        //.OrderBy(r => sortList.IndexOf(r.Request.Approval.Level)).ThenByDescending(r => r.Request.SubmissionDateTime)
                        .ToList(),
                Dates = date
            };

            //System.Diagnostics.Debug.WriteLine(
            //    "Controller Execution: " + timer.ElapsedMilliseconds + " ms");
            return View(vm);
        }

        // Prepare create catering request page
        public ActionResult Create(FacilitiesRequest facilitiesRequest)
        {
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var roleLinks = _context.ServiceUsersRolesLinks
                .Include(r => r.User)
                .Include(r => r.Role)
                .Where(r => r.User.Id == user.Id && r.Active == true);
            var nominals = new List<SelectListItem>();
            var departments = new List<SelectListItem>();
            var budgets = new List<SelectListItem>();
            // restrict budgets by role, budget holder or budget restrictions
            if (roleLinks.Any(l => l.Role.Role == "Admin" | l.Role.Role == "Finance" | l.Role.Role == "Bursar" | l.Role.Role == "Sodexo" | l.Role.Role == "Holroyd Howe"))
            {
                nominals.AddRange(
                        _context.Budgets
                        .Include(b => b.Nominal)
                        .Include(b => b.Department)
                        .Where(b => b.InUse == true && b.Nominal.InUse == true && (b.Department == null | b.Department.InUse == true))
                        .GroupBy(b => b.Nominal)
                        .Select(b => new SelectListItem { Text = b.Key.Description, Value = b.Key.Id.ToString() })
                        .ToList()
                    );
                departments.AddRange(
                        _context.Budgets
                        .Include(b => b.Nominal)
                        .Include(b => b.Department)
                        .Where(b => b.InUse == true && b.Nominal.InUse == true && (b.Department.InUse == true))
                        .GroupBy(b => b.Department)
                        .Select(b => new SelectListItem { Text = b.Key.Description, Value = b.Key.Id.ToString() })
                        .ToList()
                    );
                budgets.AddRange(
                        _context.Budgets
                        .Include(b => b.Nominal)
                        .Include(b => b.Department)
                        .Where(b => b.InUse == true && b.Nominal.InUse == true && (b.Department == null | b.Department.InUse == true))
                        .Select(b => new SelectListItem { Text = b.Department != null ? b.Nominal.Description + " " + b.Department.Description : b.Nominal.Description, Value = b.Id.ToString() })
                        .ToList()
                    );
            }
            else
            {
                var budgetRestrictions = _context.BudgetRestictions
                    .Include(r => r.Budget)
                    .Include(r => r.Budget.Nominal)
                    .Include(r => r.Budget.Department)
                    .Include(r => r.User)
                    .Where(r => r.User.Id == user.Id)
                    .ToList();
                var allBudgets = _context.Budgets
                    .Include(b => b.Nominal)
                    .Include(b => b.Department)
                    .Include(b => b.BudgetHolder)
                    .Where(b => b.InUse && b.Nominal.InUse && (b.Department == null | b.Department.InUse))
                    .ToList();
                nominals.AddRange(
                        allBudgets
                        .Where(b => (b.Restricted && budgetRestrictions.Any(r => r.Budget.Id == b.Id)) | !b.Restricted | b.BudgetHolder.Id == user.Id)
                        .GroupBy(b => b.Nominal)
                        .Select(b => new SelectListItem { Text = b.Key.Description, Value = b.Key.Id.ToString() })
                        .ToList()
                    );
                departments.AddRange(
                        allBudgets
                        .Where(b => (b.Department != null && (b.Restricted && budgetRestrictions.Any(r => r.Budget.Id == b.Id)) | !b.Restricted | b.BudgetHolder.Id == user.Id))
                        .GroupBy(b => b.Department)
                        .Select(b => new SelectListItem { Text = b.Key.Description, Value = b.Key.Id.ToString() })
                        .ToList()
                    );
                budgets.AddRange(
                        allBudgets
                        .Where(b => (b.Restricted && budgetRestrictions.Any(r => r.Budget.Id == b.Id)) | !b.Restricted | b.BudgetHolder.Id == user.Id)
                        .Select(b => new SelectListItem { Text = b.Department != null ? b.Nominal.Description + " " + b.Department.Description : b.Nominal.Description, Value = b.Id.ToString() })
                        .ToList()
                    );
            }
            // get information from Facilities Request if given
            var request = new CateringRequest()
            {
                Event = facilitiesRequest.Event,
                EventStartDateTime = facilitiesRequest.EventStartDateTime,
                EventEndDateTime = facilitiesRequest.EventEndDateTime
            };
            if (facilitiesRequest.Event != null)
            {
                var location = _context.EventLocations
                    .Include(l => l.Request)
                    .Where(l => l.Request.Id == facilitiesRequest.Id)
                    .FirstOrDefault();
                request.EventLocation = location.Location;
            }
            var dates = new List<RequestDate>();
            if (facilitiesRequest.SubmissionDateTime > DateTime.MinValue)
            {
                dates.AddRange(_context.FacilitiesRequestDates
                .Include(d => d.Request)
                .Where(d => d.Request.Id == facilitiesRequest.Id)
                .ToList()
                .Select(d => new RequestDate { Event = d.Event, EventStartDateTime = d.EventStartDateTime, EventEndDateTime = d.EventEndDateTime })
                .ToList()
                );
            }
            var cateringRequest = new NewRequestViewModel()
            {
                Request = request,
                Nominals = nominals,
                Departments = departments,
                Budgets = budgets,
                Items = new List<SelectListItem>(),
                BudgetList = _context.Budgets
                    .Include(b => b.Nominal)
                    .Include(b => b.Department)
                    .Where(b => b.InUse == true)
                    .ToList(),
                ItemList = _context.Items
                    .Include(i => i.ItemType)
                    .Where(i => i.Active)
                    .ToList(),
                RequestDatesList = dates
            };
            // Catering items with group
            var groups = _context.Items.Include(i => i.ItemType).Where(i => i.Active).OrderBy(i => i.ItemType.Id).GroupBy(i => i.ItemType.Description);
            foreach (var group in groups)
            {
                var optionGroup = new SelectListGroup() { Name = group.Key };
                foreach (var item in group)
                {
                    cateringRequest.Items.Add(
                        new SelectListItem() { Text = item.Description, Value = item.Id.ToString(), Group = optionGroup }
                        );
                }
            }
            return View(cateringRequest);
        }

        // Process create catering request form submission
        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Create(FormCollection form)
        {
            // convert form items with list into object
            var dates = JsonConvert.DeserializeObject<List<FormDate>>(form["RequestDates"]);
            var items = JsonConvert.DeserializeObject<List<FormItem>>(form["RequestItems"]);
            var newitems = JsonConvert.DeserializeObject<List<FormNewItem>>(form["RequestNewItems"]);
            var nominalId = Int32.Parse(form["NominalId"]);
            var nominal = _context.Nominals.FirstOrDefault(n => n.Id == nominalId);
            Budget budget;
            if (form["DepartmentId"].Length > 0)
            {
                var departmentId = Int32.Parse(form["DepartmentId"]);
                var department = _context.Departments.FirstOrDefault(d => d.Id == departmentId);
                budget = _context.Budgets
                    .Include(b => b.BudgetHolder)
                    .Include(b => b.Nominal)
                    .FirstOrDefault(b => b.Nominal.Id == nominal.Id && b.Department.Id == department.Id);
            }
            else
            {
                budget = _context.Budgets
                    .Include(b => b.BudgetHolder)
                    .Include(b => b.Nominal)
                    .FirstOrDefault(b => b.Nominal.Id == nominal.Id);
            }
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var roleLinks = _context.ServiceUsersRolesLinks
                .Include(r => r.User)
                .Include(r => r.Role)
                .Where(r => r.User.Id == user.Id && r.Active == true);
            var approval = _context.Approvals.FirstOrDefault(a => a.Level == "Submitted");
            int pupilHotMeal;
            int pupilsattending;
            int staffattending;
            var request = new CateringRequest()
            {
                Event = form["Request.Event"],
                PupilsAttending = Int32.TryParse(form["Request.PupilsAttending"], out pupilsattending) ? pupilsattending : 0,
                StaffAttending = Int32.TryParse(form["Request.StaffAttending"], out staffattending) ? staffattending : 0,
                EventLocation = form["Request.EventLocation"],
                LabourRequired = bool.Parse(form["Request.LabourRequired"].Replace("true,false", "true")),
                StaffLabourRequirements = "",
                StaffCost = 0f,
                Notes = form["Request.Notes"],
                ReplacingHotMeal = bool.Parse(form["Request.ReplacingHotMeal"].Replace("true,false", "true")),
                PupilsHotMeals = Int32.TryParse(form["Request.PupilsHotMeals"], out pupilHotMeal) ? pupilHotMeal : 0,
                Budget = budget,
                Approval = approval,
                SubmittedBy = user,
                SubmissionDateTime = DateTime.Now,
                BudgetNotes = form["Request.BudgetNotes"]
            };
            var dbRequest = _context.CateringRequests.Add(request);
            _context.SaveChanges();
            // create audit entry
            var auditRequest = new AuditRequest()
            {
                User = user,
                Request = dbRequest,
                DateTime = DateTime.Now,
                Action = "Create",
                Description = ""
            };
            _context.AuditRequests.Add(auditRequest);
            _context.SaveChanges();

            // prepare email
            // list dates in email
            string dateListEmail = "<table><thead><tr><th align=\"left\">Event</th><th align=\"left\">Start</th><th align=\"left\">End</th></tr></thead><tbody>";
            var j = 1;
            foreach (var date in dates.OrderBy(d => DateTime.ParseExact(d.Start, "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture).Ticks))
            {
                var requestDate = new RequestDate()
                {
                    Request = dbRequest,
                    EventStartDateTime = DateTime.ParseExact(date.Start, "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture),
                    EventEndDateTime = DateTime.ParseExact(date.End, "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture),
                    Event = j
                };
                j++;
                dateListEmail = dateListEmail + "<tr><td align=\"left\">" + date.Event +
                                "</td><td align=\"left\">" + date.Start + "</td><td align=\"left\">" +
                                date.End + "</td></tr>";
                _context.RequestDates.Add(requestDate);
                _context.SaveChanges();
            }
            dateListEmail += "</tbody></table>";

            // list items in email and calculate total cost
            float totalCost = 0f;
            // check if lunch pupil discount is required
            var discountApplied = false;
            string itemListEmail = "<table><thead><tr><th align=\"left\">Item</th><th align=\"left\">Pupil Numbers</th><th align=\"left\">Pupil Cost</th><th align=\"left\">Staff Numbers</th><th align=\"left\">Staff Cost</th></tr></thead><tbody>";
            foreach (var item in items)
            {
                var dbItem = _context.Items.FirstOrDefault(i => i.Description == item.ItemDesc);
                var requestItem = new RequestItem()
                {
                    Request = dbRequest,
                    Item = dbItem,
                    PupilNumber = item.PupilNo,
                    StaffNumber = item.StaffNo,
                    PupilPrice = dbItem.PupilPrice,
                    StaffPrice = dbItem.StaffPrice
                };
                float discount = 0f;
                if (dbItem.Description == "Packed Lunch" && requestItem.PupilNumber > 0)
                {
                    discount += pupilHotMeal * 1.36f;
                    discountApplied = true;
                }
                totalCost += requestItem.Cost - discount;
                itemListEmail = itemListEmail + "<tr><td align=\"left\">" + dbItem.Description +
                                "</td><td align=\"left\">" + item.PupilNo + "</td><td align=\"left\">" +
                                string.Format("{0:C}", requestItem.PupilPrice) + "</td><td align=\"left\">" +
                                item.StaffNo + "</td><td align=\"left\">" +
                                string.Format("{0:C}", requestItem.StaffPrice) + "</td></tr>";
                _context.RequestItems.Add(requestItem);
                _context.SaveChanges();
            }
            if (discountApplied)
            {
                itemListEmail += "</tbody><tfoot><th>*Includes pupil lunches discount</th></tfoot></table>";
            }
            else
            {
                itemListEmail += "</tbody></table>";
            }

            // list bespoke items in email
            string newitemListEmail = "<table><thead><tr><th align=\"left\">Item</th><th align=\"left\">Pupil Numbers</th><th align=\"left\">Pupil Cost</th><th align=\"left\">Staff Numbers</th><th align=\"left\">Staff Cost</th></tr></thead><tbody>";
            foreach (var item in newitems)
            {
                var requestItem = new RequestNewItem()
                {
                    Request = dbRequest,
                    Description = item.ItemDesc,
                    PupilNumber = item.PupilNo,
                    StaffNumber = item.StaffNo,
                    FurtherAuthorisation = item.Alcohol
                };
                newitemListEmail = newitemListEmail + "<tr><td align=\"left\">" + requestItem.Description +
                                "</td><td align=\"left\">" + item.PupilNo + "</td><td align=\"left\">" +
                                string.Format("{0:C}", 0) + "</td><td align=\"left\">" + item.StaffNo + "</td>" +
                                "<td align=\"left\">" + string.Format("{0:C}", 0) + "</td></tr>";
                _context.RequestNewItems.Add(requestItem);
                _context.SaveChanges();
            }
            newitemListEmail += "</tbody></table>";

            totalCost = totalCost * dates.Count();

            ServiceUser name;
            var role = "";

            var from = new MailAddress("kesforms@kesforms.co.uk", "Catering Request");
            var message = new MailMessage()
            {
                From = from,
                Subject = "Catering Request to Approve",
                IsBodyHtml = true
            };
            
            
            var sodexoRoles = _context.ServiceUsersRolesLinks
                    .Where(r => (r.Role.Role == "Sodexo" || r.Role.Role == "Holroyd Howe") && r.Active == true)
                    .Include(r => r.User);
            var sodexoUsers = _context.ServiceUsers.Where(u => u.ActiveUser == true);
            var query = from u in sodexoUsers
                        join r in sodexoRoles
                        on u.Id equals r.User.Id
                        select u;
            var sodexo = query.ToList();
            foreach (var member in sodexo)
            {
                message.To.Add(new MailAddress(member.Email, member.FullName));
            }
            
            name = new ServiceUser()
            {
                FirstName = "Catering Department",
                Initials = "Catering"
            };
            role += " as Catering Department";
            // replace :81 was for when website was self hosted - not so necessary now
            var baseUrl = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81", "");
            string budgetEmail;
            if (budget.Department == null)
            {
                budgetEmail = request.Budget.Nominal.Description;
                if (request.Budget.Nominal.Id == 3)
                {
                    budgetEmail += " " + request.BudgetNotes;
                }
            }
            else
            {
                budgetEmail = request.Budget.Nominal.Description + " - " + request.Budget.Department.Description;
            }
            var body = "Dear " + name.FirstName + ",<br /><br />" +
                       user.FullName +
                       " has submitted a Catering Request form for your approval" + role + ". Please find the details below and link to the portal where you can choose to authorise the request.<br /><br />" +
                       "<table>" +
                       "<tbody>" +
                       "<tr>" +
                       "<th align=\"left\">Event</th>" +
                       "<td>" + request.Event + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Dates</th>" +
                       "<td>" + dateListEmail + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Location</th>" +
                       "<td>" + request.EventLocation + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Notes</th>" +
                       "<td>" + request.Notes + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Budget</th>" +
                       "<td>" + budgetEmail + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Items</th>" +
                       "<td>" + itemListEmail + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">New Items</th>" +
                       "<td>" + newitemListEmail + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Cost</th>" +
                       "<td>" + string.Format("{0:C}", totalCost) + "</td>" +
                       "</tr>" +
                       "</tbody>" +
                       "</table><br />" +
                       "<a href=\"" + baseUrl + "Catering/Edit/" + dbRequest.Id + "\">View Request in Portal</a><br /><br />" +
                       "Many thanks.<br /><br /><br />" +
                       "Please email twkchan@kes.school if you have any issues.";
            message.Body = body;
            // IONOS SMTP Server can fail and send an error, this will catch the error and throw it after processing
            Exception error = new Exception();
            try
            {
                error = new SendEmailDKIM().Send(message);
            }
            catch (Exception e)
            {
                error = e;
            }
            // add email audit entry and save email
            var auditRequestEmail = new AuditRequest()
            {
                User = user,
                Request = dbRequest,
                DateTime = DateTime.Now,
                Action = "Email",
                Description = "Email sent to " + name.Initials + " for authorisation"
            };
            _context.AuditRequests.Add(auditRequestEmail);
            _context.SaveChanges();
            var emailAudit = new EmailAudit()
            {
                ToEmail = message.To.First().Address,
                ToName = message.To.First().DisplayName,
                FromEmail = from.Address,
                FromName = from.DisplayName,
                Subject = message.Subject,
                Body = message.Body,
                SubmissionDate = DateTime.Now,
                SubmittedBy = user
            };
            var dbEmailAudit = _context.EmailAudits.Add(emailAudit);
            _context.SaveChanges();
            foreach (var address in message.To)
            {
                if (address != message.To.First())
                {
                    var emailCCAudit = new EmailCCAudit()
                    {
                        CCEmail = address.Address,
                        CCName = address.DisplayName,
                        Email = dbEmailAudit
                    };
                    _context.EmailCCAudits.Add(emailCCAudit);
                    _context.SaveChanges();
                }
            }
            foreach (var address in message.CC)
            {
                var emailCCAudit = new EmailCCAudit()
                {
                    CCEmail = address.Address,
                    CCName = address.DisplayName,
                    Email = dbEmailAudit
                };
                _context.EmailCCAudits.Add(emailCCAudit);
                _context.SaveChanges();
            }
            if (error.Message != "Exception of type 'System.Exception' was thrown.")
            {
                throw error;
            }
            return RedirectToAction("CreateNext", "Catering", dbRequest);
        }

        // Prepare page for catering request view, edit or approval
        public ActionResult Edit(int id)
        {
            var request = _context.CateringRequests
                .Include(r => r.Approval)
                .Include(r => r.Budget)
                .Include(r => r.Budget.BudgetHolder)
                .Include(r => r.Budget.Nominal)
                .Include(r => r.Budget.Department)
                .Include(r => r.SubmittedBy)
                .FirstOrDefault(r => r.Id == id);
            if (request != null)
            {
                var username = User.Identity.GetUserName();
                var user = _context.ServiceUsers.Single(u => u.Email == username);
                var roleLinks = _context.ServiceUsersRolesLinks
                    .Include(l => l.Role)
                    .Where(r => r.User.Id == user.Id && r.Active == true);
                var userGroups = _context.ServiceUsersGroupsLinks
                    .Include(g => g.ServiceUserGroup)
                    .Include(g => g.ServiceUser)
                    .Where(g => g.ServiceUser.Id == request.SubmittedBy.Id)
                    .GroupBy(g => g.ServiceUserGroup)
                    .Select(g => g.Key)
                    .ToList();
                var allGroups = _context.ServiceUsersGroupsLinks
                    .Include(g => g.ServiceUserGroup)
                    .Include(g => g.ServiceUser)
                    .ToList();
                var gQuery = from g in allGroups
                             join u in userGroups
                             on g.ServiceUserGroup.Id equals u.Id
                             select g;
                var groupsLink = gQuery.ToList();
                var submitRole = groupsLink.Any(g => g.ServiceUser.Id == user.Id);
                ViewBag.SubmitRole = submitRole;
                var sodexoRoles = _context.ServiceUsersRolesLinks
                    .Where(r => (r.Role.Role == "Sodexo" || r.Role.Role == "Holroyd Howe") && r.Active == true)
                    .Include(r => r.User);
                var sodexoUsers = _context.ServiceUsers.Where(u => u.ActiveUser == true);
                var querySodexo = from u in sodexoUsers
                                  join r in sodexoRoles
                                      on u.Id equals r.User.Id
                                  select u;
                var sodexo = querySodexo.ToList();
                var financeRoles = _context.ServiceUsersRolesLinks
                    .Include(l => l.User)
                    .Where(r => r.Role.Role == "Finance" && r.Active == true)
                    .Include(r => r.User);
                var financeUsers = _context.ServiceUsers.Where(u => u.ActiveUser == true);
                var queryFinance = from u in financeUsers
                                   join r in financeRoles
                                       on u.Id equals r.User.Id
                                   select u;
                var finance = queryFinance.ToList();
                var bursarRoles = _context.ServiceUsersRolesLinks
                    .Where(r => r.Role.Role == "Bursar" && r.Active == true)
                    .Include(r => r.User);
                var bursarUsers = _context.ServiceUsers.Where(u => u.ActiveUser == true);
                var queryBursar = from u in bursarUsers
                                  join r in bursarRoles
                                      on u.Id equals r.User.Id
                                  select u;
                var bursar = queryBursar.ToList();
                var adminRoles = _context.ServiceUsersRolesLinks
                    .Where(r => r.Role.Role == "Admin" && r.Active == true)
                    .Include(r => r.User);
                var adminUsers = _context.ServiceUsers.Where(u => u.ActiveUser == true);
                var queryAdmin = from u in adminUsers
                                 join r in adminRoles
                       on u.Id equals r.User.Id
                                 select u;
                var admin = queryAdmin.ToList();
                if (request.SubmittedBy == user | request.Budget.BudgetHolder == user | bursar.Contains(user) | finance.Contains(user) | sodexo.Contains(user) | admin.Contains(user) | submitRole)
                {
                    var requestItems = _context.RequestItems
                        .Include(i => i.Item)
                        .Include(i => i.Item.ItemType)
                        .Where(i => i.Request.Id == id)
                        .ToList();
                    var requestNewItems = _context.RequestNewItems
                        .Where(i => i.Request.Id == id)
                        .ToList();
                    var requestDates = _context.RequestDates
                        .Where(d => d.Request.Id == id)
                        .ToList();
                    var nominals = new List<SelectListItem>();
                    var departments = new List<SelectListItem>();
                    var budgets = new List<SelectListItem>();
                    if (roleLinks.Any(l => l.Role.Role == "Admin" | l.Role.Role == "Finance" | l.Role.Role == "Bursar" | l.Role.Role == "Sodexo" | l.Role.Role == "Holroyd Howe"))
                    {
                        nominals.AddRange(
                                _context.Budgets
                                .Include(b => b.Nominal)
                                .Include(b => b.Department)
                                .Where(b => b.InUse == true && b.Nominal.InUse == true && (b.Department == null | b.Department.InUse == true))
                                .GroupBy(b => b.Nominal)
                                .Select(b => new SelectListItem { Text = b.Key.Description, Value = b.Key.Id.ToString() })
                                .ToList()
                            );
                        departments.AddRange(
                                _context.Budgets
                                .Include(b => b.Nominal)
                                .Include(b => b.Department)
                                .Where(b => b.InUse == true && b.Nominal.InUse == true && (b.Department.InUse == true))
                                .GroupBy(b => b.Department)
                                .Select(b => new SelectListItem { Text = b.Key.Description, Value = b.Key.Id.ToString() })
                                .ToList()
                            );
                        budgets.AddRange(
                                _context.Budgets
                                .Include(b => b.Nominal)
                                .Include(b => b.Department)
                                .Where(b => b.InUse == true && b.Nominal.InUse == true && (b.Department == null | b.Department.InUse == true))
                                .Select(b => new SelectListItem { Text = b.Department != null ? b.Nominal.Description + " " + b.Department.Description : b.Nominal.Description, Value = b.Id.ToString() })
                                .ToList()
                            );
                    }
                    else
                    {
                        var budgetRestrictions = _context.BudgetRestictions
                            .Include(r => r.Budget)
                            .Include(r => r.Budget.Nominal)
                            .Include(r => r.Budget.Department)
                            .Include(r => r.User)
                            .Where(r => r.User.Id == user.Id)
                            .ToList();
                        var allBudgets = _context.Budgets
                            .Include(b => b.Nominal)
                            .Include(b => b.Department)
                            .Include(b => b.BudgetHolder)
                            .Where(b => b.InUse && b.Nominal.InUse && (b.Department == null | b.Department.InUse))
                            .ToList();
                        nominals.AddRange(
                                allBudgets
                                .Where(b => (b.Restricted && budgetRestrictions.Any(r => r.Budget.Id == b.Id)) | !b.Restricted | b.BudgetHolder.Id == user.Id)
                                .GroupBy(b => b.Nominal)
                                .Select(b => new SelectListItem { Text = b.Key.Description, Value = b.Key.Id.ToString() })
                                .ToList()
                            );
                        departments.AddRange(
                                allBudgets
                                .Where(b => (b.Department != null && (b.Restricted && budgetRestrictions.Any(r => r.Budget.Id == b.Id)) | !b.Restricted | b.BudgetHolder.Id == user.Id))
                                .GroupBy(b => b.Department)
                                .Select(b => new SelectListItem { Text = b.Key.Description, Value = b.Key.Id.ToString() })
                                .ToList()
                            );
                        budgets.AddRange(
                                allBudgets
                                .Where(b => (b.Restricted && budgetRestrictions.Any(r => r.Budget.Id == b.Id)) | !b.Restricted | b.BudgetHolder.Id == user.Id)
                                .Select(b => new SelectListItem { Text = b.Department != null ? b.Nominal.Description + " " + b.Department.Description : b.Nominal.Description, Value = b.Id.ToString() })
                                .ToList()
                            );
                    }
                    var nominalId = "";
                    if (request.Budget.Nominal != null)
                    {
                        nominalId += request.Budget.Nominal.Id.ToString();
                    }
                    var editRequest = new EditRequestViewModel()
                    {
                        Request = request,
                        Nominals = nominals,
                        Departments = departments,
                        Budgets = budgets,
                        Items = new List<SelectListItem>(),
                        BudgetList = _context.Budgets
                            .Include(b => b.Nominal)
                            .Include(b => b.Department)
                            .Where(b => b.InUse == true)
                            .ToList(),
                        ItemList = _context.Items
                            .Include(i => i.ItemType)
                            .Where(i => i.Active)
                            .ToList(),
                        NominalId = nominalId
                    };
                    if (request.Budget.Department != null)
                    {
                        editRequest.DepartmentId = request.Budget.Department.Id.ToString();
                    }
                    var groups = _context.Items.Include(i => i.ItemType).Where(i => i.Active).OrderBy(i => i.ItemType.Id).GroupBy(i => i.ItemType.Description);
                    foreach (var group in groups)
                    {
                        var optionGroup = new SelectListGroup() { Name = group.Key };
                        foreach (var item in group)
                        {
                            editRequest.Items.Add(
                                new SelectListItem() { Text = item.Description, Value = item.Id.ToString(), Group = optionGroup }
                                );
                        }
                    }
                    string role;
                    if (admin.Contains(user))
                    {
                        role = "Admin";
                    }
                    else if (bursar.Contains(user))
                    {
                        role = "Bursar";
                    }
                    else if (finance.Contains(user))
                    {
                        role = "Finance";
                    }
                    else if (sodexo.Contains(user))
                    {
                        //role = "Sodexo";
                        role = "Holroyd Howe";
                    }
                    else if (request.Budget.BudgetHolder == user)
                    {
                        role = "BudgetHolder";
                    }
                    else
                    {
                        role = "User";
                    }
                    editRequest.Role = role;
                    if (requestItems != null)
                    {
                        editRequest.RequestItems = requestItems;
                    }
                    if (requestDates != null)
                    {
                        editRequest.RequestDates = requestDates;
                    }
                    if (requestNewItems != null)
                    {
                        editRequest.RequestNewItems = requestNewItems;
                    }
                    editRequest.Audit = _context.AuditRequests
                        .Include(a => a.Request)
                        .Include(a => a.User)
                        .Where(a => a.Request.Id == request.Id)
                        .ToList();
                    var users = _context.ServiceUsers
                        .Select(u => new SelectListItem { Text = u.FirstName + " " + u.Surname + " (" + u.Initials + ")", Value = u.Id.ToString() })
                        .ToList();
                    editRequest.Users = users;
                    var BHId = request.Approval.Level != "Draft" ? request.Budget.BudgetHolder.Id : 0;
                    var BHIsFinance = financeRoles.Any(f => f.User.Id == BHId);
                    editRequest.BHIsFinance = BHIsFinance;

                    return View(editRequest);
                }
            }
            return RedirectToAction("Index", "Home");
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Edit(FormCollection form)
        {
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var roleLinks = _context.ServiceUsersRolesLinks
                .Include(r => r.User)
                .Include(r => r.Role)
                .Where(r => r.User.Id == user.Id && r.Active == true);
            var userIsSodexo = _context.ServiceUsersRolesLinks
                .Where(r => r.Active == true)
                .Any(r => r.Role.Role == "Sodexo" | r.Role.Role == "Holroyd Howe");
            var requestId = Int32.Parse(form["Request.Id"]);
            var dbRequest = _context.CateringRequests
                .Include(r => r.Approval)
                .Include(r => r.Budget)
                .Include(r => r.Budget.BudgetHolder)
                .Include(r => r.Budget.Nominal)
                .Include(r => r.Budget.Department)
                .Include(r => r.SubmittedBy)
                .FirstOrDefault(r => r.Id == requestId);
            var approval = dbRequest.Approval.Level;
            var nominalId = Int32.Parse(form["NominalId"]);
            var nominal = _context.Nominals.FirstOrDefault(n => n.Id == nominalId);
            var prevBudget = dbRequest.Budget;
            Budget budget;
            if (form["DepartmentId"].Length > 0)
            {
                var departmentId = Int32.Parse(form["DepartmentId"]);
                var department = _context.Departments.FirstOrDefault(d => d.Id == departmentId);
                budget = _context.Budgets
                    .Include(b => b.BudgetHolder)
                    .FirstOrDefault(b => b.Nominal.Id == nominal.Id && b.Department.Id == department.Id);
            }
            else
            {
                budget = _context.Budgets
                    .Include(b => b.BudgetHolder)
                    .FirstOrDefault(b => b.Nominal.Id == nominal.Id);
            }
            var subHosp = _context.ServiceUsersRolesLinks
                .Include(l => l.Role)
                .Include(l => l.User)
                .Any(l => l.Role.Role == "Hospitality" && l.User.Id == dbRequest.SubmittedBy.Id && l.Active == true)
                && nominal.Code == "2WEL1050";
            var budgetCheck = dbRequest.Budget.Id == budget.Id;
            var budgetHolderCheck = dbRequest.Budget.Nominal == null ? false : dbRequest.Budget.BudgetHolder.Id == budget.BudgetHolder.Id;
            var dbStaffCost = dbRequest.StaffCost;
            int pupilHotMeal;
            int pupilsattending;
            int staffattending;
            float staffcost;
            dbRequest.Event = form["Request.Event"];
            dbRequest.PupilsAttending = Int32.TryParse(form["Request.PupilsAttending"], out pupilsattending) ? pupilsattending : 0;
            dbRequest.StaffAttending = Int32.TryParse(form["Request.StaffAttending"], out staffattending) ? staffattending : 0;
            dbRequest.EventLocation = form["Request.EventLocation"];
            dbRequest.LabourRequired = bool.Parse(form["Request.LabourRequired"].Replace("true,false", "true"));
            dbRequest.StaffLabourRequirements = form["Request.StaffLabourRequirements"];
            dbRequest.StaffCost = float.TryParse(form["Request.StaffCost"], out staffcost) ? staffcost : 0f;
            dbRequest.Notes = form["Request.Notes"];
            dbRequest.ReplacingHotMeal = bool.Parse(form["Request.ReplacingHotMeal"].Replace("true,false", "true"));
            dbRequest.PupilsHotMeals = Int32.TryParse(form["Request.PupilsHotMeals"], out pupilHotMeal) ? pupilHotMeal : 0;
            dbRequest.Budget = budget;
            dbRequest.BudgetNotes = form["Request.BudgetNotes"];
            _context.Set<CateringRequest>().AddOrUpdate(dbRequest);
            _context.SaveChanges();
            var dbRequestDates = _context.RequestDates
                .Where(d => d.Request.Id == requestId)
                .ToList();
            var formDatesRaw = JsonConvert.DeserializeObject<List<FormDate>>(form["RequestDates"]);
            var formDates = new List<RequestDate>();
            var k = 1;
            foreach (var date in formDatesRaw.OrderBy(d => DateTime.ParseExact(d.Start, "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture).Ticks))
            {
                var formDate = new RequestDate()
                {
                    Event = k,
                    EventStartDateTime = DateTime.ParseExact(date.Start, "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture),
                    EventEndDateTime = DateTime.ParseExact(date.End, "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture),
                    Request = dbRequest
                };
                k++;
                formDates.Add(formDate);
            }
            var checkRequestDates = new List<RequestDate>();
            if (dbRequestDates.Count() > 0)
            {
                checkRequestDates.AddRange(
                    dbRequestDates.Where(i =>
                        formDates.Any(
                            ii =>
                                ii.Request.Id == i.Request.Id &&
                                ii.Event == i.Event &&
                                ii.EventStartDateTime == i.EventStartDateTime &&
                                ii.EventEndDateTime == i.EventEndDateTime
                            )
                        )
                     .ToList()
                );
            }
            var checkDates = dbRequestDates.Count() == checkRequestDates.Count() && formDates.Count() > 0;
            var dbRequestItems = _context.RequestItems
                .Include(i => i.Request)
                .Include(i => i.Item)
                .Where(i => i.Request.Id == requestId).ToList();
            var dbRequestItemsTotal = dbRequestItems.Sum(i => i.Cost) + dbStaffCost;
            var formRequestDescs = JsonConvert.DeserializeObject<List<FormItem>>(form["RequestItems"]);
            var formStaffPrices = new List<string>();
            if (form["item.StaffPrice"] != null)
            {
                formStaffPrices.AddRange(form["item.StaffPrice"].Split(',').ToList());
            }
            var formPupilPrices = new List<string>();
            if (form["item.PupilPrice"] != null)
            {
                formPupilPrices.AddRange(form["item.PupilPrice"].Split(',').ToList());
            }
            var formStaffNumbers = new List<string>();
            if (form["item.StaffNumber"] != null)
            {
                formStaffNumbers.AddRange(form["item.StaffNumber"].Split(',').ToList());
            }
            var formPupilNumbers = new List<string>();
            if (form["item.PupilNumber"] != null)
            {
                formPupilNumbers.AddRange(form["item.PupilNumber"].Split(',').ToList());
            }
            var formRequestItems = new List<RequestItem>();
            var discountApplied = false;
            float discount = 0f;
            for (var j = 0; j < formRequestDescs.Count(); j++)
            {
                var formRequestDesc = formRequestDescs[j];
                var item = _context.Items
                    .Include(t => t.ItemType)
                    .FirstOrDefault(i => i.Description == formRequestDesc.ItemDesc);
                if (userIsSodexo)
                {
                    if (item.StaffPrice != float.Parse(formStaffPrices[j]) |
                    item.PupilPrice != float.Parse(formPupilPrices[j]))
                    {
                        item.StaffPrice = float.Parse(formStaffPrices[j]);
                        item.PupilPrice = float.Parse(formPupilPrices[j]);
                        _context.Set<Item>().AddOrUpdate(item);
                        _context.SaveChanges();
                    }
                }
                var formRequestItem = new RequestItem()
                {
                    Request = dbRequest,
                    Item = item,
                    StaffNumber = Int32.TryParse(formStaffNumbers[j], out int tp) ? Int32.Parse(formStaffNumbers[j]) : 0,
                    PupilNumber = Int32.TryParse(formPupilNumbers[j], out int tp2) ? Int32.Parse(formPupilNumbers[j]) : 0,
                    StaffPrice = float.Parse(formStaffPrices[j]),
                    PupilPrice = float.Parse(formPupilPrices[j])
                };
                if (item.Description == "Packed Lunch" && formRequestItem.PupilNumber > 0)
                {
                    discount += pupilHotMeal * 1.36f;
                    discountApplied = true;
                }
                formRequestItems.Add(formRequestItem);
            }
            var checkRequestItems = new List<RequestItem>();
            if (dbRequestItems.Count() > 0)
            {
                checkRequestItems.AddRange(
                    dbRequestItems.Where(i =>
                        formRequestItems.Any(
                            ii =>
                                ii.Request.Id == i.Request.Id &&
                                ii.Item.Id == i.Item.Id &&
                                ii.StaffNumber == i.StaffNumber &&
                                ii.PupilNumber == i.PupilNumber
                            )
                        )
                        .ToList()
                    );
            }
            var checkItemsNo = (formRequestItems.Count() == checkRequestItems.Count() && formRequestItems.Count() > 0) | (formRequestItems.Count() == 0 && dbRequestItems.Count() == 0);
            var formRequestItemsTotal = formRequestItems.Sum(i => i.Cost) + dbRequest.StaffCost;
            var checkItemsTotal = dbRequestItemsTotal == formRequestItemsTotal;

            var dbRequestNewItems = _context.RequestNewItems
                .Include(i => i.Request)
                .Where(i => i.Request.Id == requestId).ToList();
            var dbRequestNewItemsTotal = dbRequestNewItems.Sum(i => i.Cost);

            var formRequestNewDescs = JsonConvert.DeserializeObject<List<FormNewItem>>(form["RequestNewItems"]);
            var formNewRequestItems = new List<RequestNewItem>();
            for (var j = 0; j < formRequestNewDescs.Count(); j++)
            {
                var formRequestNewDesc = formRequestNewDescs[j];
                var formRequestItem = new RequestNewItem()
                {
                    Request = dbRequest,
                    Description = formRequestNewDesc.ItemDesc,
                    StaffNumber = formRequestNewDesc.StaffNo,
                    PupilNumber = formRequestNewDesc.PupilNo,
                    StaffPrice = formRequestNewDesc.StaffCost,
                    PupilPrice = formRequestNewDesc.PupilCost,
                    FurtherAuthorisation = formRequestNewDesc.Alcohol
                };
                formNewRequestItems.Add(formRequestItem);
            }
            var checkRequestNewItems = new List<RequestNewItem>();
            if (dbRequestNewItems.Count() > 0)
            {
                checkRequestNewItems.AddRange(
                    dbRequestNewItems.Where(i =>
                        formNewRequestItems.Any(
                            ii =>
                                ii.Request.Id == i.Request.Id &&
                                ii.Description == i.Description &&
                                ii.StaffNumber == i.StaffNumber &&
                                ii.PupilNumber == i.PupilNumber &&
                                ii.StaffPrice == i.StaffPrice &&
                                ii.PupilPrice == i.PupilPrice &&
                                ii.FurtherAuthorisation == i.FurtherAuthorisation
                            )
                        )
                        .ToList()
                    );
            }
            var checkNewItemsNo = (formNewRequestItems.Count() == checkRequestNewItems.Count() && formNewRequestItems.Count() > 0) | (formNewRequestItems.Count() == 0 && dbRequestNewItems.Count() == 0);
            var formRequestNewItemsTotal = formNewRequestItems.Sum(i => i.Cost);
            var checkItemsNewTotal = dbRequestNewItemsTotal == formRequestNewItemsTotal;

            string auditRequestDescription = "";
            if (!budgetCheck)
            {
                auditRequestDescription += budget.Department != null ? "Budget Changed to " + budget.Department.Description : "Budget Changed to " + budget.Nominal.Description;
            }
            if (!checkItemsNo)
            {
                auditRequestDescription += "Items added/removed ";
            }
            if (!checkNewItemsNo)
            {
                auditRequestDescription += "Items added/removed ";
            }
            if (dbRequestItemsTotal != formRequestItemsTotal)
            {
                auditRequestDescription += "Total value changed ";
            }
            if (!checkDates)
            {
                auditRequestDescription += "Dates added/removed ";
            }
            if (auditRequestDescription != "")
            {
                auditRequestDescription = auditRequestDescription.Substring(0, auditRequestDescription.Length - 1);
            }
            var auditRequest = new AuditRequest()
            {
                User = user,
                Request = dbRequest,
                DateTime = DateTime.Now,
                Action = "Edit",
                Description = auditRequestDescription
            };
            _context.AuditRequests.Add(auditRequest);
            _context.SaveChanges();
            var budgetHolder = dbRequest.Budget.BudgetHolder;
            float totalCost = 0f;
            var staffCostEmail = "";
            Exception error = new Exception();
            if (dbRequest.LabourRequired && dbRequest.StaffCost > 0)
            {
                staffCostEmail += "<tr>" +
                       "<th align=\"left\">Staff Required Breakdown Details</th>" +
                       "<td>" + dbRequest.StaffLabourRequirements + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Total Staff Required Cost</th>" +
                       "<td>" + dbRequest.StaffCost + "</td>" +
                       "</tr>";
            }
            string itemListEmail = "<table><thead><tr><th align=\"left\">Item</th><th align=\"left\">Pupil Numbers</th><th align=\"left\">Pupil Cost</th><th align=\"left\">Staff Numbers</th><th align=\"left\">Staff Cost</th></tr></thead><tbody>";
            foreach (var item in formRequestItems)
            {
                totalCost += item.Cost;
                itemListEmail = itemListEmail + "<tr><td align=\"left\">" + item.Item.Description +
                                "</td><td align=\"left\">" + item.PupilNumber + "</td><td align=\"left\">" +
                                string.Format("{0:C}", item.Item.PupilPrice) + "</td><td align=\"left\">" +
                                item.StaffNumber + "</td><td align=\"left\">" +
                                string.Format("{0:C}", item.Item.StaffPrice) + "</td></tr>";
            }
            if (discountApplied)
            {
                totalCost -= discount;
                itemListEmail += "</tbody><tfoot><th>*Includes pupil lunches discount</th></tfoot></table>";
            }
            else
            {
                itemListEmail += "</tbody></table>";
            }
            string newItemListEmail = "<table><thead><tr><th align=\"left\">Item</th><th align=\"left\">Pupil Numbers</th><th align=\"left\">Pupil Cost</th><th align=\"left\">Staff Numbers</th><th align=\"left\">Staff Cost</th></tr></thead><tbody>";
            foreach (var item in formNewRequestItems)
            {
                totalCost += item.Cost;
                newItemListEmail = newItemListEmail + "<tr><td align=\"left\">" + item.Description +
                                "</td><td align=\"left\">" + item.PupilNumber + "</td><td align=\"left\">" +
                                string.Format("{0:C}", item.PupilPrice) + "</td><td align=\"left\">" +
                                item.StaffNumber + "</td><td align=\"left\">" +
                                string.Format("{0:C}", item.StaffPrice) + "</td></tr>";
            }
            newItemListEmail += "</tbody></table>";
            totalCost += dbRequest.StaffCost;
            string dateListEmail = "<table><thead><tr><th align=\"left\">Event</th><th align=\"left\">Start</th><th align=\"left\">End</th></tr></thead><tbody>";
            foreach (var date in formDatesRaw)
            {
                dateListEmail = dateListEmail + "<tr><td align=\"left\">" + date.Event +
                                "</td><td align=\"left\">" + date.Start + "</td><td align=\"left\">" +
                                date.End + "</td></tr>";
            }
            dateListEmail += "</tbody></table>";
            totalCost = totalCost * formDatesRaw.Count();
            if (user.Id != dbRequest.SubmittedBy.Id)
            {
                var to = new MailAddress(dbRequest.SubmittedBy.Email, dbRequest.SubmittedBy.FullName);
                var name = dbRequest.SubmittedBy;
                var from = new MailAddress("kesforms@kesforms.co.uk", "Catering Request");
                var message = new MailMessage(from, to)
                {
                    IsBodyHtml = true
                };
                string body = "";
                var baseUrl = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81", "");
                string budgetEmail;
                if (dbRequest.Budget.Department == null)
                {
                    budgetEmail = dbRequest.Budget.Nominal.Description;
                    if (dbRequest.Budget.Nominal.Id == 3)
                    {
                        budgetEmail += " " + dbRequest.BudgetNotes;
                    }
                }
                else
                {
                    budgetEmail = dbRequest.Budget.Nominal.Description + " - " + dbRequest.Budget.Department.Description;
                }
                string auditRequestEmailDescription = "";
                message.Subject = "Catering Request Amended";
                body = "Dear " + name.FirstName + ",<br /><br />" +
                       user.FullName +
                       " has amended a Catering Request. Please find the details below and link to the portal where you can view the request.<br /><br />" +
                       "<table>" +
                       "<tbody>" +
                       "<tr>" +
                       "<th align=\"left\">Event</th>" +
                       "<td>" + dbRequest.Event + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Dates</th>" +
                       "<td>" + dateListEmail + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Location</th>" +
                       "<td>" + dbRequest.EventLocation + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Notes</th>" +
                       "<td>" + dbRequest.Notes + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Budget</th>" +
                       "<td>" + budgetEmail + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Items</th>" +
                       "<td>" + itemListEmail + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Bespoke Items</th>" +
                       "<td>" + newItemListEmail + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Cost</th>" +
                       "<td>" + string.Format("{0:C}", totalCost) + "</td>" +
                       "</tr>" +
                       "</tbody>" +
                       "</table><br />" +
                       "<a href=\"" + baseUrl + "Catering/Edit/" + dbRequest.Id + "\">View Request in Portal</a><br /><br />" +
                       "Many thanks.<br /><br /><br />" +
                       "Please email twkchan@kes.school if you have any issues.";
                auditRequestEmailDescription += "Email sent to " + name.Initials + " with amendments";
                message.Body = body;
                try
                {
                    error = new SendEmailDKIM().Send(message);
                }
                catch (Exception e)
                {
                    error = e;
                }
                var auditRequestEmail = new AuditRequest()
                {
                    User = user,
                    Request = dbRequest,
                    DateTime = DateTime.Now,
                    Action = "Email",
                    Description = auditRequestEmailDescription
                };
                _context.AuditRequests.Add(auditRequestEmail);
                _context.SaveChanges();
                var emailAudit = new EmailAudit()
                {
                    ToEmail = to.Address,
                    ToName = to.DisplayName,
                    FromEmail = from.Address,
                    FromName = from.DisplayName,
                    Subject = message.Subject,
                    Body = message.Body,
                    SubmissionDate = DateTime.Now,
                    SubmittedBy = user
                };
                var dbEmailAudit = _context.EmailAudits.Add(emailAudit);
                _context.SaveChanges();
                foreach (var address in message.CC)
                {
                    var emailCCAudit = new EmailCCAudit()
                    {
                        CCEmail = address.Address,
                        CCName = address.DisplayName,
                        Email = dbEmailAudit
                    };
                    _context.EmailCCAudits.Add(emailCCAudit);
                    _context.SaveChanges();
                }
            }
            if (checkItemsNo && checkItemsTotal && checkNewItemsNo && checkItemsNewTotal && checkDates && approval != "Draft" && approval != "Not Approved")
            {
                if (approval == "Submitted" && !userIsSodexo)
                {
                    var sodexos = _context.ServiceUsersRolesLinks
                        .Include(r => r.User)
                        .Include(r => r.Role)
                        .Where(r => (r.Role.Role == "Sodexo" || r.Role.Role == "Holroyd Howe") && r.Active == true);
                    var from = new MailAddress("kesforms@kesforms.co.uk", "Catering Request");
                    var message = new MailMessage()
                    {
                        From = from,
                        IsBodyHtml = true
                    };
                    foreach (var s in sodexos)
                    {
                        message.To.Add(new MailAddress(s.User.Email, s.User.Initials));
                    }
                    string body = "";
                    var baseUrl = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81", "");
                    string budgetEmail;
                    if (dbRequest.Budget.Department == null)
                    {
                        budgetEmail = dbRequest.Budget.Nominal.Description;
                        if (dbRequest.Budget.Nominal.Id == 3)
                        {
                            budgetEmail += " " + dbRequest.BudgetNotes;
                        }
                    }
                    else
                    {
                        budgetEmail = dbRequest.Budget.Nominal.Description + " - " + dbRequest.Budget.Department.Description;
                    }
                    string auditRequestEmailDescription = "";
                    message.Subject = "Catering Request Amended";
                    body = "Dear Catering Department,<br /><br />" +
                           user.FullName +
                           " has amended a Catering Request and is still awaiting your approval as Budget Holder. Please find the details below and link to the portal where you can choose to authorise the request.<br /><br />" +
                           "<table>" +
                           "<tbody>" +
                           "<tr>" +
                           "<th align=\"left\">Event</th>" +
                           "<td>" + dbRequest.Event + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Dates</th>" +
                           "<td>" + dateListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Location</th>" +
                           "<td>" + dbRequest.EventLocation + "</td>" +
                           "</tr>" +
                           staffCostEmail +
                           "<tr>" +
                           "<th align=\"left\">Notes</th>" +
                           "<td>" + dbRequest.Notes + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Budget</th>" +
                           "<td>" + budgetEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Items</th>" +
                           "<td>" + itemListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Bespoke Items</th>" +
                           "<td>" + newItemListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Cost</th>" +
                           "<td>" + string.Format("{0:C}", totalCost) + "</td>" +
                           "</tr>" +
                           "</tbody>" +
                           "</table><br />" +
                           "<a href=\"" + baseUrl + "Catering/Edit/" + dbRequest.Id + "\">View Request in Portal</a><br /><br />" +
                           "Many thanks.<br /><br /><br />" +
                           "Please email twkchan@kes.school if you have any issues.";
                    auditRequestEmailDescription += "Email sent to Catering Department with amendments";
                    message.Body = body;
                    try
                    {
                        error = new SendEmailDKIM().Send(message);
                    }
                    catch (Exception e)
                    {
                        error = e;
                    }
                    var auditRequestEmail = new AuditRequest()
                    {
                        User = user,
                        Request = dbRequest,
                        DateTime = DateTime.Now,
                        Action = "Email",
                        Description = auditRequestEmailDescription
                    };
                    _context.AuditRequests.Add(auditRequestEmail);
                    _context.SaveChanges();
                    var emailAudit = new EmailAudit()
                    {
                        ToEmail = message.To.First().Address,
                        ToName = message.To.First().DisplayName,
                        FromEmail = from.Address,
                        FromName = from.DisplayName,
                        Subject = message.Subject,
                        Body = message.Body,
                        SubmissionDate = DateTime.Now,
                        SubmittedBy = user
                    };
                    var dbEmailAudit = _context.EmailAudits.Add(emailAudit);
                    _context.SaveChanges();
                    foreach (var address in message.To)
                    {
                        if (address.Address != message.To.First().Address)
                        {
                            var emailCCAudit = new EmailCCAudit()
                            {
                                CCEmail = address.Address,
                                CCName = address.DisplayName,
                                Email = dbEmailAudit
                            };
                            _context.EmailCCAudits.Add(emailCCAudit);
                            _context.SaveChanges();
                        }
                    }
                    foreach (var address in message.CC)
                    {
                        var emailCCAudit = new EmailCCAudit()
                        {
                            CCEmail = address.Address,
                            CCName = address.DisplayName,
                            Email = dbEmailAudit
                        };
                        _context.EmailCCAudits.Add(emailCCAudit);
                        _context.SaveChanges();
                    }
                }
                if ((userIsSodexo && approval == "Submitted"))
                {
                    if (error.Message != "Exception of type 'System.Exception' was thrown.")
                    {
                        throw error;
                    }
                    return RedirectToAction("Edit", "Catering", dbRequest.Id);
                }
                else if ((approval == "Sodexo Approved" | approval == "Holroyd Howe Approved" | approval == "Budget Holder Approved" | approval == "Finance Approved") && user.Id != dbRequest.Budget.BudgetHolder.Id)
                {
                    var to = new MailAddress(budgetHolder.Email, budgetHolder.FullName);
                    var name = budgetHolder;
                    var from = new MailAddress("kesforms@kesforms.co.uk", "Catering Request");
                    var message = new MailMessage(from, to)
                    {
                        IsBodyHtml = true
                    };
                    string body = "";
                    var baseUrl = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81", "");
                    string budgetEmail;
                    var cc = new List<MailAddress>();
                    if (dbRequest.Budget.Department == null)
                    {
                        budgetEmail = dbRequest.Budget.Nominal.Description;
                        if (dbRequest.Budget.Nominal.Id == 3)
                        {
                            budgetEmail += " " + dbRequest.BudgetNotes;
                        }
                    }
                    else
                    {
                        budgetEmail = dbRequest.Budget.Nominal.Description + " - " + dbRequest.Budget.Department.Description;
                    }
                    string auditRequestEmailDescription = "";
                    if ((approval == "Sodexo Approved" || approval == "Holroyd Howe Approved") && ((prevBudget.Id == dbRequest.Budget.Id) | (prevBudget.Id != dbRequest.Budget.Id && prevBudget.BudgetHolder.Id == dbRequest.Budget.BudgetHolder.Id)))
                    {
                        message.Subject = "Catering Request Amended";
                        body = "Dear " + name.FirstName + ",<br /><br />" +
                               user.FullName +
                               " has amended a Catering Request and is still awaiting your approval as Budget Holder. Please find the details below and link to the portal where you can choose to authorise the request.<br /><br />" +
                               "<table>" +
                               "<tbody>" +
                               "<tr>" +
                               "<th align=\"left\">Event</th>" +
                               "<td>" + dbRequest.Event + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Dates</th>" +
                               "<td>" + dateListEmail + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Location</th>" +
                               "<td>" + dbRequest.EventLocation + "</td>" +
                               "</tr>" +
                               staffCostEmail +
                               "<tr>" +
                               "<th align=\"left\">Notes</th>" +
                               "<td>" + dbRequest.Notes + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Budget</th>" +
                               "<td>" + budgetEmail + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Items</th>" +
                               "<td>" + itemListEmail + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Bespoke Items</th>" +
                               "<td>" + newItemListEmail + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Cost</th>" +
                               "<td>" + string.Format("{0:C}", totalCost) + "</td>" +
                               "</tr>" +
                               "</tbody>" +
                               "</table><br />" +
                               "<a href=\"" + baseUrl + "Catering/Edit/" + dbRequest.Id + "\">View Request in Portal</a><br /><br />" +
                               "Many thanks.<br /><br /><br />" +
                               "Please email twkchan@kes.school if you have any issues.";
                        auditRequestEmailDescription += "Email sent to " + name.Initials + " with amendments";
                    }
                    else if (prevBudget.Id != dbRequest.Budget.Id && prevBudget.BudgetHolder.Id != dbRequest.Budget.BudgetHolder.Id)
                    {
                        dbRequest.Approval = _context.Approvals.FirstOrDefault(a => a.Level == "Sodexo Approved" || a.Level == "Holroyd Howe Approved" );
                        _context.Set<CateringRequest>().AddOrUpdate(dbRequest);
                        _context.SaveChanges();
                        cc.Add(new MailAddress(prevBudget.BudgetHolder.Email, prevBudget.BudgetHolder.Initials));
                        message.Subject = "Catering Request To Approve";
                        body = "Dear " + name.FirstName + ",<br /><br />" +
                               user.FullName +
                               " has amended a Catering Request and your approval as Budget Holder is required. Please find the details below and link to the portal where you can choose to authorise the request.<br /><br />" +
                               "<table>" +
                               "<tbody>" +
                               "<tr>" +
                               "<th align=\"left\">Event</th>" +
                               "<td>" + dbRequest.Event + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Dates</th>" +
                               "<td>" + dateListEmail + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Location</th>" +
                               "<td>" + dbRequest.EventLocation + "</td>" +
                               "</tr>" +
                               staffCostEmail +
                               "<tr>" +
                               "<th align=\"left\">Notes</th>" +
                               "<td>" + dbRequest.Notes + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Budget</th>" +
                               "<td>" + budgetEmail + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Items</th>" +
                               "<td>" + itemListEmail + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Bespoke Items</th>" +
                               "<td>" + newItemListEmail + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Cost</th>" +
                               "<td>" + string.Format("{0:C}", totalCost) + "</td>" +
                               "</tr>" +
                               "</tbody>" +
                               "</table><br />" +
                               "<a href=\"" + baseUrl + "Catering/Edit/" + dbRequest.Id + "\">View Request in Portal</a><br /><br />" +
                               "Many thanks.<br /><br /><br />" +
                               "Please email twkchan@kes.school if you have any issues.";
                        auditRequestEmailDescription += "Email sent to " + name.Initials + " for authorisation";
                    }
                    else
                    {
                        message.Subject = "Catering Request Amended";
                        body = "Dear " + name.FirstName + ",<br /><br />" +
                               user.FullName +
                               " has amended a Catering Request and <b>NO ACTION IS REQUIRED</b>. Please find the details below and link to the portal where you can view the request.<br /><br />" +
                               "<table>" +
                               "<tbody>" +
                               "<tr>" +
                               "<th align=\"left\">Event</th>" +
                               "<td>" + dbRequest.Event + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Dates</th>" +
                               "<td>" + dateListEmail + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Location</th>" +
                               "<td>" + dbRequest.EventLocation + "</td>" +
                               "</tr>" +
                               staffCostEmail +
                               "<tr>" +
                               "<th align=\"left\">Notes</th>" +
                               "<td>" + dbRequest.Notes + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Budget</th>" +
                               "<td>" + budgetEmail + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Items</th>" +
                               "<td>" + itemListEmail + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Bespoke Items</th>" +
                               "<td>" + newItemListEmail + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Cost</th>" +
                               "<td>" + string.Format("{0:C}", totalCost) + "</td>" +
                               "</tr>" +
                               "</tbody>" +
                               "</table><br />" +
                               "<a href=\"" + baseUrl + "Catering/Edit/" + dbRequest.Id + "\">View Request in Portal</a><br /><br />" +
                               "Many thanks.<br /><br /><br />" +
                               "Please email twkchan@kes.school if you have any issues.";
                        auditRequestEmailDescription += "Email sent to " + name.Initials + " with amendments";
                    }
                    message.Body = body;
                    if (cc.Count() > 0)
                    {
                        foreach (var address in cc)
                        {
                            message.CC.Add(address);
                        }
                    }
                    if (dbRequest.SubmittedBy.Id != dbRequest.Budget.BudgetHolder.Id)
                    {
                        try
                        {
                            error = new SendEmailDKIM().Send(message);
                        }
                        catch (Exception e)
                        {
                            error = e;
                        }
                        var auditRequestEmail = new AuditRequest()
                        {
                            User = user,
                            Request = dbRequest,
                            DateTime = DateTime.Now,
                            Action = "Email",
                            Description = auditRequestEmailDescription
                        };
                        _context.AuditRequests.Add(auditRequestEmail);
                        _context.SaveChanges();
                        var emailAudit = new EmailAudit()
                        {
                            ToEmail = to.Address,
                            ToName = to.DisplayName,
                            FromEmail = from.Address,
                            FromName = from.DisplayName,
                            Subject = message.Subject,
                            Body = message.Body,
                            SubmissionDate = DateTime.Now,
                            SubmittedBy = user
                        };
                        var dbEmailAudit = _context.EmailAudits.Add(emailAudit);
                        _context.SaveChanges();
                        foreach (var address in message.CC)
                        {
                            var emailCCAudit = new EmailCCAudit()
                            {
                                CCEmail = address.Address,
                                CCName = address.DisplayName,
                                Email = dbEmailAudit
                            };
                            _context.EmailCCAudits.Add(emailCCAudit);
                            _context.SaveChanges();
                        }
                    }
                }
                else if ((approval == "Budget Holder Approved" | approval == "Finance Approved") && !userIsSodexo)
                {
                    var name = new ServiceUser()
                    {
                        FirstName = "Catering Department",
                        Initials = "Catering"
                    };
                    var from = new MailAddress("kesforms@kesforms.co.uk", "Catering Request");
                    var message = new MailMessage()
                    {
                        From = from,
                        IsBodyHtml = true
                    };
                    var sodexoUsers = _context.ServiceUsersRolesLinks
                        .Include(l => l.Role)
                        .Include(l => l.User)
                        .Where(l => (l.Role.Role == "Sodexo" || l.Role.Role == "Holroyd Howe") && l.Active)
                        .ToList();
                    foreach (var sodexoUser in sodexoUsers)
                    {
                        message.To.Add(new MailAddress(sodexoUser.User.Email, sodexoUser.User.Initials));
                    }
                    string body = "";
                    var baseUrl = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81", "");
                    string budgetEmail;
                    if (dbRequest.Budget.Department == null)
                    {
                        budgetEmail = dbRequest.Budget.Nominal.Description;
                        if (dbRequest.Budget.Nominal.Id == 3)
                        {
                            budgetEmail += " " + dbRequest.BudgetNotes;
                        }
                    }
                    else
                    {
                        budgetEmail = dbRequest.Budget.Nominal.Description + " - " + dbRequest.Budget.Department.Description;
                    }
                    string auditRequestEmailDescription = "";
                    if (approval == "Submitted")
                    {
                        message.Subject = "Catering Request Amended";
                        body = "Dear " + name.FirstName + ",<br /><br />" +
                               user.FullName +
                               " has amended a Catering Request and is still awaiting your approval as Catering Department. Please find the details below and link to the portal where you can choose to authorise the request.<br /><br />" +
                               "<table>" +
                               "<tbody>" +
                               "<tr>" +
                               "<th align=\"left\">Event</th>" +
                               "<td>" + dbRequest.Event + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Dates</th>" +
                               "<td>" + dateListEmail + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Location</th>" +
                               "<td>" + dbRequest.EventLocation + "</td>" +
                               "</tr>" +
                               staffCostEmail +
                               "<tr>" +
                               "<th align=\"left\">Notes</th>" +
                               "<td>" + dbRequest.Notes + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Budget</th>" +
                               "<td>" + budgetEmail + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Items</th>" +
                               "<td>" + itemListEmail + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Bespoke Items</th>" +
                               "<td>" + newItemListEmail + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Cost</th>" +
                               "<td>" + string.Format("{0:C}", totalCost) + "</td>" +
                               "</tr>" +
                               "</tbody>" +
                               "</table><br />" +
                               "<a href=\"" + baseUrl + "Catering/Edit/" + dbRequest.Id + "\">View Request in Portal</a><br /><br />" +
                               "Many thanks.<br /><br /><br />" +
                               "Please email twkchan@kes.school if you have any issues.";
                        auditRequestEmailDescription += "Email sent to " + name.Initials + " with amendments";
                    }
                    else
                    {
                        message.Subject = "Catering Request Amended";
                        body = "Dear " + name.FirstName + ",<br /><br />" +
                               user.FullName +
                               " has amended a Catering Request and <b>NO ACTION IS REQUIRED</b>. Please find the details below and link to the portal where you can view the request.<br /><br />" +
                               "<table>" +
                               "<tbody>" +
                               "<tr>" +
                               "<th align=\"left\">Event</th>" +
                               "<td>" + dbRequest.Event + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Dates</th>" +
                               "<td>" + dateListEmail + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Location</th>" +
                               "<td>" + dbRequest.EventLocation + "</td>" +
                               "</tr>" +
                               staffCostEmail +
                               "<tr>" +
                               "<th align=\"left\">Notes</th>" +
                               "<td>" + dbRequest.Notes + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Budget</th>" +
                               "<td>" + budgetEmail + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Items</th>" +
                               "<td>" + itemListEmail + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Bespoke Items</th>" +
                               "<td>" + newItemListEmail + "</td>" +
                               "</tr>" +
                               "<tr>" +
                               "<th align=\"left\">Cost</th>" +
                               "<td>" + string.Format("{0:C}", totalCost) + "</td>" +
                               "</tr>" +
                               "</tbody>" +
                               "</table><br />" +
                               "<a href=\"" + baseUrl + "Catering/Edit/" + dbRequest.Id + "\">View Request in Portal</a><br /><br />" +
                               "Many thanks.<br /><br /><br />" +
                               "Please email twkchan@kes.school if you have any issues.";
                        auditRequestEmailDescription += "Email sent to " + name.Initials + " with amendments";
                    }
                    message.Body = body;
                    try
                    {
                        error = new SendEmailDKIM().Send(message);
                    }
                    catch (Exception e)
                    {
                        error = e;
                    }
                    var auditRequestEmail = new AuditRequest()
                    {
                        User = user,
                        Request = dbRequest,
                        DateTime = DateTime.Now,
                        Action = "Email",
                        Description = auditRequestEmailDescription
                    };
                    _context.AuditRequests.Add(auditRequestEmail);
                    _context.SaveChanges();
                    var emailAudit = new EmailAudit()
                    {
                        ToEmail = message.To.First().Address,
                        ToName = message.To.First().DisplayName,
                        FromEmail = from.Address,
                        FromName = from.DisplayName,
                        Subject = message.Subject,
                        Body = message.Body,
                        SubmissionDate = DateTime.Now,
                        SubmittedBy = user
                    };
                    var dbEmailAudit = _context.EmailAudits.Add(emailAudit);
                    _context.SaveChanges();
                    foreach (var address in message.To)
                    {
                        if (address != message.To.First())
                        {
                            var emailCCAudit = new EmailCCAudit()
                            {
                                CCEmail = address.Address,
                                CCName = address.DisplayName,
                                Email = dbEmailAudit
                            };
                            _context.EmailCCAudits.Add(emailCCAudit);
                            _context.SaveChanges();
                        }
                    }
                    foreach (var address in message.CC)
                    {
                        var emailCCAudit = new EmailCCAudit()
                        {
                            CCEmail = address.Address,
                            CCName = address.DisplayName,
                            Email = dbEmailAudit
                        };
                        _context.EmailCCAudits.Add(emailCCAudit);
                        _context.SaveChanges();
                    }
                }
                if (error.Message != "Exception of type 'System.Exception' was thrown.")
                {
                    throw error;
                }
                if ((approval == "Submitted" && userIsSodexo)
                    | ((approval == "Sodexo Approved"|| approval == "Holroyd Howe Approved") && user.Id == dbRequest.Budget.BudgetHolder.Id)
                    | (approval == "Budget Holder Approved" && _context.ServiceUsersRolesLinks.Include(l => l.User).Include(l => l.Role).Any(l => l.Role.Role == "Finance" && l.Active && l.User.Id == user.Id))
                    | (approval == "Finance Approved" && _context.ServiceUsersRolesLinks.Include(l => l.User).Include(l => l.Role).Any(l => l.Role.Role == "Bursar" && l.Active && l.User.Id == user.Id))
                    )
                {
                    return RedirectToAction("Edit", "Catering", dbRequest.Id);
                }
                else
                {
                    return RedirectToAction("Index", "Home");
                }
            }
            else
            {
                if (!checkDates | approval == "Draft")
                {
                    foreach (var dbRequestDate in dbRequestDates)
                    {
                        _context.RequestDates.Remove(dbRequestDate);
                        _context.SaveChanges();
                    }
                    foreach (var formDate in formDates)
                    {
                        _context.RequestDates.Add(formDate);
                        _context.SaveChanges();
                    }
                }
                if ((!checkItemsNo | !checkItemsTotal) | approval == "Draft")
                {
                    foreach (var dbRequestItem in dbRequestItems)
                    {
                        _context.RequestItems.Remove(dbRequestItem);
                        _context.SaveChanges();
                    }
                    foreach (var formRequestItem in formRequestItems)
                    {
                        _context.RequestItems.Add(formRequestItem);
                        _context.SaveChanges();
                    }
                }
                if ((!checkNewItemsNo | !checkItemsNewTotal) | approval == "Draft")
                {
                    foreach (var dbRequestNewItem in dbRequestNewItems)
                    {
                        _context.RequestNewItems.Remove(dbRequestNewItem);
                        _context.SaveChanges();
                    }
                    foreach (var formRequestNewItem in formNewRequestItems)
                    {
                        _context.RequestNewItems.Add(formRequestNewItem);
                        _context.SaveChanges();
                    }
                }
                if (userIsSodexo && approval == "Submitted")
                {
                    return RedirectToAction("Edit", "Catering", dbRequest.Id);
                }
                else if (userIsSodexo && (approval == "Sodexo Approved" || approval == "Holroyd Howe Approved"))
                {
                    var to = new MailAddress(budgetHolder.Email, budgetHolder.FullName);
                    var name = budgetHolder;
                    var from = new MailAddress("kesforms@kesforms.co.uk", "Catering Request");
                    var message = new MailMessage(from, to)
                    {
                        IsBodyHtml = true
                    };
                    message.Subject = "Catering Request To Approve";
                    string body = "";
                    var baseUrl = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81", "");
                    string budgetEmail;
                    if (dbRequest.Budget.Department == null)
                    {
                        budgetEmail = dbRequest.Budget.Nominal.Description;
                        if (dbRequest.Budget.Nominal.Id == 3)
                        {
                            budgetEmail += " " + dbRequest.BudgetNotes;
                        }
                    }
                    else
                    {
                        budgetEmail = dbRequest.Budget.Nominal.Description + " - " + dbRequest.Budget.Department.Description;
                    }
                    string auditRequestEmailDescription = "";
                    body = "Dear " + name.FirstName + ",<br /><br />" +
                           user.FullName +
                           " has amended a Catering Request and your approval as Budget Holder is required. Please find the details below and link to the portal where you can choose to authorise the request.<br /><br />" +
                           "<table>" +
                           "<tbody>" +
                           "<tr>" +
                           "<th align=\"left\">Event</th>" +
                           "<td>" + dbRequest.Event + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Dates</th>" +
                           "<td>" + dateListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Location</th>" +
                           "<td>" + dbRequest.EventLocation + "</td>" +
                           "</tr>" +
                           staffCostEmail +
                           "<tr>" +
                           "<th align=\"left\">Notes</th>" +
                           "<td>" + dbRequest.Notes + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Budget</th>" +
                           "<td>" + budgetEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Items</th>" +
                           "<td>" + itemListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Bespoke Items</th>" +
                           "<td>" + newItemListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Cost</th>" +
                           "<td>" + string.Format("{0:C}", totalCost) + "</td>" +
                           "</tr>" +
                           "</tbody>" +
                           "</table><br />" +
                           "<a href=\"" + baseUrl + "Catering/Edit/" + dbRequest.Id + "\">View Request in Portal</a><br /><br />" +
                           "Many thanks.<br /><br /><br />" +
                           "Please email twkchan@kes.school if you have any issues.";
                    auditRequestEmailDescription += "Email sent to " + name.Initials + " with amendments and authorisation";
                    message.Body = body;
                    try
                    {
                        error = new SendEmailDKIM().Send(message);
                    }
                    catch (Exception e)
                    {
                        error = e;
                    }
                    var auditRequestEmail = new AuditRequest()
                    {
                        User = user,
                        Request = dbRequest,
                        DateTime = DateTime.Now,
                        Action = "Email",
                        Description = auditRequestEmailDescription
                    };
                    _context.AuditRequests.Add(auditRequestEmail);
                    _context.SaveChanges();
                    var emailAudit = new EmailAudit()
                    {
                        ToEmail = message.To.First().Address,
                        ToName = message.To.First().DisplayName,
                        FromEmail = from.Address,
                        FromName = from.DisplayName,
                        Subject = message.Subject,
                        Body = message.Body,
                        SubmissionDate = DateTime.Now,
                        SubmittedBy = user
                    };
                    var dbEmailAudit = _context.EmailAudits.Add(emailAudit);
                    _context.SaveChanges();
                    foreach (var address in message.To)
                    {
                        if (address != message.To.First())
                        {
                            var emailCCAudit = new EmailCCAudit()
                            {
                                CCEmail = address.Address,
                                CCName = address.DisplayName,
                                Email = dbEmailAudit
                            };
                            _context.EmailCCAudits.Add(emailCCAudit);
                            _context.SaveChanges();
                        }
                    }
                    foreach (var address in message.CC)
                    {
                        var emailCCAudit = new EmailCCAudit()
                        {
                            CCEmail = address.Address,
                            CCName = address.DisplayName,
                            Email = dbEmailAudit
                        };
                        _context.EmailCCAudits.Add(emailCCAudit);
                        _context.SaveChanges();
                    }
                }
                else
                {
                    dbRequest.Approval = _context.Approvals.FirstOrDefault(a => a.Level == "Submitted");
                    _context.Set<CateringRequest>().AddOrUpdate(dbRequest);
                    _context.SaveChanges();
                    var name = new ServiceUser()
                    {
                        FirstName = "Catering Department",
                        Initials = "Catering"
                    };
                    var from = new MailAddress("kesforms@kesforms.co.uk", "Catering Request");
                    var message = new MailMessage()
                    {
                        From = from,
                        IsBodyHtml = true
                    };
                    var sodexoUsers = _context.ServiceUsersRolesLinks
                            .Include(l => l.Role)
                            .Include(l => l.User)
                            .Where(l => (l.Role.Role == "Sodexo"|| l.Role.Role == "Holroyd Howe") && l.Active)
                            .ToList();
                    foreach (var sodexoUser in sodexoUsers)
                    {
                        message.To.Add(new MailAddress(sodexoUser.User.Email, sodexoUser.User.Initials));
                    }
                    string body = "";
                    var baseUrl = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81", "");
                    string budgetEmail;
                    if (dbRequest.Budget.Department == null)
                    {
                        budgetEmail = dbRequest.Budget.Nominal.Description;
                        if (dbRequest.Budget.Nominal.Id == 3)
                        {
                            budgetEmail += " " + dbRequest.BudgetNotes;
                        }
                    }
                    else
                    {
                        budgetEmail = dbRequest.Budget.Nominal.Description + " - " + dbRequest.Budget.Department.Description;
                    }
                    string auditRequestEmailDescription = "";
                    if (approval == "Draft")
                    {
                        message.Subject = "Catering Request to Approve";
                    }
                    else
                    {
                        message.Subject = "Catering Request Amended";
                    }
                    body = "Dear " + name.FirstName + ",<br /><br />" +
                           user.FullName +
                           " has amended a Catering Request and is still awaiting your approval as Budget Holder. Please find the details below and link to the portal where you can choose to authorise the request.<br /><br />" +
                           "<table>" +
                           "<tbody>" +
                           "<tr>" +
                           "<th align=\"left\">Event</th>" +
                           "<td>" + dbRequest.Event + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Dates</th>" +
                           "<td>" + dateListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Location</th>" +
                           "<td>" + dbRequest.EventLocation + "</td>" +
                           "</tr>" +
                           staffCostEmail +
                           "<tr>" +
                           "<th align=\"left\">Notes</th>" +
                           "<td>" + dbRequest.Notes + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Budget</th>" +
                           "<td>" + budgetEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Items</th>" +
                           "<td>" + itemListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Cost</th>" +
                           "<td>" + string.Format("{0:C}", totalCost) + "</td>" +
                           "</tr>" +
                           "</tbody>" +
                           "</table><br />" +
                           "<a href=\"" + baseUrl + "Catering/Edit/" + dbRequest.Id + "\">View Request in Portal</a><br /><br />" +
                           "Many thanks.<br /><br /><br />" +
                           "Please email twkchan@kes.school if you have any issues.";
                    auditRequestEmailDescription += "Email sent to " + name.Initials + " with amendments";
                    message.Body = body;
                    try
                    {
                        error = new SendEmailDKIM().Send(message);
                    }
                    catch (Exception e)
                    {
                        error = e;
                    }
                    var auditRequestEmail = new AuditRequest()
                    {
                        User = user,
                        Request = dbRequest,
                        DateTime = DateTime.Now,
                        Action = "Email",
                        Description = auditRequestEmailDescription
                    };
                    _context.AuditRequests.Add(auditRequestEmail);
                    _context.SaveChanges();
                    var emailAudit = new EmailAudit()
                    {
                        ToEmail = message.To.First().Address,
                        ToName = message.To.First().DisplayName,
                        FromEmail = from.Address,
                        FromName = from.DisplayName,
                        Subject = message.Subject,
                        Body = message.Body,
                        SubmissionDate = DateTime.Now,
                        SubmittedBy = user
                    };
                    var dbEmailAudit = _context.EmailAudits.Add(emailAudit);
                    _context.SaveChanges();
                    foreach (var address in message.To)
                    {
                        if (address != message.To.First())
                        {
                            var emailCCAudit = new EmailCCAudit()
                            {
                                CCEmail = address.Address,
                                CCName = address.DisplayName,
                                Email = dbEmailAudit
                            };
                            _context.EmailCCAudits.Add(emailCCAudit);
                            _context.SaveChanges();
                        }
                    }
                    foreach (var address in message.CC)
                    {
                        var emailCCAudit = new EmailCCAudit()
                        {
                            CCEmail = address.Address,
                            CCName = address.DisplayName,
                            Email = dbEmailAudit
                        };
                        _context.EmailCCAudits.Add(emailCCAudit);
                        _context.SaveChanges();
                    }
                }
                if ((approval == "Sodexo Approved" | approval == "Holroyd Howe Approved" | approval == "Budget Holder Approved" | approval == "Finance Approved") && user.Id != dbRequest.Budget.BudgetHolder.Id && !(userIsSodexo && (approval == "Sodexo Approved" | approval == "Holroyd Howe Approved")))
                {
                    var to = new MailAddress(budgetHolder.Email, budgetHolder.FullName);
                    var name = budgetHolder;
                    var from = new MailAddress("kesforms@kesforms.co.uk", "Catering Request");
                    var message = new MailMessage(from, to)
                    {
                        IsBodyHtml = true
                    };
                    string body = "";
                    var baseUrl = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81", "");
                    string budgetEmail;
                    if (dbRequest.Budget.Department == null)
                    {
                        budgetEmail = dbRequest.Budget.Nominal.Description;
                        if (dbRequest.Budget.Nominal.Id == 3)
                        {
                            budgetEmail += " " + dbRequest.BudgetNotes;
                        }
                    }
                    else
                    {
                        budgetEmail = dbRequest.Budget.Nominal.Description + " - " + dbRequest.Budget.Department.Description;
                    }
                    string auditRequestEmailDescription = "";
                    message.Subject = "Catering Request Amended";
                    body = "Dear " + name.FirstName + ",<br /><br />" +
                           user.FullName +
                           " has amended a Catering Request and the authorisation process has restarted with Holroyd Howe. Please find the request details below.<br /><br />" +
                           "<table>" +
                           "<tbody>" +
                           "<tr>" +
                           "<th align=\"left\">Event</th>" +
                           "<td>" + dbRequest.Event + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Dates</th>" +
                           "<td>" + dateListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Location</th>" +
                           "<td>" + dbRequest.EventLocation + "</td>" +
                           "</tr>" +
                           "</tbody>" +
                           "</table>" +
                           "<br /><br />" +
                           "Many thanks.<br /><br /><br />" +
                           "Please email twkchan@kes.school if you have any issues.";
                    auditRequestEmailDescription += "Email sent to " + name.Initials + " with amendments";
                    message.Body = body;
                    if (dbRequest.SubmittedBy.Id != dbRequest.Budget.BudgetHolder.Id)
                    {
                        try
                        {
                            error = new SendEmailDKIM().Send(message);
                        }
                        catch (Exception e)
                        {
                            error = e;
                        }
                        var auditRequestEmail = new AuditRequest()
                        {
                            User = user,
                            Request = dbRequest,
                            DateTime = DateTime.Now,
                            Action = "Email",
                            Description = auditRequestEmailDescription
                        };
                        _context.AuditRequests.Add(auditRequestEmail);
                        _context.SaveChanges();
                        var emailAudit = new EmailAudit()
                        {
                            ToEmail = to.Address,
                            ToName = to.DisplayName,
                            FromEmail = from.Address,
                            FromName = from.DisplayName,
                            Subject = message.Subject,
                            Body = message.Body,
                            SubmissionDate = DateTime.Now,
                            SubmittedBy = user
                        };
                        var dbEmailAudit = _context.EmailAudits.Add(emailAudit);
                        _context.SaveChanges();
                        foreach (var address in message.CC)
                        {
                            var emailCCAudit = new EmailCCAudit()
                            {
                                CCEmail = address.Address,
                                CCName = address.DisplayName,
                                Email = dbEmailAudit
                            };
                            _context.EmailCCAudits.Add(emailCCAudit);
                            _context.SaveChanges();
                        }
                    }
                }
                if ((approval == "Budget Holder Approved" | approval == "Finance Approved") && user.Id != dbRequest.Budget.BudgetHolder.Id)
                {
                    var name = budgetHolder;
                    var from = new MailAddress("kesforms@kesforms.co.uk", "Catering Request");
                    var message = new MailMessage()
                    {
                        From = from,
                        IsBodyHtml = true
                    };
                    var financeUsers = _context.ServiceUsersRolesLinks
                        .Include(l => l.Role)
                        .Include(l => l.User)
                        .Where(l => l.Active && l.Role.Role == "Finance")
                        .ToList();
                    foreach (var financeUser in financeUsers)
                    {
                        message.To.Add(new MailAddress(financeUser.User.Email, financeUser.User.Initials));
                    }
                    string body = "";
                    var baseUrl = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81", "");
                    string budgetEmail;
                    if (dbRequest.Budget.Department == null)
                    {
                        budgetEmail = dbRequest.Budget.Nominal.Description;
                        if (dbRequest.Budget.Nominal.Id == 3)
                        {
                            budgetEmail += " " + dbRequest.BudgetNotes;
                        }
                    }
                    else
                    {
                        budgetEmail = dbRequest.Budget.Nominal.Description + " - " + dbRequest.Budget.Department.Description;
                    }
                    string auditRequestEmailDescription = "";
                    message.Subject = "Catering Request Amended";
                    body = "Dear Finance,<br /><br />" +
                           user.FullName +
                           " has amended a Catering Request and the authorisation process has restarted with Holroyd Howe. Please find the request details below.<br /><br />" +
                           "<table>" +
                           "<tbody>" +
                           "<tr>" +
                           "<th align=\"left\">Event</th>" +
                           "<td>" + dbRequest.Event + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Dates</th>" +
                           "<td>" + dateListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Location</th>" +
                           "<td>" + dbRequest.EventLocation + "</td>" +
                           "</tr>" +
                           "</tbody>" +
                           "</table>" +
                           "<br /><br />" +
                           "Many thanks.<br /><br /><br />" +
                           "Please email twkchan@kes.school if you have any issues.";
                    auditRequestEmailDescription += "Email sent to " + name.Initials + " with amendments";
                    message.Body = body;
                    try
                    {
                        error = new SendEmailDKIM().Send(message);
                    }
                    catch (Exception e)
                    {
                        error = e;
                    }
                    var auditRequestEmail = new AuditRequest()
                    {
                        User = user,
                        Request = dbRequest,
                        DateTime = DateTime.Now,
                        Action = "Email",
                        Description = auditRequestEmailDescription
                    };
                    _context.AuditRequests.Add(auditRequestEmail);
                    _context.SaveChanges();
                    var emailAudit = new EmailAudit()
                    {
                        ToEmail = message.To.First().Address,
                        ToName = message.To.First().DisplayName,
                        FromEmail = from.Address,
                        FromName = from.DisplayName,
                        Subject = message.Subject,
                        Body = message.Body,
                        SubmissionDate = DateTime.Now,
                        SubmittedBy = user
                    };
                    var dbEmailAudit = _context.EmailAudits.Add(emailAudit);
                    _context.SaveChanges();
                    foreach (var address in message.To)
                    {
                        if (address != message.To.First())
                        {
                            var emailCCAudit = new EmailCCAudit()
                            {
                                CCEmail = address.Address,
                                CCName = address.DisplayName,
                                Email = dbEmailAudit
                            };
                            _context.EmailCCAudits.Add(emailCCAudit);
                            _context.SaveChanges();
                        }
                    }
                    foreach (var address in message.CC)
                    {
                        var emailCCAudit = new EmailCCAudit()
                        {
                            CCEmail = address.Address,
                            CCName = address.DisplayName,
                            Email = dbEmailAudit
                        };
                        _context.EmailCCAudits.Add(emailCCAudit);
                        _context.SaveChanges();
                    }
                }
                if (approval == "Finance Approved" && user.Id != dbRequest.Budget.BudgetHolder.Id)
                {
                    var bursar = _context.ServiceUsersRolesLinks
                        .Include(l => l.Role)
                        .Include(l => l.User)
                        .FirstOrDefault(l => l.Active && l.Role.Role == "Bursar");
                    var to = new MailAddress(bursar.User.Email, bursar.User.FullName);
                    var name = bursar.User;
                    var from = new MailAddress("kesforms@kesforms.co.uk", "Catering Request");
                    var message = new MailMessage(from, to)
                    {
                        IsBodyHtml = true
                    };
                    string body = "";
                    var baseUrl = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81", "");
                    string budgetEmail;
                    if (dbRequest.Budget.Department == null)
                    {
                        budgetEmail = dbRequest.Budget.Nominal.Description;
                        if (dbRequest.Budget.Nominal.Id == 3)
                        {
                            budgetEmail += " " + dbRequest.BudgetNotes;
                        }
                    }
                    else
                    {
                        budgetEmail = dbRequest.Budget.Nominal.Description + " - " + dbRequest.Budget.Department.Description;
                    }
                    string auditRequestEmailDescription = "";
                    message.Subject = "Catering Request Amended";
                    body = "Dear " + name.FirstName + ",<br /><br />" +
                           user.FullName +
                           " has amended a Catering Request and the authorisation process has restarted with Holroyd Howe. Please find the request details below.<br /><br />" +
                           "<table>" +
                           "<tbody>" +
                           "<tr>" +
                           "<th align=\"left\">Event</th>" +
                           "<td>" + dbRequest.Event + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Dates</th>" +
                           "<td>" + dateListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Location</th>" +
                           "<td>" + dbRequest.EventLocation + "</td>" +
                           "</tr>" +
                           "</tbody>" +
                           "</table>" +
                           "<br /><br />" +
                           "Many thanks.<br /><br /><br />" +
                           "Please email twkchan@kes.school if you have any issues.";
                    auditRequestEmailDescription += "Email sent to " + name.Initials + " with amendments";
                    message.Body = body;
                    try
                    {
                        error = new SendEmailDKIM().Send(message);
                    }
                    catch (Exception e)
                    {
                        error = e;
                    }
                    var auditRequestEmail = new AuditRequest()
                    {
                        User = user,
                        Request = dbRequest,
                        DateTime = DateTime.Now,
                        Action = "Email",
                        Description = auditRequestEmailDescription
                    };
                    _context.AuditRequests.Add(auditRequestEmail);
                    _context.SaveChanges();
                    var emailAudit = new EmailAudit()
                    {
                        ToEmail = to.Address,
                        ToName = to.DisplayName,
                        FromEmail = from.Address,
                        FromName = from.DisplayName,
                        Subject = message.Subject,
                        Body = message.Body,
                        SubmissionDate = DateTime.Now,
                        SubmittedBy = user
                    };
                    var dbEmailAudit = _context.EmailAudits.Add(emailAudit);
                    _context.SaveChanges();
                    foreach (var address in message.CC)
                    {
                        var emailCCAudit = new EmailCCAudit()
                        {
                            CCEmail = address.Address,
                            CCName = address.DisplayName,
                            Email = dbEmailAudit
                        };
                        _context.EmailCCAudits.Add(emailCCAudit);
                        _context.SaveChanges();
                    }
                }
                if (error.Message != "Exception of type 'System.Exception' was thrown.")
                {
                    throw error;
                }
                return RedirectToAction("Index", "Home");
            }
        }

        [UserRolesAuthorisation("Admin", "Finance", "Sodexo", "Holroyd Howe")]
        public ActionResult Audit(int id)
        {
            var request = _context.CateringRequests
                .Include(r => r.Approval)
                .Include(r => r.Budget)
                .Include(r => r.Budget.BudgetHolder)
                .Include(r => r.Budget.Nominal)
                .Include(r => r.Budget.Department)
                .Include(r => r.SubmittedBy)
                .FirstOrDefault(r => r.Id == id);
            var requestItems = _context.RequestItems
                .Include(i => i.Item)
                .Include(i => i.Item.ItemType)
                .Include(i => i.Request)
                .Where(i => i.Request.Id == id)
                .ToList();
            var requestNewItems = _context.RequestNewItems
                .Include(i => i.Request)
                .Where(i => i.Request.Id == id)
                .ToList();
            var requestDates = _context.RequestDates
                .Where(d => d.Request.Id == id)
                .ToList();
            var requestAudits = _context.AuditRequests
                .Include(a => a.Request)
                .Include(a => a.User)
                .Where(a => a.Request.Id == id)
                .ToList();
            var auditRequests = new RequestAuditViewModel()
            {
                Request = request,
                RequestItems = requestItems,
                RequestNewItems = requestNewItems,
                RequestDates = requestDates,
                RequestAudits = requestAudits
            };
            return View(auditRequests);
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Approve(int id)
        {
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var request = _context.CateringRequests
                .Include(r => r.Approval)
                .Include(r => r.Budget)
                .Include(r => r.Budget.BudgetHolder)
                .Include(r => r.Budget.Nominal)
                .Include(r => r.Budget.Department)
                .Include(r => r.SubmittedBy)
                .FirstOrDefault(r => r.Id == id);
            var subHosp = _context.ServiceUsersRolesLinks
                .Include(l => l.Role)
                .Include(l => l.User)
                .Any(l => l.Role.Role == "Hospitality" && l.User.Id == request.SubmittedBy.Id && l.Active == true)
                && (request.Budget.Nominal.Code == "2WEL1050"|| request.Budget.Nominal.Code == "13100");
            var serviceUsers = _context.ServiceUsersRolesLinks.Include(l => l.User).Include(l => l.Role).Where(l => l.Active && (l.Role.Role == "Sodexo"|| l.Role.Role == "Holroyd Howe"));
            var subBH = request.Budget.BudgetHolder.Id == request.SubmittedBy.Id &&
                !_context.AuditRequests
                    .Include(a => a.Request)
                    .Include(a => a.User)
                    .Any(a => a.Action == "Edit" && serviceUsers.Any(l => l.User.Id == a.User.Id) && a.Request.Id == request.Id);
            var BHisFinance = _context.ServiceUsersRolesLinks
                .Include(l => l.Role)
                .Include(l => l.User)
                .Any(l => l.Active && l.Role.Role == "Finance" && l.User.Id == request.Budget.BudgetHolder.Id);
            var dates = _context.RequestDates
                .Include(d => d.Request)
                .Where(d => d.Request.Id == id)
                .ToList();
            var items = _context.RequestItems
                .Include(i => i.Request)
                .Include(i => i.Item)
                .Include(i => i.Item.ItemType)
                .Where(i => i.Request.Id == id)
                .ToList();
            var newItems = _context.RequestNewItems
                .Include(i => i.Request)
                .Where(i => i.Request.Id == id)
                .ToList();
            var approval = request.Approval;
            var budget = request.Budget;
            var role = "";
            float totalCost = 0f;
            float discount = 0f;
            var discountApplied = false;
            string itemListEmail = "<table><thead><tr><th align=\"left\">Item</th><th align=\"left\">Pupil Numbers</th><th align=\"left\">Pupil Cost</th><th align=\"left\">Staff Numbers</th><th align=\"left\">Staff Cost</th></tr></thead><tbody>";
            foreach (var item in items)
            {
                if (item.Item.Description == "Packed Lunch" && item.PupilNumber > 0)
                {
                    discount += request.PupilsHotMeals * 1.36f;
                    discountApplied = true;
                }
                totalCost += item.Cost - discount;
                itemListEmail = itemListEmail + "<tr><td align=\"left\">" + item.Item.Description +
                                "</td><td align=\"left\">" + item.PupilNumber + "</td><td align=\"left\">" +
                                string.Format("{0:C}", item.PupilPrice) + "</td><td align=\"left\">" +
                                item.StaffNumber + "</td><td align=\"left\">" +
                                string.Format("{0:C}", item.StaffPrice) + "</td></tr>";
            }
            if (discountApplied)
            {
                itemListEmail += "</tbody><tfoot><th>*Includes pupil lunches discount</th></tfoot></table>";
            }
            else
            {
                itemListEmail += "</tbody></table>";
            }
            string newItemListEmail = "<table><thead><tr><th align=\"left\">Item</th><th align=\"left\">Pupil Numbers</th><th align=\"left\">Pupil Cost</th><th align=\"left\">Staff Numbers</th><th align=\"left\">Staff Cost</th></tr></thead><tbody>";
            foreach (var item in newItems)
            {
                totalCost += item.Cost;
                newItemListEmail = newItemListEmail + "<tr><td align=\"left\">" + item.Description +
                                "</td><td align=\"left\">" + item.PupilNumber + "</td><td align=\"left\">" +
                                string.Format("{0:C}", item.PupilPrice) + "</td><td align=\"left\">" +
                                item.StaffNumber + "</td><td align=\"left\">" +
                                string.Format("{0:C}", item.StaffPrice) + "</td></tr>";
            }
            newItemListEmail += "</tbody></table>";
            totalCost += request.StaffCost;
            string dateListEmail = "<table><thead><tr><th align=\"left\">Event</th><th align=\"left\">Start</th><th align=\"left\">End</th></tr></thead><tbody>";
            foreach (var date in dates)
            {
                dateListEmail = dateListEmail + "<tr><td align=\"left\">" + date.Event.ToString() +
                                "</td><td align=\"left\">" + date.EventStartDateTime.ToString("dd/MM/yyyy HH:mm") + "</td><td align=\"left\">" +
                                date.EventEndDateTime.ToString("dd/MM/yyyy HH:mm") + "</td></tr>";
            }
            dateListEmail += "</tbody></table>";
            totalCost *= dates.Count();
            var to = new List<MailAddress>();
            ServiceUser name;
            var nextApproval = "";
            if ((approval.Level == "Submitted" | (approval.Level == "Further Authorisation" && BHisFinance)) && !subHosp && !subBH)
            {
                to.Add(new MailAddress(request.Budget.BudgetHolder.Email, request.Budget.BudgetHolder.Initials));
                if (BHisFinance)
                {
                    var financeUsers = _context.ServiceUsersRolesLinks
                        .Include(l => l.Role)
                        .Include(l => l.User)
                        .Where(l => l.Active && l.Role.Role == "Finance" && l.User.Id != request.Budget.BudgetHolder.Id)
                        .GroupBy(l => l.User)
                        .Select(g => g.Key)
                        .ToList();
                    foreach (var financeUser in financeUsers)
                    {
                        to.Add(new MailAddress(financeUser.Email, financeUser.Initials));
                    }
                    name = new ServiceUser()
                    {
                        FirstName = "Finance Department",
                        Initials = "Finance"
                    };
                }
                else
                {
                    name = request.Budget.BudgetHolder;
                }
                request.Approval = _context.Approvals.FirstOrDefault(a => a.Level == "Sodexo Approved" || a.Level == "Holroyd Howe Approved");
                nextApproval += "Budget Holder";
                role += "Budget Holder";
            }
            else if (approval.Level == "Sodexo Approved" | approval.Level == "Holroyd Howe Approved" | (approval.Level == "Submitted" && (subHosp | subBH)) | approval.Level == "Further Authorisation")
            {
                if (approval.Level == "Submitted" && (subHosp | subBH))
                {
                    var autoBH = new AuditRequest()
                    {
                        User = user,
                        Request = request,
                        DateTime = DateTime.Now,
                        Action = "Authorise",
                        Description = "Automatically authorised by " + request.SubmittedBy.Initials + " as budget holder"
                    };
                    _context.AuditRequests.Add(autoBH);
                    _context.SaveChanges();
                }
                var alco = items.Any(i => i.Item.ItemType.Description == "Alcohol") | newItems.Any(n => n.FurtherAuthorisation);
                if ((totalCost >= 50 | alco) && (!BHisFinance | subHosp))
                {
                    var financeRoles = _context.ServiceUsersRolesLinks
                        .Where(r => r.Role.Role == "Finance" && r.Active == true)
                        .Include(r => r.User);
                    var financeUsers = _context.ServiceUsers.Where(u => u.ActiveUser == true);
                    var query = from u in financeUsers
                                join r in financeRoles
                                    on u.Id equals r.User.Id
                                select u;
                    var finances = query.ToList();
                    foreach (var finance in finances)
                    {
                        to.Add(new MailAddress(finance.Email, finance.FullName));
                    }
                    name = new ServiceUser()
                    {
                        FirstName = "Finance Department",
                        Initials = "Finance"
                    };
                    request.Approval = _context.Approvals.FirstOrDefault(a => a.Level == "Budget Holder Approved");
                    nextApproval += "Finance";
                    role += "Finance";
                }
                else if (BHisFinance)
                {
                    var autoBHF = new AuditRequest()
                    {
                        User = user,
                        Request = request,
                        DateTime = DateTime.Now,
                        Action = "Authorise",
                        Description = "Automatically authorised by Finance as budget holder"
                    };
                    _context.AuditRequests.Add(autoBHF);
                    _context.SaveChanges();
                    if (totalCost >= 1000 | alco)
                    {
                        var bursarRoles = _context.ServiceUsersRolesLinks
                            .Where(r => r.Role.Role == "Bursar" && r.Active == true)
                            .Include(r => r.User);
                        var bursarUsers = _context.ServiceUsers.Where(u => u.ActiveUser == true);
                        var query = from u in bursarUsers
                                    join r in bursarRoles
                                on u.Id equals r.User.Id
                                    select u;
                        var bursar = query.First();
                        to.Add(new MailAddress(bursar.Email, bursar.FullName));
                        name = bursar;
                        request.Approval = _context.Approvals.FirstOrDefault(a => a.Level == "Finance Approved");
                        nextApproval += "Bursar";
                        role += "Bursar";
                    }
                    else
                    {
                        request.Approval = _context.Approvals.FirstOrDefault(a => a.Level == "Fully Approved");
                        name = null;
                        to = null;
                    }
                }
                else
                {
                    request.Approval = _context.Approvals.FirstOrDefault(a => a.Level == "Fully Approved");
                    name = null;
                    to = null;
                }
            }
            else if (approval.Level == "Budget Holder Approved")
            {
                var alco = items.Any(i => i.Item.ItemType.Description == "Alcohol") | newItems.Any(n => n.FurtherAuthorisation);
                if (totalCost >= 1000 | alco)
                {
                    var bursarRoles = _context.ServiceUsersRolesLinks
                        .Where(r => r.Role.Role == "Bursar" && r.Active == true)
                        .Include(r => r.User);
                    var bursarUsers = _context.ServiceUsers.Where(u => u.ActiveUser == true);
                    var query = from u in bursarUsers
                                join r in bursarRoles
                            on u.Id equals r.User.Id
                                select u;
                    var bursar = query.First();
                    to.Add(new MailAddress(bursar.Email, bursar.FullName));
                    name = bursar;
                    request.Approval = _context.Approvals.FirstOrDefault(a => a.Level == "Finance Approved");
                    nextApproval += "Bursar";
                    role += "Bursar";
                }
                else
                {
                    request.Approval = _context.Approvals.FirstOrDefault(a => a.Level == "Fully Approved");
                    name = null;
                    to = null;
                }
            }
            else
            {
                request.Approval = _context.Approvals.FirstOrDefault(a => a.Level == "Fully Approved");
                name = null;
                to = null;
            }
            _context.Set<CateringRequest>().AddOrUpdate(request);
            _context.SaveChanges();
            var auditRequest = new AuditRequest()
            {
                User = user,
                Request = request,
                DateTime = DateTime.Now,
                Action = "Authorise",
                Description = "Authorised by " + user.Initials
            };
            _context.AuditRequests.Add(auditRequest);
            _context.SaveChanges();
            Exception error = new Exception();
            var from = new MailAddress("kesforms@kesforms.co.uk", "Catering Request");
            if (request.Approval.Level != "Fully Approved")
            {
                var message = new MailMessage()
                {
                    From = from,
                    Subject = "Catering Request to Approve",
                    IsBodyHtml = true
                };
                foreach (var too in to)
                {
                    message.To.Add(too);
                }
                var baseUrl = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81", "");
                string budgetEmail;
                if (budget.Department == null)
                {
                    budgetEmail = request.Budget.Nominal.Description;
                }
                else
                {
                    budgetEmail = request.Budget.Nominal.Description + " - " + request.Budget.Department.Description;
                }
                var body = "Dear " + name.FirstName + ",<br /><br />" +
                           request.SubmittedBy.FullName +
                           " has submitted a Catering Request form for your approval. Please find the details below and link to the portal where you can choose to authorise the request.<br /><br />" +
                           "<table>" +
                           "<tbody>" +
                           "<tr>" +
                           "<th align=\"left\">Event</th>" +
                           "<td>" + request.Event + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Dates</th>" +
                           "<td>" + dateListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Location</th>" +
                           "<td>" + request.EventLocation + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Notes</th>" +
                           "<td>" + request.Notes + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Budget</th>" +
                           "<td>" + budgetEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Items</th>" +
                           "<td>" + itemListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Bespoke Items</th>" +
                           "<td>" + newItemListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Cost</th>" +
                           "<td>" + string.Format("{0:C}", totalCost) + "</td>" +
                           "</tr>" +
                           "</tbody>" +
                           "</table><br />" +
                           "<a href=\"" + baseUrl + "Catering/Edit/" + request.Id + "\">View Request in Portal</a><br /><br />" +
                           "Many thanks.<br /><br /><br />" +
                           "Please email twkchan@kes.school if you have any issues.";
                message.Body = body;
                try
                {
                    error = new SendEmailDKIM().Send(message);
                }
                catch (Exception e)
                {
                    error = e;
                }
                var auditRequestEmail = new AuditRequest()
                {
                    User = user,
                    Request = request,
                    DateTime = DateTime.Now,
                    Action = "Email",
                    Description = "Email sent to " + name.Initials + " for authorisation"
                };
                _context.AuditRequests.Add(auditRequestEmail);
                _context.SaveChanges();
                var emailAudit = new EmailAudit()
                {
                    ToEmail = to.First().Address,
                    ToName = to.First().DisplayName,
                    FromEmail = from.Address,
                    FromName = from.DisplayName,
                    Subject = message.Subject,
                    Body = message.Body,
                    SubmissionDate = DateTime.Now,
                    SubmittedBy = user
                };
                var dbEmailAudit = _context.EmailAudits.Add(emailAudit);
                _context.SaveChanges();
                foreach (var address in message.To.Where(t => t.Address != to.First().Address).ToList())
                {
                    var emailCCAudit = new EmailCCAudit()
                    {
                        CCEmail = address.Address,
                        CCName = address.DisplayName,
                        Email = dbEmailAudit
                    };
                    _context.EmailCCAudits.Add(emailCCAudit);
                    _context.SaveChanges();
                }
                foreach (var address in message.CC)
                {
                    var emailCCAudit = new EmailCCAudit()
                    {
                        CCEmail = address.Address,
                        CCName = address.DisplayName,
                        Email = dbEmailAudit
                    };
                    _context.EmailCCAudits.Add(emailCCAudit);
                    _context.SaveChanges();
                }
                var toSub = new MailAddress(request.SubmittedBy.Email, request.SubmittedBy.Initials);
                var messageSub = new MailMessage(from, toSub)
                {
                    Subject = "Catering Request PART Authorised",
                    IsBodyHtml = true
                };
                var bodySub = "Dear " + request.SubmittedBy.FirstName + ",<br /><br />" +
                              user.FullName +
                              " has part authorised your Catering Request form and has been sent to " + name.Initials + " - " + nextApproval + ". Please find the details below and link to the portal where you can view your request.<br /><br />" +
                              "<table>" +
                              "<tbody>" +
                              "<tr>" +
                              "<th align=\"left\">Event</th>" +
                              "<td>" + request.Event + "</td>" +
                              "</tr>" +
                              "<tr>" +
                              "<th align=\"left\">Dates</th>" +
                              "<td>" + dateListEmail + "</td>" +
                              "</tr>" +
                              "<tr>" +
                              "<th align=\"left\">Location</th>" +
                              "<td>" + request.EventLocation + "</td>" +
                              "</tr>" +
                              "<tr>" +
                              "<th align=\"left\">Notes</th>" +
                              "<td>" + request.Notes + "</td>" +
                              "</tr>" +
                              "<tr>" +
                              "<th align=\"left\">Budget</th>" +
                              "<td>" + budgetEmail + "</td>" +
                              "</tr>" +
                              "<tr>" +
                              "<th align=\"left\">Items</th>" +
                              "<td>" + itemListEmail + "</td>" +
                              "</tr>" +
                              "<tr>" +
                              "<th align=\"left\">Bespoke Items</th>" +
                              "<td>" + newItemListEmail + "</td>" +
                              "</tr>" +
                              "<tr>" +
                              "<th align=\"left\">Cost</th>" +
                              "<td>" + string.Format("{0:C}", totalCost) + "</td>" +
                              "</tr>" +
                              "</tbody>" +
                              "</table><br />" +
                              "<a href=\"" + baseUrl + "Catering/Edit/" + request.Id + "\">View Request in Portal</a><br /><br />" +
                              "Many thanks.<br /><br /><br />" +
                              "Please email twkchan@kes.school if you have any issues.";
                messageSub.Body = bodySub;
                if ((approval.Level == "Submitted" && !subBH) | ((approval.Level == "Sodexo Approved" || approval.Level == "Holroyd Howe Approved") && request.Budget.BudgetHolder.Id != request.SubmittedBy.Id) | (approval.Level == "Submitted" && request.Budget.BudgetHolder.Id != request.SubmittedBy.Id) | (approval.Level == "Budget Holder Approved"))
                {
                    try
                    {
                        error = new SendEmailDKIM().Send(messageSub);
                    }
                    catch (Exception e)
                    {
                        error = e;
                    }
                    var auditRequestEmailSub = new AuditRequest()
                    {
                        User = user,
                        Request = request,
                        DateTime = DateTime.Now,
                        Action = "Email",
                        Description = "Email sent to " + request.SubmittedBy.Initials + " for confirmation of authorisation"
                    };
                    _context.AuditRequests.Add(auditRequestEmailSub);
                    _context.SaveChanges();
                    var emailAuditSub = new EmailAudit()
                    {
                        ToEmail = toSub.Address,
                        ToName = toSub.DisplayName,
                        FromEmail = from.Address,
                        FromName = from.DisplayName,
                        Subject = messageSub.Subject,
                        Body = messageSub.Body,
                        SubmissionDate = DateTime.Now,
                        SubmittedBy = user
                    };
                    var dbEmailAuditSub = _context.EmailAudits.Add(emailAuditSub);
                    _context.SaveChanges();
                    foreach (var address in messageSub.CC)
                    {
                        var emailCCAudit = new EmailCCAudit()
                        {
                            CCEmail = address.Address,
                            CCName = address.DisplayName,
                            Email = dbEmailAuditSub
                        };
                        _context.EmailCCAudits.Add(emailCCAudit);
                        _context.SaveChanges();
                    }
                }
            }
            else
            {
                var alco = items.Any(i => i.Item.ItemType.Description == "Alcohol") | newItems.Any(n => n.FurtherAuthorisation);
                var auditRequestSub = new AuditRequest()
                {
                    User = user,
                    Request = request,
                    DateTime = DateTime.Now,
                    Action = "Full Authorisation",
                    Description = "Full Authorisation"
                };
                _context.AuditRequests.Add(auditRequestSub);
                _context.SaveChanges();
                var toSub = new MailAddress(request.SubmittedBy.Email, request.SubmittedBy.Initials);
                var message = new MailMessage(from, toSub)
                {
                    Subject = "Catering Request FULLY AUTHORISED",
                    IsBodyHtml = true
                };
                if (alco)
                {
                    var cateringMemebers = _context.ServiceUsersRolesLinks
                        .Include(l => l.Role)
                        .Include(l => l.User)
                        .Where(l => (l.Role.Role == "Sodexo"|| l.Role.Role == "Holroyd Howe") && l.Active == true)
                        .ToList();
                    foreach (var address in cateringMemebers)
                    {
                        message.CC.Add(new MailAddress(address.User.Email, address.User.Initials));
                    }
                }
                var baseUrl = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81", "");
                string budgetEmail;
                if (budget.Department == null)
                {
                    budgetEmail = request.Budget.Nominal.Description;
                }
                else
                {
                    budgetEmail = request.Budget.Nominal.Description + " - " + request.Budget.Department.Description;
                }
                var body = "Dear " + request.SubmittedBy.FirstName + ",<br /><br />" +
                           "The Catering Request form below has been fully approved. Please find the details below and link to the portal where you can view the request.<br /><br />" +
                           "<table>" +
                           "<tbody>" +
                           "<tr>" +
                           "<th align=\"left\">Event</th>" +
                           "<td>" + request.Event + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Dates</th>" +
                           "<td>" + dateListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Location</th>" +
                           "<td>" + request.EventLocation + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Notes</th>" +
                           "<td>" + request.Notes + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Budget</th>" +
                           "<td>" + budgetEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Items</th>" +
                           "<td>" + itemListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Bespoke Items</th>" +
                           "<td>" + newItemListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Cost</th>" +
                           "<td>" + string.Format("{0:C}", totalCost) + "</td>" +
                           "</tr>" +
                           "</tbody>" +
                           "</table><br />" +
                           "<a href=\"" + baseUrl + "Catering/Edit/" + request.Id + "\">View Request in Portal</a><br /><br />" +
                           "Many thanks.<br /><br /><br />" +
                           "Please email twkchan@kes.school if you have any issues.";
                message.Body = body;
                try
                {
                    error = new SendEmailDKIM().Send(message);
                }
                catch (Exception e)
                {
                    error = e;
                }
                var auditRequestEmail = new AuditRequest()
                {
                    User = user,
                    Request = request,
                    DateTime = DateTime.Now,
                    Action = "Fully Authorised Email",
                    Description = "Email sent to " + request.SubmittedBy.Initials + " for confirmation of authorisation"
                };
                _context.AuditRequests.Add(auditRequestEmail);
                _context.SaveChanges();
                var emailAudit = new EmailAudit()
                {
                    ToEmail = toSub.Address,
                    ToName = toSub.DisplayName,
                    FromEmail = from.Address,
                    FromName = from.DisplayName,
                    Subject = message.Subject,
                    Body = message.Body,
                    SubmissionDate = DateTime.Now,
                    SubmittedBy = user
                };
                var dbEmailAudit = _context.EmailAudits.Add(emailAudit);
                _context.SaveChanges();
                foreach (var address in message.CC)
                {
                    var emailCCAudit = new EmailCCAudit()
                    {
                        CCEmail = address.Address,
                        CCName = address.DisplayName,
                        Email = dbEmailAudit
                    };
                    _context.EmailCCAudits.Add(emailCCAudit);
                    _context.SaveChanges();
                }
            }
            if (error.Message != "Exception of type 'System.Exception' was thrown.")
            {
                throw error;
            }
            return RedirectToAction("Index", "Catering");
        }

        public ActionResult ApproveLink(int id)
        {
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var request = _context.CateringRequests
                .Include(r => r.Approval)
                .Include(r => r.Budget)
                .Include(r => r.Budget.BudgetHolder)
                .Include(r => r.Budget.Nominal)
                .Include(r => r.Budget.Department)
                .Include(r => r.SubmittedBy)
                .FirstOrDefault(r => r.Id == id);
            var subHosp = _context.ServiceUsersRolesLinks
                .Include(l => l.Role)
                .Include(l => l.User)
                .Any(l => l.Role.Role == "Hospitality" && l.User.Id == request.SubmittedBy.Id && l.Active == true)
                && (request.Budget.Nominal.Code == "2WEL1050"|| request.Budget.Nominal.Code == "13100") ;
            var serviceUsers = _context.ServiceUsersRolesLinks.Include(l => l.User).Include(l => l.Role).Where(l => l.Active && (l.Role.Role == "Sodexo"|| l.Role.Role == "Holroyd Howe"));
            var subBH = request.Budget.BudgetHolder.Id == request.SubmittedBy.Id &&
                !_context.AuditRequests
                    .Include(a => a.Request)
                    .Include(a => a.User)
                    .Any(a => a.Action == "Edit" && serviceUsers.Any(l => l.User.Id == a.User.Id) && a.Request.Id == request.Id);
            var BHisFinance = _context.ServiceUsersRolesLinks
                .Include(l => l.Role)
                .Include(l => l.User)
                .Any(l => l.Active && l.Role.Role == "Finance" && l.User.Id == request.Budget.BudgetHolder.Id);
            var dates = _context.RequestDates
                .Include(d => d.Request)
                .Where(d => d.Request.Id == id)
                .ToList();
            var items = _context.RequestItems
                .Include(i => i.Request)
                .Include(i => i.Item)
                .Include(i => i.Item.ItemType)
                .Where(i => i.Request.Id == id)
                .ToList();
            var newItems = _context.RequestNewItems
                .Include(i => i.Request)
                .Where(i => i.Request.Id == id)
                .ToList();
            var approval = request.Approval;
            var budget = request.Budget;
            var role = "";
            float totalCost = 0f;
            float discount = 0f;
            var discountApplied = false;
            string itemListEmail = "<table><thead><tr><th align=\"left\">Item</th><th align=\"left\">Pupil Numbers</th><th align=\"left\">Pupil Cost</th><th align=\"left\">Staff Numbers</th><th align=\"left\">Staff Cost</th></tr></thead><tbody>";
            foreach (var item in items)
            {
                if (item.Item.Description == "Packed Lunch" && item.PupilNumber > 0)
                {
                    discount += request.PupilsHotMeals * 1.36f;
                    discountApplied = true;
                }
                totalCost += item.Cost - discount;
                itemListEmail = itemListEmail + "<tr><td align=\"left\">" + item.Item.Description +
                                "</td><td align=\"left\">" + item.PupilNumber + "</td><td align=\"left\">" +
                                string.Format("{0:C}", item.PupilPrice) + "</td><td align=\"left\">" +
                                item.StaffNumber + "</td><td align=\"left\">" +
                                string.Format("{0:C}", item.StaffPrice) + "</td></tr>";
            }
            if (discountApplied)
            {
                itemListEmail += "</tbody><tfoot><th>*Includes pupil lunches discount</th></tfoot></table>";
            }
            else
            {
                itemListEmail += "</tbody></table>";
            }
            string newItemListEmail = "<table><thead><tr><th align=\"left\">Item</th><th align=\"left\">Pupil Numbers</th><th align=\"left\">Pupil Cost</th><th align=\"left\">Staff Numbers</th><th align=\"left\">Staff Cost</th></tr></thead><tbody>";
            foreach (var item in newItems)
            {
                totalCost += item.Cost;
                newItemListEmail = newItemListEmail + "<tr><td align=\"left\">" + item.Description +
                                "</td><td align=\"left\">" + item.PupilNumber + "</td><td align=\"left\">" +
                                string.Format("{0:C}", item.PupilPrice) + "</td><td align=\"left\">" +
                                item.StaffNumber + "</td><td align=\"left\">" +
                                string.Format("{0:C}", item.StaffPrice) + "</td></tr>";
            }
            newItemListEmail += "</tbody></table>";
            totalCost += request.StaffCost;
            string dateListEmail = "<table><thead><tr><th align=\"left\">Event</th><th align=\"left\">Start</th><th align=\"left\">End</th></tr></thead><tbody>";
            foreach (var date in dates)
            {
                dateListEmail = dateListEmail + "<tr><td align=\"left\">" + date.Event.ToString() +
                                "</td><td align=\"left\">" + date.EventStartDateTime.ToString("dd/MM/yyyy HH:mm") + "</td><td align=\"left\">" +
                                date.EventEndDateTime.ToString("dd/MM/yyyy HH:mm") + "</td></tr>";
            }
            dateListEmail += "</tbody></table>";
            totalCost *= dates.Count();
            var to = new List<MailAddress>();
            ServiceUser name;
            var nextApproval = "";
            if ((approval.Level == "Submitted" | (approval.Level == "Further Authorisation" && BHisFinance)) && !subHosp && !subBH)
            {
                to.Add(new MailAddress(request.Budget.BudgetHolder.Email, request.Budget.BudgetHolder.Initials));
                if (BHisFinance)
                {
                    var financeUsers = _context.ServiceUsersRolesLinks
                        .Include(l => l.Role)
                        .Include(l => l.User)
                        .Where(l => l.Active && l.Role.Role == "Finance" && l.User.Id != request.Budget.BudgetHolder.Id)
                        .GroupBy(l => l.User)
                        .Select(g => g.Key)
                        .ToList();
                    foreach (var financeUser in financeUsers)
                    {
                        to.Add(new MailAddress(financeUser.Email, financeUser.Initials));
                    }
                    name = new ServiceUser()
                    {
                        FirstName = "Finance Department",
                        Initials = "Finance"
                    };
                }
                else
                {
                    name = request.Budget.BudgetHolder;
                }
                request.Approval = _context.Approvals.FirstOrDefault(a => a.Level == "Sodexo Approved"|| a.Level == "Holroyd Howe Approved");
                nextApproval += "Budget Holder";
                role += "Budget Holder";
            }
            else if ((approval.Level == "Sodexo Approved" | approval.Level == "Holroyd Howe Approved") | (approval.Level == "Submitted" && (subHosp | subBH)) | approval.Level == "Further Authorisation")
            {
                if (approval.Level == "Submitted" && (subHosp | subBH))
                {
                    var autoBH = new AuditRequest()
                    {
                        User = user,
                        Request = request,
                        DateTime = DateTime.Now,
                        Action = "Authorise",
                        Description = "Automatically authorised by " + request.SubmittedBy.Initials + " as budget holder"
                    };
                    _context.AuditRequests.Add(autoBH);
                    _context.SaveChanges();
                }
                var alco = items.Any(i => i.Item.ItemType.Description == "Alcohol") | newItems.Any(n => n.FurtherAuthorisation);
                if ((totalCost >= 50 | alco) && (!BHisFinance | subHosp))
                {
                    var financeRoles = _context.ServiceUsersRolesLinks
                        .Where(r => r.Role.Role == "Finance" && r.Active == true)
                        .Include(r => r.User);
                    var financeUsers = _context.ServiceUsers.Where(u => u.ActiveUser == true);
                    var query = from u in financeUsers
                                join r in financeRoles
                                    on u.Id equals r.User.Id
                                select u;
                    var finances = query.ToList();
                    foreach (var finance in finances)
                    {
                        to.Add(new MailAddress(finance.Email, finance.FullName));
                    }
                    name = new ServiceUser()
                    {
                        FirstName = "Finance Department",
                        Initials = "Finance"
                    };
                    request.Approval = _context.Approvals.FirstOrDefault(a => a.Level == "Budget Holder Approved");
                    nextApproval += "Finance";
                    role += "Finance";
                }
                else if (BHisFinance)
                {
                    var autoBHF = new AuditRequest()
                    {
                        User = user,
                        Request = request,
                        DateTime = DateTime.Now,
                        Action = "Authorise",
                        Description = "Automatically authorised by Finance as budget holder"
                    };
                    _context.AuditRequests.Add(autoBHF);
                    _context.SaveChanges();
                    if (totalCost >= 1000 | alco)
                    {
                        var bursarRoles = _context.ServiceUsersRolesLinks
                            .Where(r => r.Role.Role == "Bursar" && r.Active == true)
                            .Include(r => r.User);
                        var bursarUsers = _context.ServiceUsers.Where(u => u.ActiveUser == true);
                        var query = from u in bursarUsers
                                    join r in bursarRoles
                                on u.Id equals r.User.Id
                                    select u;
                        var bursar = query.First();
                        to.Add(new MailAddress(bursar.Email, bursar.FullName));
                        name = bursar;
                        request.Approval = _context.Approvals.FirstOrDefault(a => a.Level == "Finance Approved");
                        nextApproval += "Bursar";
                        role += "Bursar";
                    }
                    else
                    {
                        request.Approval = _context.Approvals.FirstOrDefault(a => a.Level == "Fully Approved");
                        name = null;
                        to = null;
                    }
                }
                else
                {
                    request.Approval = _context.Approvals.FirstOrDefault(a => a.Level == "Fully Approved");
                    name = null;
                    to = null;
                }
            }
            else if (approval.Level == "Budget Holder Approved")
            {
                var alco = items.Any(i => i.Item.ItemType.Description == "Alcohol") | newItems.Any(n => n.FurtherAuthorisation);
                if (totalCost >= 1000 | alco)
                {
                    var bursarRoles = _context.ServiceUsersRolesLinks
                        .Where(r => r.Role.Role == "Bursar" && r.Active == true)
                        .Include(r => r.User);
                    var bursarUsers = _context.ServiceUsers.Where(u => u.ActiveUser == true);
                    var query = from u in bursarUsers
                                join r in bursarRoles
                            on u.Id equals r.User.Id
                                select u;
                    var bursar = query.First();
                    to.Add(new MailAddress(bursar.Email, bursar.FullName));
                    name = bursar;
                    request.Approval = _context.Approvals.FirstOrDefault(a => a.Level == "Finance Approved");
                    nextApproval += "Bursar";
                    role += "Bursar";
                }
                else
                {
                    request.Approval = _context.Approvals.FirstOrDefault(a => a.Level == "Fully Approved");
                    name = null;
                    to = null;
                }
            }
            else
            {
                request.Approval = _context.Approvals.FirstOrDefault(a => a.Level == "Fully Approved");
                name = null;
                to = null;
            }
            _context.Set<CateringRequest>().AddOrUpdate(request);
            _context.SaveChanges();
            var auditRequest = new AuditRequest()
            {
                User = user,
                Request = request,
                DateTime = DateTime.Now,
                Action = "Authorise",
                Description = "Authorised by " + user.Initials
            };
            _context.AuditRequests.Add(auditRequest);
            _context.SaveChanges();
            Exception error = new Exception();
            var from = new MailAddress("kesforms@kesforms.co.uk", "Catering Request");
            if (request.Approval.Level != "Fully Approved")
            {
                var message = new MailMessage()
                {
                    From = from,
                    Subject = "Catering Request to Approve",
                    IsBodyHtml = true
                };
                foreach (var too in to)
                {
                    message.To.Add(too);
                }
                var baseUrl = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81", "");
                string budgetEmail;
                if (budget.Department == null)
                {
                    budgetEmail = request.Budget.Nominal.Description;
                }
                else
                {
                    budgetEmail = request.Budget.Nominal.Description + " - " + request.Budget.Department.Description;
                }
                var body = "Dear " + name.FirstName + ",<br /><br />" +
                           request.SubmittedBy.FullName +
                           " has submitted a Catering Request form for your approval. Please find the details below and link to the portal where you can choose to authorise the request.<br /><br />" +
                           "<table>" +
                           "<tbody>" +
                           "<tr>" +
                           "<th align=\"left\">Event</th>" +
                           "<td>" + request.Event + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Dates</th>" +
                           "<td>" + dateListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Location</th>" +
                           "<td>" + request.EventLocation + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Notes</th>" +
                           "<td>" + request.Notes + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Budget</th>" +
                           "<td>" + budgetEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Items</th>" +
                           "<td>" + itemListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Bespoke Items</th>" +
                           "<td>" + newItemListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Cost</th>" +
                           "<td>" + string.Format("{0:C}", totalCost) + "</td>" +
                           "</tr>" +
                           "</tbody>" +
                           "</table><br />" +
                           "<a href=\"" + baseUrl + "Catering/Edit/" + request.Id + "\">View Request in Portal</a><br /><br />" +
                           "Many thanks.<br /><br /><br />" +
                           "Please email twkchan@kes.school if you have any issues.";
                message.Body = body;
                try
                {
                    error = new SendEmailDKIM().Send(message);
                }
                catch (Exception e)
                {
                    error = e;
                }
                var auditRequestEmail = new AuditRequest()
                {
                    User = user,
                    Request = request,
                    DateTime = DateTime.Now,
                    Action = "Email",
                    Description = "Email sent to " + name.Initials + " for authorisation"
                };
                _context.AuditRequests.Add(auditRequestEmail);
                _context.SaveChanges();
                var emailAudit = new EmailAudit()
                {
                    ToEmail = to.First().Address,
                    ToName = to.First().DisplayName,
                    FromEmail = from.Address,
                    FromName = from.DisplayName,
                    Subject = message.Subject,
                    Body = message.Body,
                    SubmissionDate = DateTime.Now,
                    SubmittedBy = user
                };
                var dbEmailAudit = _context.EmailAudits.Add(emailAudit);
                _context.SaveChanges();
                foreach (var address in message.To.Where(t => t.Address != to.First().Address).ToList())
                {
                    var emailCCAudit = new EmailCCAudit()
                    {
                        CCEmail = address.Address,
                        CCName = address.DisplayName,
                        Email = dbEmailAudit
                    };
                    _context.EmailCCAudits.Add(emailCCAudit);
                    _context.SaveChanges();
                }
                foreach (var address in message.CC)
                {
                    var emailCCAudit = new EmailCCAudit()
                    {
                        CCEmail = address.Address,
                        CCName = address.DisplayName,
                        Email = dbEmailAudit
                    };
                    _context.EmailCCAudits.Add(emailCCAudit);
                    _context.SaveChanges();
                }
                var toSub = new MailAddress(request.SubmittedBy.Email, request.SubmittedBy.Initials);
                var messageSub = new MailMessage(from, toSub)
                {
                    Subject = "Catering Request PART Authorised",
                    IsBodyHtml = true
                };
                var bodySub = "Dear " + request.SubmittedBy.FirstName + ",<br /><br />" +
                              user.FullName +
                              " has part authorised your Catering Request form and has been sent to " + name.Initials + " - " + nextApproval + ". Please find the details below and link to the portal where you can view your request.<br /><br />" +
                              "<table>" +
                              "<tbody>" +
                              "<tr>" +
                              "<th align=\"left\">Event</th>" +
                              "<td>" + request.Event + "</td>" +
                              "</tr>" +
                              "<tr>" +
                              "<th align=\"left\">Dates</th>" +
                              "<td>" + dateListEmail + "</td>" +
                              "</tr>" +
                              "<tr>" +
                              "<th align=\"left\">Location</th>" +
                              "<td>" + request.EventLocation + "</td>" +
                              "</tr>" +
                              "<tr>" +
                              "<th align=\"left\">Notes</th>" +
                              "<td>" + request.Notes + "</td>" +
                              "</tr>" +
                              "<tr>" +
                              "<th align=\"left\">Budget</th>" +
                              "<td>" + budgetEmail + "</td>" +
                              "</tr>" +
                              "<tr>" +
                              "<th align=\"left\">Items</th>" +
                              "<td>" + itemListEmail + "</td>" +
                              "</tr>" +
                              "<tr>" +
                              "<th align=\"left\">Bespoke Items</th>" +
                              "<td>" + newItemListEmail + "</td>" +
                              "</tr>" +
                              "<tr>" +
                              "<th align=\"left\">Cost</th>" +
                              "<td>" + string.Format("{0:C}", totalCost) + "</td>" +
                              "</tr>" +
                              "</tbody>" +
                              "</table><br />" +
                              "<a href=\"" + baseUrl + "Catering/Edit/" + request.Id + "\">View Request in Portal</a><br /><br />" +
                              "Many thanks.<br /><br /><br />" +
                              "Please email twkchan@kes.school if you have any issues.";
                messageSub.Body = bodySub;
                if ((approval.Level == "Submitted" && !subBH) | ((approval.Level == "Sodexo Approved"|| approval.Level == "Holroyd Howe Approved") && request.Budget.BudgetHolder.Id != request.SubmittedBy.Id) | (approval.Level == "Submitted" && request.Budget.BudgetHolder.Id != request.SubmittedBy.Id) | (approval.Level == "Budget Holder Approved"))
                {
                    try
                    {
                        error = new SendEmailDKIM().Send(messageSub);
                    }
                    catch (Exception e)
                    {
                        error = e;
                    }
                    var auditRequestEmailSub = new AuditRequest()
                    {
                        User = user,
                        Request = request,
                        DateTime = DateTime.Now,
                        Action = "Email",
                        Description = "Email sent to " + request.SubmittedBy.Initials + " for confirmation of authorisation"
                    };
                    _context.AuditRequests.Add(auditRequestEmailSub);
                    _context.SaveChanges();
                    var emailAuditSub = new EmailAudit()
                    {
                        ToEmail = toSub.Address,
                        ToName = toSub.DisplayName,
                        FromEmail = from.Address,
                        FromName = from.DisplayName,
                        Subject = messageSub.Subject,
                        Body = messageSub.Body,
                        SubmissionDate = DateTime.Now,
                        SubmittedBy = user
                    };
                    var dbEmailAuditSub = _context.EmailAudits.Add(emailAuditSub);
                    _context.SaveChanges();
                    foreach (var address in messageSub.CC)
                    {
                        var emailCCAudit = new EmailCCAudit()
                        {
                            CCEmail = address.Address,
                            CCName = address.DisplayName,
                            Email = dbEmailAuditSub
                        };
                        _context.EmailCCAudits.Add(emailCCAudit);
                        _context.SaveChanges();
                    }
                }
            }
            else
            {
                var alco = items.Any(i => i.Item.ItemType.Description == "Alcohol") | newItems.Any(n => n.FurtherAuthorisation);
                var auditRequestSub = new AuditRequest()
                {
                    User = user,
                    Request = request,
                    DateTime = DateTime.Now,
                    Action = "Full Authorisation",
                    Description = "Full Authorisation"
                };
                _context.AuditRequests.Add(auditRequestSub);
                _context.SaveChanges();
                var toSub = new MailAddress(request.SubmittedBy.Email, request.SubmittedBy.Initials);
                var message = new MailMessage(from, toSub)
                {
                    Subject = "Catering Request FULLY AUTHORISED",
                    IsBodyHtml = true
                };
                if (alco)
                {
                    var cateringMemebers = _context.ServiceUsersRolesLinks
                        .Include(l => l.Role)
                        .Include(l => l.User)
                        .Where(l => (l.Role.Role == "Sodexo"|| l.Role.Role == "Holroyd Howe") && l.Active == true)
                        .ToList();
                    foreach (var address in cateringMemebers)
                    {
                        message.CC.Add(new MailAddress(address.User.Email, address.User.Initials));
                    }
                }
                var baseUrl = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81", "");
                string budgetEmail;
                if (budget.Department == null)
                {
                    budgetEmail = request.Budget.Nominal.Description;
                }
                else
                {
                    budgetEmail = request.Budget.Nominal.Description + " - " + request.Budget.Department.Description;
                }
                var body = "Dear " + request.SubmittedBy.FirstName + ",<br /><br />" +
                           "The Catering Request form below has been fully approved. Please find the details below and link to the portal where you can view the request.<br /><br />" +
                           "<table>" +
                           "<tbody>" +
                           "<tr>" +
                           "<th align=\"left\">Event</th>" +
                           "<td>" + request.Event + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Dates</th>" +
                           "<td>" + dateListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Location</th>" +
                           "<td>" + request.EventLocation + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Notes</th>" +
                           "<td>" + request.Notes + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Budget</th>" +
                           "<td>" + budgetEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Items</th>" +
                           "<td>" + itemListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Bespoke Items</th>" +
                           "<td>" + newItemListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Cost</th>" +
                           "<td>" + string.Format("{0:C}", totalCost) + "</td>" +
                           "</tr>" +
                           "</tbody>" +
                           "</table><br />" +
                           "<a href=\"" + baseUrl + "Catering/Edit/" + request.Id + "\">View Request in Portal</a><br /><br />" +
                           "Many thanks.<br /><br /><br />" +
                           "Please email twkchan@kes.school if you have any issues.";
                message.Body = body;
                try
                {
                    error = new SendEmailDKIM().Send(message);
                }
                catch (Exception e)
                {
                    error = e;
                }
                var auditRequestEmail = new AuditRequest()
                {
                    User = user,
                    Request = request,
                    DateTime = DateTime.Now,
                    Action = "Fully Authorised Email",
                    Description = "Email sent to " + request.SubmittedBy.Initials + " for confirmation of authorisation"
                };
                _context.AuditRequests.Add(auditRequestEmail);
                _context.SaveChanges();
                var emailAudit = new EmailAudit()
                {
                    ToEmail = toSub.Address,
                    ToName = toSub.DisplayName,
                    FromEmail = from.Address,
                    FromName = from.DisplayName,
                    Subject = message.Subject,
                    Body = message.Body,
                    SubmissionDate = DateTime.Now,
                    SubmittedBy = user
                };
                var dbEmailAudit = _context.EmailAudits.Add(emailAudit);
                _context.SaveChanges();
                foreach (var address in message.CC)
                {
                    var emailCCAudit = new EmailCCAudit()
                    {
                        CCEmail = address.Address,
                        CCName = address.DisplayName,
                        Email = dbEmailAudit
                    };
                    _context.EmailCCAudits.Add(emailCCAudit);
                    _context.SaveChanges();
                }
            }
            if (error.Message != "Exception of type 'System.Exception' was thrown.")
            {
                throw error;
            }
            return RedirectToAction("Index", "Catering", new { message = "Email" });
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Reject(int id)
        {
            var request = _context.CateringRequests
                .Include(r => r.Approval)
                .Include(r => r.Budget)
                .Include(r => r.Budget.BudgetHolder)
                .Include(r => r.Budget.Nominal)
                .Include(r => r.Budget.Department)
                .Include(r => r.SubmittedBy)
                .FirstOrDefault(r => r.Id == id);
            var requestDates = _context.RequestDates
                .Where(d => d.Request.Id == id)
                .ToList();
            var requestItems = _context.RequestItems
                .Include(i => i.Item)
                .Include(i => i.Item.ItemType)
                .Include(i => i.Request)
                .Where(i => i.Request.Id == id)
                .ToList();
            var requestNewItems = _context.RequestNewItems
                .Include(i => i.Request)
                .Where(i => i.Request.Id == id)
                .ToList();
            var rejectRequests = new RejectRequestViewModel()
            {
                Request = request,
                RequestDates = requestDates,
                RequestItems = requestItems,
                RequestNewItems = requestNewItems
            };
            return View(rejectRequests);
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult ConfirmRejection(FormCollection form)
        {
            var requestId = Int32.Parse(form["Request.Id"]);
            var rejectionNotes = form["Request.RejectionNotes"];
            var request = _context.CateringRequests
                .Include(r => r.Approval)
                .Include(r => r.Budget)
                .Include(r => r.Budget.Nominal)
                .Include(r => r.Budget.Department)
                .Include(r => r.Budget.BudgetHolder)
                .Include(r => r.SubmittedBy)
                .FirstOrDefault(r => r.Id == requestId);
            var dates = _context.RequestDates
                .Where(d => d.Request.Id == requestId)
                .ToList();
            var items = _context.RequestItems
                .Include(i => i.Request)
                .Include(i => i.Item)
                .Include(i => i.Item.ItemType)
                .Where(i => i.Request.Id == requestId)
                .ToList();
            var newItems = _context.RequestNewItems
                .Include(i => i.Request)
                .Where(i => i.Request.Id == requestId)
                .ToList();
            request.RejectionNotes = rejectionNotes;
            var approval = request.Approval;
            request.Approval = _context.Approvals.FirstOrDefault(a => a.Level == "Not Approved");
            _context.Set<CateringRequest>().AddOrUpdate(request);
            _context.SaveChanges();
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var budget = request.Budget;
            float totalCost = 0f;
            float discount = 0f;
            var discountApplied = false;
            string itemListEmail = "<table><thead><tr><th align=\"left\">Item</th><th align=\"left\">Pupil Numbers</th><th align=\"left\">Pupil Cost</th><th align=\"left\">Staff Numbers</th><th align=\"left\">Staff Cost</th></tr></thead><tbody>";
            foreach (var item in items)
            {
                if (item.Item.Description == "Packed Lunch" && item.PupilNumber > 0)
                {
                    discount += request.PupilsHotMeals * 1.36f;
                    discountApplied = true;
                }
                totalCost += item.Cost - discount;
                itemListEmail = itemListEmail + "<tr><td align=\"left\">" + item.Item.Description +
                                "</td><td align=\"left\">" + item.PupilNumber + "</td><td align=\"left\">" +
                                string.Format("{0:C}", item.PupilPrice) + "</td><td align=\"left\">" +
                                item.StaffNumber + "</td><td align=\"left\">" +
                                string.Format("{0:C}", item.StaffPrice) + "</td></tr>";
            }
            if (discountApplied)
            {
                itemListEmail += "</tbody><tfoot><th>*Includes pupil lunches discount</th></tfoot></table>";
            }
            else
            {
                itemListEmail += "</tbody></table>";
            }
            string newItemListEmail = "<table><thead><tr><th align=\"left\">Item</th><th align=\"left\">Pupil Numbers</th><th align=\"left\">Pupil Cost</th><th align=\"left\">Staff Numbers</th><th align=\"left\">Staff Cost</th></tr></thead><tbody>";
            foreach (var item in newItems)
            {
                totalCost += item.Cost;
                newItemListEmail = newItemListEmail + "<tr><td align=\"left\">" + item.Description +
                                "</td><td align=\"left\">" + item.PupilNumber + "</td><td align=\"left\">" +
                                string.Format("{0:C}", item.PupilPrice) + "</td><td align=\"left\">" +
                                item.StaffNumber + "</td><td align=\"left\">" +
                                string.Format("{0:C}", item.StaffPrice) + "</td></tr>";
            }
            newItemListEmail += "</tbody></table>";
            totalCost += request.StaffCost;
            string dateListEmail = "<table><thead><tr><th align=\"left\">Event</th><th align=\"left\">Start</th><th align=\"left\">End</th></tr></thead><tbody>";
            foreach (var date in dates)
            {
                dateListEmail = dateListEmail + "<tr><td align=\"left\">" + date.Event.ToString() +
                                "</td><td align=\"left\">" + date.EventStartDateTime.ToString("dd/MM/yyyy HH:mm") + "</td><td align=\"left\">" +
                                date.EventEndDateTime.ToString("dd/MM/yyyy HH:mm") + "</td></tr>";
            }
            dateListEmail += "</tbody></table>";
            totalCost *= dates.Count();
            var from = new MailAddress("kesforms@kesforms.co.uk", "Catering Request");
            var auditRequestSub = new AuditRequest()
            {
                User = user,
                Request = request,
                DateTime = DateTime.Now,
                Action = "Rejected",
                Description = "Rejected by " + user.Initials + ": " + rejectionNotes
            };
            _context.AuditRequests.Add(auditRequestSub);
            _context.SaveChanges();
            var toSub = new MailAddress(request.SubmittedBy.Email, request.SubmittedBy.Initials);
            var message = new MailMessage(from, toSub)
            {
                Subject = "Catering Request REJECTED",
                IsBodyHtml = true
            };
            var baseUrl = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81", "");
            string budgetEmail;
            if (budget.Department == null)
            {
                budgetEmail = request.Budget.Nominal.Description;
            }
            else
            {
                budgetEmail = request.Budget.Nominal.Description + " - " + request.Budget.Department.Description;
            }
            var body = "Dear " + request.SubmittedBy.FirstName + ",<br /><br />" +
                       "The Catering Request form below has been <b>REJECTED</b> by " + user.Initials + ". Please find the details below and link to the portal where you can view the request.<br /><br />" +
                       "<table>" +
                       "<tbody>" +
                       "<tr>" +
                       "<th align=\"left\">Rejection Reason</th>" +
                       "<td>" + rejectionNotes + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Event</th>" +
                       "<td>" + request.Event + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Dates</th>" +
                       "<td>" + dateListEmail + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Location</th>" +
                       "<td>" + request.EventLocation + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Notes</th>" +
                       "<td>" + request.Notes + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Budget</th>" +
                       "<td>" + budgetEmail + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Items</th>" +
                       "<td>" + itemListEmail + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Bespoke Items</th>" +
                       "<td>" + newItemListEmail + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Cost</th>" +
                       "<td>" + string.Format("{0:C}", totalCost) + "</td>" +
                       "</tr>" +
                       "</tbody>" +
                       "</table><br />" +
                       "<a href=\"" + baseUrl + "Catering/Edit/" + request.Id + "\">View Request in Portal</a><br /><br />" +
                       "Many thanks.<br /><br /><br />" +
                       "Please email twkchan@kes.school if you have any issues.";
            message.Body = body;
            Exception error = new Exception();
            try
            {
                error = new SendEmailDKIM().Send(message);
            }
            catch (Exception e)
            {
                error = e;
            }
            var auditRequestEmail = new AuditRequest()
            {
                User = user,
                Request = request,
                DateTime = DateTime.Now,
                Action = "Rejection Email",
                Description = "Email sent to " + request.SubmittedBy.Initials + " for confirmation of rejection"
            };
            _context.AuditRequests.Add(auditRequestEmail);
            _context.SaveChanges();
            var emailAudit = new EmailAudit()
            {
                ToEmail = toSub.Address,
                ToName = toSub.DisplayName,
                FromEmail = from.Address,
                FromName = from.DisplayName,
                Subject = message.Subject,
                Body = message.Body,
                SubmissionDate = DateTime.Now,
                SubmittedBy = user
            };
            var dbEmailAudit = _context.EmailAudits.Add(emailAudit);
            _context.SaveChanges();
            foreach (var address in message.CC)
            {
                var emailCCAudit = new EmailCCAudit()
                {
                    CCEmail = address.Address,
                    CCName = address.DisplayName,
                    Email = dbEmailAudit
                };
                _context.EmailCCAudits.Add(emailCCAudit);
                _context.SaveChanges();
            }
            if (approval.Level != "Submitted" && (approval.Level != "Sodexo Approved" && approval.Level != "Holroyd Howe Approved"))
            {
                var to = new MailAddress(request.Budget.BudgetHolder.Email, request.Budget.BudgetHolder.Initials);
                var messageA = new MailMessage(from, to)
                {
                    Subject = "Catering Request REJECTED",
                    IsBodyHtml = true
                };
                var bodyA = "Dear " + request.Budget.BudgetHolder.FirstName + ",<br /><br />" +
                           "The Catering Request form below has been <b>REJECTED</b> by " + user.Initials + ". Please find the details below and link to the portal where you can view the request.<br /><br />" +
                           "<table>" +
                           "<tbody>" +
                           "<tr>" +
                           "<th align=\"left\">Rejection Reason</th>" +
                           "<td>" + rejectionNotes + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Event</th>" +
                           "<td>" + request.Event + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Dates</th>" +
                           "<td>" + dateListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Location</th>" +
                           "<td>" + request.EventLocation + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Notes</th>" +
                           "<td>" + request.Notes + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Budget</th>" +
                           "<td>" + budgetEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Items</th>" +
                           "<td>" + itemListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Bespoke Items</th>" +
                           "<td>" + newItemListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Cost</th>" +
                           "<td>" + string.Format("{0:C}", totalCost) + "</td>" +
                           "</tr>" +
                           "</tbody>" +
                           "</table><br />" +
                           "<a href=\"" + baseUrl + "Catering/Edit/" + request.Id + "\">View Request in Portal</a><br /><br />" +
                           "Many thanks.<br /><br /><br />" +
                           "Please email twkchan@kes.school if you have any issues.";
                messageA.Body = bodyA;
                try
                {
                    error = new SendEmailDKIM().Send(messageA);
                }
                catch (Exception e)
                {
                    error = e;
                }
                var auditRequestEmailA = new AuditRequest()
                {
                    User = user,
                    Request = request,
                    DateTime = DateTime.Now,
                    Action = "Rejection Email",
                    Description = "Email sent to " + request.Budget.BudgetHolder.Initials + " for confirmation of rejection as Budget Holder."
                };
                _context.AuditRequests.Add(auditRequestEmailA);
                _context.SaveChanges();
                var emailAuditA = new EmailAudit()
                {
                    ToEmail = to.Address,
                    ToName = to.DisplayName,
                    FromEmail = from.Address,
                    FromName = from.DisplayName,
                    Subject = messageA.Subject,
                    Body = messageA.Body,
                    SubmissionDate = DateTime.Now,
                    SubmittedBy = user
                };
                var dbEmailAuditA = _context.EmailAudits.Add(emailAuditA);
                _context.SaveChanges();
                foreach (var address in messageA.CC)
                {
                    var emailCCAudit = new EmailCCAudit()
                    {
                        CCEmail = address.Address,
                        CCName = address.DisplayName,
                        Email = dbEmailAuditA
                    };
                    _context.EmailCCAudits.Add(emailCCAudit);
                    _context.SaveChanges();
                }
            }
            if (approval.Level != "Submitted")
            {
                var sodexoRoles = _context.ServiceUsersRolesLinks
                    .Where(r => (r.Role.Role == "Sodexo"|| r.Role.Role == "Holroyd Howe") && r.Active == true)
                    .Include(r => r.User);
                var sodexoUsers = _context.ServiceUsers.Where(u => u.ActiveUser == true);
                var query = from u in sodexoUsers
                            join r in sodexoRoles
                                on u.Id equals r.User.Id
                            select u;
                var sodexo = query.ToList();
                var messageB = new MailMessage()
                {
                    From = from,
                    Subject = "Catering Request REJECTED",
                    IsBodyHtml = true
                };
                foreach (var member in sodexo)
                {
                    messageB.To.Add(new MailAddress(member.Email, member.FullName));
                }
                var bodyB = "Dear Catering Department,<br /><br />" +
                           "The Catering Request form below has been <b>REJECTED</b> by " + user.Initials + ". Please find the details below and link to the portal where you can view the request.<br /><br />" +
                           "<table>" +
                           "<tbody>" +
                           "<tr>" +
                           "<th align=\"left\">Rejection Reason</th>" +
                           "<td>" + rejectionNotes + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Event</th>" +
                           "<td>" + request.Event + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Dates</th>" +
                           "<td>" + dateListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Location</th>" +
                           "<td>" + request.EventLocation + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Notes</th>" +
                           "<td>" + request.Notes + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Budget</th>" +
                           "<td>" + budgetEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Items</th>" +
                           "<td>" + itemListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Bespoke Items</th>" +
                           "<td>" + newItemListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Cost</th>" +
                           "<td>" + string.Format("{0:C}", totalCost) + "</td>" +
                           "</tr>" +
                           "</tbody>" +
                           "</table><br />" +
                           "<a href=\"" + baseUrl + "Catering/Edit/" + request.Id + "\">View Request in Portal</a><br /><br />" +
                           "Many thanks.<br /><br /><br />" +
                           "Please email twkchan@kes.school if you have any issues.";
                messageB.Body = bodyB;
                try
                {
                    error = new SendEmailDKIM().Send(messageB);
                }
                catch (Exception e)
                {
                    error = e;
                }
                var auditRequestEmailB = new AuditRequest()
                {
                    User = user,
                    Request = request,
                    DateTime = DateTime.Now,
                    Action = "Rejection Email",
                    Description = "Email sent to Holroyd Howe for confirmation of rejection."
                };
                _context.AuditRequests.Add(auditRequestEmailB);
                _context.SaveChanges();
                var emailAuditB = new EmailAudit()
                {
                    ToEmail = messageB.To.First().Address,
                    ToName = messageB.To.First().DisplayName,
                    FromEmail = from.Address,
                    FromName = from.DisplayName,
                    Subject = messageB.Subject,
                    Body = messageB.Body,
                    SubmissionDate = DateTime.Now,
                    SubmittedBy = user
                };
                var dbEmailAuditB = _context.EmailAudits.Add(emailAuditB);
                _context.SaveChanges();
                foreach (var address in messageB.To)
                {
                    if (address != messageB.To.First())
                    {
                        var emailCCAudit = new EmailCCAudit()
                        {
                            CCEmail = address.Address,
                            CCName = address.DisplayName,
                            Email = dbEmailAuditB
                        };
                        _context.EmailCCAudits.Add(emailCCAudit);
                        _context.SaveChanges();
                    }
                }
                foreach (var address in messageB.CC)
                {
                    var emailCCAudit = new EmailCCAudit()
                    {
                        CCEmail = address.Address,
                        CCName = address.DisplayName,
                        Email = dbEmailAuditB
                    };
                    _context.EmailCCAudits.Add(emailCCAudit);
                    _context.SaveChanges();
                }
            }
            if (approval.Level != "Submitted" && (approval.Level != "Sodexo Approved" || approval.Level != "Holroyd Howe Approved" ) && approval.Level != "Budget Holder Approved")
            {
                var messageC = new MailMessage()
                {
                    From = from,
                    Subject = "Catering Request REJECTED",
                    IsBodyHtml = true
                };
                var financeRoles = _context.ServiceUsersRolesLinks
                    .Where(r => r.Role.Role == "Finance" && r.Active == true)
                    .Include(r => r.User);
                var financeUsers = _context.ServiceUsers.Where(u => u.ActiveUser == true);
                var query = from u in financeUsers
                            join r in financeRoles
                                on u.Id equals r.User.Id
                            select u;
                var finances = query.ToList();
                foreach (var finance in finances)
                {
                    messageC.To.Add(new MailAddress(finance.Email, finance.FullName));
                }
                var bodyC = "Dear Finance Department,<br /><br />" +
                           "The Catering Request form below has been <b>REJECTED</b> by " + user.Initials + ". Please find the details below and link to the portal where you can view the request.<br /><br />" +
                           "<table>" +
                           "<tbody>" +
                           "<tr>" +
                           "<th align=\"left\">Rejection Reason</th>" +
                           "<td>" + rejectionNotes + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Event</th>" +
                           "<td>" + request.Event + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Dates</th>" +
                           "<td>" + dateListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Location</th>" +
                           "<td>" + request.EventLocation + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Notes</th>" +
                           "<td>" + request.Notes + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Budget</th>" +
                           "<td>" + budgetEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Items</th>" +
                           "<td>" + itemListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Bespoke Items</th>" +
                           "<td>" + newItemListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Cost</th>" +
                           "<td>" + string.Format("{0:C}", totalCost) + "</td>" +
                           "</tr>" +
                           "</tbody>" +
                           "</table><br />" +
                           "<a href=\"" + baseUrl + "Catering/Edit/" + request.Id + "\">View Request in Portal</a><br /><br />" +
                           "Many thanks.<br /><br /><br />" +
                           "Please email twkchan@kes.school if you have any issues.";
                messageC.Body = bodyC;
                try
                {
                    error = new SendEmailDKIM().Send(messageC);
                }
                catch (Exception e)
                {
                    error = e;
                }
                var auditRequestEmailC = new AuditRequest()
                {
                    User = user,
                    Request = request,
                    DateTime = DateTime.Now,
                    Action = "Rejection Email",
                    Description = "Email sent to Finance Department for confirmation of rejection."
                };
                _context.AuditRequests.Add(auditRequestEmailC);
                _context.SaveChanges();
                var emailAuditC = new EmailAudit()
                {
                    ToEmail = messageC.To.First().Address,
                    ToName = messageC.To.First().DisplayName,
                    FromEmail = from.Address,
                    FromName = from.DisplayName,
                    Subject = messageC.Subject,
                    Body = messageC.Body,
                    SubmissionDate = DateTime.Now,
                    SubmittedBy = user
                };
                var dbEmailAuditC = _context.EmailAudits.Add(emailAuditC);
                _context.SaveChanges();
                foreach (var address in messageC.To)
                {
                    if (address != messageC.To.First())
                    {
                        var emailCCAudit = new EmailCCAudit()
                        {
                            CCEmail = address.Address,
                            CCName = address.DisplayName,
                            Email = dbEmailAuditC
                        };
                        _context.EmailCCAudits.Add(emailCCAudit);
                        _context.SaveChanges();
                    }
                }
                foreach (var address in messageC.CC)
                {
                    var emailCCAudit = new EmailCCAudit()
                    {
                        CCEmail = address.Address,
                        CCName = address.DisplayName,
                        Email = dbEmailAuditC
                    };
                    _context.EmailCCAudits.Add(emailCCAudit);
                    _context.SaveChanges();
                }
            }
            if (error.Message != "Exception of type 'System.Exception' was thrown.")
            {
                throw error;
            }
            return RedirectToAction("Index", "Catering");
        }
        
        [HttpGet]
        public ActionResult Delete(int id)
        {
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var roleLinks = _context.ServiceUsersRolesLinks
                .Include(r => r.User)
                .Include(r => r.Role)
                .Where(r => r.User.Id == user.Id && r.Active == true);
            var request = _context.CateringRequests
                .Include(r => r.Approval)
                .Include(r => r.Budget)
                .Include(r => r.Budget.BudgetHolder)
                .Include(r => r.Budget.Nominal)
                .Include(r => r.Budget.Department)
                .Include(r => r.SubmittedBy)
                .FirstOrDefault(r => r.Id == id);
            if (roleLinks.Any(l => l.Role.Role == "Admin") | (request.Approval.Level == "Draft" && request.SubmittedBy.Id == user.Id))
            {
                var dates = _context.RequestDates
                    .Where(d => d.Request.Id == id)
                    .ToList();
                var requestItems = _context.RequestItems
                    .Include(i => i.Item)
                    .Include(i => i.Item.ItemType)
                    .Include(i => i.Request)
                    .Where(i => i.Request.Id == id)
                    .ToList();
                var requestNewItems = _context.RequestNewItems
                    .Include(i => i.Request)
                    .Where(i => i.Request.Id == id)
                    .ToList();
                var rejectRequests = new RejectRequestViewModel()
                {
                    Request = request,
                    RequestDates = dates,
                    RequestItems = requestItems,
                    RequestNewItems = requestNewItems
                };
                return View(rejectRequests);
            }
            return RedirectToAction("Index", "Catering");
        }
        
        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Delete(int id, string delete)
        {
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var roleLinks = _context.ServiceUsersRolesLinks
                .Include(r => r.User)
                .Include(r => r.Role)
                .Where(r => r.User.Id == user.Id && r.Active == true);
            var dbRequest = _context.CateringRequests.Include(r => r.Approval).FirstOrDefault(r => r.Id == id);
            if (dbRequest != null && (roleLinks.Any(l => l.Role.Role == "Admin") | (dbRequest.Approval.Level == "Draft" && dbRequest.SubmittedBy.Id == user.Id)))
            {
                var dbRequestAudits = _context.AuditRequests.Where(a => a.Request.Id == id);
                if (dbRequestAudits.Count() > 0)
                {
                    foreach (var dbRequestAudit in dbRequestAudits)
                    {
                        _context.AuditRequests.Remove(dbRequestAudit);
                    }
                }

                var dbRequestItems = _context.RequestItems.Where(i => i.Request.Id == id);
                if (dbRequestItems.Count() > 0)
                {
                    foreach (var dbRequestItem in dbRequestItems)
                    {
                        _context.RequestItems.Remove(dbRequestItem);
                    }
                }

                var dbRequestNewItems = _context.RequestNewItems.Where(i => i.Request.Id == id);
                if (dbRequestNewItems.Count() > 0)
                {
                    foreach (var dbRequestNewItem in dbRequestNewItems)
                    {
                        _context.RequestNewItems.Remove(dbRequestNewItem);
                    }
                }

                var dbRequestDates = _context.RequestDates.Where(d => d.Request.Id == id);
                if (dbRequestDates.Count() > 0)
                {
                    foreach (var date in dbRequestDates)
                    {
                        _context.RequestDates.Remove(date);
                    }
                }

                _context.CateringRequests.Remove(dbRequest);
                _context.SaveChanges();
            }
            return RedirectToAction("Index", "Catering");
        }

        public ActionResult Copy(int id)
        {
            var request = _context.CateringRequests
                .Include(r => r.Approval)
                .Include(r => r.Budget)
                .Include(r => r.Budget.BudgetHolder)
                .Include(r => r.Budget.Nominal)
                .Include(r => r.Budget.Department)
                .Include(r => r.SubmittedBy)
                .FirstOrDefault(r => r.Id == id);
            if (request != null)
            {
                var username = User.Identity.GetUserName();
                var user = _context.ServiceUsers.Single(u => u.Email == username);
                var roleLinks = _context.ServiceUsersRolesLinks
                    .Include(l => l.Role)
                    .Where(r => r.User.Id == user.Id && r.Active == true);
                var userGroups = _context.ServiceUsersGroupsLinks
                     .Include(g => g.ServiceUserGroup)
                     .Include(g => g.ServiceUser)
                     .Where(g => g.ServiceUser.Id == request.SubmittedBy.Id)
                     .GroupBy(g => g.ServiceUserGroup)
                     .Select(g => g.Key)
                     .ToList();
                var allGroups = _context.ServiceUsersGroupsLinks
                    .Include(g => g.ServiceUserGroup)
                    .Include(g => g.ServiceUser)
                    .ToList();
                var gQuery = from g in allGroups
                             join u in userGroups
                             on g.ServiceUserGroup.Id equals u.Id
                             select g;
                var groupsLink = gQuery.ToList();
                var submitRole = groupsLink.Any(g => g.ServiceUser.Id == user.Id);
                ViewBag.SubmitRole = submitRole;
                var sodexoRoles = _context.ServiceUsersRolesLinks
                    .Where(r => (r.Role.Role == "Sodexo" || r.Role.Role == "Holroyd Howe") && r.Active == true)
                    .Include(r => r.User);
                var sodexoUsers = _context.ServiceUsers.Where(u => u.ActiveUser == true);
                var querySodexo = from u in sodexoUsers
                                  join r in sodexoRoles
                                      on u.Id equals r.User.Id
                                  select u;
                var sodexo = querySodexo.ToList();
                var adminRoles = _context.ServiceUsersRolesLinks
                    .Where(r => r.Role.Role == "Admin" && r.Active == true)
                    .Include(r => r.User);
                var adminUsers = _context.ServiceUsers.Where(u => u.ActiveUser == true);
                var queryAdmin = from u in adminUsers
                                 join r in adminRoles
                       on u.Id equals r.User.Id
                                 select u;
                var admin = queryAdmin.ToList();
                if (request.SubmittedBy == user | request.Budget.BudgetHolder == user | sodexo.Contains(user) | admin.Contains(user) | submitRole)
                {
                    var requestItems = _context.RequestItems
                        .Include(i => i.Item)
                        .Include(i => i.Item.ItemType)
                        .Where(i => i.Request.Id == id)
                        .ToList();
                    var requestNewItems = _context.RequestNewItems
                        .Where(i => i.Request.Id == id)
                        .ToList();
                    var requestDates = _context.RequestDates
                        .Where(d => d.Request.Id == id)
                        .ToList();
                    var nominals = new List<SelectListItem>();
                    var departments = new List<SelectListItem>();
                    var budgets = new List<SelectListItem>();
                    if (roleLinks.Any(l => l.Role.Role == "Admin" | l.Role.Role == "Finance" | l.Role.Role == "Bursar" | l.Role.Role == "Sodexo" | l.Role.Role == "Holroyd Howe" ))
                    {
                        nominals.AddRange(
                                _context.Budgets
                                .Include(b => b.Nominal)
                                .Include(b => b.Department)
                                .Where(b => b.InUse == true && b.Nominal.InUse == true && (b.Department == null | b.Department.InUse == true))
                                .GroupBy(b => b.Nominal)
                                .Select(b => new SelectListItem { Text = b.Key.Description, Value = b.Key.Id.ToString() })
                                .ToList()
                            );
                        departments.AddRange(
                                _context.Budgets
                                .Include(b => b.Nominal)
                                .Include(b => b.Department)
                                .Where(b => b.InUse == true && b.Nominal.InUse == true && (b.Department.InUse == true))
                                .GroupBy(b => b.Department)
                                .Select(b => new SelectListItem { Text = b.Key.Description, Value = b.Key.Id.ToString() })
                                .ToList()
                            );
                        budgets.AddRange(
                                _context.Budgets
                                .Include(b => b.Nominal)
                                .Include(b => b.Department)
                                .Where(b => b.InUse == true && b.Nominal.InUse == true && (b.Department == null | b.Department.InUse == true))
                                .Select(b => new SelectListItem { Text = b.Department != null ? b.Nominal.Description + " " + b.Department.Description : b.Nominal.Description, Value = b.Id.ToString() })
                                .ToList()
                            );
                    }
                    else
                    {
                        var budgetRestrictions = _context.BudgetRestictions
                            .Include(r => r.Budget)
                            .Include(r => r.Budget.Nominal)
                            .Include(r => r.Budget.Department)
                            .Include(r => r.User)
                            .Where(r => r.User.Id == user.Id)
                            .ToList();
                        var allBudgets = _context.Budgets
                            .Include(b => b.Nominal)
                            .Include(b => b.Department)
                            .Include(b => b.BudgetHolder)
                            .Where(b => b.InUse && b.Nominal.InUse && (b.Department == null | b.Department.InUse))
                            .ToList();
                        nominals.AddRange(
                                allBudgets
                                .Where(b => (b.Restricted && budgetRestrictions.Any(r => r.Budget.Id == b.Id)) | !b.Restricted | b.BudgetHolder.Id == user.Id)
                                .GroupBy(b => b.Nominal)
                                .Select(b => new SelectListItem { Text = b.Key.Description, Value = b.Key.Id.ToString() })
                                .ToList()
                            );
                        departments.AddRange(
                                allBudgets
                                .Where(b => (b.Department != null && (b.Restricted && budgetRestrictions.Any(r => r.Budget.Id == b.Id)) | !b.Restricted | b.BudgetHolder.Id == user.Id))
                                .GroupBy(b => b.Department)
                                .Select(b => new SelectListItem { Text = b.Key.Description, Value = b.Key.Id.ToString() })
                                .ToList()
                            );
                        budgets.AddRange(
                                allBudgets
                                .Where(b => (b.Restricted && budgetRestrictions.Any(r => r.Budget.Id == b.Id)) | !b.Restricted | b.BudgetHolder.Id == user.Id)
                                .Select(b => new SelectListItem { Text = b.Department != null ? b.Nominal.Description + " " + b.Department.Description : b.Nominal.Description, Value = b.Id.ToString() })
                                .ToList()
                            );
                    }
                    var editRequest = new EditRequestViewModel()
                    {
                        Request = request,
                        RequestDates = requestDates,
                        Nominals = nominals,
                        Departments = departments,
                        Budgets = budgets,
                        Items = _context.Items
                            .Select(i => new SelectListItem { Text = i.Description, Value = i.Id.ToString() })
                            .ToList(),
                        BudgetList = _context.Budgets
                            .Include(b => b.Nominal)
                            .Include(b => b.Department)
                            .Where(b => b.InUse == true)
                            .ToList(),
                        ItemList = _context.Items
                            .Include(i => i.ItemType)
                            .ToList(),
                        NominalId = request.Budget.Nominal.Id.ToString()
                    };
                    if (request.Budget.Department != null)
                    {
                        editRequest.DepartmentId = request.Budget.Department.Id.ToString();
                    }
                    string role;
                    if (admin.Contains(user))
                    {
                        role = "Admin";
                    }
                    else if (sodexo.Contains(user))
                    {
                        /*
                         role = "Sodexo";
                         */ 
                        role = "Holroyd Howe";
                    }
                    else if (request.Budget.BudgetHolder == user)
                    {
                        role = "BudgetHolder";
                    }
                    else
                    {
                        role = "User";
                    }
                    editRequest.Role = role;
                    if (requestItems != null)
                    {
                        editRequest.RequestItems = requestItems;
                    }
                    if (requestNewItems != null)
                    {
                        editRequest.RequestNewItems = requestNewItems;
                    }

                    return View(editRequest);
                }
            }
            return RedirectToAction("Index", "Home");
        }

        
        [UserRolesAuthorisation("Admin", "Finance", "Sodexo", "Holroyd Howe")]
        public ActionResult Reports()
        {
            var username = User.Identity.GetUserName();
            var userId = _context.ServiceUsers.Single(u => u.Email == username).Id;
            var finance = _context.ServiceUsersRolesLinks
                .Include(l => l.Role)
                .Include(l => l.User)
                .Where(l => (l.Role.Role == "Finance" | l.Role.Role == "Admin") && l.Active)
                .ToList();
            var isFinance = finance.Any(f => f.User.Id == userId);
            return View(isFinance);
        }

        
         [UserRolesAuthorisation("Admin", "Finance", "Sodexo", "Holroyd Howe")]
        
        public ActionResult Orders(DateTime? startDateTime, DateTime? endDateTime)
        {
            if (startDateTime == null)
            {
                startDateTime = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-1);
            }
            if (endDateTime == null)
            {
                var endcheck = (DateTime)startDateTime;
                endDateTime = endcheck.AddMonths(1).AddHours(-1);
                if (endDateTime < startDateTime)
                {
                    endDateTime = DateTime.Today;
                }
            }
            var orders = _context.RequestItems
                .Include(r => r.Item)
                .Include(r => r.Request)
                .Include(r => r.Request.SubmittedBy)
                .Include(r => r.Request.Approval)
                .Include(r => r.Request.Budget)
                .Include(r => r.Request.Budget.Nominal)
                .Include(r => r.Request.Budget.Department)
                .ToList();
            var newPreOrders = _context.RequestNewItems
                .Include(r => r.Request)
                .Include(r => r.Request.SubmittedBy)
                .Include(r => r.Request.Approval)
                .Include(r => r.Request.Budget)
                .Include(r => r.Request.Budget.Nominal)
                .Include(r => r.Request.Budget.Department)
                .ToList();
            if (newPreOrders.Count() > 0)
            {
                var newOrders = newPreOrders
                .Select(r => new RequestItem { Item = new Item { Description = r.Description, PupilPrice = r.PupilPrice, StaffPrice = r.StaffPrice }, PupilPrice = r.PupilPrice, StaffPrice = r.StaffPrice, PupilNumber = r.PupilNumber, StaffNumber = r.StaffNumber, Request = r.Request })
                .ToList();
                orders.AddRange(newOrders);
            }
            var dates = _context.RequestDates
                .Include(d => d.Request)
                .ToList();
            var query = from o in orders
                        join d in dates on o.Request.Id equals d.Request.Id
                        where d.EventStartDateTime >= startDateTime && d.EventStartDateTime <= endDateTime
                        orderby o.Request.EventStartDateTime
                        select new OrderItemDate()
                        {
                            RequestItem = o,
                            RequestDate = d.EventStartDateTime
                        };
            var items = query.ToList();
            var ordersVM = new CateringOrdersViewModel()
            {
                Items = items,
                StartDateTime = (DateTime)startDateTime,
                EndDateTime = (DateTime)endDateTime
            };
            return View(ordersVM);
        }

        [UserRolesAuthorisation("Admin", "Finance")]
        public ActionResult OrdersFinance(DateTime? startDateTime, DateTime? endDateTime)
        {
            if (startDateTime == null)
            {
                startDateTime = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-1);
            }
            if (endDateTime == null)
            {
                var endcheck = (DateTime)startDateTime;
                endDateTime = endcheck.AddMonths(1).AddHours(-1);
                if (endDateTime < startDateTime)
                {
                    endDateTime = DateTime.Today;
                }
            }
            var requestItems = new List<RequestItem>();
            var orders = _context.RequestItems
                .Include(r => r.Item)
                .Include(r => r.Request)
                .Include(r => r.Request.SubmittedBy)
                .Include(r => r.Request.Approval)
                .Include(r => r.Request.Budget)
                .Include(r => r.Request.Budget.BudgetHolder)
                .Include(r => r.Request.Budget.Nominal)
                .Include(r => r.Request.Budget.Department)
                .ToList();
            var newPreOrders = _context.RequestNewItems
                .Include(r => r.Request)
                .Include(r => r.Request.SubmittedBy)
                .Include(r => r.Request.Approval)
                .Include(r => r.Request.Budget)
                .Include(r => r.Request.Budget.BudgetHolder)
                .Include(r => r.Request.Budget.Nominal)
                .Include(r => r.Request.Budget.Department)
                .ToList();
            if (newPreOrders.Count() > 0)
            {
                var newOrders = newPreOrders
                    .Select(r => new RequestItem { Item = new Item { Description = r.Description, PupilPrice = r.PupilPrice, StaffPrice = r.StaffPrice }, PupilPrice = r.PupilPrice, StaffPrice = r.StaffPrice, PupilNumber = r.PupilNumber, StaffNumber = r.StaffNumber, Request = r.Request })
                    .ToList();
                orders.AddRange(newOrders);
            }
            requestItems.AddRange(orders);
            var cateringRequests = new List<RequestTotalViewModel>();
            var dates = _context.RequestDates
                    .Include(d => d.Request)
                    .Include(r => r.Request.SubmittedBy)
                    .Include(r => r.Request.Approval)
                    .Include(r => r.Request.Budget)
                    .Include(r => r.Request.Budget.BudgetHolder)
                    .Include(r => r.Request.Budget.Nominal)
                    .Include(r => r.Request.Budget.Department)
                    .Where(d => d.EventStartDateTime >= startDateTime && d.EventStartDateTime <= endDateTime)
                    .ToList();
            //cateringRequests.AddRange(
            //        requestItems
            //            .GroupBy(r => r.Request)
            //            .Select(r => new RequestTotalViewModel() { Request = r.Key, ItemsCost = (r.Sum(s => s.Cost) - (_context.RequestItems.Include(i => i.Item).Include(i => i.Request).Where(i => i.Request.Id == r.Key.Id).Any(i => i.Item.Description == "Packed Lunch") ? r.Key.PupilsHotMeals * 1.36f : 0)) * dates.Where(d => d.Request.Id == r.Key.Id).Count(), LabourCost = r.Key.StaffCost * dates.Where(d => d.Request.Id == r.Key.Id).Count(), TotalCost = (r.Sum(s => s.Cost) + r.Key.StaffCost - (_context.RequestItems.Include(i => i.Item).Include(i => i.Request).Where(i => i.Request.Id == r.Key.Id).Any(i => i.Item.Description == "Packed Lunch") ? r.Key.PupilsHotMeals * 1.36f : 0)) * dates.Where(d => d.Request.Id == r.Key.Id).Count() })
            //            .ToList()
            //    );
            var query = from o in orders
                        join d in dates on o.Request.Id equals d.Request.Id
                        group o by d into ed
                        select new RequestTotalViewModel()
                        {
                            Request = ed.Key.Request,
                            ItemsCost = ed.Sum(i => i.Cost) - (_context.RequestItems.Include(ii => ii.Item).Include(ii => ii.Request).Where(ii => ii.Request.Id == ed.Key.Request.Id).Any(ii => ii.Item.Description == "Packed Lunch") ? ed.Key.Request.PupilsHotMeals * 1.36f : 0),
                            LabourCost = ed.Key.Request.StaffCost,
                            TotalCost = ed.Sum(i => i.Cost) - (_context.RequestItems.Include(ii => ii.Item).Include(ii => ii.Request).Where(ii => ii.Request.Id == ed.Key.Request.Id).Any(ii => ii.Item.Description == "Packed Lunch") ? ed.Key.Request.PupilsHotMeals * 1.36f : 0) + ed.Key.Request.StaffCost,
                            EventDate = ed.Key.EventStartDateTime
                        };
            var items = query.ToList();
            var vm = new CateringOrdersFinanceViewModel()
            {
                Requests = items,
                StartDateTime = (DateTime)startDateTime,
                EndDateTime = (DateTime)endDateTime
            };

            return View(vm);
        }

        public ActionResult CreateNext(CateringRequest request)
        {
            return View(request);
        }

        [ValidateAntiForgeryToken]
        public ActionResult GoToFacilities(CateringRequest request)
        {
            return RedirectToAction("Create", "Facilities", request);
        }

        public ActionResult Cancel(int id)
        {
            var requestDb = _context.CateringRequests
                .Include(r => r.SubmittedBy)
                .Include(r => r.Approval)
                .Include(r => r.Budget)
                .Include(r => r.Budget.BudgetHolder)
                .Single(r => r.Id == id);
            var approval = requestDb.Approval.Level;
            requestDb.Approval = _context.Approvals.FirstOrDefault(a => a.Level == "Cancelled");
            _context.SaveChanges();
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            Exception error = new Exception();
            if (approval != "Not Approved" && approval != "Cancelled")
            {
                var datesDb = _context.RequestDates
                    .Include(d => d.Request)
                    .Where(a => a.Request.Id == id)
                    .ToList();
                string dateListEmail = "<table><thead><tr><th align=\"left\">Event</th><th align=\"left\">Start</th><th align=\"left\">End</th></tr></thead><tbody>";
                foreach (var d in datesDb)
                {
                    dateListEmail = dateListEmail + "<tr><td align=\"left\">" + d.Event +
                                    "</td><td align=\"left\">" + d.EventStartDateTime.ToString("dd/MM/yyyy HH:mm") + "</td><td align=\"left\">" +
                                    d.EventEndDateTime.ToString("dd/MM/yyyy HH:mm") + "</td></tr>";
                }
                dateListEmail += "</tbody></table>";
                var to = new List<MailAddress>();
                var cc = new List<MailAddress>();
                string toTitle;
                var sodexoRoles = _context.ServiceUsersRolesLinks
                    .Where(r => (r.Role.Role == "Sodexo" || r.Role.Role == "Holroyd Howe" ) && r.Active == true)
                    .Include(r => r.User);
                var sodexoUsers = _context.ServiceUsers.Where(u => u.ActiveUser == true);
                var query = from u in sodexoUsers
                            join r in sodexoRoles
                                on u.Id equals r.User.Id
                            select u;
                var sodexo = query.ToList();
                foreach (var member in sodexo)
                {
                    to.Add(new MailAddress(member.Email, member.FullName));
                }
                toTitle = "Catering Department";
                if (requestDb.Approval.Level != "Submitted" && requestDb.SubmittedBy.Email != requestDb.Budget.BudgetHolder.Email)
                {
                    cc.Add(new MailAddress(requestDb.Budget.BudgetHolder.Email, requestDb.Budget.BudgetHolder.Initials));
                }
                var from = new MailAddress("kesforms@kesforms.co.uk", "Catering Bookings");
                var reply = new MailAddress(user.Email, user.Initials);
                var message = new MailMessage()
                {
                    From = from,
                    Subject = "Catering Requirement Cancelled",
                    IsBodyHtml = true
                };
                foreach (var too in to)
                {
                    message.To.Add(too);
                }
                cc.Add(new MailAddress(requestDb.SubmittedBy.Email, requestDb.SubmittedBy.Initials));
                foreach (var c in cc)
                {
                    message.CC.Add(c);
                }
                var body = "Dear " + toTitle + ",<br /><br />" +
                           user.FullName +
                           " has cancelled a Catering Request. Please find the details below.<br /><br />" +
                           "<table>" +
                           "<tbody>" +
                           "<tr>" +
                           "<th align=\"left\">Event</th>" +
                           "<td>" + requestDb.Event + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Dates</th>" +
                           "<td>" + dateListEmail + "</td>" +
                           "</tr>" +
                           "</tbody>" +
                           "</table><br /><br />" +
                           "Many thanks.<br /><br /><br />" +
                           "Please email twkchan@kes.school if you have any issues.";
                message.Body = body;
                try
                {
                    error = new SendEmailDKIM().Send(message);
                }
                catch (Exception e)
                {
                    error = e;
                }
                var emailAudit = new EmailAudit()
                {
                    ToEmail = to.First().Address,
                    ToName = to.First().DisplayName,
                    FromEmail = from.Address,
                    FromName = from.DisplayName,
                    Subject = message.Subject,
                    Body = message.Body,
                    SubmissionDate = DateTime.Now,
                    SubmittedBy = user
                };
                var dbEmailAudit = _context.EmailAudits.Add(emailAudit);
                _context.SaveChanges();
                foreach (var address in message.To)
                {
                    if (address.Address != message.To.First().Address)
                    {
                        var emailCCAudit = new EmailCCAudit()
                        {
                            CCEmail = address.Address,
                            CCName = address.DisplayName,
                            Email = dbEmailAudit
                        };
                        _context.EmailCCAudits.Add(emailCCAudit);
                        _context.SaveChanges();
                    }
                }
                foreach (var address in message.CC)
                {
                    var emailCCAudit = new EmailCCAudit()
                    {
                        CCEmail = address.Address,
                        CCName = address.DisplayName,
                        Email = dbEmailAudit
                    };
                    _context.EmailCCAudits.Add(emailCCAudit);
                    _context.SaveChanges();
                }
                var auditRequestBH = new AuditRequest()
                {
                    User = user,
                    Request = requestDb,
                    DateTime = DateTime.Now,
                    Action = "Cancelled",
                    Description = "Booking cancelled"
                };
                _context.AuditRequests.Add(auditRequestBH);
                _context.SaveChanges();
            }
            if (error.Message != "Exception of type 'System.Exception' was thrown.")
            {
                throw error;
            }
            return RedirectToAction("Index", "Catering");
        }

        [UserRolesAuthorisation("Admin")]
        public ActionResult ResendAuthorisation(int cid)
        {
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var request = _context.CateringRequests
                .Include(r => r.Approval)
                .Include(r => r.Budget)
                .Include(r => r.Budget.BudgetHolder)
                .Include(r => r.Budget.Nominal)
                .Include(r => r.Budget.Department)
                .Include(r => r.SubmittedBy)
                .FirstOrDefault(r => r.Id == cid);
            if (request == null)
            {
                throw new Exception();
            }
            var dates = _context.RequestDates
                .Include(d => d.Request)
                .Where(d => d.Request.Id == cid)
                .ToList();
            string dateListEmail = "<table><thead><tr><th align=\"left\">Event</th><th align=\"left\">Start</th><th align=\"left\">End</th></tr></thead><tbody>";
            foreach (var date in dates)
            {
                dateListEmail = dateListEmail + "<tr><td align=\"left\">" + date.Event +
                                "</td><td align=\"left\">" + date.EventStartDateTime.ToString("dd/MM/yyyy HH:mm") + "</td><td align=\"left\">" +
                                date.EventEndDateTime.ToString("dd/MM/yyyy HH:mm") + "</td></tr>";
            }
            dateListEmail += "</tbody></table>";

            var items = _context.RequestItems
                .Include(i => i.Request)
                .Include(i => i.Item)
                .Where(i => i.Request.Id == cid)
                .ToList();
            float totalCost = 0f;
            string itemListEmail = "<table><thead><tr><th align=\"left\">Item</th><th align=\"left\">Pupil Numbers</th><th align=\"left\">Pupil Cost</th><th align=\"left\">Staff Numbers</th><th align=\"left\">Staff Cost</th></tr></thead><tbody>";
            foreach (var item in items)
            {
                totalCost += item.Cost;
                itemListEmail = itemListEmail + "<tr><td align=\"left\">" + item.Item.Description +
                                "</td><td align=\"left\">" + item.PupilNumber + "</td><td align=\"left\">" +
                                string.Format("{0:C}", item.PupilPrice) + "</td><td align=\"left\">" +
                                item.StaffNumber + "</td><td align=\"left\">" +
                                string.Format("{0:C}", item.StaffPrice) + "</td></tr>";
            }
            itemListEmail += "</tbody></table>";

            var newItems = _context.RequestNewItems
                .Include(i => i.Request)
                .Where(i => i.Request.Id == cid)
                .ToList();
            string newItemListEmail = "<table><thead><tr><th align=\"left\">Item</th><th align=\"left\">Pupil Numbers</th><th align=\"left\">Pupil Cost</th><th align=\"left\">Staff Numbers</th><th align=\"left\">Staff Cost</th></tr></thead><tbody>";
            foreach (var item in newItems)
            {
                totalCost += item.Cost;
                newItemListEmail = newItemListEmail + "<tr><td align=\"left\">" + item.Description +
                                "</td><td align=\"left\">" + item.PupilNumber + "</td><td align=\"left\">" +
                                string.Format("{0:C}", item.PupilPrice) + "</td><td align=\"left\">" +
                                item.StaffNumber + "</td><td align=\"left\">" +
                                string.Format("{0:C}", item.StaffPrice) + "</td></tr>";
            }
            newItemListEmail += "</tbody></table>";

            totalCost += request.StaffCost;

            var to = new List<MailAddress>();
            ServiceUser name;
            var role = "";
            if (request.Approval.Level == "Submitted")
            {
                var sodexoRoles = _context.ServiceUsersRolesLinks
                    .Where(r => (r.Role.Role == "Sodexo"|| r.Role.Role == "Holroyd Howe")  && r.Active == true)
                    .Include(r => r.User);
                var sodexoUsers = _context.ServiceUsers.Where(u => u.ActiveUser == true);
                var query = from u in sodexoUsers
                            join r in sodexoRoles
                            on u.Id equals r.User.Id
                            select u;
                var sodexo = query.ToList();
                foreach (var member in sodexo)
                {
                    to.Add(new MailAddress(member.Email, member.FullName));
                }
                name = new ServiceUser()
                {
                    FirstName = "Catering Department",
                    Initials = "Catering"
                };
            }
            else if (request.Approval.Level == "Sodexo Approved" || request.Approval.Level == "Holroyd Howe Approved")
            {
                to.Add(new MailAddress(request.Budget.BudgetHolder.Email, request.Budget.BudgetHolder.FullName));
                var bHIsFinance = _context.ServiceUsersRolesLinks
                    .Include(l => l.Role)
                    .Include(l => l.User)
                    .Where(l => l.Active && l.Role.Role == "Finance")
                    .Any(l => l.User.Id == request.Budget.BudgetHolder.Id);
                if (bHIsFinance)
                {
                    name = new ServiceUser()
                    {
                        FirstName = "Finance"
                    };
                    role += " as Budget Holder";
                    var finaceRoles = _context.ServiceUsersRolesLinks
                        .Include(l => l.Role)
                        .Include(l => l.User)
                        .Where(l => l.Active && l.Role.Role == "Finance" && l.User.Id != request.Budget.BudgetHolder.Id)
                        .ToList();
                    foreach (var finance in finaceRoles.GroupBy(f => f.User).Select(f => f.Key).ToList())
                    {
                        to.Add(new MailAddress(finance.Email, finance.FullName));
                    }
                }
                else
                {
                    name = request.Budget.BudgetHolder;
                    role += " as Budget Holder";
                }
            }
            else if (request.Approval.Level == "Budget Holder Approved")
            {
                var finance = _context.ServiceUsersRolesLinks
                    .Include(l => l.User)
                    .Include(l => l.Role)
                    .Where(l => l.Active && l.Role.Role == "Finance")
                    .ToList();
                foreach (var member in finance)
                {
                    to.Add(new MailAddress(member.User.Email, member.User.Initials));
                }
                name = new ServiceUser()
                {
                    FirstName = "Finance Department",
                    Initials = "Finance"
                };
                role += " as the Finance Department";
            }
            else
            {
                var bursar = _context.ServiceUsersRolesLinks
                    .Include(l => l.User)
                    .Include(l => l.Role)
                    .FirstOrDefault(l => l.Active && l.Role.Role == "Bursar");
                to.Add(new MailAddress(bursar.User.Email, bursar.User.FullName));
                name = bursar.User;
                role += " as Bursar";
            }
            var from = new MailAddress("kesforms@kesforms.co.uk", "Catering Request");
            var message = new MailMessage()
            {
                From = from,
                Subject = "Catering Request to Approve",
                IsBodyHtml = true
            };
            foreach (var too in to)
            {
                message.To.Add(too);
            }
            var baseUrl = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81", "");
            string budgetEmail;
            if (request.Budget.Department == null)
            {
                budgetEmail = request.Budget.Nominal.Description;
            }
            else
            {
                budgetEmail = request.Budget.Nominal.Description + " - " + request.Budget.Department.Description;
            }
            var body = "Dear " + name.FirstName + ",<br /><br />" +
                       request.SubmittedBy.FullName +
                       " has submitted a Catering Request form for your approval" + role + ". Please find the details below and link to the portal where you can choose to authorise the request.<br /><br />" +
                       "<table>" +
                       "<tbody>" +
                       "<tr>" +
                       "<th align=\"left\">Event</th>" +
                       "<td>" + request.Event + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Dates</th>" +
                       "<td>" + dateListEmail + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Location</th>" +
                       "<td>" + request.EventLocation + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Notes</th>" +
                       "<td>" + request.Notes + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Budget</th>" +
                       "<td>" + budgetEmail + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Items</th>" +
                       "<td>" + itemListEmail + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Bespoke Items</th>" +
                       "<td>" + newItemListEmail + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Cost</th>" +
                       "<td>" + string.Format("{0:C}", totalCost) + "</td>" +
                       "</tr>" +
                       "</tbody>" +
                       "</table><br />" +
                       "<a href=\"" + baseUrl + "Catering/Edit/" + cid + "\">View Request in Portal</a><br /><br />" +
                       "Many thanks.<br /><br /><br />" +
                       "Please email twkchan@kes.school if you have any issues.";
            message.Body = body;
            Exception error = new Exception();
            try
            {
                error = new SendEmailDKIM().Send(message);
            }
            catch (Exception e)
            {
                error = e;
                var file = DateTime.Now.ToString("dd_MM_yyyy_HH_mm_ss");
                var path = Server.MapPath("~/App_Data/" + file + ".txt");
                using (StreamWriter output = new StreamWriter(path))
                {
                    output.WriteLine(message.Body);
                    output.WriteLine();
                    output.WriteLine(e.Message);
                }
            }
            var emailAudit = new EmailAudit()
            {
                ToEmail = to.First().Address,
                ToName = to.First().DisplayName,
                FromEmail = from.Address,
                FromName = from.DisplayName,
                Subject = message.Subject,
                Body = message.Body,
                SubmissionDate = DateTime.Now,
                SubmittedBy = user
            };
            var dbEmailAudit = _context.EmailAudits.Add(emailAudit);
            _context.SaveChanges();
            foreach (var address in message.To)
            {
                if (address.Address != to.First().Address)
                {
                    var emailCCAudit = new EmailCCAudit()
                    {
                        CCEmail = address.Address,
                        CCName = address.DisplayName,
                        Email = dbEmailAudit
                    };
                    _context.EmailCCAudits.Add(emailCCAudit);
                    _context.SaveChanges();
                }
            }
            foreach (var address in message.CC)
            {
                var emailCCAudit = new EmailCCAudit()
                {
                    CCEmail = address.Address,
                    CCName = address.DisplayName,
                    Email = dbEmailAudit
                };
                _context.EmailCCAudits.Add(emailCCAudit);
                _context.SaveChanges();
            }
            if (error.Message != "Exception of type 'System.Exception' was thrown.")
            {
                throw error;
            }
            return RedirectToAction("Index", "Catering", new { message = "Email" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SaveDraft(FormCollection form)
        {
            var dates = JsonConvert.DeserializeObject<List<FormDate>>(form["DraftRequestDates"]);
            var items = JsonConvert.DeserializeObject<List<FormItem>>(form["DraftItems"]);
            var newitems = JsonConvert.DeserializeObject<List<FormNewItem>>(form["DraftNewItems"]);
            Budget budget;
            if (form["DraftNominal"].Length > 0)
            {
                var nominalId = Int32.Parse(form["DraftNominal"]);
                var nominal = _context.Nominals.FirstOrDefault(n => n.Id == nominalId);
                var budgets = _context.Budgets
                        .Include(b => b.BudgetHolder)
                        .Include(b => b.Nominal)
                        .Where(b => b.Nominal.Id == nominal.Id)
                        .ToList();
                if (form["DraftDepartment"].Length > 0)
                {
                    var departmentId = Int32.Parse(form["DraftDepartment"]);
                    var department = _context.Departments.FirstOrDefault(d => d.Id == departmentId);
                    budget = _context.Budgets
                        .Include(b => b.BudgetHolder)
                        .Include(b => b.Nominal)
                        .FirstOrDefault(b => b.Nominal.Id == nominal.Id && b.Department.Id == department.Id);
                }
                else if (budgets.Count == 1)
                {
                    budget = _context.Budgets
                        .Include(b => b.BudgetHolder)
                        .Include(b => b.Nominal)
                        .FirstOrDefault(b => b.Nominal.Id == nominal.Id);
                }
                else
                {
                    budget = _context.Budgets
                        .FirstOrDefault(b => b.Nominal == null);
                }
            }
            else
            {
                budget = _context.Budgets
                    .FirstOrDefault(b => b.Nominal == null);
            }
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var roleLinks = _context.ServiceUsersRolesLinks
                .Include(r => r.User)
                .Include(r => r.Role)
                .Where(r => r.User.Id == user.Id && r.Active == true);
            var approval = _context.Approvals.FirstOrDefault(a => a.Level == "Draft");
            int pupilHotMeal;
            int pupilsattending;
            int staffattending;
            var request = new CateringRequest()
            {
                Event = form["DraftReference"],
                PupilsAttending = Int32.TryParse(form["DraftPupilsAttending"], out pupilsattending) ? pupilsattending : 0,
                StaffAttending = Int32.TryParse(form["DraftStaffAttending"], out staffattending) ? staffattending : 0,
                EventLocation = form["DraftLocation"],
                LabourRequired = bool.Parse(form["DraftLabour"]),
                StaffLabourRequirements = "",
                StaffCost = 0f,
                Notes = form["DraftNotes"],
                ReplacingHotMeal = bool.Parse(form["DraftHotMeals"]),
                PupilsHotMeals = Int32.TryParse(form["DraftHotMealsNo"], out pupilHotMeal) ? pupilHotMeal : 0,
                Budget = budget,
                Approval = approval,
                SubmittedBy = user,
                SubmissionDateTime = DateTime.Now,
                BudgetNotes = form["DraftBudgetNotes"]
            };
            var dbRequest = _context.CateringRequests.Add(request);
            _context.SaveChanges();
            var auditRequest = new AuditRequest()
            {
                User = user,
                Request = dbRequest,
                DateTime = DateTime.Now,
                Action = "Create",
                Description = ""
            };
            _context.AuditRequests.Add(auditRequest);
            _context.SaveChanges();

            var j = 1;
            foreach (var date in dates.OrderBy(d => DateTime.ParseExact(d.Start, "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture).Ticks))
            {
                var requestDate = new RequestDate()
                {
                    Request = dbRequest,
                    EventStartDateTime = DateTime.ParseExact(date.Start, "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture),
                    EventEndDateTime = DateTime.ParseExact(date.End, "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture),
                    Event = j
                };
                j++;
                _context.RequestDates.Add(requestDate);
                _context.SaveChanges();
            }

            foreach (var item in items)
            {
                var dbItem = _context.Items.FirstOrDefault(i => i.Description == item.ItemDesc);
                var requestItem = new RequestItem()
                {
                    Request = dbRequest,
                    Item = dbItem,
                    PupilNumber = item.PupilNo,
                    StaffNumber = item.StaffNo,
                    PupilPrice = dbItem.PupilPrice,
                    StaffPrice = dbItem.StaffPrice
                };
                _context.RequestItems.Add(requestItem);
                _context.SaveChanges();
            }

            foreach (var item in newitems)
            {
                var requestItem = new RequestNewItem()
                {
                    Request = dbRequest,
                    Description = item.ItemDesc,
                    PupilNumber = item.PupilNo,
                    StaffNumber = item.StaffNo,
                    FurtherAuthorisation = item.Alcohol
                };
                _context.RequestNewItems.Add(requestItem);
                _context.SaveChanges();
            }

            return RedirectToAction("Edit", "Catering", new { id = dbRequest.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SaveDraftEdit(FormCollection form)
        {
            var dates = JsonConvert.DeserializeObject<List<FormDate>>(form["DraftRequestDates"]);
            var items = JsonConvert.DeserializeObject<List<FormItem>>(form["DraftItems"]);
            var newitems = JsonConvert.DeserializeObject<List<FormItem>>(form["DraftNewItems"]);
            Budget budget;
            if (form["DraftNominal"].Length > 0)
            {
                var nominalId = Int32.Parse(form["DraftNominal"]);
                var nominal = _context.Nominals.FirstOrDefault(n => n.Id == nominalId);
                if (form["DraftDepartment"].Length > 0)
                {
                    var departmentId = Int32.Parse(form["DraftDepartment"]);
                    var department = _context.Departments.FirstOrDefault(d => d.Id == departmentId);
                    budget = _context.Budgets
                        .Include(b => b.BudgetHolder)
                        .Include(b => b.Nominal)
                        .FirstOrDefault(b => b.Nominal.Id == nominal.Id && b.Department.Id == department.Id);
                }
                else
                {
                    budget = _context.Budgets
                        .Include(b => b.BudgetHolder)
                        .Include(b => b.Nominal)
                        .FirstOrDefault(b => b.Nominal.Id == nominal.Id);
                }
            }
            else
            {
                budget = _context.Budgets
                    .FirstOrDefault(b => b.Nominal == null);
            }
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var roleLinks = _context.ServiceUsersRolesLinks
                .Include(r => r.User)
                .Include(r => r.Role)
                .Where(r => r.User.Id == user.Id && r.Active == true);
            int pupilHotMeal;
            int pupilsattending;
            int staffattending;
            var request = new CateringRequest()
            {
                Event = form["DraftReference"],
                PupilsAttending = Int32.TryParse(form["DraftPupilsAttending"], out pupilsattending) ? pupilsattending : 0,
                StaffAttending = Int32.TryParse(form["DraftStaffAttending"], out staffattending) ? staffattending : 0,
                EventLocation = form["DraftLocation"],
                LabourRequired = bool.Parse(form["DraftLabour"]),
                StaffLabourRequirements = "",
                StaffCost = 0f,
                Notes = form["DraftNotes"],
                ReplacingHotMeal = bool.Parse(form["DraftHotMeals"]),
                PupilsHotMeals = Int32.TryParse(form["DraftHotMealsNo"], out pupilHotMeal) ? pupilHotMeal : 0,
                Budget = budget,
                BudgetNotes = form["DraftBudgetNotes"]
            };
            int id;
            var check = Int32.TryParse(form["DraftId"], out id);
            if (check == false)
            {
                return RedirectToAction("Index", "Catering");
            }
            var dbRequest = _context.CateringRequests.FirstOrDefault(r => r.Id == id);
            dbRequest.Event = request.Event;
            dbRequest.EventLocation = request.EventLocation;
            dbRequest.LabourRequired = request.LabourRequired;
            dbRequest.Notes = request.Notes;
            dbRequest.ReplacingHotMeal = request.ReplacingHotMeal;
            dbRequest.PupilsHotMeals = request.PupilsHotMeals;
            dbRequest.Budget = request.Budget;
            _context.Set<CateringRequest>().AddOrUpdate(dbRequest);
            _context.SaveChanges();
            var auditRequest = new AuditRequest()
            {
                User = user,
                Request = dbRequest,
                DateTime = DateTime.Now,
                Action = "Draft Edit",
                Description = ""
            };
            _context.AuditRequests.Add(auditRequest);
            _context.SaveChanges();

            var dbDates = _context.RequestDates
                .Where(d => d.Request.Id == id)
                .ToList();

            foreach (var date in dbDates)
            {
                _context.RequestDates.Remove(date);
                _context.SaveChanges();
            }

            var j = 1;
            foreach (var date in dates.OrderBy(d => DateTime.ParseExact(d.Start, "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture).Ticks))
            {
                var requestDate = new RequestDate()
                {
                    Request = dbRequest,
                    EventStartDateTime = DateTime.ParseExact(date.Start, "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture),
                    EventEndDateTime = DateTime.ParseExact(date.End, "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture),
                    Event = j
                };
                j++;
                _context.RequestDates.Add(requestDate);
                _context.SaveChanges();
            }

            var dbItems = _context.RequestItems
                .Where(d => d.Request.Id == id)
                .ToList();

            foreach (var item in dbItems)
            {
                _context.RequestItems.Remove(item);
                _context.SaveChanges();
            }

            foreach (var item in items)
            {
                var dbItem = _context.Items.FirstOrDefault(i => i.Description == item.ItemDesc);
                var requestItem = new RequestItem()
                {
                    Request = dbRequest,
                    Item = dbItem,
                    PupilNumber = item.PupilNo,
                    StaffNumber = item.StaffNo,
                    PupilPrice = dbItem.PupilPrice,
                    StaffPrice = dbItem.StaffPrice
                };
                _context.RequestItems.Add(requestItem);
                _context.SaveChanges();
            }

            var dbNewItems = _context.RequestNewItems
                .Where(d => d.Request.Id == id)
                .ToList();

            foreach (var item in dbNewItems)
            {
                _context.RequestNewItems.Remove(item);
                _context.SaveChanges();
            }

            foreach (var item in newitems)
            {
                var requestItem = new RequestNewItem()
                {
                    Request = dbRequest,
                    Description = item.ItemDesc,
                    PupilNumber = item.PupilNo,
                    StaffNumber = item.StaffNo
                };
                _context.RequestNewItems.Add(requestItem);
                _context.SaveChanges();
            }

            return RedirectToAction("Edit", "Catering", new { id = dbRequest.Id });
        }

        public ActionResult CancelDate(int id)
        {
            var dateDb = _context.RequestDates
                .Include(d => d.Request)
                .Single(a => a.Id == id);
            var requestDb = _context.CateringRequests
                .Include(r => r.SubmittedBy)
                .Single(r => r.Id == dateDb.Request.Id);
            string dateListEmail = "<table><thead><tr><th align=\"left\">Event</th><th align=\"left\">Start</th><th align=\"left\">End</th></tr></thead><tbody>";
            dateListEmail = dateListEmail + "<tr><td align=\"left\">" + dateDb.Event +
                                "</td><td align=\"left\">" + dateDb.EventStartDateTime.ToString("dd/MM/yyyy HH:mm") + "</td><td align=\"left\">" +
                                dateDb.EventEndDateTime.ToString("dd/MM/yyyy HH:mm") + "</td></tr>";
            dateListEmail += "</tbody></table>";
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var roleLinks = _context.ServiceUsersRolesLinks
                .Include(l => l.Role)
                .Include(l => l.User)
                .Where(r => r.User.Id == user.Id && r.Active == true);
            if (user.Id == requestDb.SubmittedBy.Id | roleLinks.Any(r => r.Role.Role == "Admin") | roleLinks.Any(r => r.Role.Role == "Sodexo"| r.Role.Role == "Holroyd Howe"))
            {
                dateDb.Cancelled = true;
                _context.Set<RequestDate>().AddOrUpdate(dateDb);
                _context.SaveChanges();
                var auditRequest = new AuditRequest()
                {
                    User = user,
                    Request = requestDb,
                    DateTime = DateTime.Now,
                    Action = "Cancel",
                    Description = "Cancelled Date " + dateDb.EventStartDateTime.ToString("dd/MM/yyyy HH:mm")
                };
                _context.AuditRequests.Add(auditRequest);
                _context.SaveChanges();
                var from = new MailAddress("kesforms@kesforms.co.uk", "Facilities Bookings");
                var reply = new MailAddress(user.Email, user.Initials);
                var message = new MailMessage()
                {
                    From = from,
                    Subject = "Room Booking Facilities Cancelled Date",
                    IsBodyHtml = true
                };
                var sodexoUsers = roleLinks.Where(l => l.Role.Role == "Sodexo" | l.Role.Role == "Holroyd Howe").GroupBy(l => l.User).Select(l => l.Key).ToList();
                foreach (var sodexo in sodexoUsers)
                {
                    message.To.Add(new MailAddress(sodexo.Email, sodexo.Initials));
                }
                var cc = new MailAddress(requestDb.SubmittedBy.Email, requestDb.SubmittedBy.Initials);
                message.CC.Add(cc);
                if (user.Id != requestDb.SubmittedBy.Id)
                {
                    message.CC.Add(new MailAddress(user.Email, user.Initials));
                }
                var body = "Dear Catering,<br /><br />" +
                           user.FullName +
                           " has Cancelled one date in a Catering Request. Please find the details below.<br /><br />" +
                           "<table>" +
                           "<tbody>" +
                           "<tr>" +
                           "<th align=\"left\">Event</th>" +
                           "<td>" + requestDb.Event + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Date</th>" +
                           "<td>" + dateListEmail + "</td>" +
                           "</tr>" +
                           "</tbody>" +
                           "</table><br /><br />" +
                           "Many thanks.<br /><br /><br />" +
                           "Please email twkchan@kes.school if you have any issues.";
                message.Body = body;
                Exception error = new Exception();
                try
                {
                    error = new SendEmailDKIM().Send(message);
                }
                catch (Exception e)
                {
                    error = e;
                }
                var emailAudit = new EmailAudit()
                {
                    ToEmail = message.To.First().Address,
                    ToName = message.To.First().DisplayName,
                    FromEmail = from.Address,
                    FromName = from.DisplayName,
                    Subject = message.Subject,
                    Body = message.Body,
                    SubmissionDate = DateTime.Now,
                    SubmittedBy = user
                };
                var dbEmailAudit = _context.EmailAudits.Add(emailAudit);
                _context.SaveChanges();
                foreach (var address in message.To)
                {
                    if (address != message.To.First())
                    {
                        var emailCCAudit = new EmailCCAudit()
                        {
                            CCEmail = address.Address,
                            CCName = address.DisplayName,
                            Email = dbEmailAudit
                        };
                        _context.EmailCCAudits.Add(emailCCAudit);
                        _context.SaveChanges();
                    }
                }
                foreach (var address in message.CC)
                {
                    var emailCCAudit = new EmailCCAudit()
                    {
                        CCEmail = address.Address,
                        CCName = address.DisplayName,
                        Email = dbEmailAudit
                    };
                    _context.EmailCCAudits.Add(emailCCAudit);
                    _context.SaveChanges();
                }
                if (error.Message != "Exception of type 'System.Exception' was thrown.")
                {
                    throw error;
                }
                return RedirectToAction("Edit", "Catering", new { id = requestDb.Id });
            }
            else
            {
                throw new UnauthorizedAccessException();
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult GetFurtherAuthorisation(FormCollection form)
        {
            var requestId = Int32.Parse(form["Request.Id"]);
            var request = _context.CateringRequests
                .FirstOrDefault(r => r.Id == requestId);
            var authId = Int32.Parse(form["UserId"]);
            var auth = _context.ServiceUsers
                .FirstOrDefault(u => u.Id == authId);
            if (request != null && auth != null)
            {
                var approval = _context.Approvals
                    .Single(a => a.Level == "Further Authorisation");
                request.Approval = approval;
                _context.Set<CateringRequest>().AddOrUpdate(request);
                _context.SaveChanges();
                var username = User.Identity.GetUserName();
                var user = _context.ServiceUsers.Single(u => u.Email == username);
                var dates = _context.RequestDates
                    .Include(d => d.Request)
                    .Where(d => d.Request.Id == requestId)
                    .ToList();
                var items = _context.RequestItems
                    .Include(i => i.Request)
                    .Include(i => i.Item)
                    .Include(i => i.Item.ItemType)
                    .Where(i => i.Request.Id == requestId)
                    .ToList();
                var newItems = _context.RequestNewItems
                    .Include(i => i.Request)
                    .Where(i => i.Request.Id == requestId)
                    .ToList();
                var budget = request.Budget;
                float totalCost = 0f;
                float discount = 0f;
                var discountApplied = false;
                string itemListEmail = "<table><thead><tr><th align=\"left\">Item</th><th align=\"left\">Pupil Numbers</th><th align=\"left\">Pupil Cost</th><th align=\"left\">Staff Numbers</th><th align=\"left\">Staff Cost</th></tr></thead><tbody>";
                foreach (var item in items)
                {
                    if (item.Item.Description == "Packed Lunch" && item.PupilNumber > 0)
                    {
                        discount += request.PupilsHotMeals * 1.36f;
                        discountApplied = true;
                    }
                    totalCost += item.Cost - discount;
                    itemListEmail = itemListEmail + "<tr><td align=\"left\">" + item.Item.Description +
                                    "</td><td align=\"left\">" + item.PupilNumber + "</td><td align=\"left\">" +
                                    string.Format("{0:C}", item.PupilPrice) + "</td><td align=\"left\">" +
                                    item.StaffNumber + "</td><td align=\"left\">" +
                                    string.Format("{0:C}", item.StaffPrice) + "</td></tr>";
                }
                if (discountApplied)
                {
                    itemListEmail += "</tbody><tfoot><th>*Includes pupil lunches discount</th></tfoot></table>";
                }
                else
                {
                    itemListEmail += "</tbody></table>";
                }
                string newItemListEmail = "<table><thead><tr><th align=\"left\">Item</th><th align=\"left\">Pupil Numbers</th><th align=\"left\">Pupil Cost</th><th align=\"left\">Staff Numbers</th><th align=\"left\">Staff Cost</th></tr></thead><tbody>";
                foreach (var item in newItems)
                {
                    totalCost += item.Cost;
                    newItemListEmail = newItemListEmail + "<tr><td align=\"left\">" + item.Description +
                                    "</td><td align=\"left\">" + item.PupilNumber + "</td><td align=\"left\">" +
                                    string.Format("{0:C}", item.PupilPrice) + "</td><td align=\"left\">" +
                                    item.StaffNumber + "</td><td align=\"left\">" +
                                    string.Format("{0:C}", item.StaffPrice) + "</td></tr>";
                }
                newItemListEmail += "</tbody></table>";
                totalCost += request.StaffCost;
                string dateListEmail = "<table><thead><tr><th align=\"left\">Event</th><th align=\"left\">Start</th><th align=\"left\">End</th></tr></thead><tbody>";
                foreach (var date in dates)
                {
                    dateListEmail = dateListEmail + "<tr><td align=\"left\">" + date.Event.ToString() +
                                    "</td><td align=\"left\">" + date.EventStartDateTime.ToString("dd/MM/yyyy HH:mm") + "</td><td align=\"left\">" +
                                    date.EventEndDateTime.ToString("dd/MM/yyyy HH:mm") + "</td></tr>";
                }
                dateListEmail += "</tbody></table>";
                totalCost *= dates.Count();
                var to = new List<MailAddress>();

                Exception error = new Exception();
                var from = new MailAddress("kesforms@kesforms.co.uk", "Catering Request");
                var message = new MailMessage()
                {
                    From = from,
                    Subject = "Catering Request to Approve",
                    IsBodyHtml = true
                };
                foreach (var too in to)
                {
                    message.To.Add(too);
                }
                var baseUrl = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81", "");
                string budgetEmail;
                if (budget.Department == null)
                {
                    budgetEmail = request.Budget.Nominal.Description;
                }
                else
                {
                    budgetEmail = request.Budget.Nominal.Description + " - " + request.Budget.Department.Description;
                }
                var body = "Dear " + auth.FirstName + ",<br /><br />" +
                           request.SubmittedBy.FullName +
                           " has submitted a Catering Request form for your approval. Please find the details below and link to the portal where you can choose to authorise the request.<br /><br />" +
                           "<table>" +
                           "<tbody>" +
                           "<tr>" +
                           "<th align=\"left\">Event</th>" +
                           "<td>" + request.Event + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Dates</th>" +
                           "<td>" + dateListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Location</th>" +
                           "<td>" + request.EventLocation + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Notes</th>" +
                           "<td>" + request.Notes + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Budget</th>" +
                           "<td>" + budgetEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Items</th>" +
                           "<td>" + itemListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Bespoke Items</th>" +
                           "<td>" + newItemListEmail + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Cost</th>" +
                           "<td>" + string.Format("{0:C}", totalCost) + "</td>" +
                           "</tr>" +
                           "</tbody>" +
                           "</table><br />" +
                           "<a href=\"" + baseUrl + "Catering/Edit/" + request.Id + "\">View Request in Portal</a><br /><br />" +
                           "Many thanks.<br /><br /><br />" +
                           "Please email twkchan@kes.school if you have any issues.";
                message.Body = body;
                try
                {
                    error = new SendEmailDKIM().Send(message);
                }
                catch (Exception e)
                {
                    error = e;
                }
                var auditRequestEmail = new AuditRequest()
                {
                    User = user,
                    Request = request,
                    DateTime = DateTime.Now,
                    Action = "Email",
                    Description = "Email sent to " + auth.Initials + " for authorisation"
                };
                _context.AuditRequests.Add(auditRequestEmail);
                _context.SaveChanges();
                var emailAudit = new EmailAudit()
                {
                    ToEmail = to.First().Address,
                    ToName = to.First().DisplayName,
                    FromEmail = from.Address,
                    FromName = from.DisplayName,
                    Subject = message.Subject,
                    Body = message.Body,
                    SubmissionDate = DateTime.Now,
                    SubmittedBy = user
                };
                var dbEmailAudit = _context.EmailAudits.Add(emailAudit);
                _context.SaveChanges();
                foreach (var address in message.To.Where(t => t.Address != to.First().Address).ToList())
                {
                    var emailCCAudit = new EmailCCAudit()
                    {
                        CCEmail = address.Address,
                        CCName = address.DisplayName,
                        Email = dbEmailAudit
                    };
                    _context.EmailCCAudits.Add(emailCCAudit);
                    _context.SaveChanges();
                }
                foreach (var address in message.CC)
                {
                    var emailCCAudit = new EmailCCAudit()
                    {
                        CCEmail = address.Address,
                        CCName = address.DisplayName,
                        Email = dbEmailAudit
                    };
                    _context.EmailCCAudits.Add(emailCCAudit);
                    _context.SaveChanges();
                }
                var toSub = new MailAddress(request.SubmittedBy.Email, request.SubmittedBy.Initials);
                var messageSub = new MailMessage(from, toSub)
                {
                    Subject = "Catering Request Further Authorisation Needed",
                    IsBodyHtml = true
                };
                var bodySub = "Dear " + request.SubmittedBy.FirstName + ",<br /><br />" +
                              "Finance haveasked for further approval for the Catering Request below and has been sent to " + auth.Initials + ". Please find the details below and link to the portal where you can view your request.<br /><br />" +
                              "<table>" +
                              "<tbody>" +
                              "<tr>" +
                              "<th align=\"left\">Event</th>" +
                              "<td>" + request.Event + "</td>" +
                              "</tr>" +
                              "<tr>" +
                              "<th align=\"left\">Dates</th>" +
                              "<td>" + dateListEmail + "</td>" +
                              "</tr>" +
                              "<tr>" +
                              "<th align=\"left\">Location</th>" +
                              "<td>" + request.EventLocation + "</td>" +
                              "</tr>" +
                              "<tr>" +
                              "<th align=\"left\">Notes</th>" +
                              "<td>" + request.Notes + "</td>" +
                              "</tr>" +
                              "<tr>" +
                              "<th align=\"left\">Budget</th>" +
                              "<td>" + budgetEmail + "</td>" +
                              "</tr>" +
                              "<tr>" +
                              "<th align=\"left\">Items</th>" +
                              "<td>" + itemListEmail + "</td>" +
                              "</tr>" +
                              "<tr>" +
                              "<th align=\"left\">Bespoke Items</th>" +
                              "<td>" + newItemListEmail + "</td>" +
                              "</tr>" +
                              "<tr>" +
                              "<th align=\"left\">Cost</th>" +
                              "<td>" + string.Format("{0:C}", totalCost) + "</td>" +
                              "</tr>" +
                              "</tbody>" +
                              "</table><br />" +
                              "<a href=\"" + baseUrl + "Catering/Edit/" + request.Id + "\">View Request in Portal</a><br /><br />" +
                              "Many thanks.<br /><br /><br />" +
                              "Please email twkchan@kes.school if you have any issues.";
                messageSub.Body = bodySub;
                try
                {
                    error = new SendEmailDKIM().Send(messageSub);
                }
                catch (Exception e)
                {
                    error = e;
                }
                var auditRequestEmailSub = new AuditRequest()
                {
                    User = user,
                    Request = request,
                    DateTime = DateTime.Now,
                    Action = "Email",
                    Description = "Email sent to " + request.SubmittedBy.Initials + " for confirmation of further authorisation"
                };
                _context.AuditRequests.Add(auditRequestEmailSub);
                _context.SaveChanges();
                var emailAuditSub = new EmailAudit()
                {
                    ToEmail = toSub.Address,
                    ToName = toSub.DisplayName,
                    FromEmail = from.Address,
                    FromName = from.DisplayName,
                    Subject = messageSub.Subject,
                    Body = messageSub.Body,
                    SubmissionDate = DateTime.Now,
                    SubmittedBy = user
                };
                var dbEmailAuditSub = _context.EmailAudits.Add(emailAuditSub);
                _context.SaveChanges();
                foreach (var address in messageSub.CC)
                {
                    var emailCCAudit = new EmailCCAudit()
                    {
                        CCEmail = address.Address,
                        CCName = address.DisplayName,
                        Email = dbEmailAuditSub
                    };
                    _context.EmailCCAudits.Add(emailCCAudit);
                    _context.SaveChanges();
                }
                return RedirectToAction("Index", "Home");
            }
            else
            {
                throw new KeyNotFoundException();
            }
        }
    }
}