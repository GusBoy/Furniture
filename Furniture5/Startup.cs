using Microsoft.Owin;
using Owin;

[assembly: OwinStartupAttribute(typeof(OSS.Content.Startup))]
namespace OSS.Content
{
    public partial class Startup
    {
        public void Configuration(IAppBuilder app)
        {
            ConfigureAuth(app);
        }
    }
}
