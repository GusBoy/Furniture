using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading; 

namespace FurnitureService
{
    class Program
    { 
        
        #region LogIt
        public enum LogType
        {
            Info,
            Error,
            Warning,
            Verbose
        }
        public static void LogIt(LogType logtype, Exception pEx,string suffix="")
        {
            if (Environment.UserInteractive)
            {
                Console.WriteLine(pEx.ToString());
            }

            LogIt(logtype, pEx.ToString(),suffix);
        }
        private static string currrentDateFolder = string.Empty;
        public static void LogIt(LogType logtype,string message,string suffix="")
        {
            try
            {
                if (Environment.UserInteractive)
                {
                    Console.WriteLine(DateTime.Now.ToString() +" "+message);
                }
                string shortDate = DateTime.Now.ToShortDateString().Replace("/", "-");
               
                if (currrentDateFolder != shortDate)
                {
                    if (!System.IO.Directory.Exists(@"logs\"+shortDate))
                    {
                        System.IO.Directory.CreateDirectory(@"logs\"+shortDate);
                    }
                    currrentDateFolder = shortDate;
                }

                string filePath = @"logs\"+ currrentDateFolder+"\\" + shortDate+"-"+(logtype.ToString())+"-"+suffix + ".log";

                using (System.IO.StreamWriter w = System.IO.File.AppendText(filePath))
                {
                    w.WriteLine("DATE: " + DateTime.Now.ToString() + "\r\nMessage : " + message + "\r\n----------------------------------------------------- ");
                    w.Flush();
                    w.Close();
                }
            }
            catch { };
        }
        public static void LogItRaw(LogType logtype, string message, string suffix = "")
        {
            try
            {
                if (Environment.UserInteractive)
                {
                    Console.Write(DateTime.Now.ToString()+" "+message);
                }

                 string shortDate = DateTime.Now.ToShortDateString().Replace("/", "-");
               
                if (currrentDateFolder != shortDate)
                {
                    if (!System.IO.Directory.Exists(@"logs\"+shortDate))
                    {
                        System.IO.Directory.CreateDirectory(@"logs\"+shortDate);
                    }
                    currrentDateFolder = shortDate;
                }

                 string filePath = @"logs\"+ currrentDateFolder+"\\" + shortDate+"-"+(logtype.ToString())+"-"+suffix + ".log";

                using (System.IO.StreamWriter w = System.IO.File.AppendText(filePath))
                {
                    w.Write(message);
                    w.Flush();
                    w.Close();
                }
            }
            catch { };
        }
        #endregion

        private static Thread WorkThread=null;

        public static void Start()
        {
            try
            {
                if (!System.IO.Directory.Exists("logs"))
                {
                    System.IO.Directory.CreateDirectory("logs");
                }
                ThreadStart myThreadDelegate = new ThreadStart(RunIt.Start);
                WorkThread = new Thread(myThreadDelegate);
                WorkThread.Start();

            }
            catch (Exception ex)
            {
                LogIt(LogType.Error, ex); 
            }
        }

        public static void Stop()
        {
            try
            {
                if (WorkThread != null)
                {
                    //if (WorkThread.ThreadState == System.Threading.ThreadState.Running)
                    //{
                    WorkThread.Join();
                    //}
                }
            }
            catch (Exception ex)
            {
                LogIt(LogType.Error, ex);
            }
        }




        static void Main(string[] args)
        {

            if (!Environment.UserInteractive)
            {

                FurnitureServiceBase[] servicesToRun = new FurnitureServiceBase[]
                {
                    new FurnitureServiceBase()
                };

                FurnitureServiceBase.Run(servicesToRun);

            }
            else
            {

                Start();
                Thread.Sleep(Timeout.Infinite);
            }
        }
    }
}
