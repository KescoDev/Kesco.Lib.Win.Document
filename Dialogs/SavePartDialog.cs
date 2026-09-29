using Kesco.Lib.Win.DocumentImageEditor.Models;
using Kesco.Lib.Win.DocumentImageEditor.Tools;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows.Forms;

namespace Kesco.Lib.Win.Document.Dialogs
{
	public class SavePartDialog : FreeDialog
	{
		private static readonly ComponentResourceManager resources = new ComponentResourceManager(typeof(SavePartDialog));
		private readonly static string numericName = resources.GetString("numericName");
		private readonly static string fromName = resources.GetString("fromName");
		private readonly static string toName = resources.GetString("toName");
		private readonly static string freeInputName = resources.GetString("freeInputName");
		private readonly static string cancelName = resources.GetString("cancelName");
		private readonly static string dialogTitleName = resources.GetString("dialogTitleName");

		private readonly ImageModel imageModel;
		private int firstPage = 1;
		private int lastPage = 1;

		private readonly TableLayoutPanel tableLayoutPanelMain = new TableLayoutPanel();
		private readonly FlowLayoutPanel flowLayoutPanelButtons = new FlowLayoutPanel();
		private readonly RadioButton radioButtonNumeric = new RadioButton();
		private readonly RadioButton radioButtonFreeInput = new RadioButton();
		private readonly Button buttonOK = new Button();
		private readonly Button buttonCancel = new Button();
		private readonly Label labelNumeric = new Label();
		private readonly Label labelFreeInput = new Label();
		private readonly Label labelFrom = new Label();
		private readonly Label labelTo = new Label();
		private readonly NumericUpDown numericFirst = new NumericUpDown();
		private readonly NumericUpDown numericLast = new NumericUpDown();
		private readonly PanelSelectionMultiple panelSelectionMultiple = new PanelSelectionMultiple();

		public SavePartDialog(ImageModel im)
		{
			imageModel = im.BuildUnsafeCopy(BuildCopySettings.Simple);
			SetupInitialPages();
			imageModel.SelectedMultiplePagesChanged += CheckSavingPermission;
			imageModel.ChosenPagesChanged += panelSelectionMultiple.SetTextBoxPagesMulipleSelectedTextSafeThread;
			imageModel.SelectedMultiplePagesChanged += panelSelectionMultiple.SetTextBoxPagesMulipleSelectedTextSafeThread;
			panelSelectionMultiple.ImageModelCurrent = imageModel;
			panelSelectionMultiple.SetTextBoxPagesMulipleSelectedTextSafeThread();
			
			InitializeComponent();

			radioButtonFreeInput.Checked = imageModel.IsSelectedMultiple;
			radioButtonNumeric.Checked = !radioButtonFreeInput.Checked;

			CheckSavingPermission();
		}

		public bool Delete { get; set; }

		/// <summary>
		///   Clean up any resources being used.
		/// </summary>
		protected override void Dispose(bool disposing)
		{
			imageModel.SelectedMultiplePagesChanged -= CheckSavingPermission;
			imageModel.ChosenPagesChanged -= panelSelectionMultiple.SetTextBoxPagesMulipleSelectedTextSafeThread;
			imageModel.SelectedMultiplePagesChanged -= panelSelectionMultiple.SetTextBoxPagesMulipleSelectedTextSafeThread;
			base.Dispose(disposing);
		}

		private void InitializeComponent()
		{
			//
			// radioButtonNumeric
			//
			this.radioButtonNumeric.Name = "radioButtonNumeric";
			this.radioButtonNumeric.AutoSize = true;
			this.radioButtonNumeric.Margin = new Padding(10);
			this.radioButtonNumeric.CheckedChanged += SetNumericValues;
			//
			// labelNumeric
			//
			this.labelNumeric.Name = "labelNumericName";
			this.labelNumeric.Text = numericName;
			this.labelNumeric.AutoSize = true;
			this.labelNumeric.Margin = new Padding(0, 10, 0, 10);
			this.labelNumeric.Click += (o, e) => radioButtonNumeric.Checked = true;
			// 
			// labelFrom
			// 
			this.labelFrom.Name = "labelFrom";
			this.labelFrom.FlatStyle = FlatStyle.System;
			this.labelFrom.Text = fromName;
			this.labelFrom.AutoSize = true;
			this.labelFrom.Margin = new Padding(0, 10, 0, 10);
			//
			// numericFirst
			//
			this.numericFirst.Name = "numericFirst";
			this.numericFirst.AutoSize = true;
			this.numericFirst.Margin = new Padding(10);
			this.numericFirst.Minimum = 1;
			this.numericFirst.Maximum = imageModel.PagesChosenCount;
			this.numericFirst.Value = firstPage;
			this.numericFirst.ValueChanged += SetSelectedMultiplePagesByNumericChanged;
			this.numericFirst.KeyUp += SetSelectedMultiplePagesByNumericChanged;
			// 
			// labelTo
			// 
			this.labelTo.Name = "labelTo";
			this.labelTo.FlatStyle = FlatStyle.System;
			this.labelTo.Text = toName;
			this.labelTo.AutoSize = true;
			this.labelTo.Margin = new Padding(0, 10, 0, 10);
			//
			// numericLast
			//
			this.numericLast.Name = "numericLast";
			this.numericLast.AutoSize = true;
			this.numericLast.Margin = new Padding(10);
			this.numericLast.Minimum = 1;
			this.numericLast.Maximum = imageModel.PagesChosenCount;
			this.numericLast.Value = lastPage;
			this.numericLast.ValueChanged += SetSelectedMultiplePagesByNumericChanged;
			this.numericLast.KeyUp += SetSelectedMultiplePagesByNumericChanged;
			//
			// radioButtonFreeInput
			//
			this.radioButtonFreeInput.Name = "radioButtonFreeInput";
			this.radioButtonFreeInput.AutoSize = true;
			this.radioButtonFreeInput.Margin = new Padding(10);
			//
			// labelFreeInput
			//
			this.labelFreeInput.Name = "labelFreeInput";
			this.labelFreeInput.AutoSize = true;
			this.labelFreeInput.Text = freeInputName;
			this.labelFreeInput.Margin = new Padding(0, 10, 0, 10);
			this.labelFreeInput.Click += (o, e) => radioButtonFreeInput.Checked = true;
						//
			// panelSelectionMultiple
			//
			this.panelSelectionMultiple.Name = "panelSelectionMultiple";
			this.panelSelectionMultiple.Margin = new Padding(10);
			this.panelSelectionMultiple.EnabledChanged += (o, e) => panelSelectionMultiple.BorderStyle = 
				panelSelectionMultiple.Enabled ? BorderStyle.None : BorderStyle.FixedSingle;
			// 
			// buttonOK
			// 
			this.buttonOK.Name = "buttonOK";
			this.buttonOK.Text = "OK";
			this.buttonOK.AutoSize = true;
			this.buttonOK.Margin = new Padding(10);
			this.buttonOK.Click += ButtonOK_Click;
			// 
			// buttonCancel
			// 
			this.buttonCancel.Name = "buttonCancel";
			this.buttonCancel.Text = cancelName;
			this.buttonCancel.Margin = new Padding(10);
			this.buttonCancel.DialogResult = DialogResult.Cancel;
			this.buttonCancel.Click += ButtonCancel_Click;

			this.flowLayoutPanelButtons.AutoSize = true;
			this.flowLayoutPanelButtons.Margin = new Padding();
			this.flowLayoutPanelButtons.Dock = DockStyle.Fill;
			this.flowLayoutPanelButtons.FlowDirection = FlowDirection.RightToLeft;
			this.flowLayoutPanelButtons.Controls.Add(this.buttonCancel);
			this.flowLayoutPanelButtons.Controls.Add(this.buttonOK);

			this.tableLayoutPanelMain.AutoSize = true;
			this.tableLayoutPanelMain.Dock = DockStyle.Fill;
			this.tableLayoutPanelMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
			this.tableLayoutPanelMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
			this.tableLayoutPanelMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));

			var i = 0;

			this.tableLayoutPanelMain.Controls.Add(radioButtonNumeric, 0, i);
			this.tableLayoutPanelMain.Controls.Add(labelNumeric, 1, i);
			this.tableLayoutPanelMain.Controls.Add(labelFrom, 2, i);
			this.tableLayoutPanelMain.Controls.Add(numericFirst, 3, i);
			this.tableLayoutPanelMain.Controls.Add(labelTo, 4, i);
			this.tableLayoutPanelMain.Controls.Add(numericLast, 5, i);
			this.tableLayoutPanelMain.Controls.Add(radioButtonFreeInput, 0, ++i);
			this.tableLayoutPanelMain.Controls.Add(labelFreeInput, 1, i);
			this.tableLayoutPanelMain.Controls.Add(panelSelectionMultiple, 3, i);
			this.tableLayoutPanelMain.SetColumnSpan(panelSelectionMultiple, 3);
			this.tableLayoutPanelMain.Controls.Add(flowLayoutPanelButtons, 3, ++i);
			this.tableLayoutPanelMain.SetColumnSpan(flowLayoutPanelButtons,3);
			// 
			// SavePartDialog
			// 
			this.Name = "SavePartDialog";
			this.Text = dialogTitleName;
			this.AcceptButton = this.buttonOK;
			this.CancelButton = this.buttonCancel;
			this.AutoSize = true;
			this.AutoSizeMode = AutoSizeMode.GrowAndShrink;
			this.FormBorderStyle = FormBorderStyle.FixedSingle;
			this.MaximizeBox = false;
			this.MinimizeBox = false;
			this.ShowIcon = false;
			this.Controls.Add(this.tableLayoutPanelMain);
		}

		private void SetupInitialPages()
		{
			if (imageModel is not null && !imageModel.IsSelectedMultiple)
			{
				var cp = imageModel.GetPageModelCurrent();
				var number = cp is null ? 1 : cp.PageNumberSorted + 1;
				firstPage = number;
				lastPage = number;
			}
		}

		private void CheckSavingPermission(object _ = null, EventArgs __ = null) => buttonOK.Enabled = 
			imageModel.IsSelectedMultiple && imageModel.PagesSelectedMultiple.Count < imageModel.PagesChosenCount;

		private void SetNumericValues(object o, EventArgs e)
		{
			if (radioButtonNumeric.Checked)
			{
				numericFirst.Value = firstPage;
				numericLast.Value = lastPage;
				SetSelectedMultiplePagesByNumericChanged(null, null);
			}

			panelSelectionMultiple.Enabled = radioButtonFreeInput.Checked;
			numericFirst.Enabled = !radioButtonFreeInput.Checked;
			numericLast.Enabled = !radioButtonFreeInput.Checked;
		}

		private void SetSelectedMultiplePagesByNumericChanged(object o, EventArgs e)
		{
			if (numericFirst.Value > numericLast.Value)
			{
				if (o == numericFirst)
				{
					numericLast.Value = numericFirst.Value;
				}
				else if (o == numericLast)
				{
					numericFirst.Value = numericLast.Value;
				}
			}

			firstPage = (int)numericFirst.Value;
			lastPage = (int)numericLast.Value;

			if (
				imageModel is not null &&
				imageModel.GetSortedPages().ToList() is List<PageModel> pagesSorted && pagesSorted.Any())
			{
				for (var i = 0; i < pagesSorted.Count; i++)
				{
					var pm = pagesSorted[i];
					pm.IsSelectedMultiple = i >= firstPage - 1 && i <= lastPage - 1;
				}
			}
		}

		private void ButtonOK_Click(object sender, EventArgs e)
		{
			if (radioButtonFreeInput.Checked)
			{
				panelSelectionMultiple.SelectMultiplePagesSafeThread();
				CheckSavingPermission();
			}

			End(DialogResult.OK);
		}

		private void ButtonCancel_Click(object sender, EventArgs e) => End(DialogResult.Cancel);
	}
}