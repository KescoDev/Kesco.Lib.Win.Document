using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Kesco.Lib.Win.Document.Select
{
	public partial class SelectSignEmployeeDialog : Form
	{
		private Data.Temp.Objects.SignType signType;

		public Data.Temp.Objects.Employee Employee4 { get; private set; }

		/// <summary>
		/// удалить из работы, после подписания
		/// </summary>
		public bool RemoveFromWork { get; private set; }

		public bool SendMessage
		{
			get
			{
				CheckBox ckb = null;
				foreach(var contr in tableLayoutPanel.Controls)
					if(contr is CheckBox)
					{
						ckb = contr as CheckBox;
						break;
					}
				if(ckb != null)
					return ckb.Checked;
				return false;
			}
		}

		public SelectSignEmployeeDialog(List<Data.Temp.Objects.Employee> replacementEmployees, Data.Temp.Objects.SignType sign)
		{
			InitializeComponent();
			signType = sign;

			tableLayoutPanel.GrowStyle = TableLayoutPanelGrowStyle.AddRows;
			tableLayoutPanel.RowCount = replacementEmployees.Count + 2 + (sign == Data.Temp.Objects.SignType.firstSign? 0 : 1) + (sign == Data.Temp.Objects.SignType.cancelSign || sign == Data.Temp.Objects.SignType.finalSign? 1:0);

			int startButtonIdx = 0;
			if(sign != Data.Temp.Objects.SignType.firstSign)
			{
				Width += 120;
				AddSignLabel(signType);
				startButtonIdx = 1;
			}
			else
			{
				pictureBox.Hide();
				Controls.Remove(pictureBox);
			}

			if(DocumentEnvironment.CurCultureInfo.TwoLetterISOLanguageName.Equals("ru"))
				replacementEmployees = replacementEmployees.OrderBy(x => x.ShortName).ToList();
			else
				replacementEmployees = replacementEmployees.OrderBy(x => x.ShortEngName).ToList();


			AddButton(startButtonIdx, DocumentEnvironment.CurEmp);
			AddButton(startButtonIdx + 1, DocumentEnvironment.CurEmp, true);
			bool fa = true;
			for(int idx = 0; idx < replacementEmployees.Count; idx++)
			{
				if(replacementEmployees[idx].ID != DocumentEnvironment.CurEmp.ID)
					AddButton(idx + startButtonIdx + (fa ? 0 : 1), replacementEmployees[idx]);
				else
					fa = true;
			}

			AddCancelButton(startButtonIdx + replacementEmployees.Count + 1);
			AddCheckBox(startButtonIdx + replacementEmployees.Count + 2);
			//if(sign == Data.Temp.Objects.SignType.cancelSign || sign == Data.Temp.Objects.SignType.finalSign)
			//	AddCheckBox2(startButtonIdx + replacementEmployees.Count + 2);

			ClientSize = new Size(tableLayoutPanel.Width, tableLayoutPanel.Height + 10);
			MinimumSize = Size;
		}

		private void AddButton(int row, Data.Temp.Objects.Employee employee, bool remove = false)
		{
			string employeeName = DocumentEnvironment.CurCultureInfo.TwoLetterISOLanguageName.Equals("ru") ? employee.ShortName : employee.ShortEngName;

			Button btn = new Button();
			btn.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top | AnchorStyles.Bottom;
			btn.BackColor = SystemColors.Control;
			btn.DialogResult = DialogResult.OK;
			btn.Margin = new Padding(0);
			btn.Tag = employee;
			if(remove)
				btn.Click += btn_remove_Click;
			else
				btn.Click += btn_Click;

			string signText = DocumentEnvironment.StringResources.GetString("msgSign");
			string andText = DocumentEnvironment.StringResources.GetString("And");
			string removeText = DocumentEnvironment.StringResources.GetString("Removefromwork");
			string asText = DocumentEnvironment.StringResources.GetString("msgAs");
			btn.Text = signText + (remove ? " " + andText + " " + removeText : "") + (DocumentEnvironment.CurEmp.Equals(employee) ? "" : string.Format(" {0} [{1}]", asText, employeeName));

			tableLayoutPanel.Controls.Add(btn, 0, row);
		}

		private void btn_Click(object sender, EventArgs e)
		{
			var btn = (Button)sender;
			Employee4 = (Data.Temp.Objects.Employee)btn.Tag;

			if(signType == Data.Temp.Objects.SignType.firstSign)
				return;
			CheckBox ckb = tableLayoutPanel.GetControlFromPosition(0, tableLayoutPanel.RowCount - 1) as CheckBox;
			if(ckb != null)
			if(DocumentEnvironment.UserSettings.MessageOnEndSign != ckb.Checked)
			{
				DocumentEnvironment.UserSettings.MessageOnEndSign = ckb.Checked;
				DocumentEnvironment.UserSettings.Save();
			}
		}

		private void btn_remove_Click(object sender, EventArgs e)
		{
			btn_Click(sender, e);
			RemoveFromWork = true;
		}

		private void AddSignLabel(Data.Temp.Objects.SignType signtype)
		{
			TableLayoutPanel tlp = new TableLayoutPanel();
			tlp.AutoSize = true;
			tlp.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top | AnchorStyles.Bottom;
			tlp.ColumnCount = 2;
			tlp.Dock = DockStyle.Fill;
			tlp.Margin = new Padding(0);
			tlp.RowCount = 1;
			tlp.RowStyles.Add(new RowStyle(SizeType.AutoSize));
			tlp.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
			tlp.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
			tlp.Controls.Add(pictureBox, 0, 0);

			Controls.Remove(pictureBox);

			Label label = new Label();
			label.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top | AnchorStyles.Bottom;
			label.AutoSize = false;
			label.Margin = new Padding(0);
			switch(signType)
			{
				case Data.Temp.Objects.SignType.finalSign:
					label.Text = DocumentEnvironment.StringResources.GetString("msgFinishSign");
					break;
				case Data.Temp.Objects.SignType.cancelSign:
					label.Text = DocumentEnvironment.StringResources.GetString("msgCancelSign");
					break;
			}

			tableLayoutPanel.Controls.Add(tlp, 0, 0);
			tlp.Controls.Add(label, 1, 0);

			// Следующий код проверяет, поместился ли тект в label'е, и, если нет, увеличивает label'у высоту
			using(Graphics g = Graphics.FromHwnd(label.Handle))
			{
				SizeF size = g.MeasureString(label.Text, label.Font, label.Width);
				if(size.Height > label.Height)
					label.Height = (int)size.Height + 1;
			}
		}

		private void AddCancelButton(int row)
		{
			Button cancel = new Button();
			cancel.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top | AnchorStyles.Bottom;
			cancel.BackColor = SystemColors.Control;
			cancel.DialogResult = DialogResult.Cancel;
			cancel.Margin = new Padding(0);
			cancel.Text = DocumentEnvironment.StringResources.GetString("Cancel");

			tableLayoutPanel.Controls.Add(cancel, 0, row);
			this.CancelButton = cancel;
		}

		private void AddCheckBox(int row)
		{
			CheckBox sendMessage = new CheckBox();
			sendMessage.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top | AnchorStyles.Bottom;
			sendMessage.Checked = DocumentEnvironment.UserSettings.MessageOnEndSign;

			switch(signType)
			{
				case Data.Temp.Objects.SignType.firstSign:
					sendMessage.Text = DocumentEnvironment.StringResources.GetString("msgSend");
					break;
				case Data.Temp.Objects.SignType.finalSign:
					sendMessage.Text = DocumentEnvironment.StringResources.GetString("msgSendFinishMsg");
					break;
				case Data.Temp.Objects.SignType.cancelSign:
					sendMessage.Text = DocumentEnvironment.StringResources.GetString("msgSendCancelMsg");
					break;
			}
			tableLayoutPanel.Controls.Add(sendMessage, 0, row);
		}

		private void AddCheckBox2(int row)
		{
			CheckBox remove = new CheckBox();
			remove.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top | AnchorStyles.Bottom;
			remove.Checked = DocumentEnvironment.UserSettings.DeleteConfirm;
			remove.Text = DocumentEnvironment.StringResources.GetString("Removefromwork");
		
			tableLayoutPanel.Controls.Add(remove, 0, row);
		}
	}
}