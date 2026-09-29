using System;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Resources;
using System.Windows.Forms;

using iTextSharp.xmp.impl;

using Kesco.Lib.Win.Document.Components;
using Kesco.Lib.Win.Document.Controls;
using Kesco.Lib.Win.Document.Extentions;
using Kesco.Lib.Win.Document.Items.VarListItem;
using Kesco.Lib.Win.Document.Properties;
using Kesco.Lib.Win.DocumentImageEditor.Models;
using Kesco.Lib.Win.Trees;

using static Microsoft.WindowsAPICodePack.Shell.PropertySystem.SystemProperties.System;

namespace Kesco.Lib.Win.Document.PropertiesDialogs
{
	public class PropertiesDocImageDialog : FreeDialog
	{
		private string fileName = string.Empty;
		private VariantListItem currentVariantListItem;
		private int archiveID;
		private bool mainImage;
		private int printedID;
		private DateTime date;
		private string imageType = DocumentEnvironment.DocImageData.GetStandardExtensionName(ImageFileFormat.Tiff);
		private CheckBox original;
		private Label archiveLabel;
		private Button buttonSelectArchive;
		private TextBox archive;
		private Button buttonOK;
		private Button buttonCancel;
		private Label labelDate;
		private Label labelMain;
		private GroupBox groupBoxMainImage;
		private Button buttonMakeMain;
		private Label labelDoc;
		private GroupBox groupBoxArchives;
		private GroupBox groupBoxServers;
		private ListView servers;
		private Panel panelDoc;
		private Panel panel1;
		private Label labelEditor;
		private Label labelEdit;
		private Button buttonFileProperties;
		private GroupBox groupBoxCurrentImage;
		private Label labelColorType;
		private Label labelResolution;
		private Label labelSize;
		private Label labelCreator;
		private IContainer components;

		HoverLinkLabel linkCreator;
		private NewWindowDocumentButton newWindowDocumentButton;
		private Label archiveEditLabel;
		private Label archiveEditorLabel;
		HoverLinkLabel linkEditor;
		HoverLinkLabel linkArchiveEditor;
		private TabControl tabControlOperations;

		private TabPage tabPageEmailed;
		private ListView listViewEmailed;

		private TabPage tabPageDownloaded;
		private ListView listViewDownloaded;

		private TabPage tabPagePrinted;
		private ListView listViewPrinted;

		private TabPage tabPageFaxed;
		private ListView listViewFaxed;

		/// <summary>
		/// Текущее место хранения
		/// </summary>
		private int _originalArchiveId;

		public PropertiesDocImageDialog()
		{
			InitializeComponent();
			buttonFileProperties.Visible = false;

			linkCreator = new HoverLinkLabel(this)
			{
				AutoSize = true,
				Location = new Point(labelCreator.Right, labelCreator.Location.Y)
			};
			linkEditor = new HoverLinkLabel(this)
			{
				AutoSize = true,
				Location = new Point(labelEditor.Right, labelEditor.Location.Y)
			};
			linkArchiveEditor = new HoverLinkLabel(this)
			{
				AutoSize = true,
				Location = new Point(archiveEditorLabel.Right, archiveEditorLabel.Location.Y),
				Anchor = AnchorStyles.Top | AnchorStyles.Right
			};
			Controls.Add(linkCreator);
			Controls.Add(linkEditor);
			groupBoxArchives.Controls.Add(linkArchiveEditor);
		}

		public PropertiesDocImageDialog(VariantListItem currentVariantListItem) : this()
		{
			//this.ImageID = imageID;
			this.currentVariantListItem = currentVariantListItem;
			//this.docID = docID;

			//newWindowDocumentButton.Set(this.docID);
			newWindowDocumentButton.Set(currentVariantListItem.DocumentModelItemParent.ParentDocument);
		}

		//public PropertiesDocImageDialog(string fileName, int docID) : this()
		//{
		//this.fileName = fileName;
		//this.docID = docID;

		//newWindowDocumentButton.Set(this.docID);
		//}

		#region Accessors

		private int ImageID => 
			(currentVariantListItem is null || currentVariantListItem.DocumentModelItemParent is null) ? 
			0 : 
			currentVariantListItem.DocumentModelItemParent.ID;
		//{
		//	get; private set;
		//}

		private int DocID =>
			(
				currentVariantListItem is null ||
				currentVariantListItem.DocumentModelItemParent is null ||
				currentVariantListItem.DocumentModelItemParent.ParentDocument is null
			) ?
			0 :
			currentVariantListItem.DocumentModelItemParent.ParentDocument.DocumentID;

		public int ResolutionX
		{
			get; set;
		}

		public int ResolutionY
		{
			get; set;
		}

		public float PixelWigth
		{
			get; set;
		}

		public float PixelHeight
		{
			get; set;
		}

		public int VerticalSize
		{
			get; set;
		}

		public int HorizontalSize
		{
			get; set;
		}

		public string ColorType;

		#endregion

		protected override void Dispose(bool disposing)
		{
			if (disposing)
			{
				if (components != null)
				{
					components.Dispose();
				}
			}
			base.Dispose(disposing);
		}

		#region Windows Form Designer generated code
		/// <summary>
		/// Required method for Designer support - do not modify
		/// the contents of this method with the code editor.
		/// </summary>
		private void InitializeComponent()
		{
			this.components = new System.ComponentModel.Container();
			System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(PropertiesDocImageDialog));
			this.labelDate = new System.Windows.Forms.Label();
			this.groupBoxArchives = new System.Windows.Forms.GroupBox();
			this.archiveEditLabel = new System.Windows.Forms.Label();
			this.archiveEditorLabel = new System.Windows.Forms.Label();
			this.original = new System.Windows.Forms.CheckBox();
			this.archiveLabel = new System.Windows.Forms.Label();
			this.buttonSelectArchive = new System.Windows.Forms.Button();
			this.archive = new System.Windows.Forms.TextBox();
			this.buttonOK = new System.Windows.Forms.Button();
			this.buttonCancel = new System.Windows.Forms.Button();
			this.labelMain = new System.Windows.Forms.Label();
			this.groupBoxMainImage = new System.Windows.Forms.GroupBox();
			this.buttonMakeMain = new System.Windows.Forms.Button();
			this.labelDoc = new System.Windows.Forms.Label();
			this.groupBoxServers = new System.Windows.Forms.GroupBox();
			this.servers = new System.Windows.Forms.ListView();
			this.panelDoc = new System.Windows.Forms.Panel();
			this.panel1 = new System.Windows.Forms.Panel();
			this.tabControlOperations = new System.Windows.Forms.TabControl();

			this.tabPageEmailed = new TabPage();
			this.listViewEmailed = new ListView();

			this.tabPageDownloaded = new TabPage();
			this.listViewDownloaded = new ListView();

			this.tabPagePrinted = new TabPage();
			this.listViewPrinted = new ListView();

			this.tabPageFaxed = new TabPage();
			this.listViewFaxed = new ListView();

			this.labelEditor = new System.Windows.Forms.Label();
			this.labelEdit = new System.Windows.Forms.Label();
			this.buttonFileProperties = new System.Windows.Forms.Button();
			this.groupBoxCurrentImage = new System.Windows.Forms.GroupBox();
			this.labelResolution = new System.Windows.Forms.Label();
			this.labelSize = new System.Windows.Forms.Label();
			this.labelColorType = new System.Windows.Forms.Label();
			this.labelCreator = new System.Windows.Forms.Label();
			this.newWindowDocumentButton = new Kesco.Lib.Win.Document.Controls.NewWindowDocumentButton(this.components);
			this.groupBoxArchives.SuspendLayout();
			this.groupBoxMainImage.SuspendLayout();
			this.groupBoxServers.SuspendLayout();
			this.panelDoc.SuspendLayout();
			this.panel1.SuspendLayout();
			this.tabControlOperations.SuspendLayout();
			this.tabPageEmailed.SuspendLayout();
			this.tabPageDownloaded.SuspendLayout();
			this.tabPagePrinted.SuspendLayout();
			this.tabPageFaxed.SuspendLayout();
			this.groupBoxCurrentImage.SuspendLayout();
			this.SuspendLayout();
			// 
			// labelDate
			// 
			resources.ApplyResources(this.labelDate, "labelDate");
			this.labelDate.Name = "labelDate";
			// 
			// groupBoxArchives
			// 
			resources.ApplyResources(this.groupBoxArchives, "groupBoxArchives");
			this.groupBoxArchives.Controls.Add(this.archiveEditLabel);
			this.groupBoxArchives.Controls.Add(this.archiveEditorLabel);
			this.groupBoxArchives.Controls.Add(this.original);
			this.groupBoxArchives.Controls.Add(this.archiveLabel);
			this.groupBoxArchives.Controls.Add(this.buttonSelectArchive);
			this.groupBoxArchives.Controls.Add(this.archive);
			this.groupBoxArchives.Name = "groupBoxArchives";
			this.groupBoxArchives.TabStop = false;
			// 
			// archiveEditLabel
			// 
			resources.ApplyResources(this.archiveEditLabel, "archiveEditLabel");
			this.archiveEditLabel.Name = "archiveEditLabel";
			// 
			// archiveEditorLabel
			// 
			resources.ApplyResources(this.archiveEditorLabel, "archiveEditorLabel");
			this.archiveEditorLabel.Name = "archiveEditorLabel";
			// 
			// original
			// 
			resources.ApplyResources(this.original, "original");
			this.original.Name = "original";
			this.original.CheckedChanged += new System.EventHandler(this.original_CheckedChanged);
			// 
			// archiveLabel
			// 
			resources.ApplyResources(this.archiveLabel, "archiveLabel");
			this.archiveLabel.Name = "archiveLabel";
			// 
			// buttonSelectArchive
			// 
			resources.ApplyResources(this.buttonSelectArchive, "buttonSelectArchive");
			this.buttonSelectArchive.Name = "buttonSelectArchive";
			this.buttonSelectArchive.Click += new System.EventHandler(this.buttonSelectArchive_Click);
			// 
			// archive
			// 
			resources.ApplyResources(this.archive, "archive");
			this.archive.Name = "archive";
			// 
			// buttonOK
			// 
			resources.ApplyResources(this.buttonOK, "buttonOK");
			this.buttonOK.Name = "buttonOK";
			this.buttonOK.Size = new Size(88, 27);
			this.buttonOK.TabIndex = 0;
			this.buttonOK.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
			this.buttonOK.Text = "OK";
			this.buttonOK.Location = new Point(410, 602);
			this.buttonOK.Click += new System.EventHandler(this.buttonOK_Click);
			// 
			// buttonCancel
			// 
			resources.ApplyResources(this.buttonCancel, "buttonCancel");
			this.buttonCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
			this.buttonCancel.Name = "buttonCancel";
			this.buttonCancel.Size = new Size(88, 27);
			this.buttonCancel.TabIndex = 1;
			this.buttonCancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
			this.buttonCancel.Location = new Point(buttonOK.Right + 10, 602);
			this.buttonCancel.Click += new System.EventHandler(this.buttonCancel_Click);
			// 
			// labelMain
			// 
			resources.ApplyResources(this.labelMain, "labelMain");
			this.labelMain.Name = "labelMain";
			// 
			// groupBoxMainImage
			// 
			resources.ApplyResources(this.groupBoxMainImage, "groupBoxMainImage");
			this.groupBoxMainImage.Controls.Add(this.buttonMakeMain);
			this.groupBoxMainImage.Controls.Add(this.labelMain);
			this.groupBoxMainImage.Name = "groupBoxMainImage";
			this.groupBoxMainImage.TabStop = false;
			// 
			// buttonMakeMain
			// 
			resources.ApplyResources(this.buttonMakeMain, "buttonMakeMain");
			this.buttonMakeMain.Name = "buttonMakeMain";
			this.buttonMakeMain.Click += new System.EventHandler(this.buttonMakeMain_Click);
			// 
			// labelDoc
			// 
			resources.ApplyResources(this.labelDoc, "labelDoc");
			this.labelDoc.Name = "labelDoc";
			// 
			// groupBoxServers
			// 
			resources.ApplyResources(this.groupBoxServers, "groupBoxServers");
			this.groupBoxServers.Controls.Add(this.servers);
			this.groupBoxServers.Name = "groupBoxServers";
			this.groupBoxServers.TabStop = false;
			// 
			// servers
			// 
			resources.ApplyResources(this.servers, "servers");
			this.servers.FullRowSelect = true;
			this.servers.HideSelection = false;
			this.servers.MultiSelect = false;
			this.servers.Name = "servers";
			this.servers.ShowItemToolTips = true;
			this.servers.UseCompatibleStateImageBehavior = false;
			this.servers.View = System.Windows.Forms.View.Details;
			// 
			// panelDoc
			// 
			resources.ApplyResources(this.panelDoc, "panelDoc");
			this.panelDoc.Controls.Add(this.labelDoc);
			this.panelDoc.Name = "panelDoc";
			// 
			// panel1
			// 
			resources.ApplyResources(this.panel1, "panel1");
			this.panel1.Controls.Add(this.tabControlOperations);
			this.panel1.Name = "panel1";
			// 
			// tabControlOperations
			// 
			resources.ApplyResources(this.tabControlOperations, "tabControlOperations");
			this.tabControlOperations.Controls.Add(this.tabPageEmailed);
			this.tabControlOperations.Controls.Add(this.tabPageDownloaded);
			this.tabControlOperations.Controls.Add(this.tabPagePrinted);
			this.tabControlOperations.Controls.Add(this.tabPageFaxed);
			this.tabControlOperations.Name = "tabControlOperations";
			this.tabControlOperations.SelectedIndex = 0;

			// 
			// tabPageEmailed
			// 
			resources.ApplyResources(this.tabPageEmailed, "tabPageEmailed");
			this.tabPageEmailed.Controls.Add(this.listViewEmailed);
			this.tabPageEmailed.Name = "tabPageEmailed";
			this.tabPageEmailed.UseVisualStyleBackColor = true;
			// 
			// listviewSent
			// 
			resources.ApplyResources(this.listViewEmailed, "listViewEmailed");
			this.listViewEmailed.HideSelection = false;
			this.listViewEmailed.MultiSelect = false;
			this.listViewEmailed.Name = "listViewEmailed";
			this.listViewEmailed.ShowItemToolTips = true;
			this.listViewEmailed.UseCompatibleStateImageBehavior = false;
			this.listViewEmailed.View = System.Windows.Forms.View.Details;

			// 
			// tabPageDownload
			// 
			resources.ApplyResources(this.tabPageDownloaded, "tabPageDownloaded");
			this.tabPageDownloaded.Controls.Add(this.listViewDownloaded);
			this.tabPageDownloaded.Name = "tabPageDownloaded";
			this.tabPageDownloaded.UseVisualStyleBackColor = true;
			// 
			// listViewDownload
			// 
			resources.ApplyResources(this.listViewDownloaded, "listViewDownloaded");
			this.listViewDownloaded.HideSelection = false;
			this.listViewDownloaded.MultiSelect = false;
			this.listViewDownloaded.Name = "listViewDownloaded";
			this.listViewDownloaded.ShowItemToolTips = true;
			this.listViewDownloaded.UseCompatibleStateImageBehavior = false;
			this.listViewDownloaded.View = System.Windows.Forms.View.Details;
			this.listViewDownloaded.DoubleClick += new System.EventHandler(this.listViewDisk_DoubleClick);

			// 
			// tabPagePrinted
			// 
			resources.ApplyResources(this.tabPagePrinted, "tabPagePrinted");
			this.tabPagePrinted.Controls.Add(this.listViewPrinted);
			this.tabPagePrinted.Name = "tabPagePrinted";
			this.tabPagePrinted.UseVisualStyleBackColor = true;
			// 
			// listViewPrinted
			// 
			resources.ApplyResources(this.listViewPrinted, "listViewPrinted");
			this.listViewPrinted.HideSelection = false;
			this.listViewPrinted.MultiSelect = false;
			this.listViewPrinted.Name = "listViewPrinted";
			this.listViewPrinted.ShowItemToolTips = true;
			this.listViewPrinted.UseCompatibleStateImageBehavior = false;
			this.listViewPrinted.View = System.Windows.Forms.View.Details;

			// 
			// tabPageFaxed
			// 
			resources.ApplyResources(this.tabPageFaxed, "tabPageFaxed");
			this.tabPageFaxed.Controls.Add(this.listViewFaxed);
			this.tabPageFaxed.Name = "tabPageFaxed";
			this.tabPageFaxed.UseVisualStyleBackColor = true;
			// 
			// listViewFaxed
			// 
			resources.ApplyResources(this.listViewFaxed, "listViewFaxed");
			this.listViewFaxed.HideSelection = false;
			this.listViewFaxed.MultiSelect = false;
			this.listViewFaxed.Name = "listViewFaxed";
			this.listViewFaxed.ShowItemToolTips = true;
			this.listViewFaxed.UseCompatibleStateImageBehavior = false;
			this.listViewFaxed.View = System.Windows.Forms.View.Details;

			// 
			// labelEditor
			// 
			resources.ApplyResources(this.labelEditor, "labelEditor");
			this.labelEditor.Name = "labelEditor";
			// 
			// labelEdit
			// 
			resources.ApplyResources(this.labelEdit, "labelEdit");
			this.labelEdit.Name = "labelEdit";
			// 
			// buttonFileProperties
			// 
			resources.ApplyResources(this.buttonFileProperties, "buttonFileProperties");
			this.buttonFileProperties.Name = "buttonFileProperties";
			// 
			// groupBoxCurrentImage
			// 
			resources.ApplyResources(this.groupBoxCurrentImage, "groupBoxCurrentImage");
			this.groupBoxCurrentImage.Controls.Add(this.labelResolution);
			this.groupBoxCurrentImage.Controls.Add(this.labelSize);
			this.groupBoxCurrentImage.Controls.Add(this.labelColorType);
			this.groupBoxCurrentImage.Name = "groupBoxCurrentImage";
			this.groupBoxCurrentImage.TabStop = false;
			// 
			// labelResolution
			// 
			resources.ApplyResources(this.labelResolution, "labelResolution");
			this.labelResolution.Name = "labelResolution";
			// 
			// labelSize
			// 
			resources.ApplyResources(this.labelSize, "labelSize");
			this.labelSize.Name = "labelSize";
			// 
			// labelColorType
			// 
			resources.ApplyResources(this.labelColorType, "labelColorType");
			this.labelColorType.Name = "labelColorType";
			// 
			// labelCreator
			// 
			resources.ApplyResources(this.labelCreator, "labelCreator");
			this.labelCreator.Name = "labelCreator";
			// 
			// newWindowDocumentButton
			// 
			resources.ApplyResources(this.newWindowDocumentButton, "newWindowDocumentButton");
			this.newWindowDocumentButton.Name = "newWindowDocumentButton";
			this.newWindowDocumentButton.TabStop = false;
			this.newWindowDocumentButton.UseMnemonic = false;
			this.newWindowDocumentButton.UseVisualStyleBackColor = true;
			// 
			// PropertiesDocImageDialog
			// 
			this.AcceptButton = this.buttonOK;
			resources.ApplyResources(this, "$this");
			this.CancelButton = this.buttonCancel;
			this.Controls.Add(this.newWindowDocumentButton);
			this.Controls.Add(this.labelCreator);
			this.Controls.Add(this.groupBoxCurrentImage);
			this.Controls.Add(this.buttonFileProperties);
			this.Controls.Add(this.labelEdit);
			this.Controls.Add(this.labelEditor);
			this.Controls.Add(this.panel1);
			this.Controls.Add(this.panelDoc);
			this.Controls.Add(this.groupBoxServers);
			this.Controls.Add(this.buttonOK);
			this.Controls.Add(this.groupBoxArchives);
			this.Controls.Add(this.labelDate);
			this.Controls.Add(this.buttonCancel);
			this.Controls.Add(this.groupBoxMainImage);
			this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
			this.KeyPreview = true;
			this.MaximizeBox = false;
			this.MinimizeBox = false;
			this.Name = "PropertiesDocImageDialog";
			this.Load += new System.EventHandler(this.PropertiesDocImageDialog_Load);
			this.KeyUp += new System.Windows.Forms.KeyEventHandler(this.PropertiesDocImageDialog_KeyUp);
			this.groupBoxArchives.ResumeLayout(false);
			this.groupBoxArchives.PerformLayout();
			this.groupBoxMainImage.ResumeLayout(false);
			this.groupBoxServers.ResumeLayout(false);
			this.panelDoc.ResumeLayout(false);
			this.panelDoc.PerformLayout();
			this.panel1.ResumeLayout(false);
			this.tabControlOperations.ResumeLayout(false);
			this.tabPageEmailed.ResumeLayout(false);
			this.tabPageDownloaded.ResumeLayout(false);
			this.tabPagePrinted.ResumeLayout(false);
			this.tabPageFaxed.ResumeLayout(false);
			this.groupBoxCurrentImage.ResumeLayout(false);
			this.groupBoxCurrentImage.PerformLayout();
			this.ResumeLayout(false);
		}
		#endregion

		private void UpdateControls()
		{
			archiveLabel.Enabled = original.Checked;
			archive.Enabled = original.Checked;
			buttonSelectArchive.Enabled = original.Checked;
			archiveEditLabel.Enabled = linkArchiveEditor.Enabled = archiveEditorLabel.Enabled = original.Checked || !string.IsNullOrEmpty(linkArchiveEditor.Text);
			this.labelDoc.MaximumSize = new Size(panelDoc.ClientSize.Width, 0);
			this.panelDoc.VerticalScroll.Maximum = this.labelDoc.Height;
			this.labelDoc.MaximumSize = new Size(0, 0);
			buttonMakeMain.Enabled = !mainImage;
			if (mainImage)
				if (printedID > 0)
					labelMain.Text = DocumentEnvironment.StringResources.GetString("Properties.PropertiesDocImageDialog.UpdateControls.Message3");
				else
					labelMain.Text = DocumentEnvironment.StringResources.GetString("Properties.PropertiesDocImageDialog.UpdateControls.Message1");
			else
				if (printedID > 0)
				labelMain.Text = DocumentEnvironment.StringResources.GetString("Properties.PropertiesDocImageDialog.UpdateControls.Message4");
			else
				labelMain.Text = DocumentEnvironment.StringResources.GetString("Properties.PropertiesDocImageDialog.UpdateControls.Message2");

			newWindowDocumentButton.UnSet();
			newWindowDocumentButton.Set(currentVariantListItem?.DocumentModelItemParent?.ParentDocument);
		}

		private void original_CheckedChanged(object sender, EventArgs e)
		{
			if (original.Checked && (archiveID == 0))
				SelectArchiveDialog();

			buttonSelectArchive.Enabled = original.Checked;
			archiveLabel.Enabled = original.Checked;
			archive.Enabled = original.Checked;
			archiveEditLabel.Enabled = linkArchiveEditor.Enabled = archiveEditorLabel.Enabled = original.Checked || !string.IsNullOrEmpty(linkArchiveEditor.Text);
		}

		private void SelectArchiveDialog()
		{
			var dialog = new Select.SelectArchiveDialog(archiveID, false);
			dialog.DialogEvent += SelectArchiveDialog_DialogEvent;
			this.OpenFormAsPseudoModalDialog(dialog);
		}

		private void SelectArchiveDialog_DialogEvent(object source, DialogEventArgs e)
		{
			Focus();

			var dialog = e.Dialog as Select.SelectArchiveDialog;
			if (dialog.DialogResult == DialogResult.OK)
			{
				DTreeNode node = dialog.ArchiveNode;

				if (node != null)
				{
					archiveID = node.ID;
					archive.Text = DocumentEnvironment.ArchiveData.GetArchive(archiveID);
				}
			}
			if (original.Checked && (archiveID == 0))
				original.Checked = false;
		}

		private void buttonSelectArchive_Click(object sender, EventArgs e)
		{
			SelectArchiveDialog();
		}

		private void PropertiesDocImageDialog_Load(object sender, EventArgs e)
		{
			date = DateTime.Now;
			archive.ReadOnly = true;

			if (ImageID != 0)
			{
				Text += (DocumentEnvironment.CurCultureInfo.TwoLetterISOLanguageName.Equals("ru") ? " (код " : " ( image ID ") + ImageID + ")";

				labelDoc.Text = new DocDisplay(DocumentEnvironment.GetDataRowFromDocId(DocID))
					.MakeRepresentation(DocDisplay.RepresentationType.Стандартный);

				DataRow docImageRow = DocumentEnvironment.DocImageData.GetDocImage(ImageID);

				if (docImageRow == null)
				{
					MessageBox.Show(DocumentEnvironment.StringResources.GetString("Properties_PropertiesDocImageDialog_PropertiesDocImageDialog_Load_Message1") + " " +
						ImageID + " " + DocumentEnvironment.StringResources.GetString("Properties_PropertiesDocImageDialog_PropertiesDocImageDialog_Load_Message2"));
					Close();
				}
				else
				{
					//docID = (int)docImageRow[DocumentEnvironment.DocImageData.DocIDField];
					date = (DateTime)docImageRow[DocumentEnvironment.DocImageData.CreateDateField];

					labelDate.Text += " " + date.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss");

					labelEdit.Text += " " + ((DateTime)docImageRow[DocumentEnvironment.DocImageData.EditedField]).ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss");
					linkEditor.Url = DocumentEnvironment.UsersURL + (int)docImageRow[DocumentEnvironment.DocImageData.EditorField];
					linkEditor.Text = DocumentEnvironment.EmpData.GetEmployee((int)docImageRow[DocumentEnvironment.DocImageData.EditorField], false);
					linkEditor.Caption = string.Format("№{0} {1}", (int)docImageRow[DocumentEnvironment.DocImageData.EditorField], linkEditor.Text);

					linkCreator.Url = DocumentEnvironment.UsersURL + (int)docImageRow[DocumentEnvironment.DocImageData.CreatorField];
					linkCreator.Text = DocumentEnvironment.EmpData.GetEmployee((int)docImageRow[DocumentEnvironment.DocImageData.CreatorField], false);
					linkCreator.Caption = string.Format("№{0} {1}", (int)docImageRow[DocumentEnvironment.DocImageData.CreatorField], linkCreator.Text);

					printedID = 0;
					if (docImageRow[DocumentEnvironment.DocImageData.PrintedField] is int)
						printedID = (int)docImageRow[DocumentEnvironment.DocImageData.PrintedField];
					if (printedID > 0)
					{
						object a1 = DocumentEnvironment.PrintData.GetField(DocumentEnvironment.PrintData.NameField, printedID);
						Text = DocumentEnvironment.StringResources.GetString("PrintedImageProperties") + ((a1 != null) ? " \"" + a1 + "\"" : "") + (DocumentEnvironment.CurCultureInfo.TwoLetterISOLanguageName.Equals("ru") ? " (код " : " ( image ID ") + ImageID + ")";
						groupBoxMainImage.Text = DocumentEnvironment.StringResources.GetString("Properties_PropertiesDocImageDialog_PropertiesDocImageDialog_Load_Message7");
					}

					archiveID = (int)docImageRow[DocumentEnvironment.DocImageData.ArchiveIDField];

					_originalArchiveId = archiveID;

					if (archiveID != 0)
					{
						archive.Text = DocumentEnvironment.ArchiveData.GetArchive(archiveID);
						original.Checked = true;
					}

					var eId = (int)docImageRow[DocumentEnvironment.DocImageData.ArchiveEditorField];
					if (eId > 0)
					{
						archiveEditLabel.Text += " " + ((DateTime)docImageRow[DocumentEnvironment.DocImageData.ArchiveEditField]).ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss");
						linkArchiveEditor.Url = DocumentEnvironment.UsersURL + eId;
						linkArchiveEditor.Text = DocumentEnvironment.EmpData.GetEmployee(eId, false);
						linkArchiveEditor.Caption = string.Format("№{0} {1}", eId, linkArchiveEditor.Text);
					}

					// основное ли изображение
					mainImage = (DocumentEnvironment.DocData.GetDocIntField(DocumentEnvironment.DocData.MainImageIDField, DocID) == ImageID);

					imageType = docImageRow[DocumentEnvironment.DocImageData.ImageTypeField].ToString();

					var PDFextension = DocumentEnvironment.DocImageData.GetStandardExtensionName(ImageFileFormat.Pdf);

					labelDoc.Text += System.Environment.NewLine + DocumentEnvironment.StringResources.GetString("Properties_PropertiesDocImageDialog_ImageType_Title") +
						(imageType.ToUpper() == PDFextension ? "Adobe Acrobat Document" : "Microsoft Office Document Imaging File") + " (" + imageType.ToUpper() + ")";
					labelDoc.Text += System.Environment.NewLine + DocumentEnvironment.StringResources.GetString("FileSize") + ": " + ((int)docImageRow[DocumentEnvironment.DocImageData.FileSizeField]).ToString("N0") + " " + DocumentEnvironment.StringResources.GetString("Byte")
							+ "      " + DocumentEnvironment.StringResources.GetString("Pages") + ": " + docImageRow[DocumentEnvironment.DocImageData.PageCountField].ToString();
				}

				// loading servers
				servers.Columns.Add(DocumentEnvironment.StringResources.GetString("Archive"), servers.Width - 80, HorizontalAlignment.Left);
				servers.Columns.Add(DocumentEnvironment.StringResources.GetString("Place"), 70, HorizontalAlignment.Left);

				using (DataTable dt = DocumentEnvironment.DocImageData.GetDocImageServers(ImageID))
				using (DataTableReader dr = dt.CreateDataReader())
				{
					var fields = new string[3];
					FileInfo fi = null;

					while (dr.Read())
					{
						fields[0] = (string)dr[DocumentEnvironment.DocImageData.ServerField];
						var local = (int)dr[DocumentEnvironment.DocImageData.LocalField];

						if (local != 0)
						{
							if (string.IsNullOrEmpty(fileName))
								fileName = dr[DocumentEnvironment.DocImageData.NetworkPathField] + "\\" + DocumentEnvironment.GetFileNameFromID(ImageID) +
										   "." + imageType.ToLower();

							fields[1] = DocumentEnvironment.StringResources.GetString("Local");
							fi = new FileInfo(dr[DocumentEnvironment.DocImageData.NetworkPathField] + "\\" + DocumentEnvironment.GetFileNameFromID(ImageID) + "." + imageType.ToLower());
						}
						else
						{
							fields[1] = DocumentEnvironment.StringResources.GetString("External");
							fi = new FileInfo(dr[DocumentEnvironment.DocImageData.NetworkPathField] + "\\" + DocumentEnvironment.GetFileNameFromID(ImageID) + "." + imageType.ToLower());
						}
						var item = new ListViewItem(fields);
						item.ToolTipText = item.Text;
						servers.Items.Add(item);
					}

					dr.Close();
					//dr.Dispose();
					//dt.Dispose();
				}

				#region вкладка "отправлено из офиса"
				listViewEmailed.Columns.Add(DocumentEnvironment.StringResources.GetString("Sender"), 110, HorizontalAlignment.Left);
				listViewEmailed.Columns.Add(DocumentEnvironment.StringResources.GetString("Receiver"), 110, HorizontalAlignment.Left);
				listViewEmailed.Columns.Add(DocumentEnvironment.StringResources.GetString("Contact"), listViewEmailed.Width - 360, HorizontalAlignment.Left);
				listViewEmailed.Columns.Add(DocumentEnvironment.StringResources.GetString("SendTime"), 110, HorizontalAlignment.Left);
				listViewEmailed.FullRowSelect = true;

				foreach (var sendOccasion in currentVariantListItem?.SendOccasions)
				{
					var fields = sendOccasion.ToStringArray;
					listViewEmailed.Items.Add(new ListViewItem(fields) { ToolTipText = fields[2] });
				}
				#endregion

				#region вкладка "выгружено в файл"
				listViewDownloaded.Columns.Add(DocumentEnvironment.StringResources.GetString("Saver"), 110, HorizontalAlignment.Left);
				listViewDownloaded.Columns.Add(DocumentEnvironment.StringResources.GetString("DownloadPath"), 110, HorizontalAlignment.Left);
				listViewDownloaded.Columns.Add(DocumentEnvironment.StringResources.GetString("DownloadReason"), listViewDownloaded.Width - 363, HorizontalAlignment.Left);
				listViewDownloaded.Columns.Add(DocumentEnvironment.StringResources.GetString("DownloadTime"), 110, HorizontalAlignment.Left);
				listViewDownloaded.FullRowSelect = true;

				foreach (var downloadOccasion in currentVariantListItem?.DownloadOccasions)
				{
					var fields = downloadOccasion.ToStringArray;
					listViewDownloaded.Items.Add(new ListViewItem(fields) { ToolTipText = fields[1] });
				}
				#endregion

				#region вкладка "отправлено на принтер"
				listViewPrinted.Columns.Add(DocumentEnvironment.StringResources.GetString("PrintedBy"), 110, HorizontalAlignment.Left);
				listViewPrinted.Columns.Add(DocumentEnvironment.StringResources.GetString("Printer"), 110, HorizontalAlignment.Left);
				listViewPrinted.Columns.Add(DocumentEnvironment.StringResources.GetString("DownloadReason"), listViewPrinted.Width - 363, HorizontalAlignment.Left);
				listViewPrinted.Columns.Add(DocumentEnvironment.StringResources.GetString("PrintedTime"), 110, HorizontalAlignment.Left);
				listViewPrinted.FullRowSelect = true;

				foreach (var printOccasion in currentVariantListItem?.PrintOccasions)
				{
					var fields = printOccasion.ToStringArray;
					listViewPrinted.Items.Add(new ListViewItem(fields) { ToolTipText = fields[1] });
				}
				#endregion

				#region вкладка "получено по факсу"

				listViewFaxed.Columns.Add(
					DocumentEnvironment.StringResources.GetString("Properties_PropertiesDocImageDialog_PropertiesDocImageDialog_Load_From"),
					80,
					HorizontalAlignment.Left);
				listViewFaxed.Columns.Add(
					DocumentEnvironment.StringResources.GetString("Properties_PropertiesDocImageDialog_PropertiesDocImageDialog_Load_FromNumber"),
					90,
					HorizontalAlignment.Left);
				listViewFaxed.Columns.Add(
					DocumentEnvironment.StringResources.GetString("Properties_PropertiesDocImageDialog_PropertiesDocImageDialog_Load_ReceivedFax"),
					listViewFaxed.Width - 380,
					HorizontalAlignment.Left);
				listViewFaxed.Columns.Add(
					DocumentEnvironment.StringResources.GetString("TimeReceived"), 
					110, 
					HorizontalAlignment.Left);

				var resources = new ResourceManager(GetType());

				listViewFaxed.Columns.Add(
					resources.GetString("Direction"), 
					90, 
					HorizontalAlignment.Left);
				listViewFaxed.FullRowSelect = true;

				foreach (var faxOccasion in currentVariantListItem?.FaxOccasions)
				{
					faxOccasion.SetDirectionNameTranslator((dir)=> 
					{
						switch (dir)
						{
							case Direction.Incoming:
								return resources.GetString("Incoming");
							case Direction.Outgoing:
								return resources.GetString("Outgoing");
							default:
								return string.Empty;
						}
					});

					var fields = faxOccasion.ToStringArray;
					listViewFaxed.Items.Add(new ListViewItem(fields) { ToolTipText = fields[2] });
				}
				#endregion
			}
			else
			{
				if (DocID == 0)
				{
					MessageBox.Show("Properties.PropertiesDocImageDialog.PropertiesDocImageDialog_Load.Error1");
					Close();
				}
				else
				{
					Text = DocumentEnvironment.StringResources.GetString("Properties_PropertiesDocImageDialog_PropertiesDocImageDialog_Load_ImageAdding");

					if (!string.IsNullOrEmpty(fileName))
					{
						var f = new FileInfo(fileName);
						ScanInfo info = TextProcessor.ParseScanInfo(f);

						if (info != null)
						{
							date = info.Date;
							labelDate.Text += date.ToString();
						}
					}
					else
					{
						MessageBox.Show(DocumentEnvironment.StringResources.GetString("Properties_PropertiesDocImageDialog_PropertiesDocImageDialog_Load_FileNameMissed"));
						Close();
					}
				}
			}

			UpdateControls();
		}

		private void buttonOK_Click(object sender, EventArgs e)
		{
			if (!original.Checked)
				archiveID = 0;

			if (DocumentEnvironment.DocImageData.SetDocImageProperties(ImageID, DocID, archiveID))
			{
				if (_originalArchiveId != archiveID)
					UndoRedoStackSetDocImageArchive(_originalArchiveId, archiveID);

				End(DialogResult.OK);
			}
		}

		private void buttonMakeMain_Click(object sender, EventArgs e)
		{
			var origMainImage = DocumentEnvironment.DocData.GetDocIntField(DocumentEnvironment.DocData.MainImageIDField, DocID);

			if (DocumentEnvironment.DocData.SetMainImage(DocID, ImageID))
				UndoRedoStackSetMainImage(origMainImage, ImageID);

			DataRow dr = DocumentEnvironment.DocImageData.GetDocImage(ImageID);

			if (dr != null)
			{
				mainImage = (DocumentEnvironment.DocData.GetDocIntField(DocumentEnvironment.DocData.MainImageIDField, DocID) == ImageID);
			}

			UpdateControls();
		}

		private void buttonCancel_Click(object sender, EventArgs e)
		{
			End(DialogResult.Cancel);
		}

		/// <summary>
		/// Формирование команды Undo SetDocImageArchive
		/// </summary>
		/// <param name="archiveId"></param>
		/// <param name="newArchiveId"></param>
		private void UndoRedoStackSetDocImageArchive(int archiveId, int newArchiveId)
		{
			Func<object[], bool> undoDelegate = UndoRedoCommands.UndoSetDocImageArchive;
			Func<object[], bool> redoDelegate = UndoRedoCommands.RedoSetDocImageArchive;

			var undoText = DocumentEnvironment.StringResources.GetString("PropertiesDocImageDialog_SetDocImageArchive_Undo");
			var redoText = DocumentEnvironment.StringResources.GetString("PropertiesDocImageDialog_SetDocImageArchive_Redo");

			DocumentEnvironment.UndoredoStack.Add("SetDocImageArchive", "SetDocImageArchive", undoText, redoText, null, new object[] { ImageID, undoDelegate, redoDelegate, DocID, archiveId, newArchiveId }, DocumentEnvironment.CurEmp.ID);
		}

		/// <summary>
		/// Формирование команды Undo SetMainImage
		/// </summary>
		/// <param name="origMainImage"></param>
		/// <param name="newMainImage"></param>
		private void UndoRedoStackSetMainImage(int origMainImage, int newMainImage)
		{
			Func<object[], bool> undoDelegate = UndoRedoCommands.UndoSetMainImage;
			Func<object[], bool> redoDelegate = UndoRedoCommands.RedoSetMainImage;

			var undoText = DocumentEnvironment.StringResources.GetString("PropertiesDocImageDialog_SetMainImage_Undo");
			var redoText = DocumentEnvironment.StringResources.GetString("PropertiesDocImageDialog_SetMainImage_Redo");

			DocumentEnvironment.UndoredoStack.Add("SetMainImage", "SetMainImage", undoText, redoText, null, new object[] { DocID, undoDelegate, redoDelegate, origMainImage, newMainImage }, DocumentEnvironment.CurEmp.ID);
		}

		public void FillCurrentPage()
		{
			//var TIFextension = DocumentEnvironment.DocImageData.GetStandardExtensionName(ImageFileFormat.Tiff);
			labelColorType.Text += ColorType;
			labelResolution.Text += $"{ResolutionY} x {ResolutionX}";//(imageType.ToUpper() == TIFextension ? ResolutionY.ToString() + "x" + ResolutionX.ToString() : DocumentEnvironment.StringResources.GetString("PrinterOp_Status2"));
			labelSize.Text += ((PixelHeight * 2.54) / ResolutionY).ToString("N2") + "cm x " + ((PixelWigth * 2.54) / ResolutionX).ToString("N2") + "cm";
			if (PixelHeight > 2950 * ResolutionY / 254 && PixelHeight < 2990 * ResolutionY / 254 && PixelWigth > 2080 * ResolutionY / 254 && PixelWigth < 2120 * ResolutionY / 254)
				labelSize.Text += " (A4)";
			if (PixelWigth > 2950 * ResolutionY / 254 && PixelWigth < 2990 * ResolutionY / 254 && PixelHeight > 2080 * ResolutionY / 254 && PixelHeight < 2120 * ResolutionY / 254)
				labelSize.Text += " (A4 landscape)";
		}

		private void PropertiesDocImageDialog_KeyUp(object sender, KeyEventArgs e)
		{
			newWindowDocumentButton.ProcessKey(e.KeyData);
		}

		private void listViewDisk_DoubleClick(object sender, EventArgs e)
		{
			if (listViewDownloaded.SelectedIndices.Count == 1)
			{
				if (listViewDownloaded.SelectedItems[0].ToolTipText.StartsWith("\\\\"))
				{
					if (Directory.Exists(listViewDownloaded.SelectedItems[0].ToolTipText))
						Process.Start(listViewDownloaded.SelectedItems[0].ToolTipText);
				}
				else
				{
					string compname = listViewDownloaded.SelectedItems[0].Tag as string;
					if (!string.IsNullOrWhiteSpace(compname))
					{
						if (System.Environment.MachineName.Equals(compname) && Directory.Exists(listViewDownloaded.SelectedItems[0].ToolTipText))
							Process.Start(listViewDownloaded.SelectedItems[0].ToolTipText);
					}
				}

			}
		}
	}
}