using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureCommon.Filters
{
    public class WebClientWithTimeout : WebClient
    {
        //10 secs default
        public int Timeout { get; set; } = 10000;

        //for sync requests
        protected override WebRequest GetWebRequest(Uri uri)
        {
            var w = base.GetWebRequest(uri);
            w.Timeout = Timeout; //10 seconds timeout
            return w;
        }
    }

    public class WebDavClient
    {

        public static bool TextConnection(string targetUrl, string username, string password)
        {
            try
            {
                // Create an HTTP request
                HttpWebRequest httpRequest = (HttpWebRequest)WebRequest.Create(targetUrl);

                // Set credentials
                httpRequest.Credentials = new NetworkCredential(username, password);

                // Enable pre-authentication
                httpRequest.PreAuthenticate = true;

                // Set the method to GET
                httpRequest.Method = "PUT";

                // Set the timeout (in milliseconds)
                httpRequest.Timeout = 10000; // 10 seconds

                // Get the response
                using (HttpWebResponse httpResponse = (HttpWebResponse)httpRequest.GetResponse())
                {
                    // Check if the request was successful
                    if (httpResponse.StatusCode == HttpStatusCode.OK)
                    {
                        Console.WriteLine("Connection successfully established.");
                        return true;
                    }
                    else
                    {
                        Console.WriteLine($"Server responded with: {httpResponse.StatusCode}");
                        return false;
                    }
                }
            }
            catch (WebException ex)
            {
                // Handle errors
                Console.WriteLine("An error occurred: " + ex.Message);

                if (ex.Response != null)
                {
                    using (var responseStream = ex.Response.GetResponseStream())
                    using (var reader = new StreamReader(responseStream))
                    {
                        string errorResponse = reader.ReadToEnd();
                        Console.WriteLine("Server response: " + errorResponse);

                        // Check for 401 Unauthorized status
                        if (ex.Response is HttpWebResponse response && response.StatusCode == HttpStatusCode.Unauthorized)
                        {
                            Console.WriteLine("Invalid credentials.");
                        }
                    }
                }

                return false;
            }
            catch(Exception ex)
            {
                Console.WriteLine(ex.Message);
                return false;
            }
        }

        public static void UploadFile(string path, string sourceFilePath, string login, string password)
        {
            try
            {
                using (var webClient = new WebClientWithTimeout())
                {
                    webClient.Credentials = new NetworkCredential(login, password);
                    webClient.UploadFile(path, "PUT", sourceFilePath);
                    webClient.Dispose();
                }
                //  Program.LogIt(Program.LogType.Info, "Uploaded -  " + cnt + " of " + all + " " + path, log);
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
                // Program.LogIt(Program.LogType.Error, "func UploadFileToWebDavAsyn " + sourceFilePath + "\r\n" + ex.ToString(), log);
            }
        }

        public static bool CreateDirectory(string webDavUrl, string directoryName, string username, string password)
        {
            string targetUrl = $"{webDavUrl.TrimEnd('/')}/{directoryName}";
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(targetUrl);
            request.Method = "MKCOL"; // MKCOL is the WebDAV method to create a folder

            HttpWebResponse response = null;

            try
            {

                //Create an HTTP request for the URL.

                // Set up new credentials.
                request.Credentials = new NetworkCredential(username, password);
                // Pre-authenticate the request.
                request.PreAuthenticate = true;                // Define the HTTP method.
             
                request.Timeout = 1000;

                // Retrieve the response.
                response = (HttpWebResponse)request.GetResponse();

                //Write the response status to the console.
               // Console.WriteLine(@"MKCOL Response: {0}", response.StatusDescription + ", Folder "  + directoryName + " created");
            }
            catch(Exception ex)
            {               
                if (ex.Message.IndexOf("405") > 0)
                {
                    return true;
                }                           
                else
                {
                    throw new Exception(ex.Message);                   
                }

            }
            finally
            {
                // Ensure that the response object is closed and the connection is released.
                if (response != null)
                {
                    response.Close();
                }
            }

            return true;

        }
    }
}
