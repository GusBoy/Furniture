using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Web;

namespace FilterAppWeb.Models
{
    public class BigcommerceResultJson
    {
        public int status { get; set; }
        /// <summary>
        /// title error
        /// </summary>
        public string title { get; set; }
        public string type { get; set; }

        /// <summary>
        /// list of error
        /// </summary>
        public Dictionary<string, string> errors { get; set; }

        public HttpStatusCode Status;

        public string Result = "";

        public int xRateLimitRequestsLeft { get; set; }
        public int xRateLimitTimeResetMs { get; set; }

        public int xRateLimitRequestsQuota { get; set; }

        public int xRateLimitTimeWindowMs { get; set; }
    }
}