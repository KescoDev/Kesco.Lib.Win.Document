using System;
using System.Drawing;
using System.Windows.Forms;

namespace Kesco.Lib.Win.Document.Search.Dialogs
{
	public partial class ТипФайлаИзображенияSearchForm : BaseSearchForm
	{
		private FlowLayoutPanel panel;
		private CheckBox checkBoxTIFF;
		private CheckBox checkBoxPDF;

		/// <summary>
		/// Required designer variable.
		/// </summary>
		private System.ComponentModel.IContainer components = null;

		public ТипФайлаИзображенияSearchForm()
		{
			InitializeComponent();
		}

		private void InitializeComponent()
		{
			this.panel = new FlowLayoutPanel();
			this.checkBoxTIFF = new CheckBox();
			this.checkBoxPDF = new CheckBox();
			this.SuspendLayout();
			// 
			// checkBoxTIFF
			// 
			this.checkBoxTIFF.Name = "checkBoxTIFF";
			this.checkBoxTIFF.Text = "TIFF";
			this.checkBoxTIFF.Padding = new Padding(10, 0, 10, 0);
			this.checkBoxTIFF.AutoSize = true;
			this.checkBoxTIFF.CheckedChanged += new EventHandler(this.checkBoxTIFF_CheckedChanged);
			// 
			// checkBoxPDF
			// 
			this.checkBoxPDF.Name = "checkBoxPDF";
			this.checkBoxPDF.Text = "PDF";
			this.checkBoxPDF.Padding = new Padding(10, 0, 10, 0);
			this.checkBoxPDF.AutoSize = true;
			this.checkBoxPDF.CheckedChanged += new EventHandler(this.checkBoxPDF_CheckedChanged);
			// 
			// ТипФайлаИзображения
			// 
			this.panel.FlowDirection = FlowDirection.TopDown;
			this.panel.Dock = DockStyle.Fill;
			this.panel.TabIndex = 0;
			this.Controls.Add(panel);
			this.panel.Controls.Add(this.checkBoxTIFF);
			this.panel.Controls.Add(this.checkBoxPDF);
			this.Name = "ТипФайлаИзображенияSearchForm";
			SetSizes();
			this.AutoSize = true;
			this.ResumeLayout(false);
			this.PerformLayout();
		}

		/// <summary>
		/// Clean up any resources being used.
		/// </summary>
		/// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
		protected override void Dispose(bool disposing)
		{
			if (disposing && (components != null))
			{
				components.Dispose();
			}
			base.Dispose(disposing);
		}

		private void SetSizes()
		{
			var tiffSize = checkBoxTIFF.Size;
			var pdfSize = checkBoxPDF.Size;

			var panelHeight = (int)((tiffSize.Height + pdfSize.Height) * 1.25);
			var panelWidth = tiffSize.Width;

			if (pdfSize.Width > panelWidth)
			{
				panelWidth = pdfSize.Width;
			}

			panelWidth = (int)(panelWidth * 1.2);
			panel.ClientSize = new Size(panelWidth, panelHeight);
			this.ClientSize = new Size((int)(panel.Width * 1.25), (int)(panel.Height * 1.25) + this.PanelBottomSize.Height);
		}

		private void checkBoxPDF_CheckedChanged(object sender, EventArgs e)
		{
			if (!checkBoxPDF.Checked)
			{
				checkBoxTIFF.Checked = true;
			}
		}

		private void checkBoxTIFF_CheckedChanged(object sender, EventArgs e)
		{
			if (!checkBoxTIFF.Checked)
			{
				checkBoxPDF.Checked = true;
			}
		}

		protected override void FillElement()
		{
			int val = 0;
			if (checkBoxTIFF.Checked)
				val += 1;
			if (checkBoxPDF.Checked)
				val += 2;
			elOption.SetAttribute("value", val.ToString());
		}

		protected override void FillForm()
		{
			if (!int.TryParse(elOption.GetAttribute("value"), out int val))
				val = 0;

			checkBoxPDF.Checked = val > 1;
			checkBoxTIFF.Checked = val % 2 == 1;
		}
	}
}