using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FurnitureService;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace FilterAppWeb
{
    public class Mailer
    {
        public static async Task<bool> SendEmailAsync(string subject, string body, List<string> to, string from = "",
           string smtpserver = "", bool? enableSSL = false, int port = 25, string smtpUser = "", string smtpPwd = "",
           bool isBodyHtml = false, bool sendEmailNotification = false)
        {
            try
            {
                var message = new MimeMessage();
                if (!string.IsNullOrEmpty(from))
                {
                    message.From.Add(new MailboxAddress(from, from));
                }

                foreach (var recipient in to)
                {
                    message.To.Add(new MailboxAddress(recipient, recipient));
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
                        System.IO.File.WriteAllText(SSettings.LogUrl, "sent:" + string.Join(",", to) + " " + subject + " body:" + body);
                    }
                    else
                    {
                        System.IO.File.WriteAllText(SSettings.LogUrl, "fake sent:" + string.Join(",", to) + " " + subject + " body:" + body);
                    }

                    await client.DisconnectAsync(true);
                    return true;
                }
            }
            catch (Exception ex)
            {
                System.IO.File.WriteAllText(SSettings.LogUrl, string.Join(",", to) + " " + subject + " body:" + body + "\r\n" + ex.ToString());
                return false;
            }
        }
    }
}