#pragma warning disable CS8603 // Possible null reference return.
#pragma warning disable CS8618 
#pragma warning disable CS8601 
#pragma warning disable CA1507 

namespace MotorStateAPI.Data
{
    using System = global::System;

      public partial class MotorStateApiException : System.Exception
    {
        public int StatusCode { get; private set; }

        public string Response { get; private set; }

        public System.Collections.Generic.IReadOnlyDictionary<string, System.Collections.Generic.IEnumerable<string>> Headers { get; private set; }

        public MotorStateApiException(string message, int statusCode, string response, System.Collections.Generic.IReadOnlyDictionary<string, System.Collections.Generic.IEnumerable<string>> headers, System.Exception innerException)
            : base(message + "\n\nStatus: " + statusCode + "\nResponse: \n" + ((response == null) ? "(null)" : response.Substring(0, response.Length >= 512 ? 512 : response.Length)), innerException)
        {
            StatusCode = statusCode;
            Response = response;
            Headers = headers;
        }

        public override string ToString()
        {
            return string.Format("HTTP Response: \n\n{0}\n\n{1}", Response, base.ToString());
        }
    }

         public partial class MotorStateApiException<TResult> : MotorStateApiException
    {
        public TResult Result { get; private set; }

        public MotorStateApiException(string message, int statusCode, string response, System.Collections.Generic.IReadOnlyDictionary<string, System.Collections.Generic.IEnumerable<string>> headers, TResult result, System.Exception innerException)
            : base(message, statusCode, response, headers, innerException)
        {
            Result = result;
        }
    }



}

 
#pragma warning restore CS8603 // Possible null reference return.
#pragma warning restore CS8618
#pragma warning restore CS8601