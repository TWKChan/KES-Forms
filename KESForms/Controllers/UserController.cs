using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Net;
using KESForms.Models;
using KESForms.Models.APIModels;
using KESForms.ViewModels;
using System.Data.Entity;
using System.Data.Entity.Migrations;
using Microsoft.AspNet.Identity;
using RestSharp;
using System.Xml;
using System.Threading.Tasks;
using System.Dynamic;
using Newtonsoft.Json;
using Microsoft.AspNet.Identity.EntityFramework;
using KESForms.Functions;
using System.IO;
using KESForms.Models.Catering;
using KESForms.Models.Facilities;
using KESForms.Models.Stationery;
using static System.Net.WebRequestMethods;

namespace KESForms.Controllers
{
    [Authorize]
    public class UserController : Controller
    {
        private ApplicationDbContext _context;
        private string kesBatchAPIKey = System.Web.Configuration.WebConfigurationManager.AppSettings["KESiSAMSBatchAPIKey"];
        private string kesBatchAPISec = System.Web.Configuration.WebConfigurationManager.AppSettings["KESiSAMSBatchAPISecret"];
        private string prepBatchAPIKey = System.Web.Configuration.WebConfigurationManager.AppSettings["PrepiSAMSBatchAPIKey"];
        private string prepBatchAPISec = System.Web.Configuration.WebConfigurationManager.AppSettings["PrepiSAMSBatchAPISecret"];
        private string PMBatchAPIKey = System.Web.Configuration.WebConfigurationManager.AppSettings["PMiSAMSBatchAPIKey"];
        private string PMBatchAPISec = System.Web.Configuration.WebConfigurationManager.AppSettings["PMiSAMSBatchAPISecret"];

        public List<iSAMSUser> GetUsers()
        {
            var users = new List<iSAMSUser>();
            do
            {
                try
                {
                    var username = User.Identity.GetUserName();
                    var options = new RestClientOptions();
                    //20261216 - TWKC Update for Batch API OAuth2
                    var authToken = "";
                    string baseURL = "";
                    string batchAPIKey = "";
                    string batchAPISecret = "";

                    if (username.Contains(@"@kes-prep"))
                    {
                        baseURL = "https://kes-prep.isamshosting.cloud";
                        batchAPIKey = prepBatchAPIKey;
                        batchAPISecret = prepBatchAPISec;
                        //options = new RestClientOptions("https://isams.stroud-kes.org.uk" + "/api/batch/1.0/json.ashx?apiKey=" + stroudBatchAPIKey);
                    }
                    else if(username.Contains(@"@princes"))
                    {
                        baseURL = "https://princesmeadschool.isamshosting.cloud";
                        batchAPIKey = PMBatchAPIKey;
                        batchAPISecret = PMBatchAPISec;
                    }
                    else
                    {
                        baseURL = "https://kes-senior.isamshosting.cloud";
                        batchAPIKey = kesBatchAPIKey;
                        batchAPISecret = kesBatchAPISec;

                        //options = new RestClientOptions("https://kes-senior.isamshosting.cloud/" + "/api/batch/1.0/json.ashx?apiKey=" + kesBatchAPIKey);
                    }


                    // Get auth token - Update for Batch API OAuth2
                    authToken = GetAuthToken(baseURL, batchAPIKey, batchAPISecret, "apiv1");


                    var client = new RestClient(baseURL + "/api/batch/1.0/json.ashx?apiKey=" + batchAPIKey);
                    var request = new RestRequest();
                    //var xml = new XmlDocument();
                    var userData = String.Format(
                            "<?xml version=\"1.0\" encoding=\"utf - 8\" ?>\n" +
                            "<Filters>\n" +
                            "<MethodsToRun>\n" +
                            "<Method>ControlPanel_GetAllUsers</Method>\n" +
                            "</MethodsToRun>\n" +
                            "</Filters>"
                        );
                    //xml.LoadXml(userData);
                    request.AddStringBody(userData, ContentType.Xml);
                    request.AddHeader("Authorization", authToken);
                    
                    var result = Task.Run(async () => await client.ExecutePostAsync(request)).Result;
                    dynamic usersDynamic = JsonConvert.DeserializeObject<ExpandoObject>(result.Content);
                    List<iSAMSUser> usersAPI = JsonConvert.DeserializeObject<List<iSAMSUser>>(JsonConvert.SerializeObject(usersDynamic.iSAMS.ControlPanel.Users.User));
                    users.AddRange(usersAPI);
                }
                catch (Exception e)
                {
                    var fName = "Log_" + DateTime.Now.ToString("dd_MM_yyyy_HH_mm_ss") + ".txt";
                    var file = Server.MapPath("~/App_Data/" + fName);
                    using (var sw = new StreamWriter(file))
                    {
                        sw.Write(e.HelpLink + Environment.NewLine
                            + e.Message + Environment.NewLine
                            + e.Source + Environment.NewLine
                            + e.StackTrace + Environment.NewLine
                            + Request.Url.Host + Environment.NewLine
                            + Environment.UserName + Environment.NewLine
                            + Request.ServerVariables["LOCAL_ADDR"] + Environment.NewLine
                            + Request.ServerVariables["HTTPS"] + Environment.NewLine
                            + Request.ServerVariables["PATH_INFO"] + Environment.NewLine
                            + Request.ServerVariables["PATH_TRANSLATED"] + Environment.NewLine
                            + Request.ServerVariables["SERVER_PORT"]
                            );
                    }
                }
            }
            while (!users.Any());
            return users;
        }

        public UserController()
        {
            _context = new ApplicationDbContext();
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls
                   | SecurityProtocolType.Tls11
                   | SecurityProtocolType.Tls12
                   | SecurityProtocolType.Ssl3;
        }

        protected override void Dispose(bool disposing)
        {
            _context.Dispose();
        }

        [UserRolesAuthorisation("Admin")]
        // GET: User
        public ActionResult Index(string message)
        {
            if(message == "password")
            {
                ViewBag.Message = message;
            }
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var userRoles = _context.ServiceUsersRolesLinks
                .Include(r => r.User)
                .Include(r => r.Role)
                .Where(r => r.Active == true && r.User.Id == user.Id);
            var users = new List<ServiceUser>();
            var userDeletes = new List<UserIndexViewModel>();
            var role = "";
            if (userRoles.Any(r => r.Role.Role == "Admin"))
            {
                userDeletes.AddRange(_context.ServiceUsers.Select(u => new UserIndexViewModel(){ServiceUser = u, Delete = false}).ToList());
                role += "Admin";
            }
            else
            {
                users.AddRange(_context.ServiceUsers
                    .Where(u => u.Id == user.Id)
                    .ToList());
                role += "User";
                foreach (var userDelete in users)
                {
                    userDeletes.Add(new UserIndexViewModel()
                    {
                        ServiceUser = userDelete,
                        Delete = false
                    });
                }
            }
            ViewBag.UserRole = role;
            return View(userDeletes);
        }

        public ActionResult Creater(string email, string url)
        {
            var aUser = new EmailUrlViewModel()
            {
                Email = email,
                Url = url
            };
            return RedirectToAction("Create", "User", aUser);
        }

        [HttpGet]
        public ActionResult Create(EmailUrlViewModel aUser)
        {
            var username = User.Identity.GetUserName();
            var roleLinks = _context.ServiceUsersRolesLinks
                .Include(r => r.Role)
                .Where(r => r.User.Email == username && r.Active == true)
                .ToList();
            var userUrl = new ServiceUserUrlViewModel()
            {
                Roles = _context.ServiceUserRoles
                    .Select(r => new SelectListItem { Text = r.Role, Value = r.Id.ToString() })
                    .ToList(),
                UserRoles = roleLinks
            };
            var user = new ServiceUser()
            {
                ActiveUser = true
            };
            userUrl.User = user;
            if (aUser.Email != null && aUser.Email != "Duplicate")
            {

                user.Email = aUser.Email;
                //20161216 Better Error handling
                //var iSAMSUsers = GetUsers().Where(u => u.Name.Substring(0, 2) != "X-");
                //var iSAMSUser = iSAMSUsers.FirstOrDefault(i => i.Email.ToLower() == aUser.Email.ToLower());
                var iSAMSUsers = GetUsers()
                    .Where(u => !string.IsNullOrEmpty(u.Name) &&
                    !u.Name.StartsWith("X-"));

                var iSAMSUser = iSAMSUsers.FirstOrDefault(i =>
                    !string.IsNullOrWhiteSpace(i.Email) &&
                    string.Equals(
                        i.Email.Trim(),
                        aUser.Email?.Trim(),
                        StringComparison.OrdinalIgnoreCase));
                userUrl.Url = aUser.Url;
                if (iSAMSUser != null)
                {
                    user.FirstName = iSAMSUser.Forename;
                    user.Surname = iSAMSUser.Surname;
                    user.Initials = iSAMSUser.Name;
                    var dbUser = _context.ServiceUsers.Add(user);
                    _context.SaveChanges();
                    var roles = _context.ServiceUserRoles.ToList();
                    foreach (var role in roles)
                    {
                        var roleLink = new ServiceUsersRolesLink()
                        {
                            User = dbUser,
                            Role = role,
                            Active = false
                        };
                        _context.ServiceUsersRolesLinks.Add(roleLink);
                        _context.SaveChanges();
                    }
                    return RedirectToAction("Index", "Home");
                }
 
            }
            if(aUser.Email != "Duplicate")
            {
                ViewBag.Message = "";
            }
            else
            {
                ViewBag.Message = "Duplicate";
            }
            return View(userUrl);
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Create(FormCollection form)
        {
            var uUser = new ServiceUser()
            {
                Initials = form["User.Initials"],
                FirstName = form["User.FirstName"],
                Surname = form["User.Surname"],
                Email = form["User.Email"],
                ActiveUser = bool.Parse(form["User.ActiveUser"].Replace("true,false", "true"))
            };
            var selectedRoles = new List<string>();
            if (form["SelectedRoles"] != null)
            {
                selectedRoles.AddRange(form["SelectedRoles"].Split(',').ToList());
            }
            var aUser = new ServiceUserUrlViewModel()
            {
                User = uUser,
                Url = form["Url"],
                SelectedRoles = selectedRoles
            };
            var email = form["User.Email"];
            var userCheck = _context.ServiceUsers.Where(u => u.Email == email).Count() > 0;
            if (!ModelState.IsValid)
            {
                var user = new ServiceUser()
                {
                    Email = aUser.User.Email
                };
                var username = User.Identity.GetUserName();
                var roleLinks = _context.ServiceUsersRolesLinks
                    .Include(r => r.Role)
                    .Where(r => r.User.Email == username && r.Active == true)
                    .ToList();
                var userUrl = new ServiceUserUrlViewModel()
                {
                    User = user,
                    Url = aUser.Url,
                    Roles = _context.ServiceUserRoles
                        .Select(r => new SelectListItem { Text = r.Role, Value = r.Id.ToString() })
                        .ToList(),
                    UserRoles = roleLinks
                };
                return View("Create", userUrl);
            }
            if (aUser.User.Id == 0 && !userCheck)
            {
                var roles = _context.ServiceUserRoles.ToList();
                var roleLinks = new List<ServiceUsersRolesLink>();
                foreach (var role in roles)
                {
                    bool active;
                    if (aUser.SelectedRoles != null && aUser.SelectedRoles.Contains(role.Id.ToString()))
                    {
                        active = true;
                    }
                    else
                    {
                        active = false;
                    }
                    var roleLink = new ServiceUsersRolesLink()
                    {
                        User = aUser.User,
                        Role = role,
                        Active = active
                    };
                    roleLinks.Add(roleLink);
                }
                _context.ServiceUsers.Add(aUser.User);
                _context.SaveChanges();
                foreach (var roleLink in roleLinks)
                {
                    _context.ServiceUsersRolesLinks.Add(roleLink);
                    _context.SaveChanges();
                }
            }
            if (userCheck)
            {
                var duplicate = new EmailUrlViewModel()
                {
                    Email = "Duplicate"
                };
                return RedirectToAction("Create", "User", duplicate);
            }
            if (aUser.Url == null)
            {
                return RedirectToAction("Index", "User");
            }
            else
            {
                return RedirectToAction("Index", "Home");
            }
        }

        [HttpGet]
        public ActionResult Edit(int userid, string url, string message)
        {
            var username = User.Identity.GetUserName();
            ViewBag.Message = message;
            var user = _context.ServiceUsers
                .SingleOrDefault(u => u.Id == userid);
            var userRoles = _context.ServiceUsersRolesLinks
                .Include(l => l.User)
                .Include(l => l.Role)
                .Where(l => l.User.Email == username && l.Active)
                .ToList();
            if (user != null)
            {
                if (user.Email != username && !userRoles.Any(r => r.Role.Role == "Admin"))
                {
                    return RedirectToAction("Index", "Home");
                }
                if (user.Email == username)
                {
                    ViewBag.IsUser = true;
                }
                else
                {
                    ViewBag.IsUser = false;
                }
                var dbRoleLinks = _context.ServiceUsersRolesLinks
                    .Include(r => r.Role)
                    .Where(r => r.User.Email == username && r.Active == true)
                    .ToList();
                var store = new UserStore<ApplicationUser>(_context);
                var manager = new UserManager<ApplicationUser>(store);
                var hasPassword = false;
                if (manager.HasPassword(User.Identity.GetUserId()))
                {
                    hasPassword = true;
                }
                var userUrl = new ServiceUserUrlViewModel()
                {
                    User = user,
                    Roles = _context.ServiceUserRoles
                        .Select(r => new SelectListItem { Text = r.Role, Value = r.Id.ToString() })
                        .ToList(),
                    UserRoles = dbRoleLinks,
                    Url = url,
                    HasPassword = hasPassword
                };
                var selectedRoles = new List<string>();
                var roleLinks = _context.ServiceUsersRolesLinks
                    .Include(r => r.Role)
                    .Where(r => r.User.Id == user.Id && r.Active == true).ToList();
                if (roleLinks != null)
                {
                    foreach (var roleLink in roleLinks)
                    {
                        selectedRoles.Add(roleLink.Role.Id.ToString());
                    }
                    userUrl.SelectedRoles = selectedRoles;
                }

                var userDeleteCount = 0;
                if (user.Email != username)
                {
                    userDeleteCount += _context.CateringRequests
                        .Include(r => r.SubmittedBy)
                        .Where(r => r.SubmittedBy.Id == user.Id)
                        .Count();
                    userDeleteCount += _context.CateringRequests
                        .Include(r => r.SubmittedBy)
                        .Include(r => r.Budget)
                        .Include(r => r.Budget.BudgetHolder)
                        .Where(r => r.Budget.BudgetHolder.Id == user.Id && r.Budget.BudgetHolder.Id != r.SubmittedBy.Id)
                        .Count();
                    userDeleteCount += _context.FacilitiesRequests
                        .Include(r => r.SubmittedBy)
                        .Where(r => r.SubmittedBy.Id == user.Id)
                        .Count();
                    userDeleteCount += _context.StationeryRequests
                        .Include(r => r.SubmittedBy)
                        .Where(r => r.SubmittedBy.Id == user.Id)
                        .Count();
                    userDeleteCount += _context.StationeryRequests
                        .Include(r => r.SubmittedBy)
                        .Include(r => r.Budget)
                        .Include(r => r.Budget.BudgetHolder)
                        .Where(r => r.Budget.BudgetHolder.Id == user.Id && r.Budget.BudgetHolder.Id != r.SubmittedBy.Id)
                        .Count();
                    userDeleteCount += _context.Budgets
                        .Include(b => b.BudgetHolder)
                        .Where(b => b.BudgetHolder.Id == user.Id)
                        .Count();
                    if (userDeleteCount == 0)
                    {
                        userUrl.Delete = true;
                    }
                    else
                    {
                        userUrl.Delete = false;
                    }
                }
                else
                {
                    userUrl.Delete = false;
                }
                return View(userUrl);
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }
        public static string GetAuthToken(string url, string clientId, string clientSecret, string scope = "restapi")
        {
            var tokenType = "";
            var authToken = "";
            var clientAuth = new RestClient(url);
            var requestAuth = new RestRequest("/auth/connect/token", Method.Post);

            requestAuth.AddHeader("Content-Type", "application/x-www-form-urlencoded");
            requestAuth.AddParameter("client_id", clientId);
            requestAuth.AddParameter("client_secret", clientSecret);
            requestAuth.AddParameter("grant_type", "client_credentials");
            requestAuth.AddParameter("scope", scope);

            var response = clientAuth.Execute(requestAuth);

            if (response.StatusCode == System.Net.HttpStatusCode.OK)
            {
                dynamic content = JsonConvert.DeserializeObject(response.Content);
                tokenType += (string)content.token_type;
                authToken += (string)content.access_token;

                return tokenType + " " + authToken;
            }
            else
            {
                return "Error retrieving API Access Token";
            }
        }
        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Edit(FormCollection form)
        {
            if (form["User.Id"].Length > 0)
            {
                var url = form["Url"];
                var userId = Int32.Parse(form["User.Id"]);
                var userInUse = bool.Parse(form["User.ActiveUser"].Replace("true,false", "true"));
                var user = new ServiceUser()
                {
                    Id = userId,
                    Initials = form["User.Initials"],
                    FirstName = form["User.FirstName"],
                    Surname = form["User.Surname"],
                    Email = form["User.Email"],
                    ActiveUser = userInUse
                };
                var selectedRoles = new List<string>();
                if (form["SelectedRoles"] != null)
                {
                    selectedRoles.AddRange(form["SelectedRoles"].Split(',').ToList());
                }
                var roles = _context.ServiceUserRoles.ToList();
                var dbUser = _context.ServiceUsers.Single(u => u.Id == userId);
                if(user.Email != dbUser.Email)
                {
                    var userASP = _context.Users.Single(u => u.UserName == dbUser.Email);
                    userASP.UserName = user.Email;
                    userASP.Email = user.Email;
                    _context.Users.AddOrUpdate(userASP);
                    HttpContext.GetOwinContext().Authentication.SignOut(DefaultAuthenticationTypes.ApplicationCookie);
                }
                var roleLinks = _context.ServiceUsersRolesLinks.Where(r => r.User.Id == dbUser.Id);
                foreach (var role in roles)
                {
                    bool active;
                    if (selectedRoles.Contains(role.Id.ToString()))
                    {
                        active = true;
                    }
                    else
                    {
                        active = false;
                    }
                    if (roleLinks.Any(r => r.Role.Id == role.Id))
                    {
                        var roleLink = roleLinks.Single(r => r.Role.Id == role.Id);
                        roleLink.Active = active;
                        _context.Set<ServiceUsersRolesLink>().AddOrUpdate(roleLink);
                        _context.SaveChanges();
                    }
                    else
                    {
                        var roleLink = new ServiceUsersRolesLink()
                        {
                            User = dbUser,
                            Role = role,
                            Active = active
                        };
                        _context.ServiceUsersRolesLinks.Add(roleLink);
                        _context.SaveChanges();
                    }
                }
                _context.Set<ServiceUser>().AddOrUpdate(user);
                _context.SaveChanges();
                if (url == "")
                {
                    return RedirectToAction("Index", "User");
                }
                else
                {
                    return Redirect(url);
                }
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
        }

        [UserRolesAuthorisation("Admin")]
        [HttpGet]
        public ActionResult Delete(int id)
        {
            var user = _context.ServiceUsers.SingleOrDefault(u => u.Id == id);
            if (user != null)
                return View(user);
            else
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
        }

        [UserRolesAuthorisation("Admin")]
        [ValidateAntiForgeryToken]
        [HttpPost]
        public ActionResult Delete(ServiceUser user)
        {
            if (ModelState.IsValid && user != null)
            {
                var budgetRestrictions = _context.BudgetRestictions.Include(b => b.User)
                    .Where(b => b.User.Id == user.Id).ToList();
                foreach (var restrict in budgetRestrictions)
                {
                    _context.Set<BudgetRestiction>().Remove(restrict);
                    _context.SaveChanges();
                }
                var audits = _context.AuditRequests.Include(a => a.User)
                    .Where(a => a.User.Id == user.Id).ToList();
                foreach (var audit in audits)
                {
                    audit.User = null;
                    _context.Set<AuditRequest>().AddOrUpdate(audit);
                    _context.SaveChanges();
                }
                var emails = _context.EmailAudits.Include(e => e.SubmittedBy).Where(e => e.SubmittedBy.Id == user.Id)
                    .ToList();
                foreach (var email in emails)
                {
                    email.SubmittedBy = null;
                    _context.Set<EmailAudit>().AddOrUpdate(email);
                    _context.SaveChanges();
                }
                var userGroups = _context.ServiceUsersGroupsLinks.Include(g => g.ServiceUser)
                    .Where(g => g.ServiceUser.Id == user.Id).ToList();
                foreach (var group in userGroups)
                {
                    _context.Set<ServiceUsersGroupsLink>().Remove(group);
                    _context.SaveChanges();
                }
                var roleLinks = _context.ServiceUsersRolesLinks.Where(r => r.User.Id == user.Id).ToList();
                foreach (var roleLink in roleLinks)
                {
                    var dbRoleLink = _context.ServiceUsersRolesLinks.Single(r => r.Id == roleLink.Id);
                    _context.ServiceUsersRolesLinks.Remove(dbRoleLink);
                    _context.SaveChanges();
                }
                var aspUser = _context.Users.SingleOrDefault(u => u.UserName == user.Email);
                if(aspUser != null)
                {
                    _context.Users.Remove(aspUser);
                    _context.SaveChanges();
                }
                var serviceUser = _context.ServiceUsers.Find(user.Id);
                _context.ServiceUsers.Remove(serviceUser);
                _context.SaveChanges();
                return RedirectToAction("Index", "User");
            }
            return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
        }

        public ActionResult EditProfile()
        {
            var username = User.Identity.GetUserName();
            var userId = _context.ServiceUsers.Single(u => u.Email == username).Id;
            return RedirectToAction("Edit", "User", new { userid = userId, url = Request.UrlReferrer.ToString() });
        }

        [AllowAnonymous]
        public ActionResult AccessDenied()
        {
            return View();
        }

        [UserRolesAuthorisation("Admin")]
        public async Task<ActionResult> ResetPassword(int id, string message)
        {
            var user = _context.ServiceUsers.Single(u => u.Id == id);        

            var identity = _context.Users.Single(u => u.UserName == user.Email);
            await ResetPasswordHash(identity);
            var baseUrl = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81","");
            if(message == "Index")
            {
                return RedirectToAction("Index", new { message = "password" });
            }
            else
            {
                return RedirectToAction("Edit", new { userid = id, url = baseUrl, message = "password" });
            }
        }

        public async Task<ActionResult> ResetOwnPassword(int id)
        {
            var username = User.Identity.GetUserName();
            var userId = _context.ServiceUsers.Single(u => u.Email == username).Id;
            var identity = _context.Users.Single(u => u.UserName == username);
            if (id == userId)
            {
                await ResetPasswordHash(identity);
                var baseUrl = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81", "");
                return RedirectToAction("Edit", new { userid = id, url = baseUrl, message = "password" });
            }
            throw new UnauthorizedAccessException();
        }

        private async Task<int> ResetPasswordHash(ApplicationUser identity)
        {
            var store = new UserStore<ApplicationUser>(_context);
            var manager = new UserManager<ApplicationUser>(store);
            if (manager.HasPassword(identity.Id))
            {
                manager.RemovePassword(identity.Id);
            }
            var passwordHash = manager.PasswordHasher.HashPassword("password");
            await store.SetPasswordHashAsync(identity, passwordHash);
            await manager.UpdateAsync(identity);
            return 1;
        }
    }
}