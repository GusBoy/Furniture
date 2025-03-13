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
        private TimeSpan mEveryTime;
        private System.Timers.Timer timer;
        private DateTime busySince = DateTime.MinValue;
        private bool useLongPeriod = false; 
        public TimeSpan EveryTime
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

        public FSTask(TimeSpan everyTime,bool useLongPeriod=false)
        {
            EveryTime = everyTime;
            this.useLongPeriod = useLongPeriod;
        }

         public FSTask(bool useLongPeriod=false)
        {
            EveryTime = TimeSpan.MaxValue;
            this.useLongPeriod = useLongPeriod;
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

        public DateTime BusySince
        {
            get
            {
                return busySince ;
            }
        }
        public void Execute(object source, ElapsedEventArgs e)
        {
            StopTimer();
             busySince = DateTime.UtcNow;
            action.Invoke();
            busySince = DateTime.MinValue;
        }

        public void ExecuteBegin(object source, ElapsedEventArgs e)
        {  
           busySince = DateTime.UtcNow;
            StopTimer();
            action.BeginInvoke(new AsyncCallback(CallBackBegin), e);
        }
            
        // This method will be called at the end of the asynchronous call.
        void CallBackBegin(IAsyncResult Result)
        {
           busySince = DateTime.MinValue;
           StartTimer();
        }
        public void StartTimer()
        {
            if (EveryTime != TimeSpan.MaxValue)
            {
                double tickTime = double.MaxValue;

                if (useLongPeriod)
                {
                    DateTime nowTime = DateTime.Now;// 24 , 6 , 6 , 10, 10
                    DateTime oneAmTime = DateTime.Now.AddMinutes(EveryTime.Minutes);
                    tickTime = (oneAmTime - nowTime).TotalMilliseconds;
                }
                else
                {
                    DateTime nowTime = DateTime.Now;
                    DateTime oneAmTime = new DateTime(nowTime.Year, nowTime.Month, nowTime.Day, EveryTime.Hours, EveryTime.Minutes, 0, 0);
                    if (nowTime > oneAmTime)
                        oneAmTime = oneAmTime.AddDays(1);

                    tickTime = (oneAmTime - nowTime).TotalMilliseconds;
                }

                if (timer == null)
                {
                    timer = new Timer(tickTime);
                    timer.Elapsed += new ElapsedEventHandler(Execute);
                    timer.Start();
                }else
                {
                    timer.Stop();
                    timer.Interval = tickTime;
                    timer.Start();
                }
            }
        }

        public void StopTimer()
        {
            if (timer != null)
            {
                timer?.Stop();
                timer.Elapsed -= new ElapsedEventHandler(Execute);
                timer = null;
            }
        }

        //public static FSTask Create(TimeSpan everyTime)
        //{
        //    FSTask task = new FSTask();
        //    task.EveryTime = everyTime;

           
        //    return task;
        //}

     

    }
}
