using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureService.Code
{
    public static class HTMLHelper
    {
        public static async Task<bool> CheckIfUsesJQueryByUrlAsync(string url)
        {
            string htmlContent = await GetHtmlContent(url);

            // Check for jQuery in the HTML content
            return CheckIfUsesJQuery(htmlContent);
        }


        public static async Task<string> GetHtmlContent(string url)
        {
            using (var client = new HttpClient())
            {
                try
                {
                    HttpResponseMessage response = await client.GetAsync(url);
                    response.EnsureSuccessStatusCode();
                    return await response.Content.ReadAsStringAsync();
                }
                catch (HttpRequestException e)
                {
                    Console.WriteLine($"Request error: {e.Message}");
                    return null;
                }
            }
        }

        // Function to check if the HTML content contains references to jQuery
        public static bool CheckIfUsesJQuery(string htmlContent)
        {
            if (string.IsNullOrEmpty(htmlContent)) return false;

            // Convert the HTML to lowercase for case-insensitive search
            string lowerHtml = htmlContent.ToLower();

            // Look for the word 'jquery' within script tags
            int scriptTagStart = 0;
            while ((scriptTagStart = lowerHtml.IndexOf("<script", scriptTagStart)) != -1)
            {
                // Find the end of the current script tag
                int scriptTagEnd = lowerHtml.IndexOf("</script>", scriptTagStart);
                if (scriptTagEnd == -1)
                {
                    break; // No closing script tag, exit loop
                }

                // Extract the script tag content
                string scriptTagContent = lowerHtml.Substring(scriptTagStart, scriptTagEnd - scriptTagStart);

                // Check if the script tag contains a reference to jQuery
                if (scriptTagContent.Contains("jquery"))
                {
                    return true; // jQuery is found
                }

                // Move to the next script tag
                scriptTagStart = scriptTagEnd;
            }

            return false; // jQuery not found
        }
    }
}
