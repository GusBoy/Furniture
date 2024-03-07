using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.ServiceProcess;
using System.Text;
using System.Threading;

namespace FurnitureService
{
    partial class FurnitureServiceBase : ServiceBase
    {
        public FurnitureServiceBase()
        {
            InitializeComponent();
        }


        
        protected override void OnStart(string[] args)
        {
            // Define working directory (For a service, this is set to System)
            Process pc = Process.GetCurrentProcess();
            System.IO.Directory.SetCurrentDirectory(pc.MainModule.FileName.Substring(0,pc.MainModule.FileName.LastIndexOf(@"\")));
            
            Program.Start();
           
        }

        protected override void OnStop()
        {
            Program.LogIt(Program.LogType.Info, "The service stopped");
            Program.Stop();
        }
    }
}
