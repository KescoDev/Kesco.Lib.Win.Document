namespace Kesco.Lib.Win.Document.Items.VarListItem
{
        public class PrintOccasion
        {
                public string PrintedBy
                {
                        get; set;
                }
                public string Printer
                {
                        get; set;
                }
                public string DownloadReason
                {
                        get; set;
                }
                public string PrintedTime
                {
                        get; set;
                }

                public string[] ToStringArray => new string[] { PrintedBy, Printer, DownloadReason, PrintedTime };
        }
}
