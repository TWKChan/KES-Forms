using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web.Http;
using System.Net.Mail;
using KESForms.Models.APIModels;
using KESForms.Models;
using System.Data.Entity;
using KESForms.Functions;
//using RestSharp;
using Newtonsoft.Json;
using System.Dynamic;
using System.Threading.Tasks;
using System.Globalization;

namespace KESForms.Controllers.APIs
{
    public class EmailAPIController : ApiController
    {
        private ApplicationDbContext _context;
        private string kesBatchAPIKey = System.Web.Configuration.WebConfigurationManager.AppSettings["KESiSAMSBatchAPIKey"];
        //private string stroudBatchAPIKey = System.Web.Configuration.WebConfigurationManager.AppSettings["StroudiSAMSBatchAPIKey"];

        public EmailAPIController()
        {
            _context = new ApplicationDbContext();
        }

        protected override void Dispose(bool disposing)
        {
            _context.Dispose();
        }

        // GET api/<controller>
        [HttpGet]
        [Route("api/email/remind")]
        public Result Remind(string username, string password)
        {
            var result = new Result();
            var start = DateTime.Today.AddDays(1);
            var startDay = start.DayOfWeek;
            if (username == "api" && password == "oneeyedmanisking" && DateTime.Now.DayOfWeek != DayOfWeek.Sunday && DateTime.Now.DayOfWeek != DayOfWeek.Saturday)
            {
                var baseUrl = Request.RequestUri.GetLeftPart(UriPartial.Authority);
                DateTime end;
                if(startDay == DayOfWeek.Saturday)
                {
                    end = DateTime.Today.AddDays(4);
                }
                else
                {
                    end = DateTime.Today.AddDays(2);
                }
                var facilitiesRequests = _context.FacilitiesRequestDates
                    .Include(d => d.Request)
                    .Include(d => d.Request.SubmittedBy)
                    .Where(d => ((DbFunctions.TruncateTime(d.EventStartDateTime) >= start && DbFunctions.TruncateTime(d.EventStartDateTime) < end)
                            | (DbFunctions.TruncateTime(d.EventStartDateTime) == DateTime.Today 
                                && DbFunctions.TruncateTime(d.Request.SubmissionDateTime) >= DbFunctions.AddDays(DateTime.Today, -1)))
                            && !d.Cancelled
                        )
                    .OrderBy(d => d.EventStartDateTime)
                    .ToList();
                if(facilitiesRequests.Count() > 0 && startDay != DayOfWeek.Sunday && startDay != DayOfWeek.Monday)
                {
                    var tof = new MailAddress("facilities@kes.hants.sch.uk", "Facilities");
                    var fromf = new MailAddress("kesforms@kesforms.co.uk", "KES Forms");
                    var messagef = new MailMessage(fromf, tof)
                    {
                        Subject = "Upcoming Facilities Requests",
                        IsBodyHtml = true
                    };
                    var tablef = "<table>" +
                        "<thead><tr><th>Event</th><th>Start</th><th>End</th><th>Location(s)</th><th>Notes</th><th></th></tr></thead><tbody>";
                    foreach(var request in facilitiesRequests)
                    {
                        tablef += "<tr><td>" + request.Request.Event + "</td>" +
                            "<td>" + request.EventStartDateTime.ToString("dd/MM/yyyy HH:mm") + "</td>" +
                            "<td>" + request.EventEndDateTime.ToString("dd/MM/yyyy HH:mm") + "</td>";
                        var locations = _context.EventLocations
                            .Where(l => l.Request.Id == request.Request.Id)
                            .ToList();
                        var locationsf = "<td>";
                        foreach(var location in locations)
                        {
                            locationsf += location.Location + " - " + location.Layout + " - " + location.Notes + "<br />";
                        }
                        locationsf += "</td>";
                        tablef += locationsf +
                            "<td>Special Equipment - " + request.Request.SpecialEquipment + "<br />" +
                            "Notes - " + request.Request.Comments + "</td>" +
                            "<td><a href =\"" + baseUrl + "/Facilities/Edit/" + request.Request.Id + "\">View Request in Portal</a></td>";
                    }
                    tablef += "</tbody></table>";
                    var bodyf = "Dear Facilities,<br /><br /> " +
                        "Please find the Facilities Requests that are required tomorrow (or over the weekend) below.<br /><br />" +
                        tablef + "<br /><br />Many thanks.<br /><br /><br />" +
                        "Please email jjb@kes.hants.sch.uk if you have any issues.";
                    messagef.Body = bodyf;
                    var error = new SendEmailDKIM().Send(messagef);
                    var emailAudit = new EmailAudit()
                    {
                        ToEmail = tof.Address,
                        ToName = tof.DisplayName,
                        FromEmail = fromf.Address,
                        FromName = fromf.DisplayName,
                        Subject = messagef.Subject,
                        Body = messagef.Body,
                        SubmissionDate = DateTime.Now
                    };
                    var dbEmailAudit = _context.EmailAudits.Add(emailAudit);
                    _context.SaveChanges();
                }
                var cateringRequests = _context.RequestDates
                    .Include(d => d.Request)
                    .Include(d => d.Request.Approval)
                    .Include(d => d.Request.SubmittedBy)
                    .Where(d => ((DbFunctions.TruncateTime(d.EventStartDateTime) >= start && DbFunctions.TruncateTime(d.EventStartDateTime) < end)
                            | (DbFunctions.TruncateTime(d.EventStartDateTime) == DateTime.Today
                                && DbFunctions.TruncateTime(d.Request.SubmissionDateTime) >= DbFunctions.AddDays(DateTime.Today, -1)))
                            && !d.Cancelled
                        )
                    .OrderBy(d => d.EventStartDateTime)
                    .ToList();
                if(cateringRequests.Count() > 0 && startDay != DayOfWeek.Sunday && startDay != DayOfWeek.Monday)
                {
                    var fromc = new MailAddress("kesforms@kesforms.co.uk", "KES Forms");
                    var messagec = new MailMessage()
                    {
                        From = fromc,
                        Subject = "Upcoming Catering Requests",
                        IsBodyHtml = true
                    };
                    var cateringMemebers = _context.ServiceUsersRolesLinks
                        .Include(l => l.Role)
                        .Include(l => l.User)
                        .Where(l => l.Role.Role == "Sodexo" && l.Active == true)
                        .ToList();
                    foreach (var member in cateringMemebers)
                    {
                        messagec.To.Add(new MailAddress(member.User.Email, member.User.Initials));
                    }
                    var tablec = "<table>" +
                        "<thead><tr><th>Event</th><th>Start</th><th>End</th><th>Status</th><th></th></tr></thead><tbody>";
                    foreach (var request in cateringRequests)
                    {
                        tablec += "<tr><td>" + request.Request.Event + "</td>" +
                            "<td>" + request.EventStartDateTime.ToString("dd/MM/yyyy HH:mm") + "</td>" +
                            "<td>" + request.EventEndDateTime.ToString("dd/MM/yyyy HH:mm") + "</td>" +
                            "<td>" + request.Request.Approval.Level + "<br />" +
                            "<td><a href =\"" + baseUrl + "/Catering/Edit/" + request.Request.Id + "\">View Request in Portal</a></td>";
                    }
                    tablec += "</tbody></table>";
                    var bodyc = "Dear Catering,<br /><br /> " +
                        "Please find the Catering Requests that are required tomorrow (or over the weekend) below.<br /><br />" +
                        tablec + "<br /><br />Many thanks.<br /><br /><br />" +
                        "Please email jjb@kes.hants.sch.uk if you have any issues.";
                    messagec.Body = bodyc;
                    var error = new SendEmailDKIM().Send(messagec);
                    var emailAudit = new EmailAudit()
                    {
                        ToEmail = messagec.To.First().Address,
                        ToName = messagec.To.First().DisplayName,
                        FromEmail = fromc.Address,
                        FromName = fromc.DisplayName,
                        Subject = messagec.Subject,
                        Body = messagec.Body,
                        SubmissionDate = DateTime.Now
                    };
                    var dbEmailAudit = _context.EmailAudits.Add(emailAudit);
                    _context.SaveChanges();
                    foreach (var address in messagec.To)
                    {
                        if(address != messagec.To.First())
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
                result.Id = 1;
                result.ResultType = "success";
            }
            else if (DateTime.Now.DayOfWeek == DayOfWeek.Sunday | DateTime.Now.DayOfWeek == DayOfWeek.Saturday)
            {
                result.Id = 3;
                result.ResultType = "Closed for the weekend";
            }
            else
            {
                result.Id = 2;
                result.ResultType = "failure";
            }
            return result;
        }

        [HttpGet]
        [Route("api/email/chase")]
        public Result Chase(string username, string password)
        {
            var result = new Result();
            if (username == "api" && password == "oneeyedmanisking" && (DateTime.Now.DayOfWeek == DayOfWeek.Monday | DateTime.Now.DayOfWeek == DayOfWeek.Thursday))
            {
                var baseUrl = Request.RequestUri.GetLeftPart(UriPartial.Authority);
                var auditRequests = _context.AuditRequests.Include(a => a.Request);
                var sodexoRequests = _context.CateringRequests
                    .Include(d => d.Approval)
                    .Include(d => d.SubmittedBy)
                    .Where(r => r.Approval.Level == "Submitted" &&
                        ((
                            auditRequests.Any(a => a.Request.Id == r.Id && a.Action == "Edit") &&
                            DbFunctions.DiffDays(
                                auditRequests.Where(a => a.Request.Id == r.Id && a.Action == "Edit").Select(a => a.DateTime).DefaultIfEmpty(r.SubmissionDateTime).Max(),
                                DateTime.Now) > 2
                        ) | (
                            DbFunctions.DiffDays(r.SubmissionDateTime, DateTime.Now) > 2 &&
                            !auditRequests.Any(a => a.Request.Id == r.Id && a.Action == "Edit")
                        ))
                        )
                    .ToList();
                if (sodexoRequests.Count() > 0)
                {
                    var sodexoRequestsAll = _context.CateringRequests
                    .Include(d => d.Approval)
                    .Include(d => d.SubmittedBy)
                    .Where(r => r.Approval.Level == "Submitted")
                    .ToList();
                    var fromc = new MailAddress("kesforms@kesforms.co.uk", "KES Forms");
                    var messagec = new MailMessage()
                    {
                        From = fromc,
                        Subject = "Catering Requests Approval Outstanding",
                        IsBodyHtml = true
                    };
                    var cateringMemebers = _context.ServiceUsersRolesLinks
                        .Include(l => l.Role)
                        .Include(l => l.User)
                        .Where(l => l.Role.Role == "Sodexo" && l.Active == true)
                        .ToList();
                    foreach (var member in cateringMemebers)
                    {
                        messagec.To.Add(new MailAddress(member.User.Email, member.User.Initials));
                    }
                    var tablec = "<table>" +
                        "<thead><tr><th>Event</th><th>Submitted By</th><th>Submitted</th><th>Status</th><th>Days Outstanding</th><th></th></tr></thead><tbody>";
                    foreach (var request in sodexoRequestsAll)
                    {
                        var days = Math.Floor(DateTime.Now.Subtract(
                                auditRequests.Where(a => a.Request.Id == request.Id && a.Action == "Edit")
                                    .Select(a => a.DateTime)
                                    .DefaultIfEmpty(request.SubmissionDateTime)
                                    .Max()
                            ).TotalDays);
                        tablec += "<tr><td>" + request.Event + "</td>" +
                            "<td>" + request.SubmittedBy.Initials + "</td>" +
                            "<td>" + request.SubmissionDateTime.ToString("dd/MM/yyyy HH:mm") + "</td>" +
                            "<td>" + request.Approval.Level + "</td>" +
                            "<td>" + days + "</td>" +
                            "<td><a href =\"" + baseUrl + "/Catering/Edit/" + request.Id + "\">View Request in Portal</a></td>";
                    }
                    tablec += "</tbody></table>";
                    var bodyc = "Dear Catering,<br /><br /> " +
                        "Please find the Catering Requests that are awaiting your approval below.<br /><br />" +
                        tablec + "<br /><br />Many thanks.<br /><br /><br />" +
                        "Please email jjb@kes.hants.sch.uk if you have any issues.";
                    messagec.Body = bodyc;
                    var error = new SendEmailDKIM().Send(messagec);
                    var emailAudit = new EmailAudit()
                    {
                        ToEmail = messagec.To.First().Address,
                        ToName = messagec.To.First().DisplayName,
                        FromEmail = fromc.Address,
                        FromName = fromc.DisplayName,
                        Subject = messagec.Subject,
                        Body = messagec.Body,
                        SubmissionDate = DateTime.Now
                    };
                    var dbEmailAudit = _context.EmailAudits.Add(emailAudit);
                    _context.SaveChanges();
                    foreach (var address in messagec.To)
                    {
                        if (address != messagec.To.First())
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
                var financeRequests = _context.CateringRequests
                    .Include(d => d.Approval)
                    .Include(d => d.SubmittedBy)
                    .Where(r => r.Approval.Level == "Budget Holder Approved" &&
                        auditRequests.Any(a => a.Request.Id == r.Id && a.Action == "Authorise") &&
                        DbFunctions.DiffDays(
                            auditRequests.Where(a => a.Request.Id == r.Id && a.Action == "Authorise").Select(a => a.DateTime).DefaultIfEmpty(r.SubmissionDateTime).Max(),
                            DateTime.Now) > 2)
                    .ToList();
                if (financeRequests.Count() > 0)
                {
                    var financeRequestsAll = _context.CateringRequests
                        .Include(d => d.Approval)
                        .Include(d => d.SubmittedBy)
                        .Where(r => r.Approval.Level == "Budget Holder Approved")
                        .ToList();
                    var fromc = new MailAddress("kesforms@kesforms.co.uk", "KES Forms");
                    var messagec = new MailMessage()
                    {
                        From = fromc,
                        Subject = "Catering Requests Approval Outstanding",
                        IsBodyHtml = true
                    };
                    var financeMemebers = _context.ServiceUsersRolesLinks
                        .Include(l => l.Role)
                        .Include(l => l.User)
                        .Where(l => l.Role.Role == "Finance" && l.Active == true)
                        .ToList();
                    foreach (var member in financeMemebers)
                    {
                        messagec.To.Add(new MailAddress(member.User.Email, member.User.Initials));
                    }
                    var tablec = "<table>" +
                        "<thead><tr><th>Event</th><th>Submitted By</th><th>Submitted</th><th>Status</th><th>Days Outstanding</th><th></th></tr></thead><tbody>";
                    foreach (var request in financeRequestsAll)
                    {
                        var days = Math.Floor(DateTime.Now.Subtract(
                                auditRequests.Where(a => a.Request.Id == request.Id && a.Action == "Authorise")
                                    .Select(a => a.DateTime)
                                    .DefaultIfEmpty(request.SubmissionDateTime)
                                    .Max()
                            ).TotalDays);
                        tablec += "<tr><td>" + request.Event + "</td>" +
                            "<td>" + request.SubmittedBy.Initials + "</td>" +
                            "<td>" + request.SubmissionDateTime.ToString("dd/MM/yyyy HH:mm") + "</td>" +
                            "<td>" + request.Approval.Level + "</td>" +
                            "<td>" + days + "</td>" +
                            "<td><a href =\"" + baseUrl + "/Catering/Edit/" + request.Id + "\">View Request in Portal</a></td>";
                    }
                    tablec += "</tbody></table>";
                    var bodyc = "Dear Finance,<br /><br /> " +
                        "Please find the Catering Requests that are awaiting your approval below.<br /><br />" +
                        tablec + "<br /><br />Many thanks.<br /><br /><br />" +
                        "Please email jjb@kes.hants.sch.uk if you have any issues.";
                    messagec.Body = bodyc;
                    var error = new SendEmailDKIM().Send(messagec);
                    var emailAudit = new EmailAudit()
                    {
                        ToEmail = messagec.To.First().Address,
                        ToName = messagec.To.First().DisplayName,
                        FromEmail = fromc.Address,
                        FromName = fromc.DisplayName,
                        Subject = messagec.Subject,
                        Body = messagec.Body,
                        SubmissionDate = DateTime.Now
                    };
                    var dbEmailAudit = _context.EmailAudits.Add(emailAudit);
                    _context.SaveChanges();
                    foreach (var address in messagec.To)
                    {
                        if (address != messagec.To.First())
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
                var budgetHolderRequests = _context.CateringRequests
                    .Include(d => d.Approval)
                    .Include(d => d.SubmittedBy)
                    .Include(d => d.Budget)
                    .Include(d => d.Budget.BudgetHolder)
                    .Where(r => r.Approval.Level == "Sodexo Approved" &&
                        auditRequests.Any(a => a.Request.Id == r.Id && a.Action == "Authorise") &&
                        DbFunctions.DiffDays(
                            auditRequests.Where(a => a.Request.Id == r.Id && a.Action == "Authorise").Select(a => a.DateTime).DefaultIfEmpty(r.SubmissionDateTime).Max(),
                            DateTime.Now) > 2)
                    .ToList();
                if (budgetHolderRequests.Count() > 0)
                {
                    foreach(var budgetHolder in budgetHolderRequests.GroupBy(r => r.Budget.BudgetHolder).Select(r => r.Key).ToList())
                    {
                        var budgetHolderRequestsAll = _context.CateringRequests
                            .Include(d => d.Approval)
                            .Include(d => d.SubmittedBy)
                            .Include(d => d.Budget)
                            .Include(d => d.Budget.BudgetHolder)
                            .Where(r => r.Approval.Level == "Sodexo Approved" &&
                                r.Budget.BudgetHolder.Id == budgetHolder.Id)
                            .ToList();
                        var fromc = new MailAddress("kesforms@kesforms.co.uk", "KES Forms");
                        var messagec = new MailMessage()
                        {
                            From = fromc,
                            Subject = "Catering Requests Approval Outstanding",
                            IsBodyHtml = true
                        };
                        messagec.To.Add(new MailAddress(budgetHolder.Email, budgetHolder.Initials));
                        var financeRoles = _context.ServiceUsersRolesLinks
                            .Include(l => l.Role)
                            .Include(l => l.User)
                            .Where(l => l.Active && l.Role.Role == "Finance")
                            .ToList();
                        if (financeRoles.Any(f => f.User.Id == budgetHolder.Id))
                        {
                            foreach (var financeUser in financeRoles.Where(f => f.User.Id != budgetHolder.Id).GroupBy(f => f.User).Select(f => f.Key).ToList())
                            {
                                messagec.To.Add(new MailAddress(financeUser.Email, financeUser.Initials));
                            }
                        }
                        var tablec = "<table>" +
                            "<thead><tr><th>Event</th><th>Submitted By</th><th>Submitted</th><th>Status</th><th>Days Outstanding</th><th></th></tr></thead><tbody>";
                        foreach (var request in budgetHolderRequestsAll)
                        {
                            var days = Math.Floor(DateTime.Now.Subtract(
                                auditRequests.Where(a => a.Request.Id == request.Id && a.Action == "Edit")
                                    .Select(a => a.DateTime)
                                    .DefaultIfEmpty(request.SubmissionDateTime)
                                    .Max()
                            ).TotalDays);
                            tablec += "<tr><td>" + request.Event + "</td>" +
                                "<td>" + request.SubmittedBy.Initials + "</td>" +
                                "<td>" + request.SubmissionDateTime.ToString("dd/MM/yyyy HH:mm") + "</td>" +
                                "<td>" + request.Approval.Level + "</td>" +
                                "<td>" + days + "</td>" +
                                "<td><a href =\"" + baseUrl + "/Catering/Edit/" + request.Id + "\">View Request in Portal</a></td>";
                        }
                        tablec += "</tbody></table>";
                        var bodyc = "Dear " + budgetHolder.FirstName + ",<br /><br /> " +
                            "Please find the Catering Requests that are awaiting your approval below.<br /><br />" +
                            tablec + "<br /><br />Many thanks.<br /><br /><br />" +
                            "Please email jjb@kes.hants.sch.uk if you have any issues.";
                        messagec.Body = bodyc;
                        var error = new SendEmailDKIM().Send(messagec);
                        var emailAudit = new EmailAudit()
                        {
                            ToEmail = messagec.To.First().Address,
                            ToName = messagec.To.First().DisplayName,
                            FromEmail = fromc.Address,
                            FromName = fromc.DisplayName,
                            Subject = messagec.Subject,
                            Body = messagec.Body,
                            SubmissionDate = DateTime.Now
                        };
                        var dbEmailAudit = _context.EmailAudits.Add(emailAudit);
                        _context.SaveChanges();
                        foreach (var address in messagec.To)
                        {
                            if (address != messagec.To.First())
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
                }
                result.Id = 1;
                result.ResultType = "success";
            }
            else if (DateTime.Now.DayOfWeek != DayOfWeek.Monday && DateTime.Now.DayOfWeek != DayOfWeek.Thursday)
            {
                result.Id = 3;
                result.ResultType = "Closed. Opening Days are Monday and Thursday.";
            }
            else
            {
                result.Id = 2;
                result.ResultType = "failure";
            }
            return result;
        }

        //[HttpGet]
        //[Route("api/email/timetable")]
        //public IHttpActionResult Timetable(string username, string password, string firstName, string surname)
        //{
        //    if (username == "api" && password == "oneeyedmanisking")
        //    {
        //        var now = DateTime.Now;
        //        var options = new RestClientOptions("https://isams.kes.hants.sch.uk" + "/api/batch/1.0/json.ashx?apiKey=" + kesBatchAPIKey);
        //        var client = new RestClient(options);
        //        var request = new RestRequest();
        //        var pupilData = String.Format(
        //                    "<?xml version=\"1.0\" encoding=\"utf - 8\" ?>\n" +
        //                    "<Filters>\n" +
        //                    "<MethodsToRun>\n" +
        //                    "<Method>Pupil_GetCurrentPupils</Method>\n" +
        //                    "<Method>Timetable_GetPupilTimetables</Method>\n" +
        //                    "<Method>Timetable_GetTimetableStructure</Method>\n" +
        //                    "<Method>Timetable_GetTimetableWeekAllocations</Method>\n" +
        //                    "<Method>HumanResources_GetCurrentStaff</Method>\n" +
        //                    "<Method>Teaching_GetTeachingSets</Method>\n" +
        //                    "</MethodsToRun>\n" +
        //                    "</Filters>"
        //                );
        //        request.AddBody(pupilData, "application/xml");
        //        var result = client.Execute(request, Method.Post);
        //        dynamic resultsDynamic = JsonConvert.DeserializeObject<ExpandoObject>(result.Content);
        //        dynamic pupilsDynamic = resultsDynamic.iSAMS.PupilManager.CurrentPupils.Pupil;
        //        List<Pupil> pupils = JsonConvert.DeserializeObject<List<Pupil>>(JsonConvert.SerializeObject(pupilsDynamic));
        //        var pupil = pupils.FirstOrDefault(p => p.Forename == firstName && p.Surname == surname);
        //        List<PupilTimetable> pupilsTimetables = JsonConvert.DeserializeObject<List<PupilTimetable>>(JsonConvert.SerializeObject(resultsDynamic.iSAMS.TimetableManager.Timetable.Pupils.Pupil));
        //        var pupilTimetable = pupilsTimetables.FirstOrDefault(t => t.Id == pupil.Id);
        //        List<Week> timetableWeeks = JsonConvert.DeserializeObject<List<Week>>(JsonConvert.SerializeObject(resultsDynamic.iSAMS.TimetableManager.Structure.Week));
        //        List<TimetableAllocation> weeks = JsonConvert.DeserializeObject<List<TimetableAllocation>>(JsonConvert.SerializeObject(resultsDynamic.iSAMS.TimetableManager.TimetableAllocations.TimetableAllocation));
        //        DateTimeFormatInfo dfi = DateTimeFormatInfo.CurrentInfo;
        //        Calendar cal = dfi.Calendar;
        //        var currentWeek = weeks.SingleOrDefault(w => w.ISOWeek == cal.GetWeekOfYear(now, dfi.CalendarWeekRule, dfi.FirstDayOfWeek) && w.ISOYear == now.Year);
        //        var currentTimetableWeek = timetableWeeks.SingleOrDefault(t => t.Id == currentWeek.TimetableWeekId);
        //        var currentTimetableDay = currentTimetableWeek.Days.Day.SingleOrDefault(d => d.DayNumber == ((int)now.DayOfWeek) + 1);
        //        var currentTimetablePeriodId = currentTimetableDay.Periods.Period.SingleOrDefault(p => p.StartTime >= now.TimeOfDay && p.EndTime <= now.TimeOfDay).Id;
        //        var nextTimetablePeriod = currentTimetableDay.Periods.Period.SingleOrDefault(p => p.Id == currentTimetablePeriodId + 1);
        //        //var currentDayPupilLessons = pupilTimetable.Periods.Period.Where(t => currentTimetableDay.Periods.Period.Any(p => p.Id == t.Id));
        //        var currentDayPupilLessons = pupilTimetable.Periods.Period.Where(t => t.Id == nextTimetablePeriod.Id);
        //        List<StaffMember> staff = JsonConvert.DeserializeObject<List<StaffMember>>(JsonConvert.SerializeObject(resultsDynamic.iSAMS.HRManager.CurrentStaff.StaffMember));
        //        var resultReturns = new List<PupilLessonReturn>();
        //        foreach (var currentPupilLesson in currentDayPupilLessons)
        //        {
        //            var currentPupilTeacher = staff.SingleOrDefault(s => s.Id == currentPupilLesson.TeacherId);
        //            List<Set> sets = JsonConvert.DeserializeObject<List<Set>>(JsonConvert.SerializeObject(resultsDynamic.iSAMS.TeachingManager.Sets.Set));
        //            var currentPupilSet = sets.SingleOrDefault(s => s.Id == currentPupilLesson.SetId);
        //            var currentPeriod = currentTimetableDay.Periods.Period.SingleOrDefault(p => p.Id == currentPupilLesson.Id);
        //            var resultReturn = new PupilLessonReturn()
        //            {
        //                Pupil = pupil.Preferredname + " " + pupil.Surname,
        //                TeacherInitials = currentPupilTeacher.Initials,
        //                TeacherFirstName = currentPupilTeacher.PreferredName,
        //                TeacherEmail = currentPupilTeacher.SchoolEmailAddress,
        //                SetCode = currentPupilSet.SetCode,
        //                Period = currentPeriod.ShortName,
        //                PeriodStart = currentPeriod.StartTime.ToString("hh\\:mm"),
        //                PeriodEnd = currentPeriod.EndTime.ToString("hh\\:mm")
        //            };
        //            resultReturns.Add(resultReturn);
        //        }
        //        return Content(HttpStatusCode.OK, resultReturns);
        //    }
        //    else
        //    {
        //        var resultReturn = new Result()
        //        {
        //            Id = 1,
        //            ResultType = "Failure"
        //        };
        //        return Content(HttpStatusCode.BadRequest, resultReturn);
        //    }
        //}
    }
}