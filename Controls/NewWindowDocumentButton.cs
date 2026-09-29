using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

using Kesco.Lib.Win.Document.Components;

namespace Kesco.Lib.Win.Document.Controls
{
	public partial class NewWindowDocumentButton : Button
	{
		private SynchronizedCollection<KeyValuePair<int, string>> docIDs =
		    new SynchronizedCollection<KeyValuePair<int, string>>();

		private SynchronizedCollection<KeyValuePair<string, string>> fileNames =
		    new SynchronizedCollection<KeyValuePair<string, string>>();

		private SynchronizedCollection<DocumentModel> documentModels =
		    new SynchronizedCollection<DocumentModel>();

		private ToolTip tooltip = new ToolTip();

		public NewWindowDocumentButton()
		{
			InitializeComponent();
			DoubleBuffered = true;
		}

		public NewWindowDocumentButton(IContainer container)
		{
			container.Add(this);
			InitializeComponent();
		}

		//[Obsolete]
		//public void Set(int docID)
		//{
		//	if (docID > 0)
		//	{
		//		var docRepresentation = new DocDisplay(DocumentEnvironment.GetDataRowFromDocId(docID))
		//			.MakeRepresentation(DocDisplay.RepresentationType.Стандартный);

		//		docIDs.Add(new KeyValuePair<int, string>(docID, docRepresentation));
		//		Verify();
		//	}
		//}

		//[Obsolete]
		//public void Set(int docID, DataRow row)
		//{
		//	if (docID > 0)
		//	{
		//		var docRepresentation = new DocDisplay(row)
		//			.MakeRepresentation(DocDisplay.RepresentationType.Стандартный);

		//		docIDs.Add(new KeyValuePair<int, string>(docID, docRepresentation));
		//		Verify();
		//	}
		//}

		public void Set(DocumentModel dm)
		{
			if (dm is not null)
			{
				documentModels.Add(dm);
				Verify();
			}
		}

		//[Obsolete]
		//public void Set(string fileName, string docString)
		//{
		//	if (!string.IsNullOrEmpty(fileName))
		//		fileNames.Add(new KeyValuePair<string, string>(fileName, docString));
		//	Verify();
		//}

		//[Obsolete]
		//public void LoopSet(int docID, string docString)
		//{
		//	if (docID > 0)
		//		docIDs.Add(new KeyValuePair<int, string>(docID, docString));
		//}

		//[Obsolete]
		//public void LoopSet(string fileName, string docString)
		//{
		//	fileNames.Add(new KeyValuePair<string, string>(fileName, docString));
		//}

		public void Set(int[] docID)
		{
			foreach (int t in docID.Where(t => t > 0))
			{
				var docRepresentation = new DocDisplay(DocumentEnvironment.GetDataRowFromDocId(t))
					.MakeRepresentation(DocDisplay.RepresentationType.Стандартный);

				docIDs.Add(new KeyValuePair<int, string>(t, docRepresentation));
			}

			Verify();
		}

		public void Set(DocumentModel[] dms)
		{
			foreach (var dm in dms.Where(x => x is not null))
			{
				documentModels.Add(dm);
			}

			Verify();
		}

		public void UnSet()
		{
			docIDs.Clear();
			documentModels.Clear();
			fileNames.Clear();
			tooltip.RemoveAll();
			Enabled = false;
		}

		public void Verify()
		{
			if (docIDs.Count > 0 || fileNames.Count > 0 || documentModels.Count > 0)
			{
				var sb = new StringBuilder();
				sb.Append(DocumentEnvironment.StringResources.GetString("NewWindowDefaultToolTip"));
				foreach (KeyValuePair<int, string> t in docIDs.Where(t => t.Key > 0))
				{
					sb.Append("\n");
					sb.Append(t.Value);
				}
				foreach (KeyValuePair<string, string> t in fileNames)
				{
					sb.Append("\n");
					sb.Append(t.Value);
				}
				foreach (var dm in documentModels)
				{
					sb.Append("\n");
					sb.Append(dm.DocumentName);
				}
				tooltip.SetToolTip(this, sb.ToString());
				Text = string.Empty;
				Visible = true;
				Enabled = true;
			}
			else
			{
				tooltip.RemoveAll();
				Visible = false;
				Enabled = false;
			}
		}

		private void NewWindowDocumentButton_Click(object sender, EventArgs e)
		{
			OpenDocs();
		}

		public void OpenDocs()
		{
			Enabled = false;

			var sendRights = DocumentEnvironment.DocData.GetSendRightsForDBDocuments(docIDs.Select(x => x.Key), out _, out _);

			foreach (KeyValuePair<int, string> t in docIDs)
			{
				//DocumentEnvironment.OnNewWindow(null, new DocumentSavedEventArgs(t.Key, sendRights[t.Key], -1));
				DocumentEnvironment.OnNewWindow(
					null, 
					new DocumentSavedEventArgs(
						new DocumentModel(new DocumentInitParameters(DocumentSource.DataBase, t.Value) { DocumentID = t.Key}), 
						sendRights[t.Key]));
			}

			bool fileNotExist = false;
			var sb = new StringBuilder();
			sb.Append(DocumentEnvironment.StringResources.GetString("NewWindowFileNotFound"));

			foreach (KeyValuePair<string, string> t in fileNames)
			{
				if (File.Exists(t.Key))
				{
					var sendRight = DocumentEnvironment.DocData.GetSendRightForUnsavedDocument();//заглушка. реально мы не знаем, какие права, так как не знаем, откуда файл
					DocumentEnvironment.OnNewWindow(null, new DocumentSavedEventArgs(t.Key, t.Value, sendRight));
				}
				else
				{
					fileNotExist = true;
					sb.Append("\n");
					sb.Append(t.Value);
				}
			}

			sendRights = DocumentEnvironment.DocData.GetSendRightsForDBDocuments(documentModels.Where(x => x is not null).Select(x => x.DocumentID), out _, out _);

			foreach (var dm in documentModels.Where(x => x is not null))
			{
				if (dm.IsFile)
				{
					if (File.Exists(dm.FileName))
					{
						var sendRight = DocumentEnvironment.DocData.GetSendRightForUnsavedDocument();//заглушка. реально мы не знаем, какие права, так как не знаем, откуда файл
						DocumentEnvironment.OnNewWindow(null, new DocumentSavedEventArgs(dm, sendRight));
					}
					else
					{
						fileNotExist = true;
						sb.Append("\n");
						sb.Append(dm.DocumentName);
					}
				}
				else if (dm.IsDBDocument && dm.DocumentID > 0)
				{
					DocumentEnvironment.OnNewWindow(null, new DocumentSavedEventArgs(dm, sendRights[dm.DocumentID]));
				}
			}

			if (fileNotExist)
			{
				MessageBox.Show(sb.ToString());
			}

			Enabled = true;
		}

		public void ProcessKey(Keys keyData)
		{
			if (keyData.Equals(Keys.Control | Keys.W))
			{
				OpenDocs();
			}
		}
	}
}