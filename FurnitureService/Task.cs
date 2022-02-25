using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml;
using System.Timers;


namespace FurnitureService
{
    public class FSTask
    {
    
        /// <summary>
        /// in milliseconds
        /// </summary>
        private double mEveryTime;
        private System.Timers.Timer timer;
        
         
        public double EveryTime
        {
            get
            {
                return mEveryTime;
            }
            set
            {
                mEveryTime = value;
            }
        }

        private FSTask()
        {


        }

         ~FSTask()
        {
            StopTimer();
        }
        public Action action { get; set; }

        public void Sleep(int seconds)
        {
          System.Threading.Thread.Sleep(1000 * seconds);
        }

        public void Execute(object source, ElapsedEventArgs e)
        {
            action.Invoke();
        }
        public void StartTimer()
        {
            if (EveryTime != TimeSpan.MaxValue.TotalMilliseconds)
            {
                timer = new Timer(EveryTime);
                timer.Elapsed += new ElapsedEventHandler(Execute);
                timer.Start();
            }
        }

        public void StopTimer()
        {
            if (timer != null)
            {
                timer?.Stop();
                timer.Elapsed -= new ElapsedEventHandler(Execute);
            }
        }

        public static FSTask Create(TimeSpan everyTime)
        {
            FSTask task = new FSTask();
            task.EveryTime = everyTime.TotalMilliseconds;

           
            return task;
        }

     

    }
}
