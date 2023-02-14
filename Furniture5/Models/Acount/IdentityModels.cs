using System.Configuration;
using System.Data.Entity;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.EntityFramework;
using Microsoft.IdentityModel.Protocols;

namespace Furniture5.Models
{
    // You can add profile data for the user by adding more properties to your ApplicationUser class, please visit https://go.microsoft.com/fwlink/?LinkID=317594 to learn more.
    public class ApplicationUser : IdentityUser
    {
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
        public ApplicationDbContext()
            : base("AshleySql", throwIfV1Schema: false)
        {
        }
        public ApplicationDbContext(string dbname) : base(dbname, throwIfV1Schema: false)
        {
           // var connectionString = ConfigurationManager.ConnectionStrings["AshleySql"].ConnectionString;
            var connectionstr = "data source=GUS-PC\\SQLEXPRESS01;initial catalog=AshleyOriginal;persist security info=True; Integrated Security=SSPI;";

            //var connection = new System.Data.SqlClient.SqlConnectionStringBuilder(connectionstr);
            var connection = new System.Data.SqlClient.SqlConnectionStringBuilder(connectionstr);
            connection.InitialCatalog = dbname;

            this.Database.Connection.ConnectionString = connectionstr;   //base("DefaultConnection", throwIfV1Schema: false)
        }

        public static ApplicationDbContext Create()
        {
            return new ApplicationDbContext("AshleyOriginal");
        }
    }
}