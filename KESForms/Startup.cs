using Microsoft.Owin;
using Owin;

[assembly: OwinStartupAttribute(typeof(KESForms.Startup))]
namespace KESForms
{
    public partial class Startup
    {
        public void Configuration(IAppBuilder app)
        {
            ConfigureAuth(app);
        }
    }
}
