using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Kesco.Lib.Win.Data.DALC.Documents.Search.Image.SpreadOut;

namespace Kesco.Lib.Win.Document.Search.Dialogs
{
	//форма выбора способа отправки изображения документа для поиска
	public class SpreadOutHowSearchForm : BaseSearchForm
	{
		private FlowLayoutPanel panel;
		private CheckBox checkBoxEmailed;
		private CheckBox checkBoxDownloaded;
		private CheckBox checkBoxPrinted;
		private CheckBox checkBoxFaxed;
		private Transport transport = 0;

		public SpreadOutHowSearchForm()
		{
			InitializeComponent();
		}

		private void InitializeComponent()
		{
			var resources = new ComponentResourceManager(typeof(SpreadOutHowSearchForm));
			this.panel = new FlowLayoutPanel();
			this.checkBoxEmailed = new CheckBox();
			this.checkBoxDownloaded = new CheckBox();
			this.checkBoxPrinted = new CheckBox();
			this.checkBoxFaxed = new CheckBox();
			this.SuspendLayout();
			// 
			// checkBoxEmailed
			// 
			this.checkBoxEmailed.Name = "checkBoxEmailed";
			this.checkBoxEmailed.Text = resources.GetString("Emailed");
			this.checkBoxEmailed.Padding = new Padding(10, 0, 10, 0);
			this.checkBoxEmailed.AutoSize = true;
			this.checkBoxEmailed.CheckedChanged += new EventHandler(checkBoxEmailed_CheckedChanged);
			// 
			// checkBoxDownloaded
			// 
			this.checkBoxDownloaded.Name = "checkBoxDownloaded";
			this.checkBoxDownloaded.Text = resources.GetString("Downloaded");
			this.checkBoxDownloaded.Padding = new Padding(10, 0, 10, 0);
			this.checkBoxDownloaded.AutoSize = true;
			this.checkBoxDownloaded.CheckedChanged += new EventHandler(checkBoxDownloaded_CheckedChanged);
			// 
			// checkBoxPrinted
			// 
			this.checkBoxPrinted.Name = "checkBoxPrinted";
			this.checkBoxPrinted.Text = resources.GetString("Printed");
			this.checkBoxPrinted.Padding = new Padding(10, 0, 10, 0);
			this.checkBoxPrinted.AutoSize = true;
			this.checkBoxPrinted.CheckedChanged += new EventHandler(checkBoxPrinted_CheckedChanged);
			// 
			// checkBoxFaxed
			// 
			this.checkBoxFaxed.Name = "checkBoxFaxed";
			this.checkBoxFaxed.Text = resources.GetString("Faxed");
			this.checkBoxFaxed.Padding = new Padding(10, 0, 10, 0);
			this.checkBoxFaxed.AutoSize = true;
			this.checkBoxFaxed.CheckedChanged += new EventHandler(checkBoxFaxed_CheckedChanged);
			// 
			// SpreadOutHowSearchForm
			// 
			this.panel.FlowDirection = FlowDirection.TopDown;
			this.panel.Dock = DockStyle.Fill;
			this.Controls.Add(panel);
			this.panel.Controls.Add(this.checkBoxEmailed);
			this.panel.Controls.Add(this.checkBoxDownloaded);
			this.panel.Controls.Add(this.checkBoxPrinted);
			this.panel.Controls.Add(this.checkBoxFaxed);
			this.Name = "SpreadOutHowSearchForm";
			SetSizes();
			this.AutoSize = true;
			this.ResumeLayout(false);
			this.PerformLayout();
		}

		protected override void Dispose(bool disposing)
		{
			base.Dispose(disposing);
		}

		private void SetSizes()
		{
			var emailedSize = checkBoxEmailed.Size;
			var downloadSize = checkBoxDownloaded.Size;
			var printedSize = checkBoxPrinted.Size;
			var faxedSize = checkBoxFaxed.Size;

			var panelHeight = (int)((emailedSize.Height + downloadSize.Height + printedSize.Height + faxedSize.Height) * 1.25);
			var panelWidth = emailedSize.Width;

			if (downloadSize.Width > panelWidth)
			{
				panelWidth = downloadSize.Width;
			}

			if (printedSize.Width > panelWidth)
			{
				panelWidth = printedSize.Width;
			}

			if (faxedSize.Width > panelWidth)
			{
				panelWidth = faxedSize.Width;
			}

			panelWidth = (int)(panelWidth * 1.2);
			panel.ClientSize = new Size(panelWidth, panelHeight);
			this.ClientSize = new Size((int)(panel.Width * 1.25), (int)(panel.Height * 1.25) + this.PanelBottomSize.Height);
		}

		private void checkBoxDownloaded_CheckedChanged(object sender, EventArgs e)
		{
			if (checkBoxDownloaded.Checked)
			{
				transport |= Transport.Downloaded;
			}
			else
			{
				transport ^= Transport.Downloaded;
			}
		}

		private void checkBoxEmailed_CheckedChanged(object sender, EventArgs e)
		{
			if (checkBoxEmailed.Checked)
			{
				transport |= Transport.Emailed;
			}
			else
			{
				transport ^= Transport.Emailed;
			}
		}

		private void checkBoxPrinted_CheckedChanged(object sender, EventArgs e)
		{
			if (checkBoxPrinted.Checked)
			{
				transport |= Transport.Printed;
			}
			else
			{
				transport ^= Transport.Printed;
			}
		}

		private void checkBoxFaxed_CheckedChanged(object sender, EventArgs e)
		{
			if (checkBoxFaxed.Checked)
			{
				transport |= Transport.Faxed;
			}
			else
			{
				transport ^= Transport.Faxed;
			}
		}

		protected override void FillElement()
		{
			elOption.SetAttribute("value", $"{(int)transport}");
		}

		protected override void FillForm()
		{
			int.TryParse(elOption.GetAttribute("value"), out int val);
			transport = (Transport)val;

			checkBoxEmailed.Checked = transport.HasFlag(Transport.Emailed);
			checkBoxDownloaded.Checked = transport.HasFlag(Transport.Downloaded);
			checkBoxPrinted.Checked = transport.HasFlag(Transport.Printed);
			checkBoxFaxed.Checked = transport.HasFlag(Transport.Faxed);
		}
	}
}