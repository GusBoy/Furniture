using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Mail;
using System.Text;
using System.Threading.Tasks;

namespace FurnitureService.Code
{
    public static class Utils
    {
        
        public static async Task<bool> SendEmail(string subject, string body, List<string> to,string from="",
            string smtpserver="",bool? enableSSL=false,int port=25,string smtpUser="",string smtpPwd="",bool isBodyHtml=false,bool sendEmailNotification =false)
        {
            string log = "Email";
              try
            {
                 
                MailMessage newMail = new MailMessage();

                if( !string.IsNullOrEmpty(from))
                {
                    newMail.From = new MailAddress(from,from);
                }

                
                foreach (var t in to)
                {
                    newMail.To.Add(t);
                }
                newMail.Subject = subject; // use HTML for the email body
                newMail.IsBodyHtml = isBodyHtml;
                newMail.Body = body;
                using (var client = new SmtpClient())
                {
                    client.EnableSsl = enableSSL.Value;
                    client.Port = port;
                    if (!string.IsNullOrEmpty(smtpUser))
                    {
                        client.Credentials = new System.Net.NetworkCredential(smtpUser, smtpPwd);
                    }

                    if (sendEmailNotification)
                    {
                        await client.SendMailAsync(newMail);
                        Program.LogIt(Program.LogType.Info,"sent:"+string.Join(",",to)+" "+subject+" body:"+body,log);
                    }else
                    {
                        Program.LogIt(Program.LogType.Info,"fake sent:"+string.Join(",",to)+" "+subject+" body:"+body,log);
                    }
                     
                    return true;
                }
                
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error,string.Join(",",to)+" "+subject+" body:"+body+"\r\n"+ex.ToString(),log);
                return false;
            }
        }
        }
    }
 
