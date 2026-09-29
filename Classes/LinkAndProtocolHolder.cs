namespace Kesco.Lib.Win.Document.Classes
{
	public static class LinkAndProtocolHolder
	{
		private static readonly ProtocolType protocolType = ProtocolType.HTTP;
		private static readonly LinkContentType linkContentType = LinkContentType.InternetLink;

		public static string MakeUrl(int docId, int? imageId = null, int? page = null)
		{
			string url = string.Empty;

			switch (protocolType)
			{
				case ProtocolType.docviewURLprotocol:
					url = DocumentEnvironment.MakeDocviewProtocolUrl(docId, imageId, page);
					break;
				case ProtocolType.kescorunURLprotocol:
					url = DocumentEnvironment.MakeKescoRunProtocolUrl(docId, imageId);
					break;
				case ProtocolType.HTTP:
					url = DocumentEnvironment.MakeHTTPProtocolUrl(docId, imageId);
					break;
				default:
					break;
			}

			return url;
		}

		public static string MakeLinkContent(string documentShortName, string url)
		{
			string linkContent = string.Empty;
			switch (linkContentType)
			{
				case LinkContentType.InternetLink:
					linkContent = DocumentEnvironment.MakeDocumentLinkContentAsInternetLink(url);
					break;
				case LinkContentType.HTMLtext:
					linkContent = DocumentEnvironment.MakeDocumentLinkContentAsHTMLtext(documentShortName, url);
					break;
				default:
					break;
			}

			return linkContent;
		}

		public static string MakeExtension()
		{
			string extension = string.Empty;
			switch (linkContentType)
			{
				case LinkContentType.InternetLink:
					extension = ".url";
					break;
				case LinkContentType.HTMLtext:
					extension = ".html";
					break;
				default:
					break;
			}

			return extension;
		}
	}

	public enum LinkContentType
	{
		InternetLink,
		HTMLtext,
	}

	public enum ProtocolType
	{
		docviewURLprotocol,
		kescorunURLprotocol,
		HTTP,
	}
}
