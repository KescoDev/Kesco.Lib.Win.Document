namespace Kesco.Lib.Win.Document.Items.VarListItem
{
        public class EmailOccasion
        {
                public string Sender
                {
                        get; set;
                }

                public string Receiver
                {
                        get; set;
                }

                public string Contact
                {
                        get; set;
                }

                public string SendTime
                {
                        get; set;
                }

                public string[] ToStringArray => new string[] { Sender, Receiver, Contact, SendTime };
        }
}