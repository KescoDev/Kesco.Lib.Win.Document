using Microsoft.Exchange.WebServices.Data;

using System;
using System.Linq;

namespace Kesco.Lib.Win.Document.Items.VarListItem
{
        public class Letter
        {
                public Folder Folder
                {
                        get; private set;
                }

                public EmailMessage EmailMessage
                {
                        get; private set;
                }

                public Letter(EmailMessage emailMessage, Folder folder)
                {
                        Folder = folder;
                        EmailMessage = emailMessage;
                }

                public string OwaReadAccessUrl
                {
                        get
                        {
                                var owaReadFormQueryString = EmailMessage.WebClientReadFormQueryString;
                                var service = EmailMessage.Service;
                                Uri url = service.Url;
                                string owaReadAccessUrl = $"{url.Scheme}://{url.Host}/owa/{owaReadFormQueryString}";

                                return owaReadAccessUrl;
                        }
                }
 
                public override string ToString()
                {
                        var e = EmailMessage;
                        var nl = System.Environment.NewLine;
                        var ec = "Empty collection";

                        var bcc =
                                e.BccRecipients.Any() ?
                                e.BccRecipients.Select(x => $"{x.Address}, ").Aggregate(string.Concat) :
                                ec;

                        var cc =
                                e.CcRecipients.Any() ?
                                e.CcRecipients.Select(x => $"{x.Address}, ").Aggregate(string.Concat) :
                                ec;

                        var rt =
                                e.ReplyTo.Any() ?
                                e.ReplyTo.Select(x => $"{x.Address}, ").Aggregate(string.Concat) :
                                ec;

                        var tr =
                                e.ToRecipients.Any() ?
                                e.ToRecipients.Select(x => $"{x.Address}, ").Aggregate(string.Concat) :
                                ec;

                        var eps = 
                                e.ExtendedProperties.Any() ? 
                                e.ExtendedProperties.Select(x => $"{x.Value}, ").Aggregate(string.Concat) :
                                ec;

                        return
                                $"ConvId: {e.ConversationId}{nl}" +
                                $"Id: {e.Id}{nl}" +
                                $"Folder: {Folder}{nl}" +
                                $"BccRecipients: {bcc}{nl}" +
                                $"CcRecipients: {cc}{nl}" +
                                $"DateTimeCreated {e.DateTimeCreated}{nl}" +
                                $"DateTimeReceived: {e.DateTimeReceived}{nl}" +
                                $"DateTimeSent: {e.DateTimeSent}{nl}" +
                                $"DisplayCc: {e.DisplayCc}{nl}" +
                                $"DisplayTo: {e.DisplayTo}{nl}" +
                                $"ExtendedProps: {eps}{nl}" +
                                $"FromAddress: {e.From.Address}{nl}" +
                                $"From.Name: {e.From.Name}{nl}" +
                                $"From.MailBoxType: {e.From.MailboxType}{nl}" +
                                $"From.Id: {e.From.Id}{nl}" +
                                $"From.RoutingType: {e.From.RoutingType}{nl}" +
                                $"From: {e.From}{nl}" +
                                $"InReplyTo: {e.InReplyTo}{nl}" +
                                $"IsFromMe: {e.IsFromMe}{nl}" +
                                $"IsRead: {e.IsRead}{nl}" +
                                $"LastModifiedName: {e.LastModifiedName}{nl}" +
                                $"LastModifyTime: {e.LastModifiedTime}{nl}" +
                                $"ReceivadBy: {e.ReceivedBy}{nl}" +
                                $"References: {e.References}{nl}" +
                                $"ReplyTo: {rt}{nl}" +
                                $"Sender.Address: {e.Sender.Address}{nl}" +
                                $"Sender.Name: {e.Sender.Name}{nl}" +
                                $"Sender.MailboxType: {e.Sender.MailboxType}{nl}" +
                                $"Sender: {e.Sender.Id}{nl}" +
                                $"Sender.RoutingType: {e.Sender.RoutingType}{nl}" +
                                $"Sender: {e.Sender}{nl}" +
                                $"Size: {e.Size}{nl}" +
                                $"Subject: {e.Subject}{nl}" +
                                $"ToRecipients: {tr}";
                }
        }
}