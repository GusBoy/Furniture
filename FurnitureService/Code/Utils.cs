using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace FurnitureService.Code
{
    public static class Utils
    {
        public static bool SendEmail(string subject, string body, List<string> to, string from = "",
            string smtpserver = "", bool? enableSSL = false, int port = 25, string smtpUser = "", string smtpPwd = "",
            bool isBodyHtml = false, bool sendEmailNotification = false)
        {
            string log = "Email";
            try
            {
                var message = new MimeMessage();
                if (!string.IsNullOrEmpty(from))
                {
                    message.From.Add(new MailboxAddress(from, from));
                }

                foreach (var recipient in to)
                {
                    message.To.Add(new MailboxAddress(recipient,recipient));
                }

                message.Subject = subject;
                message.Body = new TextPart(isBodyHtml ? "html" : "plain")
                {
                    Text = body
                };

                using (var client = new SmtpClient())
                {
                    if (sendEmailNotification)
                    {
                    client.ServerCertificateValidationCallback = (s, c, h, e) => true;

                    if (!string.IsNullOrEmpty(smtpserver))
                    {
                        client.Connect(smtpserver, port, enableSSL.Value ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls);
                    }
                    else
                    {
                        client.Connect("localhost");
                    }

                    if (!string.IsNullOrEmpty(smtpUser))
                    {
                        client.Authenticate(smtpUser, smtpPwd);
                    }

                   
                        client.Send(message);
                        Program.LogIt(Program.LogType.Info, "sent:" + string.Join(",", to) + " " + subject + " body:" + body, log);
                    }
                    else
                    {
                        Program.LogIt(Program.LogType.Info, "fake sent:" + string.Join(",", to) + " " + subject + " body:" + body, log);
                    }

                    client.Disconnect(true);
                    return true;
                }
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, string.Join(",", to) + " " + subject + " body:" + body + "\r\n" + ex.ToString(), log);
                return false;
            }
        }

        public static async Task<bool> SendEmailAsync(string subject, string body, List<string> to, string from = "",
            string smtpserver = "", bool? enableSSL = false, int port = 25, string smtpUser = "", string smtpPwd = "",
            bool isBodyHtml = false, bool sendEmailNotification = false)
        {
            string log = "Email";
            try
            {
                var message = new MimeMessage();
                if (!string.IsNullOrEmpty(from))
                {
                    message.From.Add(new MailboxAddress(from, from));
                }

                foreach (var recipient in to)
                {
                    message.To.Add(new MailboxAddress(recipient,recipient));
                }

                message.Subject = subject;
                message.Body = new TextPart(isBodyHtml ? "html" : "plain")
                {
                    Text = body
                };

                using (var client = new SmtpClient())
                {
                    if (sendEmailNotification)
                    {
                    client.ServerCertificateValidationCallback = (s, c, h, e) => true;

                    if (!string.IsNullOrEmpty(smtpserver))
                    {
                        await client.ConnectAsync(smtpserver, port, enableSSL.Value ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls);
                    }
                    else
                    {
                        await client.ConnectAsync("localhost");
                    }

                    if (!string.IsNullOrEmpty(smtpUser))
                    {
                        await client.AuthenticateAsync(smtpUser, smtpPwd);
                    }

                   
                        await client.SendAsync(message);
                        Program.LogIt(Program.LogType.Info, "sent:" + string.Join(",", to) + " " + subject + " body:" + body, log);
                    }
                    else
                    {
                        Program.LogIt(Program.LogType.Info, "fake sent:" + string.Join(",", to) + " " + subject + " body:" + body, log);
                    }

                    await client.DisconnectAsync(true);
                    return true;
                }
            }
            catch (Exception ex)
            {
                Program.LogIt(Program.LogType.Error, string.Join(",", to) + " " + subject + " body:" + body + "\r\n" + ex.ToString(), log);
                return false;
            }
        }
        public static string FirstCharToUpper(string input)
        {
            if (String.IsNullOrEmpty(input))
                return "";
            return input[0].ToString().ToUpper() + input.Substring(1).ToLower();
        }
    }
}

 