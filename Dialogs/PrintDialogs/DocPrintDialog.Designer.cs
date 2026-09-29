using iTextSharp.xmp.impl;

using Kesco.Lib.Win.Document.Controls;
using Kesco.Lib.Win.Document.Dialogs.PrintDialogs;
using Kesco.Lib.Win.Document.Properties;
using Kesco.Lib.Win.DocumentImageEditor.Models;
using Kesco.Lib.Win.DocumentImageEditor.Tools;

using Org.BouncyCastle.Asn1.Cms;
using Org.BouncyCastle.Utilities;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data.Common;
using System.Drawing;
using System.Drawing.Printing;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
//using static Microsoft.WindowsAPICodePack.Shell.PropertySystem.SystemProperties.System;

namespace Kesco.Lib.Win.Document.Dialogs
{
	/// <summary>
	/// Диалог настройки печати
	/// </summary>
	partial class DocPrintDialog : FreeDialog
	{
		ComponentResourceManager resources = new ComponentResourceManager(typeof(DocPrintDialog));
		private readonly IContainer components = new Container();

		private const int height = 600;
		private readonly Size sizeControls = new Size(400, height);
		private readonly Size sizeEditor = new Size(600, height);

		private ToolTip toolTip;
		private readonly Timer timerUI = new Timer() { Interval = 2000, };

		private readonly Label labelDocumentName = new Label();
		private readonly Label labelPrintersName = new Label();
		private readonly NoDoubleClickAutoCheckListView checkListPrinters = new NoDoubleClickAutoCheckListView();
		private readonly Button buttonProperties = new Button();
		private readonly Button buttonRefresh = new Button();
		private readonly FlowLayoutPanel flowLayoutPanelPrinterButtons = new FlowLayoutPanel();

		private ImageList imageListOrintation;
		private readonly RadioButton radioButtonPortrait = new RadioButton();
		private readonly RadioButton radioButtonLandscape = new RadioButton();
		private readonly RadioButton radioButtonAutoOrientation = new RadioButton();
		private readonly PictureBox pictureBoxOrientation = new PictureBox();
		private readonly GroupBox groupBoxOrientation = new GroupBox();

		private readonly RadioButton radioButtonPrintAreaFragment = new RadioButton();
		private readonly RadioButton radioButtotPrintAreaPage = new RadioButton();
		private readonly GroupBox groupBoxPrintArea = new GroupBox();

		private readonly RadioButton radioButtonFit = new RadioButton();
		private readonly RadioButton radioButtonOriginal = new RadioButton();
		private readonly GroupBox groupBoxFit = new GroupBox();

		private readonly RadioButton radioButtonSelectedPages = new RadioButton();
		private readonly RadioButton radioButtonAllPages = new RadioButton();

		private readonly PanelSelectionMultipleForPrintDialog panelSelectionMultiple = new PanelSelectionMultipleForPrintDialog();

		private readonly GroupBox groupBoxPages = new GroupBox();
		private readonly Timer selectMultipleTimer = new Timer() { Interval = 2000, };

		private readonly Label labelCopiesNumber = new System.Windows.Forms.Label();
		private readonly NumericUpDown numericUpDownCopy = new NumericUpDown();
		private readonly GroupBox groupBoxCopy = new GroupBox();

		private readonly CheckBox checkBoxTiffAnnotations = new CheckBox();
		private readonly GroupBox groupBoxTiffAnnotations = new GroupBox();

		private readonly CheckBox checkBoxEform = new CheckBox();
		private readonly CheckBox checkPrintImage = new CheckBox();
		private readonly RadioButton radioButtonOnlyMain = new RadioButton();
		private readonly RadioButton radioButtonAll = new RadioButton();
		private readonly CheckedListBox typeBox = new CheckedListBox();
		private readonly GroupBox groupBoxDocument = new GroupBox();

		private readonly Button buttonPreview = new Button();

		private readonly CheckBox checkBoxAlwaysShow = new CheckBox();
		private Controls.NewWindowDocumentButton newWindowDocumentButton = new NewWindowDocumentButton();
		private readonly FlowLayoutPanel flowLayoutPanelNewWindow = new FlowLayoutPanel();
		private readonly Button buttonOK = new Button();
		private readonly Button buttonCancel = new Button();
		private readonly FlowLayoutPanel flowLayoutPanelMainButtons = new FlowLayoutPanel();

		private readonly TableLayoutPanel tableLayoutPanelControls = new TableLayoutPanel();

		protected override void Dispose(bool disposing)
		{
			if (disposing)
			{
				DocumentEnvironment.Printers.Updated -= PrintList_Updated;
				DocumentEnvironment.Printers.Loaded -= PrintList_Loaded;

				if (components != null)
				{
					components.Dispose();
				}
			}

			base.Dispose(disposing);
		}

		#region Windows Form Designer generated code

		/// <summary>
		///   Required method for Designer support - do not modify the contents of this method with the code editor.
		/// </summary>
		private void InitializeComponent()
		{
			this.toolTip = new System.Windows.Forms.ToolTip(this.components);
			this.imageListOrintation = new System.Windows.Forms.ImageList(this.components);
			//
			// timerUI
			//
			this.timerUI.Tick += ResetUI;
			// 
			// labelDocumentName
			// 
			this.labelDocumentName.Name = "labelDocumentName";
			this.labelDocumentName.AutoEllipsis = true;
			this.labelDocumentName.AutoSize = true;
			this.labelDocumentName.Margin = new Padding(5, 10, 0, 5);
			this.labelDocumentName.Dock = DockStyle.Fill;
			this.labelDocumentName.TabIndex = 3;
			// 
			// labelPrintersName
			// 
			resources.ApplyResources(this.labelPrintersName, "labelPrintersName");
			this.labelPrintersName.Name = "labelPrintersName";
			this.labelPrintersName.AutoSize = true;
			this.labelPrintersName.Margin = new Padding(5, 0, 0, 0);
			this.labelPrintersName.Dock = DockStyle.Fill;
			this.labelPrintersName.TabIndex = 1;
			// 
			// checkListPrinters
			// 
			this.checkListPrinters.Name = "checkListPrinters";
			this.checkListPrinters.FullRowSelect = true;
			this.checkListPrinters.HideSelection = false;
			this.checkListPrinters.MultiSelect = false;
			this.checkListPrinters.UseCompatibleStateImageBehavior = false;
			this.checkListPrinters.View = System.Windows.Forms.View.Details;
			this.checkListPrinters.Dock = DockStyle.Fill;
			this.checkListPrinters.TabIndex = 2;
			this.checkListPrinters.ColumnClick += CheckListPrinters_ColumnClick;
			this.checkListPrinters.ItemCheck += CheckListPrinters_ItemCheck;
			this.checkListPrinters.ItemChecked += CheckListPrinters_ItemChecked;
			this.checkListPrinters.SelectedIndexChanged += CheckListPrinters_SelectedIndexChanged;
			// 
			// buttonProperties
			// 
			this.buttonProperties.Name = "buttonProperties";
			resources.ApplyResources(this.buttonProperties, "buttonProperties");
			this.buttonProperties.Size = new Size(100, 22);
			this.buttonProperties.TabIndex = 0;
			this.buttonProperties.Click += ButtonProperties_Click;
			// 
			// buttonRefresh
			// 
			resources.ApplyResources(this.buttonRefresh, "buttonRefresh");
			this.buttonRefresh.Name = "buttonRefresh";
			this.buttonRefresh.Click += ButtonRefresh_Click;
			this.buttonRefresh.Size = buttonProperties.Size;
			this.buttonRefresh.TabIndex = 2;
			//
			// flowLayoutPanelPrinterButtons
			//
			this.flowLayoutPanelPrinterButtons.Name = "flowLayoutPanelMainButtons";
			this.flowLayoutPanelPrinterButtons.FlowDirection = FlowDirection.RightToLeft;
			this.flowLayoutPanelPrinterButtons.Controls.Add(buttonProperties);
			this.flowLayoutPanelPrinterButtons.Controls.Add(buttonRefresh);
			this.flowLayoutPanelPrinterButtons.AutoSize = true;
			this.flowLayoutPanelPrinterButtons.Dock = DockStyle.Fill;
			// 
			// radioButtonAll
			// 
			resources.ApplyResources(this.radioButtonAll, "radioButtonAll");
			this.radioButtonAll.Name = "radioButtonAll";
			this.radioButtonAll.AutoSize = true;
			this.radioButtonAll.Location = new Point(40, 52);
			this.radioButtonAll.TabIndex = 2;
			// 
			// radioButtonOnlyMain
			// 
			resources.ApplyResources(this.radioButtonOnlyMain, "radioButtonOnlyMain");
			this.radioButtonOnlyMain.Checked = true;
			this.radioButtonOnlyMain.Name = "radioButtonOnlyMain";
			this.radioButtonOnlyMain.TabIndex = 1;
			this.radioButtonOnlyMain.TabStop = true;
			this.radioButtonOnlyMain.CheckedChanged += RadioButtonOnlyMain_CheckedChanged;
			this.radioButtonOnlyMain.AutoSize = true;
			this.radioButtonOnlyMain.Location = new Point(40, 34);
			// 
			// checkPrintImage
			// 
			this.checkPrintImage.Name = "checkPrintImage";
			resources.ApplyResources(this.checkPrintImage, "checkPrintImage");
			this.checkPrintImage.Checked = true;
			this.checkPrintImage.CheckState = System.Windows.Forms.CheckState.Checked;
			this.checkPrintImage.Location = new Point(16, 16);
			this.checkPrintImage.Size = new Size(152, 24);
			this.checkPrintImage.TabIndex = 0;
			this.checkPrintImage.CheckedChanged += CheckBoxPrintImage_CheckedChanged;
			// 
			// checkBoxEform
			// 
			this.checkBoxEform.Name = "checkBoxEform";
			resources.ApplyResources(this.checkBoxEform, "checkBoxEform");
			this.checkBoxEform.Checked = true;
			this.checkBoxEform.CheckState = System.Windows.Forms.CheckState.Checked;
			this.checkBoxEform.Location = new Point(200, 16);
			this.checkBoxEform.Size = new Size(144, 24);
			this.checkBoxEform.TabIndex = 3;
			this.checkBoxEform.CheckedChanged += CheckBoxEform_CheckedChanged;
			// 
			// typeBox
			// 
			resources.ApplyResources(this.typeBox, "typeBox");
			this.typeBox.Name = "typeBox";
			this.toolTip.SetToolTip(this.typeBox, resources.GetString("typeBox.ToolTip"));
			this.typeBox.MouseMove += TypeBox_MouseMove;
			this.typeBox.Location = new Point(checkBoxEform.Left, checkBoxEform.Bottom);
			this.typeBox.Size = new Size(185, 53);
			this.typeBox.TabIndex = 14;
			// 
			// groupBoxDocument
			// 
			this.groupBoxDocument.Name = "groupBoxDocument";
			resources.ApplyResources(this.groupBoxDocument, "groupBoxDocument");
			this.groupBoxDocument.TabStop = false;
			this.groupBoxDocument.TabIndex = 0;
			this.groupBoxDocument.Dock = DockStyle.Fill;
			this.groupBoxDocument.Controls.Add(this.radioButtonAll);
			this.groupBoxDocument.Controls.Add(this.radioButtonOnlyMain);
			this.groupBoxDocument.Controls.Add(this.checkPrintImage);
			this.groupBoxDocument.Controls.Add(this.checkBoxEform);
			this.groupBoxDocument.Controls.Add(this.typeBox);
			// 
			// imageListOrintation
			// 
			this.imageListOrintation.ImageStream = (ImageListStreamer)resources.GetObject("imageListOrintation.ImageStream");
			this.imageListOrintation.TransparentColor = System.Drawing.Color.Transparent;
			this.imageListOrintation.Images.SetKeyName(0, "portrait");
			this.imageListOrintation.Images.SetKeyName(1, "landscape");
			this.imageListOrintation.Images.SetKeyName(2, "auto");
			// 
			// pictureBoxOrientation
			// 
			this.pictureBoxOrientation.Name = "pictureBoxOrientation";
			this.pictureBoxOrientation.TabStop = false;
			this.pictureBoxOrientation.TabIndex = 3;
			this.pictureBoxOrientation.Image = imageListOrintation.Images["auto"];
			this.pictureBoxOrientation.Size = new Size(32, 32);
			this.pictureBoxOrientation.Location = new Point(16, 24);
			// 
			// autoRButton
			// 
			this.radioButtonAutoOrientation.Name = "radioButtonAutoOrientation";
			resources.ApplyResources(this.radioButtonAutoOrientation, "radioButtonAutoOrientation");
			this.radioButtonAutoOrientation.AutoSize = true;
			this.radioButtonAutoOrientation.Location = new Point(pictureBoxOrientation.Right + 10, 16);
			this.radioButtonAutoOrientation.TabIndex = 0;
			this.radioButtonAutoOrientation.Checked = true;
			this.radioButtonAutoOrientation.CheckedChanged += RadioButtonAutoOrientation_CheckedChanged;
			// 
			// bookRButton
			// 
			resources.ApplyResources(this.radioButtonPortrait, "radioButtonPortrait");
			this.radioButtonPortrait.Name = "radioButtonPortrait";
			this.radioButtonPortrait.TabIndex = 1;
			this.radioButtonPortrait.Location = new Point(radioButtonAutoOrientation.Left, radioButtonAutoOrientation.Bottom - 5);
			this.radioButtonPortrait.AutoSize = true;
			this.radioButtonPortrait.Margin = new Padding();
			this.radioButtonPortrait.CheckedChanged += RadioButtonPortrait_CheckedChanged;
			// 
			// albumRButton
			// 
			this.radioButtonLandscape.Name = "radioButtonLandscape";
			resources.ApplyResources(this.radioButtonLandscape, "radioButtonLandscape");
			this.radioButtonLandscape.AutoSize = true;
			this.radioButtonLandscape.Margin = new Padding();
			this.radioButtonLandscape.Location = new Point(radioButtonPortrait.Left, radioButtonPortrait.Bottom - 5);
			this.radioButtonLandscape.TabIndex = 2;
			this.radioButtonLandscape.CheckedChanged += RadioButtonLandscape_CheckedChanged;
			this.pictureBoxOrientation.Top = (radioButtonAutoOrientation.Top + radioButtonLandscape.Bottom) / 2 - pictureBoxOrientation.Height / 2;
			// 
			// groupBoxOrientation
			// 
			this.groupBoxOrientation.Name = "groupBoxOrientation";
			resources.ApplyResources(this.groupBoxOrientation, "groupBoxOrientation");
			this.groupBoxOrientation.TabIndex = 0;
			this.groupBoxOrientation.AutoSize = true;
			this.groupBoxOrientation.AutoSizeMode = AutoSizeMode.GrowAndShrink;
			this.groupBoxOrientation.TabStop = false;
			this.groupBoxOrientation.Padding = new Padding();
			this.groupBoxOrientation.Dock = DockStyle.Fill;
			this.groupBoxOrientation.Controls.Add(this.pictureBoxOrientation);
			this.groupBoxOrientation.Controls.Add(this.radioButtonAutoOrientation);
			this.groupBoxOrientation.Controls.Add(this.radioButtonPortrait);
			this.groupBoxOrientation.Controls.Add(this.radioButtonLandscape);
			// 
			// originalRButton
			// 
			this.radioButtonOriginal.Name = "radioButtonOriginal";
			resources.ApplyResources(this.radioButtonOriginal, "radioButtonOriginal");
			this.radioButtonOriginal.AutoSize = true;
			this.radioButtonOriginal.Location = new Point(13, 16);
			this.radioButtonOriginal.TabIndex = 0;
			this.radioButtonOriginal.CheckedChanged += RadioButtonOriginal_CheckedChanged;
			// 
			// fitRButton
			// 
			resources.ApplyResources(this.radioButtonFit, "radioButtonFit");
			this.radioButtonFit.Name = "radioButtonFit";
			this.radioButtonFit.AutoSize = true;
			this.radioButtonFit.Location = new Point(radioButtonOriginal.Left, radioButtonOriginal.Bottom - 5);
			this.radioButtonFit.TabIndex = 1;
			this.radioButtonFit.CheckedChanged += RadioButtonFit_CheckedChanged;
			// 
			// groupBoxZoom
			// 
			this.groupBoxFit.Name = "groupBoxZoom";
			resources.ApplyResources(this.groupBoxFit, "groupBoxZoom");
			this.groupBoxFit.TabStop = false;
			this.groupBoxFit.TabIndex = 1;
			this.groupBoxFit.AutoSize = true;
			this.groupBoxFit.AutoSizeMode = AutoSizeMode.GrowAndShrink;
			this.groupBoxFit.Dock = DockStyle.Fill;
			this.groupBoxFit.Controls.Add(this.radioButtonOriginal);
			this.groupBoxFit.Controls.Add(this.radioButtonFit);
			// 
			// rbAllPages
			// 
			this.radioButtonAllPages.Name = "radioButtonAllPages";
			resources.ApplyResources(this.radioButtonAllPages, "radioButtonAllPages");
			this.radioButtonAllPages.AutoSize = true;
			this.radioButtonAllPages.Location = new Point(13, 16);
			this.radioButtonAllPages.Checked = true;
			this.radioButtonAllPages.TabStop = true;
			this.radioButtonAllPages.TabIndex = 0;
			this.radioButtonAllPages.CheckedChanged += SelectAllPagesIfNecessary;
			// 
			// rbSelectedPages
			// 
			this.radioButtonSelectedPages.Name = "radioButtonSelectedPages";
			resources.ApplyResources(this.radioButtonSelectedPages, "radioButtonSelectedPages");
			this.radioButtonSelectedPages.Location = new Point(radioButtonAllPages.Left, radioButtonAllPages.Bottom - 5);
			this.radioButtonSelectedPages.AutoSize = true;
			this.radioButtonSelectedPages.TabIndex = 1;
			//
			// panelSelectionMultiple
			//
			this.panelSelectionMultiple.Name = "panelSelectionMultiple";
			this.panelSelectionMultiple.ShowButtonPagesSelectedMultipleApply = false;
			this.panelSelectionMultiple.TextBoxSize = new Size(70, 17);
			this.panelSelectionMultiple.Location = new Point(radioButtonSelectedPages.Right, radioButtonSelectedPages.Top);
			this.panelSelectionMultiple.BeforeSelectedMultiple += (o, e) => canEnd = false;
			this.panelSelectionMultiple.AfterSetTextBoxPagesMulipleSelectedText += SetupUIAfterPagesSelected;
			// 
			// groupBoxPages
			// 
			this.groupBoxPages.Name = "groupBoxPages";
			resources.ApplyResources(this.groupBoxPages, "groupBoxPages");
			this.groupBoxPages.Dock = DockStyle.Fill;
			this.groupBoxPages.AutoSize = true;
			this.groupBoxPages.AutoSizeMode = AutoSizeMode.GrowAndShrink;
			this.groupBoxPages.TabIndex = 0;
			this.groupBoxPages.TabStop = false;
			this.groupBoxPages.Controls.Add(this.radioButtonSelectedPages);
			this.groupBoxPages.Controls.Add(this.panelSelectionMultiple);
			this.groupBoxPages.Controls.Add(this.radioButtonAllPages);
			// 
			// radioButtonPrintAreaFragment
			// 
			this.radioButtonPrintAreaFragment.Name = "radioButtonPrintAreaFragment";
			this.radioButtonPrintAreaFragment.Text = resources.GetString("printAreaSelectionName");
			this.radioButtonPrintAreaFragment.AutoSize = true;
			this.radioButtonPrintAreaFragment.Location = new Point(13, 16);
			this.radioButtonPrintAreaFragment.TabIndex = 0;
			this.radioButtonPrintAreaFragment.CheckedChanged += (o, e) =>
			{
				imagePreviewStateCurrent.PrintArea = radioButtonPrintAreaFragment.Checked ? PrintArea.Selection : PrintArea.Page;
				SavePreviewStateAndUpdateView();//PrestartSetupPrintPreview();
			};
			// 
			// radioButtotPrintAreaPage
			// 
			this.radioButtotPrintAreaPage.Name = "radioButtotPrintAreaPage";
			this.radioButtotPrintAreaPage.Text = resources.GetString("printAreaPageName");
			this.radioButtotPrintAreaPage.AutoSize = true;
			this.radioButtotPrintAreaPage.Location = new Point(radioButtonPrintAreaFragment.Left, radioButtonPrintAreaFragment.Bottom - 5);
			this.radioButtotPrintAreaPage.TabIndex = 1;
			// 
			// groupBoxPrintArea
			// 
			this.groupBoxPrintArea.Name = "groupBoxPrintArea";
			this.groupBoxPrintArea.Text = resources.GetString("printAreaName");
			this.groupBoxPrintArea.TabStop = false;
			this.groupBoxPrintArea.TabIndex = 0;
			this.groupBoxPrintArea.Dock = DockStyle.Fill;
			this.groupBoxPrintArea.AutoSize = true;
			this.groupBoxPrintArea.AutoSizeMode = AutoSizeMode.GrowAndShrink;
			this.groupBoxPrintArea.Controls.Add(this.radioButtonPrintAreaFragment);
			this.groupBoxPrintArea.Controls.Add(this.radioButtotPrintAreaPage);
			// 
			// numericUpDownCopy
			// 
			resources.ApplyResources(this.numericUpDownCopy, "numericUpDownCopy");
			this.numericUpDownCopy.Maximum = 99;
			this.numericUpDownCopy.Minimum = 1;
			this.numericUpDownCopy.Name = "numericUpDownCopy";
			this.numericUpDownCopy.Value = 1;
			this.numericUpDownCopy.BorderStyle = BorderStyle.FixedSingle;
			this.numericUpDownCopy.Location = new Point(122, 14);
			this.numericUpDownCopy.Size = new Size(40, 20);
			this.numericUpDownCopy.TabIndex = 1;
			// 
			// labelCopiesNumber
			// 
			this.labelCopiesNumber.Name = "labelCopiesNumber";
			resources.ApplyResources(this.labelCopiesNumber, "labelCopiesNumber");
			this.labelCopiesNumber.AutoSize = true;
			this.labelCopiesNumber.Location = new Point(16, 16);
			this.labelCopiesNumber.Size = new Size(93, 13);
			this.labelCopiesNumber.TabIndex = 0;
			// 
			// groupBoxCopy
			// 
			this.groupBoxCopy.Name = "groupBoxCopy";
			resources.ApplyResources(this.groupBoxCopy, "groupBoxCopy");
			this.groupBoxCopy.TabStop = false;
			this.groupBoxCopy.TabIndex = 0;
			this.groupBoxCopy.AutoSize = true;
			this.groupBoxCopy.Dock = DockStyle.Fill;
			this.groupBoxCopy.AutoSizeMode = AutoSizeMode.GrowAndShrink;
			this.groupBoxCopy.Controls.Add(this.numericUpDownCopy);
			this.groupBoxCopy.Controls.Add(this.labelCopiesNumber);
			// 
			// annotationCheck
			// 
			this.checkBoxTiffAnnotations.Name = "checkBoxTiffAnnotations";
			resources.ApplyResources(this.checkBoxTiffAnnotations, "checkBoxTiffAnnotations");
			this.checkBoxTiffAnnotations.Checked = true;
			this.checkBoxTiffAnnotations.CheckState = System.Windows.Forms.CheckState.Checked;
			this.checkBoxTiffAnnotations.Location = new Point(24, 14);
			this.checkBoxTiffAnnotations.Size = new Size(136, 16);
			this.checkBoxTiffAnnotations.TabIndex = 0;
			this.checkBoxTiffAnnotations.CheckedChanged += TiffAnnotationCheck_CheckedChanged;
			// 
			// groupBoxCopy
			// 
			this.groupBoxTiffAnnotations.Name = "groupBoxTiffAnnotations";
			resources.ApplyResources(this.groupBoxTiffAnnotations, "groupBoxTiffAnnotations");
			this.groupBoxTiffAnnotations.TabStop = false;
			this.groupBoxTiffAnnotations.TabIndex = 0;
			this.groupBoxTiffAnnotations.AutoSize = true;
			this.groupBoxTiffAnnotations.Dock = DockStyle.Fill;
			this.groupBoxTiffAnnotations.AutoSizeMode = AutoSizeMode.GrowAndShrink;
			this.groupBoxTiffAnnotations.Controls.Add(this.checkBoxTiffAnnotations);
			//
			// buttonPreview
			//
			this.buttonPreview.Name = "buttonPreview";
			resources.ApplyResources(this.buttonPreview, "buttonPreview");
			this.buttonPreview.AutoSize = true;
			this.buttonPreview.Dock = DockStyle.Fill;
			this.buttonPreview.Click += StartPrintPreview;
			// 
			// checkBoxAlwaysShow
			// 
			this.checkBoxAlwaysShow.Name = "checkBoxAlwaysShow";
			resources.ApplyResources(this.checkBoxAlwaysShow, "checkBoxAlwaysShow");
			this.checkBoxAlwaysShow.Checked = true;
			this.checkBoxAlwaysShow.CheckState = System.Windows.Forms.CheckState.Checked;
			this.checkBoxAlwaysShow.AutoSize = true;
			this.checkBoxAlwaysShow.TabIndex = 3;
			this.checkBoxAlwaysShow.CheckedChanged += CheckBoxAlwaysShow_CheckedChanged;
			// 
			// newWindowDocumentButton
			// 
			this.newWindowDocumentButton.Name = "newWindowDocumentButton";
			this.newWindowDocumentButton.TabStop = false;
			this.newWindowDocumentButton.UseMnemonic = false;
			this.newWindowDocumentButton.UseVisualStyleBackColor = true;
			//this.newWindowDocumentButton.ImageIndex = 0;
			//this.newWindowDocumentButton.TabIndex = 4;
			//
			// flowLayoutPanelNewWindow"
			//
			this.flowLayoutPanelNewWindow.Name = "flowLayoutPanelNewWindow";
			this.flowLayoutPanelNewWindow.FlowDirection = FlowDirection.LeftToRight;
			this.flowLayoutPanelNewWindow.Controls.Add(newWindowDocumentButton);
			this.flowLayoutPanelNewWindow.AutoSize = true;
			this.flowLayoutPanelNewWindow.Dock = DockStyle.Fill;
			// 
			// buttonCancel
			// 
			this.buttonCancel.Name = "buttonCancel";
			resources.ApplyResources(this.buttonCancel, "buttonCancel");
			this.buttonCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
			this.buttonCancel.Size = new Size(75, 22);
			this.buttonCancel.TabIndex = 1;
			this.buttonCancel.Click += ButtonCancel_Click;
			// 
			// buttonOK
			// 
			this.buttonOK.Name = "buttonOK";
			resources.ApplyResources(this.buttonOK, "buttonOK");
			this.buttonOK.Enabled = false;
			this.buttonOK.Size = buttonCancel.Size;
			this.buttonOK.TabIndex = 0;
			this.buttonOK.Text = "OK";
			this.buttonOK.Click += ButtonOK_Click;
			//
			// flowLayoutPanelMainButtons
			//
			this.flowLayoutPanelMainButtons.Name = "flowLayoutPanelMainButtons";
			this.flowLayoutPanelMainButtons.FlowDirection = FlowDirection.RightToLeft;
			this.flowLayoutPanelMainButtons.Controls.Add(buttonCancel);
			this.flowLayoutPanelMainButtons.Controls.Add(buttonOK);
			this.flowLayoutPanelMainButtons.AutoSize = true;
			this.flowLayoutPanelMainButtons.Dock = DockStyle.Fill;
			//
			// tableLayoutPanelControls
			//
			var i = 0;
			this.tableLayoutPanelControls.Name = "tableLayoutPanelControls";
			resources.ApplyResources(this.tableLayoutPanelControls, "tableLayoutPanelControls");

			this.tableLayoutPanelControls.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
			this.tableLayoutPanelControls.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
			
			this.tableLayoutPanelControls.RowStyles.Add(new RowStyle(SizeType.AutoSize, 0));
			this.tableLayoutPanelControls.Controls.Add(this.labelDocumentName, 0, i++);
			this.tableLayoutPanelControls.SetColumnSpan(this.labelDocumentName, 2);

			this.tableLayoutPanelControls.RowStyles.Add(new RowStyle(SizeType.AutoSize, 0));
			this.tableLayoutPanelControls.Controls.Add(this.labelPrintersName, 0, i++);
			this.tableLayoutPanelControls.SetColumnSpan(this.labelPrintersName, 2);

			this.tableLayoutPanelControls.RowStyles.Add(new RowStyle(SizeType.Percent, 20));
			this.tableLayoutPanelControls.Controls.Add(this.checkListPrinters, 0, i++);
			this.tableLayoutPanelControls.SetColumnSpan(this.checkListPrinters, 2);

			this.tableLayoutPanelControls.RowStyles.Add(new RowStyle(SizeType.AutoSize, 0));
			this.tableLayoutPanelControls.Controls.Add(this.flowLayoutPanelPrinterButtons, 0, i++);
			this.tableLayoutPanelControls.SetColumnSpan(this.flowLayoutPanelPrinterButtons, 2);

			this.tableLayoutPanelControls.RowStyles.Add(new RowStyle(SizeType.AutoSize, 0));
			this.tableLayoutPanelControls.Controls.Add(this.groupBoxOrientation, 0, i);
			this.tableLayoutPanelControls.Controls.Add(this.groupBoxFit, 1, i++);

			this.tableLayoutPanelControls.RowStyles.Add(new RowStyle(SizeType.AutoSize, 0));
			if (printContentMode == PrintContentMode.Image)
			{
				this.tableLayoutPanelControls.Controls.Add(this.groupBoxPages, 0, i);
				this.tableLayoutPanelControls.Controls.Add(this.groupBoxPrintArea, 1, i++);
			}
			else
			{
				this.tableLayoutPanelControls.Controls.Add(this.groupBoxDocument, 0, i++);
				this.tableLayoutPanelControls.SetColumnSpan(this.groupBoxDocument, 2);
			}

			this.tableLayoutPanelControls.RowStyles.Add(new RowStyle(SizeType.AutoSize, 0));
			this.tableLayoutPanelControls.Controls.Add(this.groupBoxCopy, 0, i);
			if (printContentMode == PrintContentMode.EForm)
			{
				this.tableLayoutPanelControls.SetColumnSpan(this.groupBoxCopy, 2);
				i++;
			}
			else
			{
				this.tableLayoutPanelControls.Controls.Add(this.groupBoxTiffAnnotations, 1, i++);
			}

			if (printContentMode == PrintContentMode.Image)
			{
				this.tableLayoutPanelControls.RowStyles.Add(new RowStyle(SizeType.Percent, 5));
				this.tableLayoutPanelControls.Controls.Add(this.buttonPreview, 0, i++);
				this.tableLayoutPanelControls.SetColumnSpan(this.buttonPreview, 2);
			}

			this.tableLayoutPanelControls.RowStyles.Add(new RowStyle(SizeType.AutoSize, 0));
			this.tableLayoutPanelControls.Controls.Add(this.checkBoxAlwaysShow, 0, i++);
			this.tableLayoutPanelControls.SetColumnSpan(this.checkBoxAlwaysShow, 2);

			this.tableLayoutPanelControls.RowStyles.Add(new RowStyle(SizeType.AutoSize, 0));
			this.tableLayoutPanelControls.Controls.Add(this.flowLayoutPanelNewWindow, 0, i);
			this.tableLayoutPanelControls.Controls.Add(this.flowLayoutPanelMainButtons, 1, i++);

			this.tableLayoutPanelControls.Size = sizeControls;
			this.tableLayoutPanelControls.TabIndex = 0;
			// 
			// toolTip
			// 
			this.toolTip.AutoPopDelay = 5000;
			this.toolTip.InitialDelay = 50;
			this.toolTip.ReshowDelay = 100;
			//
			// editor
			//
			this.editor.Size = sizeEditor;
			this.editor.Location = new Point(tableLayoutPanelControls.Right, 0);
			this.editor.TabIndex = 1;
			this.editor.Visible = false;
			this.editor.GetBitmapForPrint = GetBitmapForPrint;

			// 
			// DocPrintDialog
			// 
			this.Name = "DocPrintDialog";
			resources.ApplyResources(this, "$this");
			this.AcceptButton = this.buttonOK;
			this.CancelButton = this.buttonCancel;
			this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
			this.KeyPreview = true;
			this.KeyUp += DocPrintDialog_KeyUp;
			this.MaximizeBox = false;
			this.MinimizeBox = false;
			this.AutoScaleBaseSize = new Size(5, 13);
			this.StartPosition = FormStartPosition.CenterScreen;
			this.AutoSize = true;
			this.AutoSizeMode = AutoSizeMode.GrowAndShrink;
			this.Activated += DocPrintDialog_Activated;
			this.Load += DocPrintDialog_Load;
			this.Controls.Add(this.tableLayoutPanelControls);
			this.Controls.Add(this.editor);
			this.FormClosing += (o, e) => Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: DocPrintDialog is closing");
		}

		#endregion
	}
}