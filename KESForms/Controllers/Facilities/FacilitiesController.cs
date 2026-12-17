using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using KESForms.Models;
using KESForms.Models.Facilities;
using KESForms.Models.Catering;
using KESForms.ViewModels;
using KESForms.ViewModels.Facilities;
using Microsoft.AspNet.Identity;
using System.Data.Entity;
using Newtonsoft.Json;
using System.Net.Mail;
using System.Data.Entity.Migrations;
using System.IO;
using System.Net;
using KESForms.Functions;

namespace KESForms.Controllers.Facilities
{
    [Authorize]
    public class FacilitiesController : Controller
    {
        private ApplicationDbContext _context;

        public FacilitiesController()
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

        // GET: Facilities
        public ActionResult Index()
        {
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            ViewBag.UserId = user.Id;
            var roleLinks = _context.ServiceUsersRolesLinks
                .Include(l => l.Role)
                .Where(r => r.User.Id == user.Id && r.Active == true);
            var requests = new List<FacilitiesRequest>();
            var dates = new List<FacilitiesRequestDate>();
            var date = new List<FormRequestDate>();
            ViewBag.SubmitRole = false;
            if (roleLinks.Any(r => r.Role.Role == "Admin"))
            {
                requests.AddRange(_context.FacilitiesRequests
                    .Include(r => r.SubmittedBy)
                    .ToList()
                    );
                dates.AddRange(_context.FacilitiesRequestDates
                    .Include(d => d.Request)
                    .Where(d => d.EventStartDateTime >= DateTime.Now)
                    .ToList()
                    );
                date.AddRange(requests
                    .Where(r => dates.Any(d => d.Request.Id == r.Id))
                    .ToList()
                    .Select(r => new FormRequestDate
                    {
                        Id = r.Id,
                        Date = dates.Where(d => d.Request.Id == r.Id).Select(d => d.EventStartDateTime).Min(),
                        Ticks = dates.Where(d => d.Request.Id == r.Id).Select(d => d.EventStartDateTime).Min().Ticks
                    })
                    .ToList()
                    );
            }
            else if (roleLinks.Any(r => r.Role.Role == "Facilities"))
            {
                requests.AddRange(_context.FacilitiesRequests
                    .Include(r => r.SubmittedBy)
                    .Where(r => !r.Draft | (r.SubmittedBy.Id == user.Id))
                    .ToList()
                    );
                dates.AddRange(_context.FacilitiesRequestDates
                    .Include(d => d.Request)
                    .Where(d => d.EventStartDateTime >= DateTime.Now)
                    .ToList()
                    );
                date.AddRange(requests
                    .Where(r => dates.Any(d => d.Request.Id == r.Id))
                    .ToList()
                    .Select(r => new FormRequestDate
                    {
                        Id = r.Id,
                        Date = dates.Where(d => d.Request.Id == r.Id).Select(d => d.EventStartDateTime).Min(),
                        Ticks = dates.Where(d => d.Request.Id == r.Id).Select(d => d.EventStartDateTime).Min().Ticks
                    })
                    .ToList()
                    );
            }
            else
            {
                var userGroups = _context.ServiceUsersGroupsLinks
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
                var groups = gQuery.ToList();
                var facilitiesRequests = _context.FacilitiesRequests
                    .Include(r => r.SubmittedBy)
                    .ToList();
                requests.AddRange(facilitiesRequests.Where(r => r.SubmittedBy.Id == user.Id).ToList());
                var fQuery = from f in facilitiesRequests.Where(f => f.SubmittedBy.Id != user.Id)
                             join g in groups
                             on f.SubmittedBy.Id equals g.ServiceUser.Id
                             select f;
                requests.AddRange(fQuery.ToList());
                ViewBag.SubmitRole = fQuery.Count() > 0 ? true : false;
                var facilitiesDates = _context.FacilitiesRequestDates
                    .Include(d => d.Request)
                    .Include(d => d.Request.SubmittedBy)
                    .Where(d => d.EventStartDateTime >= DateTime.Now)
                    .ToList();
                dates.AddRange(facilitiesDates.Where(d => d.Request.SubmittedBy.Id == user.Id).ToList());
                var dQuery = from d in facilitiesDates.Where(d => d.Request.SubmittedBy.Id != user.Id)
                             join g in groups
                             on d.Request.SubmittedBy.Id equals g.ServiceUser.Id
                             select d;
                dates.AddRange(dQuery.ToList());
                date.AddRange(requests
                    .Where(r => dates.Any(d => d.Request.Id == r.Id))
                    .ToList()
                    .Select(r => new FormRequestDate
                    {
                        Id = r.Id,
                        Date = dates.Where(d => d.Request.Id == r.Id).Select(d => d.EventStartDateTime).Min(),
                        Ticks = dates.Where(d => d.Request.Id == r.Id).Select(d => d.EventStartDateTime).Min().Ticks
                    })
                    .ToList()
                    );
            }
            var requestsVM = new FacilitiesRequestsViewModel()
            {
                Requests = requests,
                Dates = date,
                Roles = roleLinks.ToList()
            };
            return View(requestsVM);
        }

        public ActionResult Create(CateringRequest cateringRequest)
        {
            var request = new FacilitiesRequest()
            {
                Event = cateringRequest.Event,
                EventStartDateTime = cateringRequest.EventStartDateTime,
                EventEndDateTime = cateringRequest.EventEndDateTime
            };
            if (cateringRequest.EventLocation != null)
            {
                ViewBag.Location = cateringRequest.EventLocation;
            }
            else
            {
                ViewBag.Location = "Empty";
            }
            var dates = new List<FacilitiesRequestDate>();
            if (cateringRequest.SubmissionDateTime > DateTime.MinValue)
            {
                dates.AddRange(_context.RequestDates
                .Include(d => d.Request)
                .Where(d => d.Request.Id == cateringRequest.Id)
                .ToList()
                .Select(d => new FacilitiesRequestDate { Event = d.Event, EventStartDateTime = d.EventStartDateTime, EventEndDateTime = d.EventEndDateTime })
                .ToList()
                );
            }
            var newRequest = new NewFacilitiesRequestViewModel()
            {
                Request = request,
                RequestDatesList = dates,
                AccessMethods = new List<SelectListItem>()
            };
            var groups = _context.AccessMethods.Include(a => a.AccessMethodType).OrderBy(a => a.AccessMethodType.Id).GroupBy(i => i.AccessMethodType.Type);
            foreach (var group in groups)
            {
                var optionGroup = new SelectListGroup() { Name = group.Key };
                foreach (var item in group)
                {
                    newRequest.AccessMethods.Add(
                        new SelectListItem() { Text = item.Method, Value = item.Id.ToString(), Group = optionGroup }
                        );
                }
            }
            return View(newRequest);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(FormCollection form)
        {
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            int attendees;
            int organisers;
            DateTime organisingDate;
            var request = new FacilitiesRequest()
            {
                Event = form["Request.Event"],
                Attendees = Int32.TryParse(form["Request.Attendees"], out attendees) ? attendees : 0,
                NoOfOrganisers = Int32.TryParse(form["Request.NoOfOrganisers"], out organisers) ? organisers : 0,
                OrganisingDateTime = DateTime.TryParseExact(form["Request.OrganisingDateTime"], "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal, out organisingDate) ? DateTime.ParseExact(form["Request.OrganisingDateTime"], "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture) : (DateTime?)null,
                StaffRequired = bool.Parse(form["Request.StaffRequired"].Replace("true,false", "true")),
                GroupAccessCode = bool.Parse(form["Request.GroupAccessCode"].Replace("true,false", "true")),
                VehicleParking = bool.Parse(form["Request.VehicleParking"].Replace("true,false", "true")),
                ParkingDetails = form["Request.ParkingDetails"],
                SpecialEquipment = form["Request.SpecialEquipment"],
                Comments = form["Request.Comments"],
                SubmittedBy = user,
                SubmissionDateTime = DateTime.Now
            };
            var requestDb = _context.FacilitiesRequests.Add(request);
            _context.SaveChanges();
            var to = new MailAddress("facilities@kes.hants.sch.uk", "Facilities");
            //var to = new MailAddress("jjb@kes.hants.sch.uk", "Facilities");
            var from = new MailAddress("kesforms@kesforms.co.uk", "Facilities Bookings");
            var reply = new MailAddress(user.Email, user.Initials);
            var message = new MailMessage(from, to)
            {
                Subject = "Room Booking Facilities Requirement",
                IsBodyHtml = true
            };
            var dates = JsonConvert.DeserializeObject<List<FormDate>>(form["RequestDates"]);
            string dateListEmail = "<table><thead><tr><th align=\"left\">Event</th><th align=\"left\">Start</th><th align=\"left\">End</th></tr></thead><tbody>";
            var i = 1;
            foreach (var date in dates.OrderBy(d => DateTime.ParseExact(d.Start, "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture).Ticks))
            {
                var requestDate = new FacilitiesRequestDate()
                {
                    Request = requestDb,
                    EventStartDateTime = DateTime.ParseExact(date.Start, "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture),
                    EventEndDateTime = DateTime.ParseExact(date.End, "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture),
                    Event = i
                };
                i++;
                dateListEmail = dateListEmail + "<tr><td align=\"left\">" + date.Event +
                                "</td><td align=\"left\">" + date.Start + "</td><td align=\"left\">" +
                                date.End + "</td></tr>";
                _context.FacilitiesRequestDates.Add(requestDate);
                _context.SaveChanges();
            }
            dateListEmail += "</tbody></table>";
            var formAccessMethods = JsonConvert.DeserializeObject<List<FormAccessMethod>>(form["AccessMethodItems"]);
            var emailAccess = "";
            if (formAccessMethods.Count > 0)
            {
                emailAccess += "<table>" +
                                "<thead><tr><th>Access Type</th><th>Time Open</th><th>Time Close</th></tr></thead>" +
                                "<tbody>";
                foreach (var formAccessMethod in formAccessMethods)
                {
                    var accessMethodDb = new EventAccessMethod()
                    {
                        AccessMethod = _context.AccessMethods.Single(a => a.Method == formAccessMethod.AccessMethod),
                        AccessStartTime = TimeSpan.Parse(formAccessMethod.AccessStartTime),
                        AccessEndTime = TimeSpan.Parse(formAccessMethod.AccessEndTime),
                        Request = requestDb
                    };
                    emailAccess += "<tr><td>" + formAccessMethod.AccessMethod + "</td><td>" + formAccessMethod.AccessStartTime + "</td><td>" + formAccessMethod.AccessEndTime + "</td></tr>";
                    _context.EventAccessMethods.Add(accessMethodDb);
                    _context.SaveChanges();
                }
                emailAccess += "</tbody></table>";
            }
            var formRooms = JsonConvert.DeserializeObject<List<FormEventLocation>>(form["RoomItems"]);
            var emailRooms = "";
            var auditAttachments = new List<EmailAttachmentAudit>();
            if (formRooms.Count > 0)
            {
                emailRooms += "<table>" +
                                "<thead><tr><th>Room</th><th>Setup</th><th>Notes</th></tr></thead>" +
                                "<tbody>";
                foreach (var formRoom in formRooms)
                {
                    var eventLocationDb = new EventLocation()
                    {
                        Location = formRoom.Location,
                        Layout = formRoom.Layout,
                        Notes = formRoom.Notes,
                        Request = requestDb,
                        Draw = formRoom.Draw
                    };
                    if (formRoom.Layout != "None" && formRoom.Layout != "Drawing")
                    {
                        var attachment = new Attachment(Server.MapPath(Url.Content("~/Images/")) + formRoom.Layout.Replace(" ", "") + ".jpg");
                        message.Attachments.Add(attachment);
                        var auditAttachment = new EmailAttachmentAudit()
                        {
                            Attachment = Server.MapPath(Url.Content("~/Images/")) + formRoom.Layout.Replace(" ", "") + ".jpg",
                            ContentID = attachment.ContentId
                        };
                        auditAttachments.Add(auditAttachment);
                        emailRooms += "<tr><td>" + formRoom.Location + @"</td><td><img src=""cid:" + attachment.ContentId + @""" /></td><td>" + formRoom.Notes + "</td></tr>";
                    }
                    else if (formRoom.Layout != "Drawing")
                    {
                        emailRooms += "<tr><td>" + formRoom.Location + "</td><td align=\"center\">None</td><td>" + formRoom.Notes + "</td></tr>";
                    }
                    var eventLocation = _context.EventLocations.Add(eventLocationDb);
                    _context.SaveChanges();
                    if (formRoom.Layout == "Drawing")
                    {
                        var fName = requestDb.Id.ToString() + "_" + eventLocation.Id.ToString() + "_Drawing.png";
                        var fPath = Path.Combine(Server.MapPath("~/Images/FacilitiesDrawings"), fName);
                        using (var fs = new FileStream(fPath, FileMode.Create))
                        {
                            using (var bw = new BinaryWriter(fs))
                            {
                                var data = Convert.FromBase64String(formRoom.Draw);
                                bw.Write(data);
                                bw.Close();
                            }
                            fs.Close();
                        }
                        var attachment = new Attachment(fPath);
                        message.Attachments.Add(attachment);
                        var auditAttachment = new EmailAttachmentAudit()
                        {
                            Attachment = fPath,
                            ContentID = attachment.ContentId
                        };
                        auditAttachments.Add(auditAttachment);
                        emailRooms += "<tr><td>" + formRoom.Location + @"</td><td><img src=""cid:" + attachment.ContentId + @""" /></td><td>" + formRoom.Notes + "</td></tr>";
                    }
                }
                emailRooms += "</tbody></table>";
            }
            var emailFiles = "None";
            if (Request.Files.Count > 0)
            {
                var file = Request.Files[0];

                if (file != null && file.ContentLength > 0)
                {
                    var fileName = requestDb.Id.ToString() + "_File" + Path.GetExtension(file.FileName);
                    var path = Path.Combine(Server.MapPath("~/Images/FacilitiesDrawings/"), fileName);
                    file.SaveAs(path);
                    var attachment = new Attachment(path);
                    message.Attachments.Add(attachment);
                    var auditAttachment = new EmailAttachmentAudit()
                    {
                        Attachment = path,
                        ContentID = attachment.ContentId
                    };
                    auditAttachments.Add(auditAttachment);
                    requestDb.HasAttachment = true;
                    emailFiles = "Attached";
                    _context.Set<FacilitiesRequest>().AddOrUpdate(requestDb);
                    _context.SaveChanges();
                }
            }
            message.ReplyToList.Add(reply);
            message.ReplyToList.Add(to);
            var baseUrl = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81", "");
            var body = "Dear Facilities,<br /><br />" +
                       user.FullName +
                       " has submitted a D3. Please find the details below and link to the portal where you can view the request.<br /><br />" +
                       "<table>" +
                       "<tbody>" +
                       "<tr>" +
                       "<th align=\"left\">Event Id</th>" +
                       "<td>" + request.Id.ToString() + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Event</th>" +
                       "<td>" + request.Event + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Timings</th>" +
                       "<td>" +
                       "<table><tbody>" +
                       "<tr><th align=\"left\">Start Date & Time</th><td>" + dateListEmail + "</td></tr>" +
                       "</tbody></table>" +
                       "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Organiser Set Up</th>" +
                       "<td>" +
                       "<table><tbody>" +
                       "<tr><th align=\"left\">Set Up Numbers Involved</th><td>" + request.NoOfOrganisers + "</td></tr>" +
                       "<tr><th align=\"left\">Set Up Date & Time</th><td>" + string.Format("{0:dd/MM/yyyy HH:mm}", request.OrganisingDateTime) + "</td></tr>" +
                       "<tr><th align=\"left\">Group has Access Code?</th><td>" + request.GroupAccessCode.ToString().Replace("True", "Yes").Replace("False", "No") + "</td></tr>" +
                       "<tr><th align=\"left\">Assistance Required</th><td>" + request.StaffRequired.ToString().Replace("True", "Yes").Replace("False", "No") + "</td></tr>" +
                       "<tr><th align=\"left\">Attendees</th><td>" + request.Attendees + "</td></tr>" +
                       "<tr><th align=\"left\">Vehicle Parking</th><td>" + request.VehicleParking.ToString().Replace("True", "Yes").Replace("False", "No") + "</td></tr>" +
                       "<tr><th align=\"left\">Vehicle Parking Details</th><td>" + request.ParkingDetails + "</td></tr>" +
                       "</tbody></table>" +
                       "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\" valign=\"top\">Special Equipment</th>" +
                       "<td>" + request.SpecialEquipment + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\" valign=\"top\">Comments</th>" +
                       "<td>" + request.Comments + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\" valign=\"top\">File Upload</th>" +
                       "<th color=\"red\">" + emailFiles + "</th>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\" valign=\"top\">Access Methods</th>" +
                       "<td>" + emailAccess + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\" valign=\"top\">Rooms</th>" +
                       "<td>" + emailRooms + "</td>" +
                       "</tr>" +
                       "</tbody>" +
                       "</table><br />" +
                       "<a href=\"" + baseUrl + "Facilities/Edit/" + requestDb.Id + "\">View Request in Portal</a><br /><br />" +
                       "Many thanks.<br /><br /><br />" +
                       "Please email jjb@kes.hants.sch.uk if you have any issues.";
            var cc = new MailAddress(user.Email, user.Initials);
            message.CC.Add(cc);
            message.Body = body;
            //var attachmentModel = new FacilitiesAttachmentViewModel()
            //{
            //    Request = requestDb,
            //    EventAccessMethods = _context.EventAccessMethods
            //        .Include(a => a.Request)
            //        .Include(a => a.Request.SubmittedBy)
            //        .Include(a => a.AccessMethod)
            //        .Include(a => a.AccessMethod.AccessMethodType)
            //        .Where(a => a.Request.Id == requestDb.Id)
            //        .ToList(),
            //    EventLocations = _context.EventLocations
            //        .Include(l => l.Request)
            //        .Where(l => l.Request.Id == requestDb.Id)
            //        .ToList(),
            //    RequestDates = _context.FacilitiesRequestDates
            //        .Include(d => d.Request)
            //        .Where(d => d.Request.Id == requestDb.Id)
            //        .ToList()
            //};
            //var pdf = new ViewAsPdf("RequestAttachment", attachmentModel) { FileName = "facilitiesbooking.pdf" };
            //var fileName = string.Format("facilitiesbooking_{0}.pdf", DateTime.Now.ToString("dd_MMM_yy_hh:mm"));
            //var bytes = pdf.BuildFile(this.ControllerContext);
            //message.Attachments.Add(new Attachment(new MemoryStream(bytes), fileName, "application/pdf"));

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
            foreach (var attach in auditAttachments)
            {
                var auditAttachment = new EmailAttachmentAudit()
                {
                    Attachment = attach.Attachment,
                    ContentID = attach.ContentID,
                    Email = dbEmailAudit
                };
                _context.EmailAttachmentAudits.Add(auditAttachment);
                _context.SaveChanges();
            }

            Exception error = new Exception();
            try
            {
                error = new SendEmailDKIM().Send(message);
            }
            catch (Exception e)
            {
                error = e;
            }
            //var anotherAuditAttachment = new EmailAttachmentAudit()
            //{
            //    BuildFile = bytes,
            //    FileName = fileName,
            //    Email = dbEmailAudit
            //};
            //_context.EmailAttachmentAudits.Add(anotherAuditAttachment);
            //_context.SaveChanges();
            if (error.Message != "Exception of type 'System.Exception' was thrown.")
            {
                throw error;
            }
            return RedirectToAction("CreateNext", "Facilities", requestDb);
        }

        public ActionResult Edit(int id)
        {
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var roleLinks = _context.ServiceUsersRolesLinks
                .Include(l => l.Role)
                .Include(l => l.User)
                .Where(r => r.User.Id == user.Id && r.Active == true);
            var request = _context.FacilitiesRequests
                    .Include(f => f.SubmittedBy)
                    .Single(f => f.Id == id);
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
            if (roleLinks.Any(l => l.Role.Role == "Admin" | l.Role.Role == "Facilities") | request.SubmittedBy.Id == user.Id | submitRole)
            {
                var requestDates = _context.FacilitiesRequestDates
                .Include(d => d.Request)
                .Where(d => d.Request.Id == id)
                .ToList();
                var requestAccess = _context.EventAccessMethods
                    .Include(e => e.AccessMethod)
                    .Include(e => e.AccessMethod.AccessMethodType)
                    .Where(e => e.Request.Id == id)
                    .ToList();
                var accessItems = "[";
                foreach (var access in requestAccess)
                {
                    accessItems += "{\"AccessMethod\":\"" + access.AccessMethod.Method + "\",\"AccessMethodType\":\"" + access.AccessMethod.AccessMethodType.Type + "\",\"TimeOpen\":\"" + access.AccessStartTime.ToString("hh\\:mm") + "\",\"TimeClose\":\"" + access.AccessEndTime.ToString("hh\\:mm") + "\"},";
                }
                if (accessItems != "[")
                {
                    accessItems = accessItems.Substring(0, accessItems.Length - 1);
                }
                accessItems += "]";
                var requestRooms = _context.EventLocations
                    .Where(e => e.Request.Id == id)
                    .ToList();
                var roomItems = "[";
                foreach (var room in requestRooms)
                {
                    roomItems += "{\"Id\":\"" + room.Id.ToString() + "\", \"Room\":\"" + room.Location + "\",\"Setup\":\"" + room.Layout + "\",\"Notes\":\"" + room.Notes + "\",\"Draw\":\"" + room.Draw + "\"},";
                }
                if (roomItems != "[")
                {
                    roomItems = roomItems.Substring(0, roomItems.Length - 1);
                }
                roomItems += "]";
                var requestVM = new EditFacilitiesRequestViewModel()
                {
                    Request = request,
                    RequestDates = requestDates,
                    AccessMethods = new List<SelectListItem>(),
                    AccessItems = accessItems,
                    RoomItems = roomItems,
                    RoleLinks = roleLinks.ToList(),
                    User = user
                };
                var groups = _context.AccessMethods.Include(a => a.AccessMethodType).OrderBy(a => a.AccessMethodType.Id).GroupBy(i => i.AccessMethodType.Type);
                foreach (var group in groups)
                {
                    var optionGroup = new SelectListGroup() { Name = group.Key };
                    foreach (var item in group)
                    {
                        requestVM.AccessMethods.Add(
                            new SelectListItem() { Text = item.Method, Value = item.Id.ToString(), Group = optionGroup }
                            );
                    }
                }
                var files = Directory.GetFiles(Server.MapPath("~/Images/FacilitiesDrawings/"), id.ToString() + "_File.*", SearchOption.TopDirectoryOnly);
                if (files.Length > 0)
                {
                    foreach (var deleteFile in files)
                    {
                        var fileInfo = new FileInfo(deleteFile);
                        requestVM.File = fileInfo.Name;
                    }
                }
                else
                {
                    requestVM.File = "";
                }
                return View(requestVM);
            }

            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(FormCollection form)
        {
            var requestId = Int32.Parse(form["Request.Id"]);
            var requestDb = _context.FacilitiesRequests
                .Include(f => f.SubmittedBy)
                .Single(f => f.Id == requestId);
            int attendees;
            int organisers;
            DateTime organisingDate;
            var requestForm = new FacilitiesRequest()
            {
                Attendees = Int32.TryParse(form["Request.Attendees"], out attendees) ? attendees : 0,
                NoOfOrganisers = Int32.TryParse(form["Request.NoOfOrganisers"], out organisers) ? organisers : 0,
                OrganisingDateTime = DateTime.TryParseExact(form["Request.OrganisingDateTime"], "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal, out organisingDate) ? DateTime.ParseExact(form["Request.OrganisingDateTime"], "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture) : (DateTime?)null,
                GroupAccessCode = bool.Parse(form["Request.GroupAccessCode"].Replace("true,false", "true")),
                VehicleParking = bool.Parse(form["Request.VehicleParking"].Replace("true,false", "true")),
                ParkingDetails = form["Request.ParkingDetails"],
                SpecialEquipment = form["Request.SpecialEquipment"],
                Comments = form["Request.Comments"]
            };
            var emailAmend = "<table border =\"1\" cellspacing=\"0\" cellpadding=\"2\">" +
                       "<tbody>" +
                       "<tr>" +
                       "<th align=\"left\">Event Id</th>" +
                       "<td>" + requestDb.Id.ToString() + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Event</th>" +
                       "<td>" + requestDb.Event + "</td>" +
                       "</tr>";
            var checkEmail = "<table border =\"1\" cellspacing=\"0\" cellpadding=\"2\">" +
                       "<tbody>" +
                       "<tr>" +
                       "<th align=\"left\">Event</th>" +
                       "<td>" + requestDb.Event + "</td>" +
                       "</tr>";

            var datesDb = _context.FacilitiesRequestDates
                .Include(d => d.Request)
                .Where(a => a.Request.Id == requestId)
                .ToList();
            var formDateString = JsonConvert.DeserializeObject<List<FacilitiesFormDate>>(form["RequestDates"]);
            var formDates = new List<FacilitiesRequestDate>();
            var amendDates = new List<FacilitiesRequestDate>();
            var i = 1;
            foreach (var f in formDateString.OrderBy(d => DateTime.ParseExact(d.Start, "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture).Ticks))
            {
                var formDate = new FacilitiesRequestDate()
                {
                    Event = i,
                    EventStartDateTime = DateTime.Parse(f.Start),
                    EventEndDateTime = DateTime.Parse(f.End),
                    Request = requestDb
                };
                i++;
                formDates.Add(formDate);
                if (!datesDb.Any(d => d.Event == formDate.Event && d.EventStartDateTime == formDate.EventStartDateTime && d.EventEndDateTime == formDate.EventEndDateTime))
                {
                    amendDates.Add(formDate);
                }
            }
            var deleteDates = new List<FacilitiesRequestDate>();
            foreach (var d in datesDb)
            {
                if (!formDates.Any(f => f.Event == d.Event))
                {
                    deleteDates.Add(d);
                }
            }
            if (amendDates.Count != 0 | deleteDates.Count != 0)
            {
                foreach (var d in datesDb)
                {
                    _context.FacilitiesRequestDates.Remove(d);
                    _context.SaveChanges();
                }
                foreach (var f in formDates)
                {
                    _context.FacilitiesRequestDates.Add(f);
                    _context.SaveChanges();
                }
            }
            var emailDates = "<table>" +
                            "<thead><tr><th>Event</th><th>Start</th><th>End</th><th></th></tr></thead>" +
                            "<tbody>";
            foreach (var a in formDates)
            {
                if (!datesDb.Any(d => d.Event == a.Event && d.EventStartDateTime == a.EventStartDateTime && d.EventEndDateTime == a.EventEndDateTime))
                {
                    emailDates += "<tr><td>" + a.Event + "</td><td>" + a.EventStartDateTime.ToString("dd/MM/yyyy HH:mm") + "</td><td>" + a.EventEndDateTime.ToString("dd/MM/yyyy HH:mm") + "</td><td><b>ADDITION</b></td></tr>";
                }
                else
                {
                    emailDates += "<tr><td>" + a.Event + "</td><td>" + a.EventStartDateTime.ToString("dd/MM/yyyy HH:mm") + "</td><td>" + a.EventEndDateTime.ToString("dd/MM/yyyy HH:mm") + "</td><td></td></tr>";
                }
            }
            foreach (var d in deleteDates)
            {
                emailDates += "<tr><td><s>" + d.Event + "</s></td><td><s>" + d.EventStartDateTime.ToString("dd/MM/yyyy HH:mm") + "</s></td><td><s>" + d.EventEndDateTime.ToString("dd/MM/yyyy HH:mm") + "</s></td><td><b>REMOVED</b></td></tr>";
            }
            emailDates += "</tbody></table>";
            emailAmend += "<tr>" +
                   "<th align=\"left\" valign=\"top\">Dates & Times</th>" +
                   "<td>" + emailDates + "</td>" +
                   "</tr>";

            var attendeesEmail = "";
            if (requestDb.Attendees != requestForm.Attendees)
            {
                requestDb.Attendees = requestForm.Attendees;
                attendeesEmail += " - <b>AMENDED</b>";
            }
            emailAmend += "<tr>" +
                       "<th align=\"left\">Event Attendees</th>" +
                       "<td>" + requestForm.Attendees.ToString() + attendeesEmail + "</td>" +
                       "</tr>";
            var staffRequiredEmail = "";
            if (requestDb.StaffRequired != requestForm.StaffRequired)
            {
                requestDb.NoOfOrganisers = requestForm.NoOfOrganisers;
                staffRequiredEmail += " - <b>AMENDED</b>";
            }
            emailAmend += "<tr>" +
                       "<th align=\"left\">Staff Assistance Required</th>" +
                       "<td>" + requestForm.StaffRequired.ToString().Replace("True", "Yes").Replace("False", "No") + staffRequiredEmail + "</td>" +
                       "</tr>";
            var noOfOrganisersEmail = "";
            if (requestDb.NoOfOrganisers != requestForm.NoOfOrganisers)
            {
                requestDb.NoOfOrganisers = requestForm.NoOfOrganisers;
                noOfOrganisersEmail += " - <b>AMENDED</b>";
            }
            emailAmend += "<tr>" +
                       "<th align=\"left\">Number of Organisers</th>" +
                       "<td>" + requestForm.NoOfOrganisers.ToString() + noOfOrganisersEmail + "</td>" +
                       "</tr>";
            var organisingDateTimeEmail = "";
            if (requestDb.OrganisingDateTime != requestForm.OrganisingDateTime)
            {
                requestDb.EventEndDateTime = requestForm.EventEndDateTime;
                organisingDateTimeEmail += " - <b>AMENDED</b>";
            }
            emailAmend += "<tr>" +
                       "<th align=\"left\">Organising Date</th>" +
                       "<td>" + string.Format("{0:dd/MM/yyyy HH:mm}", requestForm.OrganisingDateTime) + organisingDateTimeEmail + "</td>" +
                       "</tr>";
            var groupAccessCodeEmail = "";
            if (requestDb.GroupAccessCode != requestForm.GroupAccessCode)
            {
                requestDb.GroupAccessCode = requestForm.GroupAccessCode;
                groupAccessCodeEmail += " - <b>AMENDED</b>";
            }
            emailAmend += "<tr>" +
                       "<th align=\"left\">Group Has Access Code?</th>" +
                       "<td>" + requestForm.GroupAccessCode.ToString().Replace("True", "Yes").Replace("False", "No") + groupAccessCodeEmail + "</td>" +
                       "</tr>";
            var vehicleParkingEmail = "";
            if (requestDb.VehicleParking != requestForm.VehicleParking)
            {
                requestDb.VehicleParking = requestForm.VehicleParking;
                vehicleParkingEmail += " - <b>AMENDED</b>";
            }
            emailAmend += "<tr>" +
                       "<th align=\"left\">Vehicle Parking?</th>" +
                       "<td>" + requestForm.VehicleParking.ToString().Replace("True", "Yes").Replace("False", "No") + vehicleParkingEmail + "</td>" +
                       "</tr>";
            var parkingDetailsEmail = "";
            if (requestDb.ParkingDetails != requestForm.ParkingDetails)
            {
                requestDb.ParkingDetails = requestForm.ParkingDetails;
                parkingDetailsEmail += " - <b>AMENDED</b>";
            }
            emailAmend += "<tr>" +
                       "<th align=\"left\">Vehicle Parking Comments</th>" +
                       "<td>" + requestForm.ParkingDetails + parkingDetailsEmail + "</td>" +
                       "</tr>";
            var specialEquipmentEmail = "";
            if (requestDb.SpecialEquipment != requestForm.SpecialEquipment)
            {
                requestDb.SpecialEquipment = requestForm.SpecialEquipment;
                specialEquipmentEmail += " - <b>AMENDED</b>";
            }
            emailAmend += "<tr>" +
                       "<th align=\"left\">Special Equipment</th>" +
                       "<td>" + requestForm.SpecialEquipment + specialEquipmentEmail + "</td>" +
                       "</tr>";
            var commentsEmail = "";
            if (requestDb.Comments != requestForm.Comments)
            {
                requestDb.Comments = requestForm.Comments;
                commentsEmail += " - <b>AMENDED</b>";
            }
            emailAmend += "<tr>" +
                       "<th align=\"left\">Additional Comments</th>" +
                       "<td>" + requestForm.Comments + commentsEmail + "</td>" +
                       "</tr>";
            _context.Set<FacilitiesRequest>().AddOrUpdate(requestDb);
            _context.SaveChanges();

            var accessDb = _context.EventAccessMethods
                .Include(d => d.AccessMethod)
                .Where(a => a.Request.Id == requestId)
                .ToList();
            var formAccessMethodsString = JsonConvert.DeserializeObject<List<FormAccessMethod>>(form["AccessMethodItems"]);
            var formAccessMethods = new List<EventAccessMethod>();
            var amendAccess = new List<EventAccessMethod>();
            foreach (var f in formAccessMethodsString)
            {
                var accessMethodDb = _context.AccessMethods.Single(a => a.Method == f.AccessMethod);
                var formAccessMethod = new EventAccessMethod()
                {
                    AccessMethod = accessMethodDb,
                    AccessStartTime = TimeSpan.Parse(f.AccessStartTime),
                    AccessEndTime = TimeSpan.Parse(f.AccessEndTime),
                    Request = requestDb
                };
                formAccessMethods.Add(formAccessMethod);
                if (!accessDb.Any(d => d.AccessMethod.Method == formAccessMethod.AccessMethod.Method && d.AccessStartTime == formAccessMethod.AccessStartTime && d.AccessEndTime == formAccessMethod.AccessEndTime))
                {
                    amendAccess.Add(formAccessMethod);
                }
            }
            var deleteAccess = new List<EventAccessMethod>();
            foreach (var d in accessDb)
            {
                if (!formAccessMethods.Any(f => f.AccessMethod.Method == d.AccessMethod.Method))
                {
                    var deleteMethod = new EventAccessMethod()
                    {
                        AccessMethod = d.AccessMethod,
                        AccessStartTime = d.AccessStartTime,
                        AccessEndTime = d.AccessEndTime
                    };
                    deleteAccess.Add(deleteMethod);
                }
            }
            if (amendAccess.Count != 0 | deleteAccess.Count != 0)
            {
                foreach (var d in accessDb)
                {
                    _context.EventAccessMethods.Remove(d);
                    _context.SaveChanges();
                }
                foreach (var f in formAccessMethods)
                {
                    _context.EventAccessMethods.Add(f);
                    _context.SaveChanges();
                }
            }
            var emailAccess = "<table>" +
                                "<thead><tr><th>Access Type</th><th>Time Open</th><th>Time Close</th><th></th></tr></thead>" +
                                "<tbody>";
            foreach (var a in formAccessMethods)
            {
                if (!accessDb.Any(d => d.AccessMethod.Method == a.AccessMethod.Method && d.AccessStartTime == a.AccessStartTime && d.AccessEndTime == a.AccessEndTime))
                {
                    emailAccess += "<tr><td>" + a.AccessMethod.Method + "</td><td>" + a.AccessStartTime + "</td><td>" + a.AccessEndTime + "</td><td><b>ADDITION</b></td></tr>";
                }
                else
                {
                    emailAccess += "<tr><td>" + a.AccessMethod.Method + "</td><td>" + a.AccessStartTime + "</td><td>" + a.AccessEndTime + "</td><td></td></tr>";
                }
            }
            foreach (var d in deleteAccess)
            {
                emailAccess += "<tr><td><s>" + d.AccessMethod.Method + "</s></td><td><s>" + d.AccessStartTime + "</s></td><td><s>" + d.AccessEndTime + "</s></td><td><b>REMOVED</b></td></tr>";
            }
            emailAccess += "</tbody></table>";
            emailAmend += "<tr>" +
                   "<th align=\"left\" valign=\"top\">Access Methods</th>" +
                   "<td>" + emailAccess + "</td>" +
                   "</tr>";

            var to = new MailAddress("facilities@kes.hants.sch.uk", "Facilities");
            //var to = new MailAddress("jjb@kes.hants.sch.uk", "Facilities");
            var from = new MailAddress("kesforms@kesforms.co.uk", "Facilities Bookings");
            var reply = new MailAddress(requestDb.SubmittedBy.Email, requestDb.SubmittedBy.Initials);
            var message = new MailMessage(from, to)
            {
                Subject = "Room Booking Facilities Requirement Amendment",
                IsBodyHtml = true
            };
            message.ReplyToList.Add(reply);
            message.ReplyToList.Add(to);

            var roomsDb = _context.EventLocations
                .Where(r => r.Request.Id == requestId)
                .ToList();
            var formRoomsString = JsonConvert.DeserializeObject<List<FormEventLocation>>(form["RoomItems"]);
            var formRooms = new List<EventLocation>();
            var amendRooms = new List<EventLocation>();
            foreach (var f in formRoomsString)
            {
                var formRoom = new EventLocation()
                {
                    Request = requestDb,
                    Location = f.Location,
                    Layout = f.Layout,
                    Notes = f.Notes,
                    Draw = f.Draw
                };
                formRooms.Add(formRoom);
                if (!roomsDb.Any(r => r.Layout == f.Layout && r.Location == f.Location && r.Notes == f.Notes && r.Draw == f.Draw))
                {
                    amendRooms.Add(formRoom);
                }
            }
            var deleteRooms = new List<EventLocation>();
            foreach (var d in roomsDb)
            {
                if (!formRooms.Any(f => f.Location == d.Location))
                {
                    deleteRooms.Add(d);
                }
            }
            var auditAttachments = new List<EmailAttachmentAudit>();
            if (amendRooms.Count != 0 | deleteRooms.Count != 0)
            {
                foreach (var d in roomsDb)
                {
                    if (d.Layout == "Drawing")
                    {
                        var fName = requestId.ToString() + "_" + d.Id.ToString() + "_Drawing.png";
                        var fPath = Path.Combine(Server.MapPath("~/Images/FacilitiesDrawings"), fName);
                        var file = new FileInfo(fPath);
                        if (file.Exists)
                        {
                            file.Delete();
                        }
                    }
                    _context.EventLocations.Remove(d);
                    _context.SaveChanges();
                }
                foreach (var f in formRooms)
                {
                    _context.EventLocations.Add(f);
                    _context.SaveChanges();
                }
            }
            var emailRooms = "<table>" +
                                "<thead><tr><th>Room</th><th>Setup</th><th>Notes</th><th></th></tr></thead>" +
                                "<tbody>";
            foreach (var a in formRooms)
            {
                if (a.Layout != "None" && a.Layout != "Drawing")
                {
                    var attachment = new Attachment(Server.MapPath(Url.Content("~/Images/")) + a.Layout.Replace(" ", "") + ".jpg");
                    message.Attachments.Add(attachment);
                    var auditAttachment = new EmailAttachmentAudit()
                    {
                        Attachment = Server.MapPath(Url.Content("~/Images/")) + a.Layout.Replace(" ", "") + ".jpg",
                        ContentID = attachment.ContentId
                    };
                    auditAttachments.Add(auditAttachment);
                    if (!roomsDb.Any(r => r.Layout == a.Layout && r.Location == a.Location && r.Notes == a.Notes && r.Draw == a.Draw))
                    {
                        emailRooms += "<tr><td>" + a.Location + @"</td><td><img src=""cid:" + attachment.ContentId + @""" /></td><td>" + a.Notes + "</td><td><b>ADDITION</b></td></tr>";
                    }
                    else
                    {
                        emailRooms += "<tr><td>" + a.Location + @"</td><td><img src=""cid:" + attachment.ContentId + @""" /></td><td>" + a.Notes + "</td><td></td></tr>";
                    }
                }
                else if (a.Layout == "Drawing")
                {
                    var eventLocation = _context.EventLocations.Single(l => l.Draw == a.Draw);
                    var fName = requestDb.Id.ToString() + "_" + eventLocation.Id.ToString() + "_Drawing.png";
                    var fPath = Path.Combine(Server.MapPath("~/Images/FacilitiesDrawings"), fName);
                    using (var fs = new FileStream(fPath, FileMode.Create))
                    {
                        using (var bw = new BinaryWriter(fs))
                        {
                            var data = Convert.FromBase64String(a.Draw);
                            bw.Write(data);
                            bw.Close();
                        }
                        fs.Close();
                    }
                    var attachment = new Attachment(fPath);
                    message.Attachments.Add(attachment);
                    var auditAttachment = new EmailAttachmentAudit()
                    {
                        Attachment = fPath,
                        ContentID = attachment.ContentId
                    };
                    auditAttachments.Add(auditAttachment);
                    if (!roomsDb.Any(r => r.Layout == a.Layout && r.Location == a.Location && r.Notes == a.Notes && r.Draw == a.Draw))
                    {
                        emailRooms += "<tr><td>" + a.Location + @"</td><td><img src=""cid:" + attachment.ContentId + @""" /></td><td>" + a.Notes + "</td><td><b>ADDITION</b></td></tr>";
                    }
                    else
                    {
                        emailRooms += "<tr><td>" + a.Location + @"</td><td><img src=""cid:" + attachment.ContentId + @""" /></td><td>" + a.Notes + "</td><td></td></tr>";
                    }
                }
                else
                {
                    if (!roomsDb.Any(r => r.Layout == a.Layout && r.Location == a.Location && r.Notes == a.Notes && r.Draw == a.Draw))
                    {
                        emailRooms += "<tr><td>" + a.Location + @"</td><td>NONE</td><td>" + a.Notes + "</td><td><b>ADDED</b></td></tr>";
                    }
                    else
                    {
                        emailRooms += "<tr><td>" + a.Location + @"</td><td>NONE</td><td>" + a.Notes + "</td><td></td></tr>";
                    }
                }
            }
            foreach (var d in deleteRooms)
            {
                emailRooms += "<tr><td><s>" + d.Location + "</s></td><td><s>" + d.Layout + "</s></td><td><s>" + d.Notes + "</s></td><td align=\"center\"><b>REMOVED</b></td></tr>";
            }
            emailRooms += "</tbody></table>";
            emailAmend += "<tr>" +
                   "<th align=\"left\" valign=\"top\">Rooms</th>" +
                   "<td>" + emailRooms + "</td>" +
                   "</tr>";
            if (Request.Files.Count > 0)
            {
                var file = Request.Files[0];

                if (file != null && file.ContentLength > 0)
                {
                    var files = Directory.GetFiles(Server.MapPath("~/Images/FacilitiesDrawings/"), requestDb.Id.ToString() + "_File.*", SearchOption.TopDirectoryOnly);
                    if (files.Length > 0)
                    {
                        foreach (var deleteFile in files)
                        {
                            var fileInfo = new FileInfo(deleteFile);
                            fileInfo.Delete();
                        }
                        emailAmend += "<tr>" +
                            "<th align=\"left\">File Attachments</th>" +
                            "<td>New File Uploaded (Attached)</td>" +
                            "</tr>";
                    }
                    else
                    {
                        emailAmend += "<tr>" +
                            "<th align=\"left\">File Attachments</th>" +
                            "<td>File Uploaded (Attached)</td>" +
                            "</tr>";
                    }
                    var fileName = requestDb.Id.ToString() + "_File" + Path.GetExtension(file.FileName);
                    var path = Path.Combine(Server.MapPath("~/Images/FacilitiesDrawings/"), fileName);
                    file.SaveAs(path);
                    var attachment = new Attachment(path);
                    message.Attachments.Add(attachment);
                    var auditAttachment = new EmailAttachmentAudit()
                    {
                        Attachment = path,
                        ContentID = attachment.ContentId
                    };
                    auditAttachments.Add(auditAttachment);
                    requestDb.HasAttachment = true;
                    _context.Set<FacilitiesRequest>().AddOrUpdate(requestDb);
                    _context.SaveChanges();
                }
                else
                {
                    var files = Directory.GetFiles(Server.MapPath("~/Images/FacilitiesDrawings/"), requestDb.Id.ToString() + "_File.*", SearchOption.TopDirectoryOnly);
                    if (files.Length > 0)
                    {
                        foreach (var deleteFile in files)
                        {
                            var fileInfo = new FileInfo(deleteFile);
                            var fileName = requestDb.Id.ToString() + "_File" + Path.GetExtension(fileInfo.FullName);
                            var path = Path.Combine(Server.MapPath("~/Images/FacilitiesDrawings/"), fileName);
                            var attachment = new Attachment(path);
                            message.Attachments.Add(attachment);
                            var auditAttachment = new EmailAttachmentAudit()
                            {
                                Attachment = path,
                                ContentID = attachment.ContentId
                            };
                            auditAttachments.Add(auditAttachment);
                        }
                        emailAmend += "<tr>" +
                            "<th align=\"left\">File Attachments</th>" +
                            "<td>File Uploaded (Attached)</td>" +
                            "</tr>";
                    }
                }
            }
            else
            {
                var files = Directory.GetFiles(Server.MapPath("~/Images/FacilitiesDrawings/"), requestDb.Id.ToString() + "_File.*", SearchOption.TopDirectoryOnly);
                if (files.Length > 0)
                {
                    foreach (var deleteFile in files)
                    {
                        var fileInfo = new FileInfo(deleteFile);
                        var fileName = requestDb.Id.ToString() + "_File" + Path.GetExtension(fileInfo.FullName);
                        var path = Path.Combine(Server.MapPath("~/Images/FacilitiesDrawings/"), fileName);
                        var attachment = new Attachment(path);
                        message.Attachments.Add(attachment);
                        var auditAttachment = new EmailAttachmentAudit()
                        {
                            Attachment = path,
                            ContentID = attachment.ContentId
                        };
                        auditAttachments.Add(auditAttachment);
                    }
                    emailAmend += "<tr>" +
                        "<th align=\"left\">File Attachments</th>" +
                        "<td>File Uploaded (Attached)</td>" +
                        "</tr>";
                }
            }

            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var cc = new MailAddress(requestDb.SubmittedBy.Email, requestDb.SubmittedBy.Initials);
            message.CC.Add(cc);
            var baseUrl = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81", "");
            var body = "Dear Facilities,<br /><br />" +
                       user.FullName +
                       " has <b>amended</b> a D3. Please find the amended details below and link to the portal where you can view the request.<br /><br />" +
                       emailAmend +
                       "</tbody>" +
                       "</table><br />" +
                       "<a href=\"" + baseUrl + "Facilities/Edit/" + requestDb.Id + "\">View Request in Portal</a><br /><br />" +
                       "Many thanks.<br /><br /><br />" +
                       "Please email jjb@kes.hants.sch.uk if you have any technical issues.";
            message.Body = body;
            //var attachmentModel = new FacilitiesAttachmentViewModel()
            //{
            //    Request = requestDb,
            //    EventAccessMethods = _context.EventAccessMethods
            //        .Include(a => a.Request)
            //        .Include(a => a.Request.SubmittedBy)
            //        .Include(a => a.AccessMethod)
            //        .Include(a => a.AccessMethod.AccessMethodType)
            //        .Where(a => a.Request.Id == requestDb.Id)
            //        .ToList(),
            //    EventLocations = _context.EventLocations
            //        .Include(l => l.Request)
            //        .Where(l => l.Request.Id == requestDb.Id)
            //        .ToList()
            //};
            //var pdf = new ViewAsPdf("RequestAttachment", attachmentModel) { FileName = "facilitiesbooking.pdf" };
            //var fileName = string.Format("facilitiesbooking_{0}.pdf", DateTime.Now.ToString("dd_MMM_yy_hh:mm"));
            //var bytes = pdf.BuildFile(this.ControllerContext);
            //message.Attachments.Add(new Attachment(new MemoryStream(bytes), fileName, "application/pdf"));
            Exception error = new Exception();
            if (emailAmend != checkEmail)
            {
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
                foreach (var attach in auditAttachments)
                {
                    var auditAttachment = new EmailAttachmentAudit()
                    {
                        Attachment = attach.Attachment,
                        ContentID = attach.ContentID,
                        Email = dbEmailAudit
                    };
                    _context.EmailAttachmentAudits.Add(auditAttachment);
                    _context.SaveChanges();
                }
                //var anotherAuditAttachment = new EmailAttachmentAudit()
                //{
                //    BuildFile = bytes,
                //    FileName = fileName,
                //    Email = dbEmailAudit
                //};
                //_context.EmailAttachmentAudits.Add(anotherAuditAttachment);
                _context.SaveChanges();
            }
            if (error.Message != "Exception of type 'System.Exception' was thrown.")
            {
                throw error;
            }
            return RedirectToAction("Index", "Facilities");
        }

        public ActionResult Delete(int id)
        {
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var roleLinks = _context.ServiceUsersRolesLinks
                .Include(l => l.Role)
                .Where(r => r.User.Id == user.Id && r.Active == true);
            var request = _context.FacilitiesRequests
                    .Include(f => f.SubmittedBy)
                    .Single(f => f.Id == id);
            var submitRole = _context.ServiceUsersRolesLinks
                .Include(l => l.Role)
                .Where(r => r.User.Id == request.SubmittedBy.Id && r.Active == true);
            if (roleLinks.Any(l => l.Role.Role == "Admin") | (request.Draft && request.SubmittedBy.Id == user.Id))
            {
                var requestDates = _context.FacilitiesRequestDates
                .Include(d => d.Request)
                .Where(d => d.Request.Id == id)
                .ToList();
                var requestAccess = _context.EventAccessMethods
                    .Include(e => e.AccessMethod)
                    .Include(e => e.AccessMethod.AccessMethodType)
                    .Where(e => e.Request.Id == id)
                    .ToList();
                var accessItems = "[";
                foreach (var access in requestAccess)
                {
                    accessItems += "{\"AccessMethod\":\"" + access.AccessMethod.Method + "\",\"AccessMethodType\":\"" + access.AccessMethod.AccessMethodType.Type + "\",\"TimeOpen\":\"" + access.AccessStartTime.ToString("hh\\:mm") + "\",\"TimeClose\":\"" + access.AccessEndTime.ToString("hh\\:mm") + "\"},";
                }
                if (accessItems != "[")
                {
                    accessItems = accessItems.Substring(0, accessItems.Length - 1);
                }
                accessItems += "]";
                var requestRooms = _context.EventLocations
                    .Where(e => e.Request.Id == id)
                    .ToList();
                var roomItems = "[";
                foreach (var room in requestRooms)
                {
                    roomItems += "{\"Room\":\"" + room.Location + "\",\"Setup\":\"" + room.Layout + "\",\"Notes\":\"" + room.Notes + "\"},";
                }
                if (roomItems != "[")
                {
                    roomItems = roomItems.Substring(0, roomItems.Length - 1);
                }
                roomItems += "]";
                var requestVM = new EditFacilitiesRequestViewModel()
                {
                    Request = _context.FacilitiesRequests
                        .Single(f => f.Id == id),
                    RequestDates = requestDates,
                    AccessItems = accessItems,
                    RoomItems = roomItems
                };
                return View(requestVM);
            }

            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(FormCollection form)
        {
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var roleLinks = _context.ServiceUsersRolesLinks
                .Include(l => l.Role)
                .Where(r => r.User.Id == user.Id && r.Active == true);
            var requestId = Int32.Parse(form["Request.Id"]);
            var requestDb = _context.FacilitiesRequests
                .Include(r => r.SubmittedBy)
                .Single(r => r.Id == requestId);
            if (roleLinks.Any(l => l.Role.Role == "Admin") | (requestDb.Draft && requestDb.SubmittedBy.Id == user.Id))
            {
                var datesDb = _context.FacilitiesRequestDates
                .Include(d => d.Request)
                .Where(a => a.Request.Id == requestId)
                .ToList();
                var accessDb = _context.EventAccessMethods
                    .Include(d => d.Request)
                    .Where(a => a.Request.Id == requestId);
                var roomsDb = _context.EventLocations
                    .Include(d => d.Request)
                    .Where(l => l.Request.Id == requestId);
                DateTime? latestDate;
                if (datesDb.Count > 0)
                {
                    latestDate = datesDb.Max(d => d.EventStartDateTime);
                }
                else
                {
                    latestDate = DateTime.MinValue;
                }
                string dateListEmail = "<table><thead><tr><th align=\"left\">Event</th><th align=\"left\">Start</th><th align=\"left\">End</th></tr></thead><tbody>";
                foreach (var d in datesDb)
                {
                    dateListEmail = dateListEmail + "<tr><td align=\"left\">" + d.Event +
                                    "</td><td align=\"left\">" + d.EventStartDateTime.ToString("dd/MM/yyyy HH:mm") + "</td><td align=\"left\">" +
                                    d.EventEndDateTime.ToString("dd/MM/yyyy HH:mm") + "</td></tr>";
                    _context.FacilitiesRequestDates.Remove(d);
                }
                dateListEmail += "</tbody></table>";
                foreach (var a in accessDb)
                {
                    _context.EventAccessMethods.Remove(a);
                }
                foreach (var r in roomsDb)
                {
                    if (r.Layout == "Drawing")
                    {
                        var fName = requestId.ToString() + "_" + r.Id.ToString() + "_Drawing.png";
                        var fPath = Path.Combine(Server.MapPath("~/Images/FacilitiesDrawings"), fName);
                        var file = new FileInfo(fPath);
                        if (file.Exists)
                        {
                            file.Delete();
                        }
                    }
                    _context.EventLocations.Remove(r);
                }
                var files = Directory.GetFiles(Server.MapPath("~/Images/FacilitiesDrawings/"), requestDb.Id.ToString() + "_File.*", SearchOption.TopDirectoryOnly);
                if (files.Length > 0)
                {
                    foreach (var deleteFile in files)
                    {
                        var fileInfo = new FileInfo(deleteFile);
                        fileInfo.Delete();
                    }
                }
                var baseUrl = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81", "");
                var local = baseUrl.Contains("localhost");
                if (latestDate >= DateTime.Now && !local)
                {
                    var to = new MailAddress("facilities@kes.hants.sch.uk", "Facilities");
                    var from = new MailAddress("kesforms@kesforms.co.uk", "Facilities Bookings");
                    var reply = new MailAddress(user.Email, user.Initials);
                    var message = new MailMessage(from, to)
                    {
                        Subject = "Room Booking Facilities Requirement",
                        IsBodyHtml = true
                    };
                    if (requestDb.SubmittedBy.Email != user.Email)
                    {
                        var cc = new MailAddress(requestDb.SubmittedBy.Email, requestDb.SubmittedBy.Initials);
                        message.CC.Add(cc);
                    }
                    var body = "Dear Facilities,<br /><br />" +
                               user.FullName +
                               " has deleted a D3. Please find the details below and link to the portal where you can view the request.<br /><br />" +
                               "<table>" +
                               "<tbody>" +
                               "<tr>" +
                               "<th align=\"left\">Event Id</th>" +
                               "<td>" + requestDb.Id.ToString() + "</td>" +
                               "</tr>" +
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
                               "Please email jjb@kes.hants.sch.uk if you have any issues.";
                    message.Body = body;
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
                _context.FacilitiesRequests.Remove(requestDb);
                _context.SaveChanges();
            }
            return RedirectToAction("Index", "Facilities");
        }
        public ActionResult CreateNext(FacilitiesRequest request)
        {
            return View(request);
        }

        [ValidateAntiForgeryToken]
        public ActionResult GoToCatering(FacilitiesRequest request)
        {
            return RedirectToAction("Create", "Catering", request);
        }

        public ActionResult RequestAttachment()
        {
            var requestDb = _context.FacilitiesRequests.First();
            var id = requestDb.Id;
            var model = new FacilitiesAttachmentViewModel()
            {
                Request = requestDb,
                EventAccessMethods = _context.EventAccessMethods
                    .Include(a => a.Request)
                    .Include(a => a.Request.SubmittedBy)
                    .Include(a => a.AccessMethod)
                    .Include(a => a.AccessMethod.AccessMethodType)
                    .Where(a => a.Request.Id == id)
                    .ToList(),
                EventLocations = _context.EventLocations
                    .Include(l => l.Request)
                    .Where(l => l.Request.Id == id)
                    .ToList(),
                RequestDates = _context.FacilitiesRequestDates
                    .Include(d => d.Request)
                    .Where(d => d.Request.Id == id)
                    .ToList()
            };
            return View(model);
        }

        public ActionResult Copy(int id)
        {
            var requestDates = _context.FacilitiesRequestDates
                .Include(d => d.Request)
                .Where(d => d.Request.Id == id)
                .ToList();
            var requestAccess = _context.EventAccessMethods
                .Include(e => e.AccessMethod)
                .Include(e => e.AccessMethod.AccessMethodType)
                .Where(e => e.Request.Id == id)
                .ToList();
            var accessItems = "[";
            foreach (var access in requestAccess)
            {
                accessItems += "{\"AccessMethod\":\"" + access.AccessMethod.Method + "\",\"AccessMethodType\":\"" + access.AccessMethod.AccessMethodType.Type + "\",\"TimeOpen\":\"" + access.AccessStartTime.ToString("hh\\:mm") + "\",\"TimeClose\":\"" + access.AccessEndTime.ToString("hh\\:mm") + "\"},";
            }
            if (accessItems != "[")
            {
                accessItems = accessItems.Substring(0, accessItems.Length - 1);
            }
            accessItems += "]";
            var requestRooms = _context.EventLocations
                .Where(e => e.Request.Id == id)
                .ToList();
            var roomItems = "[";
            foreach (var room in requestRooms)
            {
                roomItems += "{\"Id\":\"" + room.Id.ToString() + "\", \"Room\":\"" + room.Location + "\",\"Setup\":\"" + room.Layout + "\",\"Notes\":\"" + room.Notes + "\"},";
            }
            if (roomItems != "[")
            {
                roomItems = roomItems.Substring(0, roomItems.Length - 1);
            }
            roomItems += "]";
            var requestVM = new EditFacilitiesRequestViewModel()
            {
                Request = _context.FacilitiesRequests
                    .Single(f => f.Id == id),
                AccessMethods = new List<SelectListItem>(),
                AccessItems = accessItems,
                RoomItems = roomItems,
                RequestDates = requestDates
            };
            var groups = _context.AccessMethods.Include(a => a.AccessMethodType).OrderBy(a => a.AccessMethodType.Id).GroupBy(i => i.AccessMethodType.Type);
            foreach (var group in groups)
            {
                var optionGroup = new SelectListGroup() { Name = group.Key };
                foreach (var item in group)
                {
                    requestVM.AccessMethods.Add(
                        new SelectListItem() { Text = item.Method, Value = item.Id.ToString(), Group = optionGroup }
                        );
                }
            }
            var files = Directory.GetFiles(Server.MapPath("~/Images/FacilitiesDrawings/"), id.ToString() + "_File.*", SearchOption.TopDirectoryOnly);
            if (files.Length > 0)
            {
                foreach (var deleteFile in files)
                {
                    var fileInfo = new FileInfo(deleteFile);
                    requestVM.File = fileInfo.Name;
                }
            }
            else
            {
                requestVM.File = "";
            }
            return View(requestVM);
        }

        public ActionResult Cancel(int id)
        {
            var requestDb = _context.FacilitiesRequests
                .Include(r => r.SubmittedBy)
                .Single(r => r.Id == id);
            var datesDb = _context.FacilitiesRequestDates
                .Include(d => d.Request)
                .Where(a => a.Request.Id == id)
                .ToList();
            requestDb.Cancelled = true;
            _context.SaveChanges();
            string dateListEmail = "<table><thead><tr><th align=\"left\">Event</th><th align=\"left\">Start</th><th align=\"left\">End</th></tr></thead><tbody>";
            foreach (var d in datesDb)
            {
                dateListEmail = dateListEmail + "<tr><td align=\"left\">" + d.Event +
                                "</td><td align=\"left\">" + d.EventStartDateTime.ToString("dd/MM/yyyy HH:mm") + "</td><td align=\"left\">" +
                                d.EventEndDateTime.ToString("dd/MM/yyyy HH:mm") + "</td></tr>";
                _context.FacilitiesRequestDates.Remove(d);
            }
            dateListEmail += "</tbody></table>";
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var to = new MailAddress("facilities@kes.hants.sch.uk", "Facilities");
            var from = new MailAddress("kesforms@kesforms.co.uk", "Facilities Bookings");
            var reply = new MailAddress(user.Email, user.Initials);
            var message = new MailMessage(from, to)
            {
                Subject = "Room Booking Facilities Cancelled",
                IsBodyHtml = true
            };
            var cc = new MailAddress(requestDb.SubmittedBy.Email, requestDb.SubmittedBy.Initials);
            message.CC.Add(cc);
            var body = "Dear Facilities,<br /><br />" +
                       user.FullName +
                       " has Cancelled a D3. Please find the details below and link to the portal where you can view the request.<br /><br />" +
                       "<table>" +
                       "<tbody>" +
                       "<tr>" +
                       "<th align=\"left\">Event Id</th>" +
                       "<td>" + requestDb.Id.ToString() + "</td>" +
                       "</tr>" +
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
                       "Please email jjb@kes.hants.sch.uk if you have any issues.";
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
            if (error.Message != "Exception of type 'System.Exception' was thrown.")
            {
                throw error;
            }
            return RedirectToAction("Index", "Facilities");
        }

        public ActionResult CancelDate(int id)
        {
            var dateDb = _context.FacilitiesRequestDates
                .Include(d => d.Request)
                .Single(a => a.Id == id);
            var requestId = dateDb.Request.Id;
            var requestDb = _context.FacilitiesRequests
                .Include(r => r.SubmittedBy)
                .Single(r => r.Id == requestId);
            var datesDb = _context.FacilitiesRequestDates
                .Include(d => d.Request)
                .Where(a => a.Request.Id == requestId)
                .ToList();
            var emailAmend = "<table>" +
                "<tbody>" +
                "<tr>" +
                "<th align=\"left\">Event Id</th>" +
                "<td>" + requestDb.Id.ToString() + "</td>" +
                "</tr>" +
                "<tr>" +
                "<th align=\"left\">Event</th>" +
                "<td>" + requestDb.Event + "</td>" +
                "</tr>";
            var emailDates = "<table>" +
                "<thead><tr><th>Event</th><th>Start</th><th>End</th><th></th></tr></thead>" +
                "<tbody>";
            foreach (var date in datesDb)
            {
                if(date == dateDb)
                {
                    emailDates += "<tr><td><s>" + date.Event + "</s></td><td><s>" + date.EventStartDateTime.ToString("dd/MM/yyyy HH:mm") + "</s></td><td><s>" + date.EventEndDateTime.ToString("dd/MM/yyyy HH:mm") + "</s></td><td><b>CANCELLED</b></td></tr>";
                }
                else
                {
                    emailDates += "<tr><td>" + date.Event + "</td><td>" + date.EventStartDateTime.ToString("dd/MM/yyyy HH:mm") + "</td><td>" + date.EventEndDateTime.ToString("dd/MM/yyyy HH:mm") + "</td><td></td></tr>";
                }
            }
            emailDates += "</tbody></table>";
            emailAmend += "<tr>" +
                "<th align=\"left\" valign=\"top\">Dates & Times</th>" +
                "<td>" + emailDates + "</td>" +
                "</tr>";
            emailAmend += "<tr>" +
                "<th align=\"left\">Event Attendees</th>" +
                "<td>" + requestDb.Attendees.ToString() + "</td>" +
                "</tr>" +
                "<tr>" +
                "<th align=\"left\">Staff Assistance Required</th>" +
                "<td>" + requestDb.StaffRequired.ToString().Replace("True", "Yes").Replace("False", "No") + "</td>" +
                "</tr>" +
                "<tr>" +
                "<th align=\"left\">Number of Organisers</th>" +
                "<td>" + requestDb.NoOfOrganisers.ToString() + "</td>" +
                "</tr>" +
                "<tr>" +
                "<th align=\"left\">Organising Date</th>" +
                "<td>" + string.Format("{0:dd/MM/yyyy HH:mm}", requestDb.OrganisingDateTime) + "</td>" +
                "</tr>" +
                "<tr>" +
                "<th align=\"left\">Group Has Access Code?</th>" +
                "<td>" + requestDb.GroupAccessCode.ToString().Replace("True", "Yes").Replace("False", "No") + "</td>" +
                "</tr>" +
                "<tr>" +
                "<th align=\"left\">Vehicle Parking?</th>" +
                "<td>" + requestDb.VehicleParking.ToString().Replace("True", "Yes").Replace("False", "No") + "</td>" +
                "</tr>" +
                "<tr>" +
                "<th align=\"left\">Vehicle Parking Comments</th>" +
                "<td>" + requestDb.ParkingDetails + "</td>" +
                "</tr>" +
                "<tr>" +
                "<th align=\"left\">Special Equipment</th>" +
                "<td>" + requestDb.SpecialEquipment + "</td>" +
                "</tr>" +
                "<tr>" +
                "<th align=\"left\">Additional Comments</th>" +
                "<td>" + requestDb.Comments + "</td>" +
                "</tr>";
            var accessDb = _context.EventAccessMethods
                .Include(d => d.AccessMethod)
                .Where(a => a.Request.Id == requestId)
                .ToList();
            var emailAccess = "<table>" +
                "<thead><tr><th>Access Type</th><th>Time Open</th><th>Time Close</th><th></th></tr></thead>" +
                "<tbody>";
            foreach (var access in accessDb)
            {
                emailAccess += "<tr><td>" + access.AccessMethod.Method + "</td><td>" + access.AccessStartTime + "</td><td>" + access.AccessEndTime + "</td><td></td></tr>";
            }
            emailAccess += "</tbody></table>";
            emailAmend += "<tr>" +
                "<th align=\"left\" valign=\"top\">Access Methods</th>" +
                "<td>" + emailAccess + "</td>" +
                "</tr>";
            var roomsDb = _context.EventLocations
                .Where(r => r.Request.Id == requestId)
                .ToList();
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var roleLinks = _context.ServiceUsersRolesLinks
                .Include(l => l.Role)
                .Where(r => r.User.Id == user.Id && r.Active == true);
            if (user.Id == requestDb.SubmittedBy.Id | roleLinks.Any(r => r.Role.Role == "Admin") | roleLinks.Any(r => r.Role.Role == "Facilities"))
            {
                dateDb.Cancelled = true;
                _context.Set<FacilitiesRequestDate>().AddOrUpdate(dateDb);
                _context.SaveChanges();
                var to = new MailAddress("facilities@kes.hants.sch.uk", "Facilities");
                //var to = new MailAddress("jjb@kes.hants.sch.uk", "Facilities");
                var from = new MailAddress("kesforms@kesforms.co.uk", "Facilities Bookings");
                var reply = new MailAddress(user.Email, user.Initials);
                var message = new MailMessage(from, to)
                {
                    Subject = "Room Booking Facilities Cancelled Date",
                    IsBodyHtml = true
                };
                var cc = new MailAddress(requestDb.SubmittedBy.Email, requestDb.SubmittedBy.Initials);
                message.CC.Add(cc);
                if (user.Id != requestDb.SubmittedBy.Id)
                {
                    message.CC.Add(new MailAddress(user.Email, user.Initials));
                }

                var emailRooms = "<table>" +
                    "<thead><tr><th>Room</th><th>Setup</th><th>Notes</th><th></th></tr></thead>" +
                    "<tbody>";
                var auditAttachments = new List<EmailAttachmentAudit>();
                foreach (var room in roomsDb)
                {
                    if (room.Layout != "None" && room.Layout != "Drawing")
                    {
                        var attachment = new Attachment(Server.MapPath(Url.Content("~/Images/")) + room.Layout.Replace(" ", "") + ".jpg");
                        message.Attachments.Add(attachment);
                        var auditAttachment = new EmailAttachmentAudit()
                        {
                            Attachment = Server.MapPath(Url.Content("~/Images/")) + room.Layout.Replace(" ", "") + ".jpg",
                            ContentID = attachment.ContentId
                        };
                        auditAttachments.Add(auditAttachment);
                        emailRooms += "<tr><td>" + room.Location + @"</td><td><img src=""cid:" + attachment.ContentId + @""" /></td><td>" + room.Notes + "</td><td></td></tr>";
                    }
                    else if (room.Layout == "Drawing")
                    {
                        var eventLocation = _context.EventLocations.Single(l => l.Draw == room.Draw);
                        var fName = requestDb.Id.ToString() + "_" + eventLocation.Id.ToString() + "_Drawing.png";
                        var fPath = Path.Combine(Server.MapPath("~/Images/FacilitiesDrawings"), fName);
                        var attachment = new Attachment(fPath);
                        message.Attachments.Add(attachment);
                        var auditAttachment = new EmailAttachmentAudit()
                        {
                            Attachment = fPath,
                            ContentID = attachment.ContentId
                        };
                        auditAttachments.Add(auditAttachment);
                        emailRooms += "<tr><td>" + room.Location + @"</td><td><img src=""cid:" + attachment.ContentId + @""" /></td><td>" + room.Notes + "</td><td></td></tr>";
                    }
                    else
                    {
                        emailRooms += "<tr><td>" + room.Location + @"</td><td>NONE</td><td>" + room.Notes + "</td><td></td></tr>";
                    }
                }
                emailRooms += "</tbody></table>";
                emailAmend += "<tr>" +
                    "<th align=\"left\" valign=\"top\">Rooms</th>" +
                    "<td>" + emailRooms + "</td>" +
                    "</tr>";
                if (requestDb.HasAttachment)
                {
                    var files = Directory.GetFiles(Server.MapPath("~/Images/FacilitiesDrawings/"), requestDb.Id.ToString() + "_File.*", SearchOption.TopDirectoryOnly);
                    if (files.Length > 0)
                    {
                        foreach (var path in files)
                        {
                            var attachment = new Attachment(path);
                            message.Attachments.Add(attachment);
                            var auditAttachment = new EmailAttachmentAudit()
                            {
                                Attachment = path,
                                ContentID = attachment.ContentId
                            };
                            auditAttachments.Add(auditAttachment);
                        }
                    }
                }
                var body = "Dear Facilities,<br /><br />" +
                           user.FullName +
                           " has Cancelled one date in a D3. Please find the details below and link to the portal where you can view the request.<br /><br />" +
                           emailAmend +
                           "</tbody>" +
                           "</table><br /><br />" +
                           "Many thanks.<br /><br /><br />" +
                           "Please email jjb@kes.hants.sch.uk if you have any issues.";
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
                foreach (var attach in auditAttachments)
                {
                    var auditAttachment = new EmailAttachmentAudit()
                    {
                        Attachment = attach.Attachment,
                        ContentID = attach.ContentID,
                        Email = dbEmailAudit
                    };
                    _context.EmailAttachmentAudits.Add(auditAttachment);
                    _context.SaveChanges();
                }
                if (error.Message != "Exception of type 'System.Exception' was thrown.")
                {
                    throw error;
                }
                return RedirectToAction("Edit", "Facilities", new { id = requestDb.Id });
            }
            else
            {
                throw new UnauthorizedAccessException();
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SaveDraft(FormCollection form)
        {
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            int attendees;
            int organisers;
            DateTime organisingDate;
            var request = new FacilitiesRequest()
            {
                Event = form["DraftReference"],
                Attendees = Int32.TryParse(form["DraftAttendees"], out attendees) ? attendees : 0,
                NoOfOrganisers = Int32.TryParse(form["DraftPeople"], out organisers) ? organisers : 0,
                OrganisingDateTime = DateTime.TryParseExact(form["DraftSetUp"], "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal, out organisingDate) ? DateTime.ParseExact(form["DraftSetUp"], "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture) : (DateTime?)null,
                StaffRequired = bool.Parse(form["DraftStaff"].Replace("true,false", "true")),
                GroupAccessCode = bool.Parse(form["DraftAccess"].Replace("true,false", "true")),
                VehicleParking = bool.Parse(form["DraftVehicle"].Replace("true,false", "true")),
                ParkingDetails = form["DraftParking"],
                SpecialEquipment = form["DraftSpecial"],
                Comments = form["DraftNotes"],
                SubmittedBy = user,
                SubmissionDateTime = DateTime.Now,
                Draft = true
            };
            var requestDb = _context.FacilitiesRequests.Add(request);
            _context.SaveChanges();
            var dates = JsonConvert.DeserializeObject<List<FormDate>>(form["RequestDates"]);
            var i = 1;
            foreach (var date in dates.OrderBy(d => DateTime.ParseExact(d.Start, "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture).Ticks))
            {
                var requestDate = new FacilitiesRequestDate()
                {
                    Request = requestDb,
                    EventStartDateTime = DateTime.ParseExact(date.Start, "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture),
                    EventEndDateTime = DateTime.ParseExact(date.End, "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture),
                    Event = i
                };
                i++;
                _context.FacilitiesRequestDates.Add(requestDate);
                _context.SaveChanges();
            }
            var formAccessMethods = JsonConvert.DeserializeObject<List<FormAccessMethod>>(form["AccessMethodItems"]);
            if (formAccessMethods.Count > 0)
            {
                foreach (var formAccessMethod in formAccessMethods)
                {
                    var accessMethodDb = new EventAccessMethod()
                    {
                        AccessMethod = _context.AccessMethods.Single(a => a.Method == formAccessMethod.AccessMethod),
                        AccessStartTime = TimeSpan.Parse(formAccessMethod.AccessStartTime),
                        AccessEndTime = TimeSpan.Parse(formAccessMethod.AccessEndTime),
                        Request = requestDb
                    };
                    _context.EventAccessMethods.Add(accessMethodDb);
                    _context.SaveChanges();
                }
            }
            var formRooms = JsonConvert.DeserializeObject<List<FormEventLocation>>(form["RoomItems"]);
            if (formRooms.Count > 0)
            {
                foreach (var formRoom in formRooms)
                {
                    var eventLocationDb = new EventLocation()
                    {
                        Location = formRoom.Location,
                        Layout = formRoom.Layout,
                        Notes = formRoom.Notes,
                        Request = requestDb,
                        Draw = formRoom.Draw
                    };
                    var eventLocation = _context.EventLocations.Add(eventLocationDb);
                    _context.SaveChanges();
                }
            }
            if (Request.Files.Count > 0)
            {
                var file = Request.Files[0];

                if (file != null && file.ContentLength > 0)
                {
                    var fileName = requestDb.Id.ToString() + "_File" + Path.GetExtension(file.FileName);
                    var path = Path.Combine(Server.MapPath("~/Images/FacilitiesDrawings/"), fileName);
                    file.SaveAs(path);
                    requestDb.HasAttachment = true;
                    _context.Set<FacilitiesRequest>().AddOrUpdate(requestDb);
                    _context.SaveChanges();
                }
            }
            return RedirectToAction("Edit", "Facilities", new { id = requestDb.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditSaveDraft(FormCollection form)
        {
            var requestId = Int32.Parse(form["DraftId"]);
            var requestDb = _context.FacilitiesRequests
                .Include(f => f.SubmittedBy)
                .Single(f => f.Id == requestId);
            int attendees;
            int organisers;
            DateTime organisingDate;
            var requestForm = new FacilitiesRequest()
            {
                Event = form["DraftReference"],
                Attendees = Int32.TryParse(form["DraftAttendees"], out attendees) ? attendees : 0,
                NoOfOrganisers = Int32.TryParse(form["DraftPeople"], out organisers) ? organisers : 0,
                OrganisingDateTime = DateTime.TryParseExact(form["DraftSetUp"], "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal, out organisingDate) ? DateTime.ParseExact(form["DraftSetUp"], "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture) : (DateTime?)null,
                StaffRequired = bool.Parse(form["DraftStaff"].Replace("true,false", "true")),
                GroupAccessCode = bool.Parse(form["DraftAccess"].Replace("true,false", "true")),
                VehicleParking = bool.Parse(form["DraftVehicle"].Replace("true,false", "true")),
                ParkingDetails = form["DraftParking"],
                SpecialEquipment = form["DraftSpecial"],
                Comments = form["DraftNotes"],
                Draft = true
            };

            var datesDb = _context.FacilitiesRequestDates
                .Include(d => d.Request)
                .Where(a => a.Request.Id == requestId)
                .ToList();
            var formDateString = JsonConvert.DeserializeObject<List<FacilitiesFormDate>>(form["RequestDates"]);
            var formDates = new List<FacilitiesRequestDate>();
            var amendDates = new List<FacilitiesRequestDate>();
            var i = 1;
            foreach (var f in formDateString.OrderBy(d => DateTime.ParseExact(d.Start, "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture).Ticks))
            {
                var formDate = new FacilitiesRequestDate()
                {
                    Event = i,
                    EventStartDateTime = DateTime.Parse(f.Start),
                    EventEndDateTime = DateTime.Parse(f.End),
                    Request = requestDb
                };
                i++;
                formDates.Add(formDate);
                if (!datesDb.Any(d => d.Event == formDate.Event && d.EventStartDateTime == formDate.EventStartDateTime && d.EventEndDateTime == formDate.EventEndDateTime))
                {
                    amendDates.Add(formDate);
                }
            }
            var deleteDates = new List<FacilitiesRequestDate>();
            foreach (var d in datesDb)
            {
                if (!formDates.Any(f => f.Event == d.Event))
                {
                    deleteDates.Add(d);
                }
            }
            if (amendDates.Count != 0 | deleteDates.Count != 0)
            {
                foreach (var d in datesDb)
                {
                    _context.FacilitiesRequestDates.Remove(d);
                    _context.SaveChanges();
                }
                foreach (var f in formDates)
                {
                    _context.FacilitiesRequestDates.Add(f);
                    _context.SaveChanges();
                }
            }

            if (requestDb.Attendees != requestForm.Attendees)
            {
                requestDb.Attendees = requestForm.Attendees;
            }
            if (requestDb.StaffRequired != requestForm.StaffRequired)
            {
                requestDb.NoOfOrganisers = requestForm.NoOfOrganisers;
            }
            if (requestDb.NoOfOrganisers != requestForm.NoOfOrganisers)
            {
                requestDb.NoOfOrganisers = requestForm.NoOfOrganisers;
            }
            if (requestDb.OrganisingDateTime != requestForm.OrganisingDateTime)
            {
                requestDb.EventEndDateTime = requestForm.EventEndDateTime;
            }
            if (requestDb.GroupAccessCode != requestForm.GroupAccessCode)
            {
                requestDb.GroupAccessCode = requestForm.GroupAccessCode;
            }
            if (requestDb.VehicleParking != requestForm.VehicleParking)
            {
                requestDb.VehicleParking = requestForm.VehicleParking;
            }
            if (requestDb.ParkingDetails != requestForm.ParkingDetails)
            {
                requestDb.ParkingDetails = requestForm.ParkingDetails;
            }
            if (requestDb.SpecialEquipment != requestForm.SpecialEquipment)
            {
                requestDb.SpecialEquipment = requestForm.SpecialEquipment;
            }
            if (requestDb.Comments != requestForm.Comments)
            {
                requestDb.Comments = requestForm.Comments;
            }
            _context.Set<FacilitiesRequest>().AddOrUpdate(requestDb);
            _context.SaveChanges();

            var accessDb = _context.EventAccessMethods
                .Include(d => d.AccessMethod)
                .Where(a => a.Request.Id == requestId)
                .ToList();
            var formAccessMethodsString = JsonConvert.DeserializeObject<List<FormAccessMethod>>(form["AccessMethodItems"]);
            var formAccessMethods = new List<EventAccessMethod>();
            var amendAccess = new List<EventAccessMethod>();
            foreach (var f in formAccessMethodsString)
            {
                var accessMethodDb = _context.AccessMethods.Single(a => a.Method == f.AccessMethod);
                var formAccessMethod = new EventAccessMethod()
                {
                    AccessMethod = accessMethodDb,
                    AccessStartTime = TimeSpan.Parse(f.AccessStartTime),
                    AccessEndTime = TimeSpan.Parse(f.AccessEndTime),
                    Request = requestDb
                };
                formAccessMethods.Add(formAccessMethod);
                if (!accessDb.Any(d => d.AccessMethod.Method == formAccessMethod.AccessMethod.Method && d.AccessStartTime == formAccessMethod.AccessStartTime && d.AccessEndTime == formAccessMethod.AccessEndTime))
                {
                    amendAccess.Add(formAccessMethod);
                }
            }
            var deleteAccess = new List<EventAccessMethod>();
            foreach (var d in accessDb)
            {
                if (!formAccessMethods.Any(f => f.AccessMethod.Method == d.AccessMethod.Method))
                {
                    deleteAccess.Add(d);
                }
            }
            if (amendAccess.Count != 0 | deleteAccess.Count != 0)
            {
                foreach (var d in accessDb)
                {
                    _context.EventAccessMethods.Remove(d);
                    _context.SaveChanges();
                }
                foreach (var f in formAccessMethods)
                {
                    _context.EventAccessMethods.Add(f);
                    _context.SaveChanges();
                }
            }

            var roomsDb = _context.EventLocations
                .Where(r => r.Request.Id == requestId)
                .ToList();
            var formRoomsString = JsonConvert.DeserializeObject<List<FormEventLocation>>(form["RoomItems"]);
            var formRooms = new List<EventLocation>();
            var amendRooms = new List<EventLocation>();
            foreach (var f in formRoomsString)
            {
                var formRoom = new EventLocation()
                {
                    Request = requestDb,
                    Location = f.Location,
                    Layout = f.Layout,
                    Notes = f.Notes,
                    Draw = f.Draw
                };
                formRooms.Add(formRoom);
                if (!roomsDb.Any(r => r.Layout == f.Layout && r.Location == f.Location && r.Notes == f.Notes && r.Draw == f.Draw))
                {
                    amendRooms.Add(formRoom);
                }
            }
            var deleteRooms = new List<EventLocation>();
            foreach (var d in roomsDb)
            {
                if (!formRooms.Any(f => f.Location == d.Location))
                {
                    deleteRooms.Add(d);
                }
            }
            var auditAttachments = new List<EmailAttachmentAudit>();
            if (amendRooms.Count != 0 | deleteRooms.Count != 0)
            {
                foreach (var d in roomsDb)
                {
                    _context.EventLocations.Remove(d);
                    _context.SaveChanges();
                }
                foreach (var f in formRooms)
                {
                    _context.EventLocations.Add(f);
                    _context.SaveChanges();
                }
            }
            if (Request.Files.Count > 0)
            {
                var file = Request.Files[0];

                if (file != null && file.ContentLength > 0)
                {
                    var files = Directory.GetFiles(Server.MapPath("~/Images/FacilitiesDrawings/"), requestDb.Id.ToString() + "_File.*", SearchOption.TopDirectoryOnly);
                    if (files.Length > 0)
                    {
                        foreach (var deleteFile in files)
                        {
                            var fileInfo = new FileInfo(deleteFile);
                            fileInfo.Delete();
                        }
                    }
                    var fileName = requestDb.Id.ToString() + "_File" + Path.GetExtension(file.FileName);
                    var path = Path.Combine(Server.MapPath("~/Images/FacilitiesDrawings/"), fileName);
                    file.SaveAs(path);
                    requestDb.HasAttachment = true;
                    _context.Set<FacilitiesRequest>().AddOrUpdate(requestDb);
                    _context.SaveChanges();
                }
            }
            return RedirectToAction("Edit", "Facilities", new { @id = requestDb.Id });
        }

        public ActionResult SubmitDraft(FormCollection form)
        {
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var to = new MailAddress("facilities@kes.hants.sch.uk", "Facilities");
            var from = new MailAddress("kesforms@kesforms.co.uk", "Facilities Bookings");
            var reply = new MailAddress(user.Email, user.Initials);
            var message = new MailMessage(from, to)
            {
                Subject = "Room Booking Facilities Requirement",
                IsBodyHtml = true
            };
            var requestId = Int32.Parse(form["DraftId"]);
            var requestDb = _context.FacilitiesRequests
                .Include(f => f.SubmittedBy)
                .Single(f => f.Id == requestId);
            int attendees;
            int organisers;
            DateTime organisingDate;
            var requestForm = new FacilitiesRequest()
            {
                Event = form["DraftReference"],
                Attendees = Int32.TryParse(form["DraftAttendees"], out attendees) ? attendees : 0,
                NoOfOrganisers = Int32.TryParse(form["DraftPeople"], out organisers) ? organisers : 0,
                OrganisingDateTime = DateTime.TryParseExact(form["DraftSetUp"], "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal, out organisingDate) ? DateTime.ParseExact(form["DraftSetUp"], "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture) : (DateTime?)null,
                StaffRequired = bool.Parse(form["DraftStaff"].Replace("true,false", "true")),
                GroupAccessCode = bool.Parse(form["DraftAccess"].Replace("true,false", "true")),
                VehicleParking = bool.Parse(form["DraftVehicle"].Replace("true,false", "true")),
                ParkingDetails = form["DraftParking"],
                SpecialEquipment = form["DraftSpecial"],
                Comments = form["DraftNotes"],
                Draft = false
            };

            var datesDb = _context.FacilitiesRequestDates
                .Include(d => d.Request)
                .Where(a => a.Request.Id == requestId)
                .ToList();
            var formDateString = JsonConvert.DeserializeObject<List<FacilitiesFormDate>>(form["RequestDates"]);
            var formDates = new List<FacilitiesRequestDate>();
            var amendDates = new List<FacilitiesRequestDate>();
            string dateListEmail = "<table><thead><tr><th align=\"left\">Event</th><th align=\"left\">Start</th><th align=\"left\">End</th></tr></thead><tbody>";
            var i = 1;
            foreach (var f in formDateString.OrderBy(d => DateTime.ParseExact(d.Start, "dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture).Ticks))
            {
                var formDate = new FacilitiesRequestDate()
                {
                    Event = i,
                    EventStartDateTime = DateTime.Parse(f.Start),
                    EventEndDateTime = DateTime.Parse(f.End),
                    Request = requestDb
                };
                i++;
                formDates.Add(formDate);
                dateListEmail = dateListEmail + "<tr><td align=\"left\">" + f.Event +
                                "</td><td align=\"left\">" + f.Start + "</td><td align=\"left\">" +
                                f.End + "</td></tr>";
                if (!datesDb.Any(d => d.Event == formDate.Event && d.EventStartDateTime == formDate.EventStartDateTime && d.EventEndDateTime == formDate.EventEndDateTime))
                {
                    amendDates.Add(formDate);
                }
            }
            dateListEmail += "</tbody></table>";
            var deleteDates = new List<FacilitiesRequestDate>();
            foreach (var d in datesDb)
            {
                if (!formDates.Any(f => f.Event == d.Event))
                {
                    deleteDates.Add(d);
                }
            }
            if (amendDates.Count != 0 | deleteDates.Count != 0)
            {
                foreach (var d in datesDb)
                {
                    _context.FacilitiesRequestDates.Remove(d);
                    _context.SaveChanges();
                }
                foreach (var f in formDates)
                {
                    _context.FacilitiesRequestDates.Add(f);
                    _context.SaveChanges();
                }
            }

            if (requestDb.Attendees != requestForm.Attendees)
            {
                requestDb.Attendees = requestForm.Attendees;
            }
            if (requestDb.StaffRequired != requestForm.StaffRequired)
            {
                requestDb.NoOfOrganisers = requestForm.NoOfOrganisers;
            }
            if (requestDb.NoOfOrganisers != requestForm.NoOfOrganisers)
            {
                requestDb.NoOfOrganisers = requestForm.NoOfOrganisers;
            }
            if (requestDb.OrganisingDateTime != requestForm.OrganisingDateTime)
            {
                requestDb.EventEndDateTime = requestForm.EventEndDateTime;
            }
            if (requestDb.GroupAccessCode != requestForm.GroupAccessCode)
            {
                requestDb.GroupAccessCode = requestForm.GroupAccessCode;
            }
            if (requestDb.VehicleParking != requestForm.VehicleParking)
            {
                requestDb.VehicleParking = requestForm.VehicleParking;
            }
            if (requestDb.ParkingDetails != requestForm.ParkingDetails)
            {
                requestDb.ParkingDetails = requestForm.ParkingDetails;
            }
            if (requestDb.SpecialEquipment != requestForm.SpecialEquipment)
            {
                requestDb.SpecialEquipment = requestForm.SpecialEquipment;
            }
            if (requestDb.Comments != requestForm.Comments)
            {
                requestDb.Comments = requestForm.Comments;
            }
            requestDb.Draft = false;
            _context.Set<FacilitiesRequest>().AddOrUpdate(requestDb);
            _context.SaveChanges();

            var accessDb = _context.EventAccessMethods
                .Include(d => d.AccessMethod)
                .Where(a => a.Request.Id == requestId)
                .ToList();
            var formAccessMethodsString = JsonConvert.DeserializeObject<List<FormAccessMethod>>(form["AccessMethodItems"]);
            var formAccessMethods = new List<EventAccessMethod>();
            var amendAccess = new List<EventAccessMethod>();
            var emailAccess = "<table>" +
                                "<thead><tr><th>Access Type</th><th>Time Open</th><th>Time Close</th></tr></thead>" +
                                "<tbody>";
            foreach (var f in formAccessMethodsString)
            {
                var accessMethodDb = _context.AccessMethods.Single(a => a.Method == f.AccessMethod);
                var formAccessMethod = new EventAccessMethod()
                {
                    AccessMethod = accessMethodDb,
                    AccessStartTime = TimeSpan.Parse(f.AccessStartTime),
                    AccessEndTime = TimeSpan.Parse(f.AccessEndTime),
                    Request = requestDb
                };
                formAccessMethods.Add(formAccessMethod);
                emailAccess += "<tr><td>" + formAccessMethod.AccessMethod.Method + "</td><td>" + formAccessMethod.AccessStartTime + "</td><td>" + formAccessMethod.AccessEndTime + "</td></tr>";
                if (!accessDb.Any(d => d.AccessMethod.Method == formAccessMethod.AccessMethod.Method && d.AccessStartTime == formAccessMethod.AccessStartTime && d.AccessEndTime == formAccessMethod.AccessEndTime))
                {
                    amendAccess.Add(formAccessMethod);
                }
            }
            emailAccess += "</tbody></table>";
            var deleteAccess = new List<EventAccessMethod>();
            foreach (var d in accessDb)
            {
                if (!formAccessMethods.Any(f => f.AccessMethod.Method == d.AccessMethod.Method))
                {
                    deleteAccess.Add(d);
                }
            }
            if (amendAccess.Count != 0 | deleteAccess.Count != 0)
            {
                foreach (var d in accessDb)
                {
                    _context.EventAccessMethods.Remove(d);
                    _context.SaveChanges();
                }
                foreach (var f in formAccessMethods)
                {
                    _context.EventAccessMethods.Add(f);
                    _context.SaveChanges();
                }
            }

            var roomsDb = _context.EventLocations
                .Where(r => r.Request.Id == requestId)
                .ToList();
            var formRoomsString = JsonConvert.DeserializeObject<List<FormEventLocation>>(form["RoomItems"]);
            var formRooms = new List<EventLocation>();
            var amendRooms = new List<EventLocation>();
            var auditAttachments = new List<EmailAttachmentAudit>();
            var emailRooms = "<table>" +
                                "<thead><tr><th>Room</th><th>Setup</th><th>Notes</th></tr></thead>" +
                                "<tbody>";
            foreach (var f in formRoomsString)
            {
                var formRoom = new EventLocation()
                {
                    Request = requestDb,
                    Location = f.Location,
                    Layout = f.Layout,
                    Notes = f.Notes,
                    Draw = f.Draw
                };
                formRooms.Add(formRoom);
                if (!roomsDb.Any(r => r.Layout == f.Layout && r.Location == f.Location && r.Notes == f.Notes && r.Draw == f.Draw))
                {
                    amendRooms.Add(formRoom);
                }
                if (formRoom.Layout != "None" && formRoom.Layout != "Drawing")
                {
                    var attachment = new Attachment(Server.MapPath(Url.Content("~/Images/")) + formRoom.Layout.Replace(" ", "") + ".jpg");
                    message.Attachments.Add(attachment);
                    var auditAttachment = new EmailAttachmentAudit()
                    {
                        Attachment = Server.MapPath(Url.Content("~/Images/")) + formRoom.Layout.Replace(" ", "") + ".jpg",
                        ContentID = attachment.ContentId
                    };
                    auditAttachments.Add(auditAttachment);
                    emailRooms += "<tr><td>" + formRoom.Location + @"</td><td><img src=""cid:" + attachment.ContentId + @""" /></td><td>" + formRoom.Notes + "</td></tr>";
                }
                else if (formRoom.Layout == "Drawing")
                {
                    var eventLocation = _context.EventLocations.Single(l => l.Draw == formRoom.Draw);
                    var fName = requestDb.Id.ToString() + "_" + eventLocation.Id.ToString() + "_Drawing.png";
                    var fPath = Path.Combine(Server.MapPath("~/Images/FacilitiesDrawings"), fName);
                    using (var fs = new FileStream(fPath, FileMode.Create))
                    {
                        using (var bw = new BinaryWriter(fs))
                        {
                            var data = Convert.FromBase64String(formRoom.Draw);
                            bw.Write(data);
                            bw.Close();
                        }
                        fs.Close();
                    }
                    var attachment = new Attachment(fPath);
                    message.Attachments.Add(attachment);
                    var auditAttachment = new EmailAttachmentAudit()
                    {
                        Attachment = fPath,
                        ContentID = attachment.ContentId
                    };
                    auditAttachments.Add(auditAttachment);
                    emailRooms += "<tr><td>" + formRoom.Location + @"</td><td><img src=""cid:" + attachment.ContentId + @""" /></td><td>" + formRoom.Notes + "</td></tr>";
                }
                else
                {
                    emailRooms += "<tr><td>" + formRoom.Location + "</td><td align=\"center\">None</td><td>" + formRoom.Notes + "</td></tr>";
                }

            }
            emailRooms += "</tbody></table>";
            var deleteRooms = new List<EventLocation>();
            foreach (var d in roomsDb)
            {
                if (!formRooms.Any(f => f.Location == d.Location))
                {
                    deleteRooms.Add(d);
                }
            }
            if (amendRooms.Count != 0 | deleteRooms.Count != 0)
            {
                foreach (var d in roomsDb)
                {
                    _context.EventLocations.Remove(d);
                    _context.SaveChanges();
                }
                foreach (var f in formRooms)
                {
                    _context.EventLocations.Add(f);
                    _context.SaveChanges();
                }
            }
            if (Request.Files.Count > 0)
            {
                var file = Request.Files[0];

                if (file != null && file.ContentLength > 0)
                {
                    var files = Directory.GetFiles(Server.MapPath("~/Images/FacilitiesDrawings/"), requestDb.Id.ToString() + "_File.*", SearchOption.TopDirectoryOnly);
                    if (files.Length > 0)
                    {
                        foreach (var deleteFile in files)
                        {
                            var fileInfo = new FileInfo(deleteFile);
                            fileInfo.Delete();
                        }
                    }
                    var fileName = requestDb.Id.ToString() + "_File" + Path.GetExtension(file.FileName);
                    var path = Path.Combine(Server.MapPath("~/Images/FacilitiesDrawings/"), fileName);
                    file.SaveAs(path);
                    var attachment = new Attachment(path);
                    message.Attachments.Add(attachment);
                    var auditAttachment = new EmailAttachmentAudit()
                    {
                        Attachment = path,
                        ContentID = attachment.ContentId
                    };
                    auditAttachments.Add(auditAttachment);
                    requestDb.HasAttachment = true;
                    _context.Set<FacilitiesRequest>().AddOrUpdate(requestDb);
                    _context.SaveChanges();
                }
                else
                {
                    var files = Directory.GetFiles(Server.MapPath("~/Images/FacilitiesDrawings/"), requestDb.Id.ToString() + "_File.*", SearchOption.TopDirectoryOnly);
                    if (files.Length > 0)
                    {
                        foreach (var deleteFile in files)
                        {
                            var fileInfo = new FileInfo(deleteFile);
                            var attachment = new Attachment(fileInfo.FullName);
                            message.Attachments.Add(attachment);
                            var auditAttachment = new EmailAttachmentAudit()
                            {
                                Attachment = fileInfo.FullName,
                                ContentID = attachment.ContentId
                            };
                            auditAttachments.Add(auditAttachment);
                        }
                    }
                }
            }
            else
            {
                var files = Directory.GetFiles(Server.MapPath("~/Images/FacilitiesDrawings/"), requestDb.Id.ToString() + "_File.*", SearchOption.TopDirectoryOnly);
                if (files.Length > 0)
                {
                    foreach (var deleteFile in files)
                    {
                        var fileInfo = new FileInfo(deleteFile);
                        var attachment = new Attachment(fileInfo.FullName);
                        message.Attachments.Add(attachment);
                        var auditAttachment = new EmailAttachmentAudit()
                        {
                            Attachment = fileInfo.FullName,
                            ContentID = attachment.ContentId
                        };
                        auditAttachments.Add(auditAttachment);
                    }
                }
            }

            message.ReplyToList.Add(reply);
            message.ReplyToList.Add(to);
            var baseUrl = string.Format("{0}://{1}{2}", Request.Url.Scheme, Request.Url.Authority, Url.Content("~")).Replace(":81", "");
            var body = "Dear Facilities,<br /><br />" +
                       user.FullName +
                       " has submitted a D3. Please find the details below and link to the portal where you can view the request.<br /><br />" +
                       "<table>" +
                       "<tbody>" +
                       "<tr>" +
                       "<th align=\"left\">Event Id</th>" +
                       "<td>" + requestDb.Id.ToString() + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Event</th>" +
                       "<td>" + requestDb.Event + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Timings</th>" +
                       "<td>" +
                       "<table><tbody>" +
                       "<tr><th align=\"left\">Start Date & Time</th><td>" + dateListEmail + "</td></tr>" +
                       "</tbody></table>" +
                       "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\">Organiser Set Up</th>" +
                       "<td>" +
                       "<table><tbody>" +
                       "<tr><th align=\"left\">Set Up Numbers Involved</th><td>" + requestDb.NoOfOrganisers + "</td></tr>" +
                       "<tr><th align=\"left\">Set Up Date & Time</th><td>" + string.Format("{0:dd/MM/yyyy HH:mm}", requestDb.OrganisingDateTime) + "</td></tr>" +
                       "<tr><th align=\"left\">Group has Access Code?</th><td>" + requestDb.GroupAccessCode.ToString().Replace("True", "Yes").Replace("False", "No") + "</td></tr>" +
                       "<tr><th align=\"left\">Assistance Required</th><td>" + requestDb.StaffRequired.ToString().Replace("True", "Yes").Replace("False", "No") + "</td></tr>" +
                       "<tr><th align=\"left\">Attendees</th><td>" + requestDb.Attendees + "</td></tr>" +
                       "<tr><th align=\"left\">Vehicle Parking</th><td>" + requestDb.VehicleParking.ToString().Replace("True", "Yes").Replace("False", "No") + "</td></tr>" +
                       "<tr><th align=\"left\">Vehicle Parking Details</th><td>" + requestDb.ParkingDetails + "</td></tr>" +
                       "</tbody></table>" +
                       "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\" valign=\"top\">Special Equipment</th>" +
                       "<td>" + requestDb.SpecialEquipment + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\" valign=\"top\">Comments</th>" +
                       "<td>" + requestDb.Comments + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\" valign=\"top\">Access Methods</th>" +
                       "<td>" + emailAccess + "</td>" +
                       "</tr>" +
                       "<tr>" +
                       "<th align=\"left\" valign=\"top\">Rooms</th>" +
                       "<td>" + emailRooms + "</td>" +
                       "</tr>" +
                       "</tbody>" +
                       "</table><br />" +
                       "<a href=\"" + baseUrl + "Facilities/Edit/" + requestDb.Id + "\">View Request in Portal</a><br /><br />" +
                       "Many thanks.<br /><br /><br />" +
                       "Please email jjb@kes.hants.sch.uk if you have any issues.";
            var cc = new MailAddress(user.Email, user.Initials);
            message.CC.Add(cc);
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
            foreach (var attach in auditAttachments)
            {
                var auditAttachment = new EmailAttachmentAudit()
                {
                    Attachment = attach.Attachment,
                    ContentID = attach.ContentID,
                    Email = dbEmailAudit
                };
                _context.EmailAttachmentAudits.Add(auditAttachment);
                _context.SaveChanges();
            }

            if (error.Message != "Exception of type 'System.Exception' was thrown.")
            {
                throw error;
            }

            return RedirectToAction("CreateNext", "Facilities", requestDb);
        }
    }
}