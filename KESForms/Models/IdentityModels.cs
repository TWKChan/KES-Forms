using System.Data.Entity;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.EntityFramework;
using KESForms.Models.Catering;
using KESForms.Models.Facilities;
using KESForms.Models.Stationery;
using KESForms.Functions;

namespace KESForms.Models
{
    // You can add profile data for the user by adding more properties to your ApplicationUser class, please visit https://go.microsoft.com/fwlink/?LinkID=317594 to learn more.
    public class ApplicationUser : IdentityUser
    {
        [EmailValidation]
        public override string Email { get; set; }
        public async Task<ClaimsIdentity> GenerateUserIdentityAsync(UserManager<ApplicationUser> manager)
        {
            // Note the authenticationType must match the one defined in CookieAuthenticationOptions.AuthenticationType
            var userIdentity = await manager.CreateIdentityAsync(this, DefaultAuthenticationTypes.ApplicationCookie);
            // Add custom user claims here
            return userIdentity;
        }
    }

    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public DbSet<ServiceUser> ServiceUsers { get; set; }
        public DbSet<Nominal> Nominals { get; set; }
        public DbSet<Department> Departments { get; set; }
        public DbSet<Budget> Budgets { get; set; }
        public DbSet<ItemType> ItemTypes { get; set; }
        public DbSet<Item> Items { get; set; }
        public DbSet<Approval> Approvals { get; set; }
        public DbSet<CateringRequest> CateringRequests { get; set; }
        public DbSet<ServiceUserRole> ServiceUserRoles { get; set; }
        public DbSet<ServiceUsersRolesLink> ServiceUsersRolesLinks { get; set; }
        public DbSet<RequestItem> RequestItems { get; set; }
        public DbSet<AuditRequest> AuditRequests { get; set; }
        public DbSet<AccessMethodType> AccessMethodTypes { get; set; }
        public DbSet<AccessMethod> AccessMethods { get; set; }
        public DbSet<EventAccessMethod> EventAccessMethods { get; set; }
        public DbSet<FacilitiesRequest> FacilitiesRequests { get; set; }
        public DbSet<EventLocation> EventLocations { get; set; }
        public DbSet<RequestDate> RequestDates { get; set; }
        public DbSet<EmailAudit> EmailAudits { get; set; }
        public DbSet<EmailCCAudit> EmailCCAudits { get; set; }
        public DbSet<EmailAttachmentAudit> EmailAttachmentAudits { get; set; }
        public DbSet<Supplier> Suppliers { get; set; }
        public DbSet<StationeryType> StationeryTypes { get; set; }
        public DbSet<StationeryItem> StationeryItems { get; set; }
        public DbSet<StationeryRequest> StationeryRequests { get; set; }
        public DbSet<StationeryRequestItem> StationeryRequestItems { get; set; }
        public DbSet<StationeryNewItem> StationeryNewItems { get; set; }
        public DbSet<FacilitiesRequestDate> FacilitiesRequestDates { get; set; }
        public DbSet<RequestNewItem> RequestNewItems { get; set; }
        public DbSet<StationeryAudit> StationeryAudits { get; set; }
        public DbSet<BudgetRestiction> BudgetRestictions { get; set; }
        public DbSet<ServiceUserGroup> ServiceUserGroups { get; set; }
        public DbSet<ServiceUsersGroupsLink> ServiceUsersGroupsLinks { get; set; }

        public ApplicationDbContext()
            : base("DefaultConnection", throwIfV1Schema: false)
        {
        }

        public static ApplicationDbContext Create()
        {
            return new ApplicationDbContext();
        }
    }
}