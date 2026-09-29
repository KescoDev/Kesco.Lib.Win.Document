using Kesco.Lib.Win.Document.Components;
using Kesco.Lib.Win.Document.DragDropper;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Kesco.Lib.Win.Document.Dialogs
{
	/// <summary>
	/// диалог оповещения об отвергнутых при добавлении документах
	/// </summary>
	public class RejectedDocumentsNotifyDialog : FreeDialog
	{
		#region fields
		private readonly ComponentResourceManager resources = new ComponentResourceManager(typeof(RejectedDocumentsNotifyDialog));

		private readonly Point startLocation;
		private readonly Color emptyBackColor;
		private readonly int basicMarginSize;
		private readonly Pen borderPen;

		private readonly TableLayoutPanel mainPanel = new TableLayoutPanel();
		private readonly ListView listViewDocuments = new ListView();
		private readonly Panel buttonsPanel = new Panel();
		private readonly Button buttonCopyToClipboard = new Button();
		private readonly Button buttonCancel = new Button();

		private readonly IEnumerable<DocumentModelToSend> documents;
		#endregion

		#region Public properties
		/// <summary>
		/// перечисление отвергнутых при добавлении документов
		/// </summary>
		public int[] RejectedDocumentIDs => [..documents.Select(x => x.DocumentID)];
		#endregion

		/// <summary>
		/// Событие открытия выбранного документа
		/// </summary>
		public event SelectDocumentEventHandler OpenRejectedDocument;

		public RejectedDocumentsNotifyDialog(IEnumerable<DocumentModelToSend> documents, Color emptyBackColor, Pen borderPen, int basicMarginSize, Point startLocation)
		{
			this.startLocation = startLocation;
			this.emptyBackColor = emptyBackColor;
			this.basicMarginSize = basicMarginSize;
			this.borderPen = borderPen;
			this.documents = [.. documents.OrderBy(y => y.DocumentName).OrderBy(x => (int)x.Trouble)];

			InitializeComponents();
			FillDocPanel();
			Show();
		}

		#region Private methods
		private void InitializeComponents()
		{
			this.listViewDocuments.BorderStyle = BorderStyle.None;
			this.listViewDocuments.BackColor = emptyBackColor;
			this.listViewDocuments.Margin = new Padding(basicMarginSize, basicMarginSize, basicMarginSize, 0);
			this.listViewDocuments.AllowColumnReorder = false;
			this.listViewDocuments.ShowItemToolTips = true;
			this.listViewDocuments.Scrollable = true;
			this.listViewDocuments.View = View.List;
			this.listViewDocuments.MultiSelect = false;
			this.listViewDocuments.AutoSize = true;
			this.listViewDocuments.Dock = DockStyle.Fill;
			this.listViewDocuments.DoubleClick += OpenDocument;
			this.listViewDocuments.MouseDown += PrestartDragDrop;
			this.listViewDocuments.MouseUp += DragDropper.DragDropper.CancelDragDrop;

			this.buttonCopyToClipboard.Name = "buttonCopyToClipboard";
			this.buttonCopyToClipboard.FlatStyle = FlatStyle.Popup;
			this.buttonCopyToClipboard.Text = resources.GetString("Copy to clipboard");
			this.buttonCopyToClipboard.Margin = new Padding(0);
			this.buttonCopyToClipboard.Anchor = AnchorStyles.Right | AnchorStyles.Top;
			this.buttonCopyToClipboard.AutoSize = true;
			this.buttonCopyToClipboard.Click += CopyToClipBoard;
			this.buttonCopyToClipboard.Enabled = true;

			this.buttonCancel.Name = "buttonCancel";
			this.buttonCancel.FlatStyle = FlatStyle.Popup;
			this.buttonCancel.Text = resources.GetString("Cancel");
			this.buttonCancel.Margin = new Padding(0);
			this.buttonCancel.Anchor = AnchorStyles.Right | AnchorStyles.Top;
			this.buttonCancel.AutoSize = true;
			this.buttonCancel.Click += (o, e) => End(DialogResult.Cancel);

			this.buttonsPanel.Margin = new Padding(0, 0, 0, basicMarginSize);
			this.buttonsPanel.Controls.Add(buttonCancel);
			this.buttonCancel.Location = new Point(buttonsPanel.Width - buttonCancel.Width - basicMarginSize, basicMarginSize);
			this.buttonsPanel.Controls.Add(buttonCopyToClipboard);
			this.buttonCopyToClipboard.Location = new Point(buttonCancel.Left - buttonCopyToClipboard.Width - basicMarginSize, basicMarginSize);
			this.buttonsPanel.Height = buttonCopyToClipboard.Height + basicMarginSize;
			this.buttonsPanel.Dock = DockStyle.Fill;

			this.mainPanel.Margin = new Padding(0);
			this.mainPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
			this.mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
			this.mainPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
			this.mainPanel.Controls.Add(listViewDocuments, 0, 0);
			this.listViewDocuments.PartialBordering(borderPen);
			this.mainPanel.Controls.Add(buttonsPanel, 0, 1);
			this.mainPanel.AutoSize = true;
			this.mainPanel.Dock = DockStyle.Fill;

			this.AutoSize = true;
			this.Controls.Add(mainPanel);
			this.StartPosition = FormStartPosition.Manual;
			this.Location = startLocation;
			this.Name = "rejectedDocumentsNotifyDialog";
			this.Text = resources.GetString("Rejected documents");
			var textsize = TextRenderer.MeasureText(this.Text, this.Font);
			this.Width = textsize.Width + 200;
			this.ShowIcon = false;
			this.AcceptButton = buttonCopyToClipboard;
			this.CancelButton = buttonCancel;
		}

		private void FillDocPanel()
		{
			var i = 0;

			foreach (var doc in documents)
			{
				var docItem = new ListViewItem()
				{
					Text = GetDocString(doc),
					ToolTipText = Text,
					BackColor = emptyBackColor,
					Tag = doc,
				};

				listViewDocuments.Items.Add(docItem);
				i++;
			}
		}

		private string GetDocString(DocumentModelToSend doc) => 
			$"{doc.TroubleName(resources)} - {(doc.DocumentID > 0 ? $"[{doc.DocumentID}] " : "")}{doc.DocumentName}";

		private void CopyToClipBoard(object _, EventArgs __)
		{
			var strings = documents.Select(x => GetDocString(x));
			var res = strings.Aggregate((acc, x) => $"{acc}{System.Environment.NewLine}{x}");
			Clipboard.SetText(res);
		}

		private void OpenDocument(object _, EventArgs __)
		{
			if (
				!(listViewDocuments is null) &&
				listViewDocuments.SelectedItems.Count == 1 &&
				listViewDocuments.SelectedItems[0].Tag is DocumentModelToSend pd &&
				pd.DocumentID is int docId && docId > 0)
			{
				OpenRejectedDocument?.Invoke(this, new SelectDocumentEventArgs(docId, pd.SendRight));
			}
		}

		private void PrestartDragDrop(object _, MouseEventArgs e)
		{
			if (e.Button != DragDropper.DragDropper.MouseToDrag)
			{
				return;
			}

			var dc = new DocumentsCollection(DocumentSource.DataBase, true);

			foreach (var pd in documents)
			{
				dc.AddDBDocument(pd.DocumentName, null, pd.DocumentID);
			}

			DragDropper.DragDropper.PrestartDragDrop(new DraggedData(this, dc));
		}
		#endregion
	}
}