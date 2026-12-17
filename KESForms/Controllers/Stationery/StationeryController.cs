using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using KESForms.Models;
using KESForms.Models.Stationery;
using System.Data.Entity;
using Microsoft.AspNet.Identity;
using KESForms.ViewModels.Stationery;
using Newtonsoft.Json;
using System.Net;
using System.Net.Mail;
using System.Data.Entity.Migrations;
using KESForms.Functions;

namespace KESForms.Controllers.Stationery
{
    [Authorize]
    public class StationeryController : Controller
    {
        private ApplicationDbContext _context;

        public StationeryController()
        {
            _context = new ApplicationDbContext();
        }

        protected override void Dispose(bool disposing)
        {
            _context.Dispose();
        }

        // GET: Stationery
        public ActionResult Index()
        {
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var rolesLinks = _context.ServiceUsersRolesLinks
                .Include(r => r.Role)
                .Where(r => r.User.Id == user.Id && r.Active == true)
                .ToList();
            var requests = _context.StationeryRequests
                .Include(r => r.SubmittedBy)
                .Include(r => r.Budget)
                .Include(r => r.Budget.BudgetHolder)
                .Include(r => r.Budget.Nominal)
                .Include(r => r.Budget.Department)
                .ToList();
            if (!rolesLinks.Any(r => r.Role.Role == "Admin" | r.Role.Role == "Stationery"))
            {
                requests = requests.Where(r => r.SubmittedBy == user | r.Budget.BudgetHolder == user).ToList();
            }
            var requestsVM = new StationeryRequestsViewModel()
            {
                StationeryRequests = requests,
                Roles = rolesLinks
            };
            return View(requestsVM);
        }

        public ActionResult Create()
        {
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var rolesLinks = _context.ServiceUsersRolesLinks
                .Include(r => r.Role)
                .Where(r => r.User.Id == user.Id && r.Active == true)
                .Select(r => r.Role.Role)
                .ToList();
            var requestVM = new NewStationeryRequestViewModel()
            {
                Request = new StationeryRequest(),
                Items = new List<SelectListItem>(),
                Budgets = _context.Budgets
                    .Include(b => b.Nominal)
                    .Include(b => b.Department)
                    .Where(b => b.InUse)
                    .Select(b => new SelectListItem() { Text = b.Department.Code.Length > 1 ? b.Department.Description : b.Nominal.Description, Value = b.Id.ToString() })
                    .ToList(),
                ItemTypes = new List<SelectListItem>(),
                ItemList = _context.StationeryItems
                    .Include(i => i.Type)
                    .Include(i => i.Supplier)
                    .ToList(),
                Roles = rolesLinks
            };
            requestVM.ItemTypes.Add(new SelectListItem() { Text = "All Items", Value = "All Items" });
            requestVM.ItemTypes.Add(new SelectListItem() { Text = "New Item", Value = "New Item" });
            requestVM.ItemTypes.AddRange(
                _context.StationeryTypes
                    .Select(t => new SelectListItem() { Text = t.Type, Value = t.Type })
                    .ToList()
            );
            var groups = _context.StationeryItems.Include(i => i.Type).OrderBy(i => i.Type.Id).GroupBy(i => i.Type.Type);
            foreach(var group in groups)
            {
                var optionGroup = new SelectListGroup { Name = group.Key };
                foreach(var item in group)
                {
                    requestVM.Items.Add(
                        new SelectListItem() { Text = item.Item + " (" + item.Description + ")", Value = item.Id.ToString(), Group = optionGroup }
                        );
                }
            }
            return View(requestVM);
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Create(FormCollection form)
        {
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var budgetId = Int32.Parse(form["BudgetId"]);
            var budget = _context.Budgets
                .Include(b => b.Nominal)
                .Include(b => b.Department)
                .Include(b => b.BudgetHolder)
                .Single(b => b.Id == budgetId);
            var status = "";
            if (user.Initials != "WHB")
            {
                status += "Submitted";
            }
            else
            {
                status += "WHB Approved";
            }
            var request = new StationeryRequest()
            {
                Reference = form["Request.Reference"],
                Budget = budget,
                SubmittedBy = user,
                SubmissionDateTime = DateTime.Now,
                Status = status
            };
            var requestDb = _context.StationeryRequests.Add(request);
            _context.SaveChanges();
            var emailItems = "<table>" +
                                "<thead><tr><th>Item</th><th>Quantity</th><th>Total Cost</th></tr></thead>" +
                                "<tbody>";
            var requestItems = JsonConvert.DeserializeObject<List<FormItems>>(form["RequestItems"]);
            var totalCost = 0f;
            foreach(var item in requestItems)
            {
                var itemDb = _context.StationeryItems.Single(i => i.Item == item.Item);
                var requestItem = new StationeryRequestItem()
                {
                    Item = itemDb,
                    Quantity = Int32.TryParse(item.Quantity, out int quan) ? quan : 0,
                    Notes = item.Notes,
                    Request = requestDb
                };
                emailItems += "<tr><td>" + item.Item + "</td><td>" + item.Quantity + "</td><td>" + String.Format("{0:C}", (itemDb.Cost / itemDb.PackSize) * requestItem.Quantity) + "</td></tr>";
                totalCost += (itemDb.Cost / itemDb.PackSize) * requestItem.Quantity;
                _context.StationeryRequestItems.Add(requestItem);
                _context.SaveChanges();
            }
            var newItems = JsonConvert.DeserializeObject<List<FormNewItems>>(form["NewItems"]);
            foreach(var item in newItems)
            {
                int quan;
                if(String.IsNullOrWhiteSpace(item.Cost) | item.Cost == "undefined")
                {
                    var newItem = new StationeryNewItem()
                    {
                        Quantity = Int32.TryParse(item.Quantity, out quan) ? quan : 0,
                        Notes = item.Notes,
                        Request = requestDb
                    };
                    emailItems += "<tr><td>" + item.Notes + "</td><td>" + item.Quantity + "</td><td></td></tr>";
                    _context.StationeryNewItems.Add(newItem);
                    _context.SaveChanges();
                }
                else
                {
                    var newItem = new StationeryItem()
                    {
                        Item = item.Item,
                        Description = item.Notes,
                        Cost = Single.TryParse(item.Cost, out float cost) ? cost : 0f,
                        PackSize = 1
                    };
                    var newItemDb = _context.StationeryItems.Add(newItem);
                    _context.SaveChanges();
                    var requestItem = new StationeryRequestItem()
                    {
                        Item = newItemDb,
                        Quantity = Int32.TryParse(item.Quantity, out quan) ? quan : 0,
                        Notes = item.Notes,
                        Request = requestDb
                    };
                    emailItems += "<tr><td>" + item.Item + "</td><td>" + item.Quantity + "</td><td>" + String.Format("{0:C}", newItemDb.Cost * requestItem.Quantity) + "</td></tr>";
                    totalCost += newItemDb.Cost * requestItem.Quantity;
                    _context.StationeryRequestItems.Add(requestItem);
                    _context.SaveChanges();
                }
            }
            emailItems += "</tbody></table>";
            var from = new MailAddress("kesforms@kesforms.co.uk", "Stationery Requests");
            var reply = new MailAddress(user.Email, user.Initials);
            var message = new MailMessage()
            {
                From = from,
                Subject = "Stationery Request",
                IsBodyHtml = true
            };
            var name = "";
            if (status == "Submitted")
            {
                message.To.Add(new MailAddress("whb@kes.hants.sch.uk", "WHB"));
                name += "Will";
            }
            else
            {
                message.To.Add(new MailAddress(budget.BudgetHolder.Email, budget.BudgetHolder.Initials));
                name += budget.BudgetHolder.FirstName;
            }
            var baseUrl = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81","");
            var body = "Dear " + name + ",<br /><br />" +
                       user.FullName +
                       " has submitted a Stationery Request for your approval. Please find the details below and link to the portal where you can view or approve the request.<br /><br />" +
                       "<table>" +
                       "<tbody>" +
                       "<tr>" +
                       "<th align=\"left\">Reference</th>" +
                       "<td>" + request.Reference + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Budget</th>" +
                       "<td>" + request.Budget.Nominal.Description + (request.Budget.Department != null ? " " + request.Budget.Department.Description : "") + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Items</th>" +
                       "<td>" + emailItems + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Total Cost</th>" +
                       "<td>" + String.Format("{0:C}", totalCost) + "</td>" +
                       "</tr>" +
                       "</tbody>" +
                       "</table><br />" +
                       "<a href=\"" + baseUrl + "Stationery/Edit/" + requestDb.Id + "\">View Request in Portal</a><br /><br />" +
                       "Many thanks.<br /><br /><br />" +
                       "Please email jjb@kes.hants.sch.uk if you have any issues.";
            var cc = new MailAddress(user.Email, user.Initials);
            message.Body = body;
            var error = new SendEmailDKIM().Send(message);
            var audit = new StationeryAudit()
            {
                User = user,
                Request = requestDb,
                DateTime = DateTime.Now,
                Action = "Create",
                Description = "New Stationery Request"
            };
            _context.StationeryAudits.Add(audit);
            _context.SaveChanges();
            if (status != "Submitted")
            {
                var auditN = new StationeryAudit()
                {
                    User = user,
                    Request = requestDb,
                    DateTime = DateTime.Now,
                    Action = "Authorised",
                    Description = "Automatically authorised by WHB as submitter"
                };
                _context.StationeryAudits.Add(auditN);
                _context.SaveChanges();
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
            return RedirectToAction("Index", "Stationery");
        }

        public ActionResult Edit(int id)
        {
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var rolesLinks = _context.ServiceUsersRolesLinks
                .Include(r => r.Role)
                .Where(r => r.User.Id == user.Id && r.Active == true)
                .Select(r => r.Role.Role)
                .ToList();
            var request = _context.StationeryRequests
                .Include(r => r.Budget)
                .Include(r => r.Budget.BudgetHolder)
                .Include(r => r.SubmittedBy)
                .Single(r => r.Id == id);
            var requestItems = _context.StationeryRequestItems
                .Include(i => i.Item)
                .Include(i => i.Request)
                .Where(i => i.Request.Id == id)
                .ToList();
            var newItems = _context.StationeryNewItems
                .Include(n => n.Request)
                .Where(n => n.Request.Id == id)
                .ToList();
            var formItems = new List<FormItems>();
            foreach(var item in requestItems)
            {
                formItems.Add(
                    new FormItems()
                    {
                        Item = item.Item.Item,
                        Quantity = item.Quantity.ToString(),
                        Notes = item.Notes
                    }
                );
            }
            var formNewItems = new List<FormItems>();
            foreach (var item in newItems)
            {
                formNewItems.Add(
                    new FormItems()
                    {
                        Item = "New Item",
                        Quantity = item.Quantity.ToString(),
                        Notes = item.Notes
                    }
                );
            }
            var budgetHolder = request.Budget.BudgetHolder.Id == user.Id;
            var audits = _context.StationeryAudits
                .Include(a => a.Request)
                .Include(a => a.User)
                .Where(a => a.Request.Id == request.Id)
                .ToList();
            var requestVM = new NewStationeryRequestViewModel()
            {
                Request = request,
                Items = new List<SelectListItem>(),
                Budgets = _context.Budgets
                    .Include(b => b.Nominal)
                    .Include(b => b.Department)
                    .Where(b => b.InUse)
                    .Select(b => new SelectListItem() { Text = b.Department.Code.Length > 1 ? b.Department.Description : b.Nominal.Description, Value = b.Id.ToString() })
                    .ToList(),
                BudgetId = request.Budget.Id.ToString(),
                ItemTypes = new List<SelectListItem>(),
                ItemList = _context.StationeryItems
                    .Include(i => i.Type)
                    .Include(i => i.Supplier)
                    .ToList(),
                RequestItems = JsonConvert.SerializeObject(formItems),
                NewItems = JsonConvert.SerializeObject(formNewItems),
                Roles = rolesLinks,
                BudgetHolder = budgetHolder,
                User = user,
                Audits = audits
            };
            requestVM.ItemTypes.Add(new SelectListItem() { Text = "All Items", Value = "All Items" });
            requestVM.ItemTypes.Add(new SelectListItem() { Text = "New Item", Value = "New Item" });
            requestVM.ItemTypes.AddRange(
                _context.StationeryTypes
                    .Select(t => new SelectListItem() { Text = t.Type, Value = t.Type })
                    .ToList()
            );
            var groups = _context.StationeryItems.Include(i => i.Type).OrderBy(i => i.Type.Id).GroupBy(i => i.Type.Type);
            foreach (var group in groups)
            {
                var optionGroup = new SelectListGroup { Name = group.Key };
                foreach (var item in group)
                {
                    requestVM.Items.Add(
                        new SelectListItem() { Text = item.Item + " (" + item.Description + ")", Value = item.Id.ToString(), Group = optionGroup }
                        );
                }
            }
            return View(requestVM);
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Edit(FormCollection form)
        {
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var budgetId = Int32.Parse(form["BudgetId"]);
            var budget = _context.Budgets
                .Include(b => b.Nominal)
                .Include(b => b.Department)
                .Include(b => b.BudgetHolder)
                .Single(b => b.Id == budgetId);
            var status = "Submitted";
            var requestId = Int32.Parse(form["Request.Id"]);
            var request = _context.StationeryRequests
                .Include(r => r.SubmittedBy)
                .Single(r => r.Id == requestId);
            request.Reference = form["Request.Reference"];
            request.Budget = budget;
            if(request.Status == "Not Approved")
            {
                request.RejectionReason = null;
            }
            var prevStatus = request.Status;
            request.Status = status;
            _context.Set<StationeryRequest>().AddOrUpdate(request);
            _context.SaveChanges();
            var emailItems = "<table>" +
                                "<thead><tr><th>Item</th><th>Quantity</th><th>Total Cost</th></tr></thead>" +
                                "<tbody>";
            var requestItems = JsonConvert.DeserializeObject<List<FormItems>>(form["RequestItems"]);
            var requestItemsDb = _context.StationeryRequestItems
                .Include(i => i.Request)
                .Where(i => i.Request.Id == requestId)
                .ToList();
            foreach(var item in requestItemsDb)
            {
                _context.StationeryRequestItems.Remove(item);
                _context.SaveChanges();
            }
            var totalCost = 0f;
            foreach (var item in requestItems)
            {
                var itemDb = _context.StationeryItems.Single(i => i.Item == item.Item);
                var requestItem = new StationeryRequestItem()
                {
                    Item = itemDb,
                    Quantity = Int32.TryParse(item.Quantity, out int quan) ? quan : 0,
                    Notes = item.Notes,
                    Request = request
                };
                emailItems += "<tr><td>" + item.Item + "</td><td>" + item.Quantity + "</td><td>" + String.Format("{0:C}", (itemDb.Cost / itemDb.PackSize) * requestItem.Quantity) + "</td></tr>";
                totalCost += (itemDb.Cost / itemDb.PackSize) * requestItem.Quantity;
                _context.StationeryRequestItems.Add(requestItem);
                _context.SaveChanges();
            }
            var newItems = JsonConvert.DeserializeObject<List<FormNewItems>>(form["NewItems"]);
            var newItemsDb = _context.StationeryNewItems
                .Include(n => n.Request)
                .Where(n => n.Request.Id == requestId)
                .ToList();
            foreach(var item in newItemsDb)
            {
                _context.StationeryNewItems.Remove(item);
                _context.SaveChanges();
            }
            foreach (var item in newItems)
            {
                int quan;
                if (String.IsNullOrWhiteSpace(item.Cost) | item.Cost == "undefined")
                {
                    var newItem = new StationeryNewItem()
                    {
                        Quantity = Int32.TryParse(item.Quantity, out quan) ? quan : 0,
                        Notes = item.Notes,
                        Request = request
                    };
                    emailItems += "<tr><td>" + item.Notes + "</td><td>" + item.Quantity + "</td><td></td></tr>";
                    _context.StationeryNewItems.Add(newItem);
                    _context.SaveChanges();
                }
                else
                {
                    var newItem = new StationeryItem()
                    {
                        Item = item.Item,
                        Description = item.Notes,
                        Cost = Single.TryParse(item.Cost, out float cost) ? cost : 0f,
                        PackSize = 1
                    };
                    var newItemDb = _context.StationeryItems.Add(newItem);
                    _context.SaveChanges();
                    var requestItem = new StationeryRequestItem()
                    {
                        Item = newItemDb,
                        Quantity = Int32.TryParse(item.Quantity, out quan) ? quan : 0,
                        Notes = item.Notes,
                        Request = request
                    };
                    emailItems += "<tr><td>" + item.Item + "</td><td>" + item.Quantity + "</td><td>" + String.Format("{0:C}", newItemDb.Cost * requestItem.Quantity) + "</td></tr>";
                    totalCost += newItemDb.Cost * requestItem.Quantity;
                    _context.StationeryRequestItems.Add(requestItem);
                    _context.SaveChanges();
                }
            }
            emailItems += "</tbody></table>";
            var audit = new StationeryAudit()
            {
                User = user,
                Request = request,
                DateTime = DateTime.Now,
                Action = "Edit",
                Description = "Stationery Request Amended"
            };
            _context.StationeryAudits.Add(audit);
            _context.SaveChanges();
            MailAddress to;
            var name = "";
            if (user.Initials == "WHB")
            {
                to = new MailAddress(request.SubmittedBy.Email, request.SubmittedBy.Initials);
                name += request.SubmittedBy.FirstName;
            }
            else
            {
                to = new MailAddress("whb@kes.hants.sch.uk", "WHB");
                name += "Will";
            }
            var from = new MailAddress("kesforms@kesforms.co.uk", "Stationery Request");
            var message = new MailMessage(from, to)
            {
                Subject = "Amended Stationery Request",
                IsBodyHtml = true
            };
            var baseUrl = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81","");
            var body = "Dear " + name + ",<br /><br />" +
                       user.FullName +
                       " has amended the Stationery Request below. Please find the details below and link to the portal where you can view or approve the request.<br /><br />" +
                       "<table>" +
                       "<tbody>" +
                       "<tr>" +
                       "<th align=\"left\">Reference</th>" +
                       "<td>" + request.Reference + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Budget</th>" +
                       "<td>" + request.Budget.Nominal.Description + (request.Budget.Department != null ? " " + request.Budget.Department.Description : "") + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Items</th>" +
                       "<td>" + emailItems + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Total Cost</th>" +
                       "<td>" + String.Format("{0:C}", totalCost) + "</td>" +
                       "</tr>" +
                       "</tbody>" +
                       "</table><br />" +
                       "<a href=\"" + baseUrl + "Stationery/Edit/" + request.Id + "\">View Request in Portal</a><br /><br />" +
                       "Many thanks.<br /><br /><br />" +
                       "Please email jjb@kes.hants.sch.uk if you have any issues.";
            var cc = new MailAddress(user.Email, user.Initials);
            message.CC.Add(cc);
            if(prevStatus == "Budget Holder Approved" && request.SubmittedBy.Id != request.Budget.BudgetHolder.Id)
            {
                message.CC.Add(new MailAddress(request.Budget.BudgetHolder.Email, request.Budget.BudgetHolder.Initials));
            }
            message.Body = body;
            var error = new SendEmailDKIM().Send(message);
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
            if (user.Initials == "WHB")
            {
                return RedirectToAction("Edit", "Stationery", new { id = request.Id });
            }
            else
            {
                return RedirectToAction("Index", "Stationery");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Approve(int id)
        {
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var request = _context.StationeryRequests
                .Include(r => r.SubmittedBy)
                .Include(r => r.Budget)
                .Include(r => r.Budget.Nominal)
                .Include(r => r.Budget.Department)
                .Include(r => r.Budget.BudgetHolder)
                .Single(r => r.Id == id);
            var to = new List<MailAddress>();
            var audit = new StationeryAudit()
            {
                User = user,
                Request = request,
                DateTime = DateTime.Now,
                Action = "Authorised",
                Description = "Stationery Request authorised at " + request.Status + " level"
            };
            _context.StationeryAudits.Add(audit);
            _context.SaveChanges();
            if (request.Status == "Submitted")
            {
                if (request.SubmittedBy.Id == request.Budget.BudgetHolder.Id)
                {
                    var auditN = new StationeryAudit()
                    {
                        User = user,
                        Request = request,
                        DateTime = DateTime.Now,
                        Action = "Authorised",
                        Description = "Stationery Request automatically authorised at WHB Approved level as submitter"
                    };
                    _context.StationeryAudits.Add(auditN);
                    _context.SaveChanges();
                    request.Status = "Budget Holder Approved";
                    var stationeryUsers = _context.ServiceUsersRolesLinks
                        .Include(l => l.Role)
                        .Include(l => l.User)
                        .Where(l => l.Active && l.Role.Role == "Stationery")
                        .ToList();
                    foreach (var stationery in stationeryUsers)
                    {
                        to.Add(new MailAddress(stationery.User.Email, stationery.User.Initials));
                    }
                }
                else
                {
                    request.Status = "WHB Approved";
                    to.Add(new MailAddress(request.Budget.BudgetHolder.Email, request.Budget.BudgetHolder.Initials));
                }
            }
            else if (request.Status == "WHB Approved")
            {
                request.Status = "Budget Holder Approved";
                var stationeryUsers = _context.ServiceUsersRolesLinks
                    .Include(l => l.Role)
                    .Include(l => l.User)
                    .Where(l => l.Active && l.Role.Role == "Stationery")
                    .ToList();
                foreach(var stationery in stationeryUsers)
                {
                    to.Add(new MailAddress(stationery.User.Email, stationery.User.Initials));
                }
            }
            else if(request.Status == "Budget Holder Approved")
            {
                request.Status = "Fully Approved";
                to.Add(new MailAddress(request.SubmittedBy.Email, request.SubmittedBy.Initials));
            }
            _context.Set<StationeryRequest>().AddOrUpdate(request);
            _context.SaveChanges();
            var emailItems = "<table>" +
                                "<thead><tr><th>Item</th><th>Quantity</th><th>Total Cost</th></tr></thead>" +
                                "<tbody>";
            var requestItemsDb = _context.StationeryRequestItems
                .Include(i => i.Request)
                .Include(i => i.Item)
                .Where(i => i.Request.Id == id)
                .ToList();
            var totalCost = 0f;
            foreach (var item in requestItemsDb)
            {
                emailItems += "<tr><td>" + item.Item.Item + "</td><td>" + item.Quantity + "</td><td>" + String.Format("{0:C}", (item.Item.Cost / item.Item.PackSize) * item.Quantity) + "</td></tr>";
                totalCost += (item.Item.Cost / item.Item.PackSize) * item.Quantity;
            }
            var newItemsDb = _context.StationeryNewItems
                .Include(n => n.Request)
                .Where(n => n.Request.Id == id)
                .ToList();
            foreach (var item in newItemsDb)
            {
                emailItems += "<tr><td>" + item.Notes + "</td><td>" + item.Quantity + "</td><td></td></tr>";
            }
            emailItems += "</tbody></table>";
            var toList = new List<MailAddress>();
            if (request.Status != "Fully Approved")
            {
                var from = new MailAddress("kesforms@kesforms.co.uk", "Stationery Request");
                var reply = new MailAddress(request.SubmittedBy.Email, request.SubmittedBy.Initials);
                var message = new MailMessage()
                {
                    From = from,
                    Subject = "Stationery Request",
                    IsBodyHtml = true
                };
                foreach(var rec in to)
                {
                    message.To.Add(rec);
                }
                var baseUrl = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81","");
                var body = "Dear Stationery Department,<br /><br />" +
                           request.SubmittedBy.FullName +
                           " has submitted the Stationery Request below for your approval. Please find the details below and link to the portal where you can view or approve the request.<br /><br />" +
                           "<table>" +
                           "<tbody>" +
                           "<tr>" +
                           "<th align=\"left\">Reference</th>" +
                           "<td>" + request.Reference + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Budget</th>" +
                           "<td>" + request.Budget.Nominal.Description + (request.Budget.Department != null ? " " + request.Budget.Department.Description : "") + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Items</th>" +
                           "<td>" + emailItems + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Total Cost</th>" +
                           "<td>" + String.Format("{0:C}", totalCost) + "</td>" +
                           "</tr>" +
                           "</tbody>" +
                           "</table><br />" +
                           "<a href=\"" + baseUrl + "Stationery/Edit/" + request.Id + "\">View Request in Portal</a><br /><br />" +
                           "Many thanks.<br /><br /><br />" +
                           "Please email jjb@kes.hants.sch.uk if you have any issues.";
                var cc = new MailAddress(user.Email, user.Initials);
                message.CC.Add(cc);
                if(user.Initials != "WHB")
                {
                    message.CC.Add(new MailAddress("whb@kes.hants.sch.uk", "WHB"));
                }
                message.Body = body;
                var error = new SendEmailDKIM().Send(message);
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
                var from = new MailAddress("kesforms@kesforms.co.uk", "Stationery Request");
                var reply = new MailAddress(user.Email, user.Initials);
                var message = new MailMessage()
                {
                    From = from,
                    Subject = "Stationery Request - Approved",
                    IsBodyHtml = true
                };
                foreach (var rec in to)
                {
                    message.To.Add(rec);
                }
                var baseUrl = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81","");
                var body = "Dear " + request.SubmittedBy.FirstName + ",<br /><br />" +
                           "The Stationery Department has approved the Stationery Request below. Please find the details below and link to the portal where you can view the request.<br /><br />" +
                           "<table>" +
                           "<tbody>" +
                           "<tr>" +
                           "<th align=\"left\">Reference</th>" +
                           "<td>" + request.Reference + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Budget</th>" +
                           "<td>" + request.Budget.Nominal.Description + (request.Budget.Department != null ? " " + request.Budget.Department.Description : "") + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Items</th>" +
                           "<td>" + emailItems + "</td>" +
                           "</tr>" +
                           "<tr>" +
                           "<th align=\"left\">Total Cost</th>" +
                           "<td>" + String.Format("{0:C}", totalCost) + "</td>" +
                           "</tr>" +
                           "</tbody>" +
                           "</table><br />" +
                           "<a href=\"" + baseUrl + "Stationery/Edit/" + request.Id + "\">View Request in Portal</a><br /><br />" +
                           "Many thanks.<br /><br /><br />" +
                           "Please email jjb@kes.hants.sch.uk if you have any issues.";
                if (request.SubmittedBy.Id != request.Budget.BudgetHolder.Id)
                {
                    var cc = new MailAddress(request.Budget.BudgetHolder.Email, request.Budget.BudgetHolder.Initials);
                    message.CC.Add(cc);
                }
                if (user.Initials != "WHB")
                {
                    message.CC.Add(new MailAddress("whb@kes.hants.sch.uk", "WHB"));
                }
                message.Body = body;
                var error = new SendEmailDKIM().Send(message);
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
            return RedirectToAction("Index", "Stationery");
        }

        public ActionResult Reject(int id)
        {
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var rolesLinks = _context.ServiceUsersRolesLinks
                .Include(r => r.Role)
                .Where(r => r.User.Id == user.Id && r.Active == true)
                .Select(r => r.Role.Role)
                .ToList();
            var request = _context.StationeryRequests
                .Include(r => r.Budget)
                .Include(r => r.Budget.Nominal)
                .Include(r => r.Budget.Department)
                .Include(r => r.Budget.BudgetHolder)
                .Include(r => r.SubmittedBy)
                .Single(r => r.Id == id);
            var requestItems = _context.StationeryRequestItems
                .Include(i => i.Item)
                .Include(i => i.Request)
                .Where(i => i.Request.Id == id)
                .ToList();
            var newItems = _context.StationeryNewItems
                .Include(n => n.Request)
                .Where(n => n.Request.Id == id)
                .ToList();
            var formItems = new List<FormItems>();
            foreach (var item in requestItems)
            {
                formItems.Add(
                    new FormItems()
                    {
                        Item = item.Item.Item,
                        Quantity = item.Quantity.ToString(),
                        Notes = item.Notes
                    }
                );
            }
            var formNewItems = new List<FormItems>();
            foreach (var item in newItems)
            {
                formNewItems.Add(
                    new FormItems()
                    {
                        Item = "New Item",
                        Quantity = item.Quantity.ToString(),
                        Notes = item.Notes
                    }
                );
            }
            var requestVM = new StationeryRequestRejectViewModel()
            {
                Request = request,
                RequestItems = formItems,
                NewItems = formNewItems,
                Roles = rolesLinks
            };
            return View(requestVM);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RejectConfirmed(FormCollection form)
        {
            var id = Int32.Parse(form["Request.Id"]);
            var rejectionNotes = form["RejectionReason"];
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var request = _context.StationeryRequests
                .Include(r => r.SubmittedBy)
                .Include(r => r.Budget)
                .Include(r => r.Budget.Nominal)
                .Include(r => r.Budget.Department)
                .Include(r => r.Budget.BudgetHolder)
                .Single(r => r.Id == id);
            var status = request.Status;
            request.Status = "Not Approved";
            request.RejectionReason = rejectionNotes;
            _context.Set<StationeryRequest>().AddOrUpdate(request);
            _context.SaveChanges();
            var audit = new StationeryAudit()
            {
                User = user,
                Request = request,
                DateTime = DateTime.Now,
                Action = "Rejected",
                Description = "Stationery Request rejected at " + request.Status + " level"
            };
            _context.StationeryAudits.Add(audit);
            _context.SaveChanges();
            var emailItems = "<table>" +
                                "<thead><tr><th>Item</th><th>Quantity</th><th>Total Cost</th></tr></thead>" +
                                "<tbody>";
            var requestItemsDb = _context.StationeryRequestItems
                .Include(i => i.Request)
                .Include(i => i.Item)
                .Where(i => i.Request.Id == id)
                .ToList();
            var totalCost = 0f;
            foreach (var item in requestItemsDb)
            {
                emailItems += "<tr><td>" + item.Item.Item + "</td><td>" + item.Quantity + "</td><td>" + String.Format("{0:C}", (item.Item.Cost / item.Item.PackSize) * item.Quantity) + "</td></tr>";
                totalCost += (item.Item.Cost / item.Item.PackSize) * item.Quantity;
            }
            var newItemsDb = _context.StationeryNewItems
                .Include(n => n.Request)
                .Where(n => n.Request.Id == id)
                .ToList();
            foreach (var item in newItemsDb)
            {
                emailItems += "<tr><td>" + item.Notes + "</td><td>" + item.Quantity + "</td><td></td></tr>";
            }
            emailItems += "</tbody></table>";
            var to = new MailAddress(request.SubmittedBy.Email, request.SubmittedBy.Initials);
            var from = new MailAddress("kesforms@kesforms.co.uk", "Stationery Request");
            var message = new MailMessage(from, to)
            {
                Subject = "Stationery Request - Rejected",
                IsBodyHtml = true
            };
            var baseUrl = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81","");
            var body = "Dear " + request.SubmittedBy.FirstName + ",<br /><br />" +
                        "The Stationery Request below has not been approved. Please find the details below and link to the portal where you can view or approve the request.<br /><br />" +
                        "<table>" +
                        "<tbody>" +
                        "<tr>" +
                        "<th align=\"left\">Reference</th>" +
                        "<td>" + request.Reference + "</td>" +
                        "</tr>" +
                        "<tr>" +
                        "<th align=\"left\">Rejection Reason</th>" +
                        "<td>" + rejectionNotes + "</td>" +
                        "</tr>" +
                        "<tr>" +
                        "<th align=\"left\">Budget</th>" +
                        "<td>" + request.Budget.Nominal.Description + (request.Budget.Department != null ? " " + request.Budget.Department.Description : "") + "</td>" +
                        "</tr>" +
                        "<tr>" +
                        "<th align=\"left\">Items</th>" +
                        "<td>" + emailItems + "</td>" +
                        "</tr>" +
                        "<tr>" +
                        "<th align=\"left\">Total Cost</th>" +
                        "<td>" + String.Format("{0:C}", totalCost) + "</td>" +
                        "</tr>" +
                        "</tbody>" +
                        "</table><br />" +
                        "<a href=\"" + baseUrl + "Stationery/Edit/" + request.Id + "\">View Request in Portal</a><br /><br />" +
                        "Many thanks.<br /><br /><br />" +
                        "Please email jjb@kes.hants.sch.uk if you have any issues.";
            message.CC.Add(new MailAddress(user.Email, user.Initials));
            message.CC.Add(new MailAddress("whb@kes.hants.sch.uk", "WHB"));
            if(status == "Budget Holder Approved" && request.SubmittedBy.Id != request.Budget.BudgetHolder.Id)
            {
                message.CC.Add(new MailAddress(request.Budget.BudgetHolder.Email, request.Budget.BudgetHolder.Initials));
            }
            message.Body = body;
            var error = new SendEmailDKIM().Send(message);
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
            return RedirectToAction("Index", "Stationery");
        }

        public ActionResult Copy(int id)
        {
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var rolesLinks = _context.ServiceUsersRolesLinks
                .Include(r => r.Role)
                .Where(r => r.User.Id == user.Id && r.Active == true)
                .Select(r => r.Role.Role)
                .ToList();
            var request = _context.StationeryRequests
                .Include(r => r.Budget)
                .Include(r => r.SubmittedBy)
                .Single(r => r.Id == id);
            var requestItems = _context.StationeryRequestItems
                .Include(i => i.Item)
                .Include(i => i.Request)
                .Where(i => i.Request.Id == id)
                .ToList();
            var newItems = _context.StationeryNewItems
                .Include(n => n.Request)
                .Where(n => n.Request.Id == id)
                .ToList();
            var formItems = new List<FormItems>();
            foreach (var item in requestItems)
            {
                formItems.Add(
                    new FormItems()
                    {
                        Item = item.Item.Item,
                        Quantity = item.Quantity.ToString(),
                        Notes = item.Notes
                    }
                );
            }
            var formNewItems = new List<FormItems>();
            foreach (var item in newItems)
            {
                formNewItems.Add(
                    new FormItems()
                    {
                        Item = "New Item",
                        Quantity = item.Quantity.ToString(),
                        Notes = item.Notes
                    }
                );
            }
            var requestVM = new NewStationeryRequestViewModel()
            {
                Request = request,
                Items = new List<SelectListItem>(),
                Budgets = _context.Budgets
                    .Include(b => b.Nominal)
                    .Include(b => b.Department)
                    .Select(b => new SelectListItem() { Text = b.Department.Code.Length > 1 ? b.Department.Description : b.Nominal.Description, Value = b.Id.ToString() })
                    .ToList(),
                BudgetId = request.Budget.Id.ToString(),
                ItemTypes = new List<SelectListItem>(),
                ItemList = _context.StationeryItems
                    .Include(i => i.Type)
                    .Include(i => i.Supplier)
                    .ToList(),
                RequestItems = JsonConvert.SerializeObject(formItems),
                NewItems = JsonConvert.SerializeObject(formNewItems),
                Roles = rolesLinks
            };
            requestVM.ItemTypes.Add(new SelectListItem() { Text = "All Items", Value = "All Items" });
            requestVM.ItemTypes.Add(new SelectListItem() { Text = "New Item", Value = "New Item" });
            requestVM.ItemTypes.AddRange(
                _context.StationeryTypes
                    .Select(t => new SelectListItem() { Text = t.Type, Value = t.Type })
                    .ToList()
            );
            var groups = _context.StationeryItems.Include(i => i.Type).OrderBy(i => i.Type.Id).GroupBy(i => i.Type.Type);
            foreach (var group in groups)
            {
                var optionGroup = new SelectListGroup { Name = group.Key };
                foreach (var item in group)
                {
                    requestVM.Items.Add(
                        new SelectListItem() { Text = item.Item + " (" + item.Description + ")", Value = item.Id.ToString(), Group = optionGroup }
                        );
                }
            }
            return View(requestVM);
        }

        public ActionResult Delete(int id)
        {
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var rolesLinks = _context.ServiceUsersRolesLinks
                .Include(r => r.Role)
                .Where(r => r.User.Id == user.Id && r.Active == true)
                .Select(r => r.Role.Role)
                .ToList();
            var request = _context.StationeryRequests
                .Include(r => r.Budget)
                .Include(r => r.Budget.Nominal)
                .Include(r => r.Budget.Department)
                .Include(r => r.Budget.BudgetHolder)
                .Include(r => r.SubmittedBy)
                .Single(r => r.Id == id);
            var requestItems = _context.StationeryRequestItems
                .Include(i => i.Item)
                .Include(i => i.Request)
                .Where(i => i.Request.Id == id)
                .ToList();
            var newItems = _context.StationeryNewItems
                .Include(n => n.Request)
                .Where(n => n.Request.Id == id)
                .ToList();
            var formItems = new List<FormItems>();
            foreach (var item in requestItems)
            {
                formItems.Add(
                    new FormItems()
                    {
                        Item = item.Item.Item,
                        Quantity = item.Quantity.ToString(),
                        Notes = item.Notes
                    }
                );
            }
            var formNewItems = new List<FormItems>();
            foreach (var item in newItems)
            {
                formNewItems.Add(
                    new FormItems()
                    {
                        Item = "New Item",
                        Quantity = item.Quantity.ToString(),
                        Notes = item.Notes
                    }
                );
            }
            var requestVM = new StationeryRequestRejectViewModel()
            {
                Request = request,
                RequestItems = formItems,
                NewItems = formNewItems,
                Roles = rolesLinks
            };
            return View(requestVM);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(FormCollection form)
        {
            var id = Int32.Parse(form["Request.Id"]);
            var request = _context.StationeryRequests.Single(r => r.Id == id);
            var requestItems = _context.StationeryRequestItems
                .Include(i => i.Request)
                .Where(i => i.Request.Id == id)
                .ToList();
            foreach(var item in requestItems)
            {
                _context.StationeryRequestItems.Remove(item);
                _context.SaveChanges();
            }
            var requestNewItems = _context.StationeryNewItems
                .Include(n => n.Request)
                .Where(n => n.Request.Id == id)
                .ToList();
            foreach(var item in requestNewItems)
            {
                _context.StationeryNewItems.Remove(item);
                _context.SaveChanges();
            }
            _context.StationeryRequests.Remove(request);
            _context.SaveChanges();
            return RedirectToAction("Index", "Stationery");
        }

        [UserRolesAuthorisation("Stationery","Admin")]
        public ActionResult Reports()
        {
            return View();
        }

        [UserRolesAuthorisation("Admin", "Stationery")]
        public ActionResult Orders(DateTime? startDateTime, DateTime? endDateTime)
        {
            if (startDateTime == null)
            {
                startDateTime = new DateTime(DateTime.Today.AddMonths(-1).Year, DateTime.Today.AddMonths(-1).Month, 1);
            }
            if (endDateTime == null)
            {
                var endcheck = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                endDateTime = endcheck.AddHours(-1);
                if (endDateTime < startDateTime)
                {
                    endDateTime = DateTime.Today;
                }
            }
            var orders = _context.StationeryRequestItems
                .Include(r => r.Item)
                .Include(r => r.Item.Supplier)
                .Include(r => r.Item.Type)
                .Include(r => r.Request)
                .Include(r => r.Request.Budget)
                .Include(r => r.Request.Budget.Nominal)
                .Include(r => r.Request.Budget.Department)
                .Include(r => r.Request.SubmittedBy)
                .ToList();
            var ordersNew = _context.StationeryNewItems
                .Include(r => r.Request)
                .Include(r => r.Request.Budget)
                .Include(r => r.Request.Budget.Nominal)
                .Include(r => r.Request.Budget.Department)
                .Include(r => r.Request.SubmittedBy)
                .ToList();
            foreach(var order in ordersNew)
            {
                var item = new StationeryRequestItem()
                {
                    Item = new StationeryItem() { Item = "New Item", PackSize = 1 },
                    Notes = order.Notes,
                    Quantity = order.Quantity,
                    Request = order.Request
                };
                orders.Add(item);
            }
            var query = from o in orders
                        where o.Request.SubmissionDateTime >= startDateTime && o.Request.SubmissionDateTime <= endDateTime
                        orderby o.Request.SubmissionDateTime
                        select new OrderItemDate()
                        {
                            RequestItem = o,
                            RequestDate = o.Request.SubmissionDateTime
                        };
            var ordersVM = new StationeryOrdersViewModel()
            {
                Items = query.ToList(),
                StartDateTime = (DateTime)startDateTime,
                EndDateTime = (DateTime)endDateTime
            };
            return View(ordersVM);
        }

        [UserRolesAuthorisation("Admin", "Stationery")]
        public ActionResult PurchaseOrders(DateTime? startDateTime, DateTime? endDateTime)
        {
            if (startDateTime == null)
            {
                startDateTime = new DateTime(DateTime.Today.AddMonths(-1).Year, DateTime.Today.AddMonths(-1).Month, 1);
            }
            if (endDateTime == null)
            {
                var endcheck = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                endDateTime = endcheck.AddHours(-1);
                if (endDateTime < startDateTime)
                {
                    endDateTime = DateTime.Today;
                }
            }
            var orders = _context.StationeryRequestItems
                .Include(r => r.Item)
                .Include(r => r.Item.Supplier)
                .Include(r => r.Item.Type)
                .Include(r => r.Request)
                .Include(r => r.Request.Budget)
                .Include(r => r.Request.Budget.Nominal)
                .Include(r => r.Request.Budget.Department)
                .Include(r => r.Request.SubmittedBy)
                .Where(r => r.Request.SubmissionDateTime >= startDateTime && r.Request.SubmissionDateTime <= endDateTime && r.Request.Status == "Fully Approved")
                .ToList();

            var ordersGrouped = orders
                .GroupBy(r => r.Item)
                .Select(r => new StationeryPurchaseOrderItem()
                {
                    Item = r.Key,
                    OrderQuanity = r.Sum(s => s.Quantity),
                    PackQuantity = (int)Math.Ceiling((double)r.Sum(s => s.Quantity) / (double)r.Key.PackSize),
                    Supplier = r.Key.Supplier
                })
                .ToList();
            foreach(var item in ordersGrouped)
            {
                var budgets = orders.Where(o => o.Item.Id == item.Item.Id).Select(o => new { Budget = o.Request.Budget, Quantity = o.Quantity }).ToList();
                var deps = "";
                foreach(var budget in budgets)
                {
                    deps += ", " + budget.Budget.Nominal.Description + " - " + budget.Budget.Department.Description + " (" + budget.Quantity + ")";
                }
                if((item.PackQuantity * item.Item.PackSize) - item.OrderQuanity != 0)
                    deps += ", Reprographics (" + ((item.PackQuantity * item.Item.PackSize) - item.OrderQuanity) + ")";
                item.Departments = deps.Substring(2, deps.Length - 2);
            }

            var ordersVM = new StationeryPurchaseOrderItemsViewModel()
            {
                Items = ordersGrouped,
                StartDateTime = (DateTime)startDateTime,
                EndDateTime = (DateTime)endDateTime
            };
            return View(ordersVM);
        }

        [UserRolesAuthorisation("Admin", "Stationery")]
        public ActionResult FBOPurchaseOrder(DateTime? startDateTime, DateTime? endDateTime)
        {
            if (startDateTime == null)
            {
                startDateTime = new DateTime(DateTime.Today.AddMonths(-1).Year, DateTime.Today.AddMonths(-1).Month, 1);
            }
            if (endDateTime == null)
            {
                var endcheck = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                endDateTime = endcheck.AddHours(-1);
                if (endDateTime < startDateTime)
                {
                    endDateTime = DateTime.Today;
                }
            }
            var orders = _context.StationeryRequestItems
                .Include(r => r.Item)
                .Include(r => r.Item.Supplier)
                .Include(r => r.Item.Type)
                .Include(r => r.Request)
                .Include(r => r.Request.Budget)
                .Include(r => r.Request.Budget.Nominal)
                .Include(r => r.Request.Budget.Department)
                .Include(r => r.Request.SubmittedBy)
                .Where(r => r.Request.SubmissionDateTime >= startDateTime && r.Request.SubmissionDateTime <= endDateTime && r.Request.Status == "Fully Approved" && r.Item.Supplier.Name == "Frank Berry Otter")
                .ToList();

            var depOrders = orders
                .Select(r => new StationeryPurchaseOrderItem()
                {
                    Item = r.Item,
                    OrderQuanity = (int)Math.Floor((double)r.Quantity / (double)r.Item.PackSize) * r.Item.PackSize,
                    PackQuantity = (int)Math.Floor((double)r.Quantity / (double)r.Item.PackSize),
                    Departments = r.Request.Budget.Nominal.Description + " - " + r.Request.Budget.Department.Description
                })
                .ToList();

            var depOrdersRem = orders
                .Select(r => new StationeryPurchaseOrderItem()
                {
                    Item = r.Item,
                    OrderQuanity = r.Quantity - ((int)Math.Floor((double)r.Quantity / (double)r.Item.PackSize) * r.Item.PackSize),
                    Departments = r.Request.Budget.Nominal.Description + " - " + r.Request.Budget.Department.Description
                })
                .Where(a => a.OrderQuanity != 0)
                .ToList();

            var repOrders = orders
                .GroupBy(o => o.Item)
                .Select(o => new StationeryPurchaseOrderItem()
                {
                    Item = o.Key,
                    OrderQuanity = o.Sum(r => r.Quantity) - depOrders.GroupBy(d => d.Item).Select(d => new { Item = d.Key, Sum = d.Sum(s => s.OrderQuanity) }).Single(i => i.Item.Id == o.Key.Id).Sum,
                    PackQuantity = (int)Math.Ceiling((double)(o.Sum(r => r.Quantity) - depOrders.GroupBy(d => d.Item).Select(d => new { Item = d.Key, Sum = d.Sum(s => s.OrderQuanity) }).Single(i => i.Item.Id == o.Key.Id).Sum) / (double)o.Key.PackSize)
                })
                .Where(r => r.PackQuantity != 0)
                .ToList();

            foreach(var item in repOrders)
            {
                var dep = "";
                foreach(var rem in depOrdersRem.Where(d => d.Item.Id == item.Item.Id))
                {
                    dep += ", " + rem.Departments + " (" + rem.OrderQuanity + ")";
                }
                if ((item.PackQuantity * item.Item.PackSize) - item.OrderQuanity != 0)
                    dep += ", Reprographics (" + ((item.PackQuantity * item.Item.PackSize) - item.OrderQuanity) + ")";
                item.Departments = "Reprographics ___ " + dep.Substring(2, dep.Length - 2);
            }

            depOrders.AddRange(repOrders);

            var ordersVM = new StationeryPurchaseOrderItemsViewModel()
            {
                Items = depOrders.Where(d => d.OrderQuanity != 0).ToList(),
                StartDateTime = (DateTime)startDateTime,
                EndDateTime = (DateTime)endDateTime
            };
            return View(ordersVM);
        }
    }
}