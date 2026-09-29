using Kesco.Lib.Win.Data.DALC.Documents;
using Kesco.Lib.Win.Document.Components;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace Kesco.Lib.Win.Document.Dialogs
{
	public class LinkedDocumentsSelectDialog : FreeDialog
	{
		#region fields
		private readonly ComponentResourceManager resources = new ComponentResourceManager(typeof(LinkedDocumentsSelectDialog));

		private readonly Point startLocation;
		private readonly Color emptyBackColor;
		private readonly int basicMarginSize;
		
		private readonly LinkedDocumentsTreeViewControl linkedDocumentsTreeViewControl;
		private readonly TableLayoutPanel mainPanel = new TableLayoutPanel();
		private readonly Panel buttonsPanel = new Panel();
		private readonly Button buttonAdd = new Button();
		private readonly Button buttonDeselect = new Button();
		private readonly Button buttonCancel = new Button();
		#endregion

		/// <summary>
		/// Событие оповещения о выбранных документах
		/// </summary>
		public event SelectDocumentsEventHandler SelectLinkedDocuments;

		/// <summary>
		/// Событие оповещения об открытии документа
		/// </summary>
		public event SelectDocumentEventHandler OpenLinkedDocument;

		public LinkedDocumentsSelectDialog(int docID, SendRight sendRight, Color emptyBackColor, Pen borderPen, int basicMarginSize, Point startLocation)
		{
			this.startLocation = startLocation;
			this.emptyBackColor = emptyBackColor;
			this.basicMarginSize = basicMarginSize;
			this.linkedDocumentsTreeViewControl = new LinkedDocumentsTreeViewControl(docID, sendRight, emptyBackColor, borderPen, basicMarginSize);

			InitializeComponents();
		}

		private void InitializeComponents()
		{
			this.linkedDocumentsTreeViewControl.Name = "linkedDocumentTreeViewControl";
			this.linkedDocumentsTreeViewControl.AutoSize = true;
			this.linkedDocumentsTreeViewControl.Dock = DockStyle.Fill;
			this.linkedDocumentsTreeViewControl.Margin = new Padding(0);
			this.linkedDocumentsTreeViewControl.BackColor = emptyBackColor;
			this.linkedDocumentsTreeViewControl.OpenLinkedDocument += (o, e) => OpenLinkedDocument?.Invoke(this, e);
			this.linkedDocumentsTreeViewControl.IsCheckedChanged += OnIsCheckedChanged;

			this.buttonAdd.Name = "buttonAdd";
			this.buttonAdd.FlatStyle = FlatStyle.Popup;
			this.buttonAdd.Text = resources.GetString("Add selected");
			this.buttonAdd.Margin = new Padding(0);
			this.buttonAdd.Anchor = AnchorStyles.Right | AnchorStyles.Top;
			this.buttonAdd.AutoSize = true;
			this.buttonAdd.Click += OnSelectedDocuments;
			this.buttonAdd.Enabled = false;

			this.buttonDeselect.Name = "buttonDeselect";
			this.buttonDeselect.FlatStyle = FlatStyle.Popup;
			this.buttonDeselect.Text = resources.GetString("Deselect");
			this.buttonDeselect.Margin = new Padding(0);
			this.buttonDeselect.Anchor = AnchorStyles.Right | AnchorStyles.Top;
			this.buttonDeselect.AutoSize = true;
			this.buttonDeselect.Click += (o, e) => linkedDocumentsTreeViewControl.UnckeckAll(null);
			this.buttonDeselect.Enabled = false;

			this.buttonCancel.Name = "buttonCancel";
			this.buttonCancel.FlatStyle = FlatStyle.Popup;
			this.buttonCancel.Text = resources.GetString("Cancel");
			this.buttonCancel.Margin = new Padding(0);
			this.buttonCancel.Anchor = AnchorStyles.Right | AnchorStyles.Top;
			this.buttonCancel.AutoSize = true;
			this.buttonCancel.Click += (o, e) => End(DialogResult.Cancel);

			this.buttonsPanel.Controls.Add(buttonCancel);
			this.buttonCancel.Location = new Point(buttonsPanel.Width - buttonCancel.Width, 0);
			this.buttonsPanel.Controls.Add(buttonDeselect);
			this.buttonDeselect.Location = new Point(buttonCancel.Left - buttonDeselect.Width - basicMarginSize, 0);
			this.buttonsPanel.Controls.Add(buttonAdd);
			this.buttonAdd.Location = new Point(buttonDeselect.Left - buttonAdd.Width - basicMarginSize, 0);
			this.buttonsPanel.Height = buttonAdd.Height;
			this.buttonsPanel.Dock = DockStyle.Fill;

			this.mainPanel.Margin = new Padding(0);
			this.mainPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
			this.mainPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
			this.mainPanel.Controls.Add(linkedDocumentsTreeViewControl, 0, 0);
			this.mainPanel.Controls.Add(buttonsPanel, 0, 1);
			this.mainPanel.Dock = DockStyle.Fill;
			this.mainPanel.AutoSize = true;

			this.Controls.Add(mainPanel);
			this.StartPosition = FormStartPosition.Manual;
			this.Location = startLocation;
			this.Name = "linkedDocumentsChooseDialog";
			this.Text = resources.GetString("Choosing linked documents");
			var textsize = TextRenderer.MeasureText(this.Text, this.Font);
			this.Width = textsize.Width + 200;
			this.ShowIcon = false;
			this.MinimumSize = new Size(300, 300);
			this.AcceptButton = buttonAdd;
			this.CancelButton = buttonCancel;
		}

		private void OnSelectedDocuments(object _, EventArgs __)
		{
			var e = new SelectDocumentsEventArgs(linkedDocumentsTreeViewControl.SelectedDocIDs);
			SelectLinkedDocuments?.Invoke(this, e);
		}

		private void OnIsCheckedChanged(object _, EventArgs __)
		{
			this.buttonAdd.Enabled = linkedDocumentsTreeViewControl.IsChecked;
			this.buttonDeselect.Enabled = linkedDocumentsTreeViewControl.IsChecked;
		}
	}

	/// <summary>
	/// Перечисление кодов выбранных документов
	/// </summary>
	public class SelectDocumentsEventArgs : EventArgs
	{
		//public Dictionary<int, SendRight> SelectedDocIDs { get; private set; }
		public DocumentsCollection DCS { get; private set; }

		public SelectDocumentsEventArgs(IEnumerable<int> docIds)
		{
			var sendRights = DocumentEnvironment.DocData.GetSendRightsForDBDocuments(docIds, out _, out _);
			DCS = new DocumentsCollection(sendRights);
		}
	}

	/// <summary>
	/// Делегат оповещение о выбранных документах 
	/// </summary>
	/// <param name="sender">сендер</param>
	/// <param name="args">выбранные документы</param>
	public delegate void SelectDocumentsEventHandler(object sender, SelectDocumentsEventArgs args);
}