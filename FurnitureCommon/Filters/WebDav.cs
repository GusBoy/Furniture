using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureCommon.Filters
{
    public class WebDavClient
    {
        public static void UploadFile(string path, string sourceFilePath, string login, string password)
        {  
            try
            {
                var webClient = new WebClient();
                webClient.Credentials = new NetworkCredential(login, password);
                webClient.UploadFile(path, "PUT", sourceFilePath);
                webClient.Dispose();

                  //Program.LogIt(Program.LogType.Info, "Uploaded -  " + cnt + " of " + all + " " + path, log);
            }
            catch (Exception ex)
            {
                 // Program.LogIt(Program.LogType.Error, "func UploadFileToWebDavAsyn " + sourceFilePath + "\r\n" + ex.ToString(), log);
            }
        }

        public static void CreateDirectory(string webDavUrl, string directoryName, string username, string password)
        {
            try
            {
                string targetUrl = $"{webDavUrl.TrimEnd('/')}/{directoryName}";
                //Create an HTTP request for the URL.
                HttpWebRequest httpMkColRequest = (HttpWebRequest)WebRequest.Create(targetUrl);
                // Set up new credentials.
                httpMkColRequest.Credentials = new NetworkCredential(username, password);
                // Pre-authenticate the request.
                httpMkColRequest.PreAuthenticate = true;
                // Define the HTTP method.
                httpMkColRequest.Method = @"MKCOL";

                // Retrieve the response.
                HttpWebResponse httpMkColResponse = (HttpWebResponse)httpMkColRequest.GetResponse();

                //Write the response status to the console.
                Console.WriteLine(@"MKCOL Response: {0}", httpMkColResponse.StatusDescription + ", Folder "  + directoryName + " created");
            }
            catch(Exception ex)
            {
                if (ex.Message.IndexOf("405") > 0)
                {
                    return;
                }
                else
                {
                    throw new Exception(ex.Message);
                }

            }

        }
    }
}
