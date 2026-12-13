using MailKit.Net.Smtp;
using Microsoft.AspNetCore.Identity.UI.Services;
using MimeKit;
using SendGrid;
using SendGrid.Helpers.Mail;
using System.ComponentModel.DataAnnotations;

namespace Blazor_Ecommerce_WebAPI.Helper
{
    public class EmailSender : IEmailSender
    {
        public string? SendGridSecret { get; set; }
        private readonly string? _userName;
        private readonly string? _password;
        public EmailSender(IConfiguration _config)
        {
            SendGridSecret = _config.GetValue<string>("SendGrid:SecretKey");
            _userName = _config.GetValue<string>("Email:UserName");
            _password = _config.GetValue<string>("Email:Password");
        }
        public async Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            if (string.IsNullOrEmpty(_userName) || string.IsNullOrEmpty(_password))
            {
                throw new InvalidOperationException("Email:UserName and Email:Password are not set");
            }
            try
            {
                //var client = new SendGridClient(SendGridSecret);
                ////TODO-add email address from adi 
                //var from = new EmailAddress(_userName);
                //var to = new EmailAddress(email);
                //var msg = MailHelper.CreateSingleEmail(from, to, subject, "", htmlMessage);
                //await client.SendEmailAsync(msg);
                var emailToSend = new MimeMessage();
                emailToSend.From.Add(MailboxAddress.Parse(_userName));
                emailToSend.To.Add(MailboxAddress.Parse(email));
                emailToSend.Subject = subject;
                emailToSend.Body = new TextPart(MimeKit.Text.TextFormat.Html) { Text = htmlMessage };
                //send email
                using var emailClient = new SmtpClient();
                emailClient.Connect("smtp.gmail.com", 587, MailKit.Security.SecureSocketOptions.StartTls);
                emailClient.Authenticate(_userName, _password);
                emailClient.Send(emailToSend);
                emailClient.Disconnect(true);
            }
            catch (Exception)
            {
                throw;
            }



        }
    }
}
