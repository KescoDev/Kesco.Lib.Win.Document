namespace Kesco.Lib.Win.Document.Items.VarListItem
{
        public class DownloadOccasion
        {
                public string Saver
                {
                        get; set;
                }
                public string DownLoadPath
                {
                        get; set;
                }
                public string DownloadReason
                {
                        get; set;
                }
                public string DownloadTime
                {
                        get; set;
                }

                public string[] ToStringArray => new string[] { Saver, DownLoadPath, DownloadReason, DownloadTime };
        }
}