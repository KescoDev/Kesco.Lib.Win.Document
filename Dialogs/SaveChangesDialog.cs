using Kesco.Lib.Win.Document.Extentions;

using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Kesco.Lib.Win.Document.Dialogs
{
	public partial class SaveChangesDialog : FreeDialog
	{
		private readonly System.ComponentModel.IContainer components = null;
		private readonly System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(SaveChangesDialog));

		private readonly bool _readOnly;
		private readonly DocumentEnvironment.ActionBefore _act;
		private readonly int _docId;
		private readonly Options.Folder _options;
		private readonly bool _canOpenCopy = true;

		private readonly Button buttonOk = new Button();
		private readonly Button buttonCancel = new Button();
		private readonly RadioButton radioButSave = new RadioButton();
		private readonly RadioButton radioButDontSave = new RadioButton();
		private readonly CheckBox chBoxOpenCopy = new CheckBox();
		private readonly Label readOnlyWarnlabel = new Label();
		private readonly RadioButton radioButActCopy = new RadioButton();
		private readonly RadioButton radioButActOrig = new RadioButton();
		private readonly Panel panel2 = new Panel();
		private readonly Panel panel1 = new Panel();
		private readonly Label savingLabel = new Label();
		private readonly Timer savingLabelTimer = new Timer() { Interval = 500 };
		private readonly Label abortedLabel = new Label();
		private readonly Button buttonAbortedOk = new Button();

		public DelPartDialogResult Result { get; private set; }

		public Task<bool> SaveTask { get; set; }
		public Task<bool> NotSaveTask { get; set; }
		public Task<bool> NotSaveAndShowCopyTask { get; set; }

		public SaveChangesDialog(bool readOnly, DocumentEnvironment.ActionBefore act, int docId, Options.Folder opts, bool canOpenCopy = true)
		{
			this._readOnly = readOnly;
			this._act = act;
			this._docId = docId;
			this._options = opts;
			this._canOpenCopy = canOpenCopy;

			InitializeComponent();
		}

		public void ForceSaving()
		{
			this.Activated += SavingProcess;
		}

		private void InitializeComponent()
		{
			this.panel2.SuspendLayout();
			this.panel1.SuspendLayout();
			this.SuspendLayout();
			//
			// savingLabel
			//
			this.savingLabel.Text = resources.GetString("savingProcessIndication");
			this.savingLabel.TextAlign = ContentAlignment.MiddleCenter;
			this.savingLabel.Visible = false;
			this.savingLabel.Dock = DockStyle.Fill;
			this.savingLabel.BorderStyle = BorderStyle.None;
			//
			// savingLabelTimer
			// 
			this.savingLabelTimer.Tick += (o, e) => 
				savingLabel.Visible = !savingLabel.Visible;
			//
			// abortedLabel
			//
			this.abortedLabel.Text = resources.GetString("operationAbortedIndication");
			this.abortedLabel.TextAlign = ContentAlignment.MiddleCenter;
			this.abortedLabel.Visible = false;
			this.abortedLabel.Dock = DockStyle.Fill;
			this.abortedLabel.BorderStyle = BorderStyle.None;
			// 
			// buttonAbortedOk
			// 
			this.buttonAbortedOk.Name = "buttonAbortedOk";
			this.buttonAbortedOk.Visible = false;
			this.buttonAbortedOk.UseVisualStyleBackColor = true;
			this.buttonAbortedOk.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
			this.buttonAbortedOk.Location = new Point(220, 129);
			this.buttonAbortedOk.Size = new Size(90, 26);
			this.buttonAbortedOk.TabIndex = 4;
			this.buttonAbortedOk.Text = "OK";
			this.buttonAbortedOk.Click += (o, e) =>
			{
				this.DialogResult = DialogResult.No;
				Close();
			};
			// 
			// buttonOk
			// 
			this.buttonOk.Name = "buttonOk";
			this.buttonOk.UseVisualStyleBackColor = true;
			this.buttonOk.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
			this.buttonOk.Location = new Point(150, 129);
			this.buttonOk.Size = new Size(90, 26);
			this.buttonOk.TabIndex = 4;
			this.buttonOk.Text = "OK";
			this.buttonOk.Click += SavingProcess;
			// 
			// buttonCancel
			// 
			this.buttonCancel.Name = "buttonCancel";
			this.buttonCancel.Text = resources.GetString("buttonCancelText");
			this.buttonCancel.DialogResult = DialogResult.Cancel;
			this.buttonCancel.UseVisualStyleBackColor = true;
			this.buttonCancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
			this.buttonCancel.Location = new Point(buttonOk.Right + 10, 129);
			this.buttonCancel.Size = new Size(90, 26);
			this.buttonCancel.TabIndex = 5;
			// 
			// radioButSave
			// 
			this.radioButSave.Name = "radioButSave";
			this.radioButSave.Checked = true;
			this.radioButSave.TabStop = true;
			this.radioButSave.UseVisualStyleBackColor = true;
			this.radioButSave.AutoSize = true;
			this.radioButSave.Location = new Point(3, 0);
			this.radioButSave.TabIndex = 0;
			// 
			// radioButDontSave
			// 
			this.radioButDontSave.Name = "radioButDontSave";
			this.radioButDontSave.Text = resources.GetString("radioButDontSaveText");
			this.radioButDontSave.UseVisualStyleBackColor = true;
			this.radioButDontSave.AutoSize = true;
			this.radioButDontSave.Location = new Point(3, 16);
			this.radioButDontSave.TabIndex = 1;
			// 
			// chBoxOpenCopy
			// 
			this.chBoxOpenCopy.Name = "chBoxOpenCopy";
			this.chBoxOpenCopy.Text = resources.GetString("chBoxOpenCopyText");
			this.chBoxOpenCopy.UseVisualStyleBackColor = true;
			this.chBoxOpenCopy.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
			this.chBoxOpenCopy.AutoSize = true;
			this.chBoxOpenCopy.Enabled = false;
			this.chBoxOpenCopy.Location = new Point(63, 102);
			this.chBoxOpenCopy.TabIndex = 3;
			// 
			// readOnlyWarnlabel
			// 
			this.readOnlyWarnlabel.Name = "readOnlyWarnlabel";
			this.readOnlyWarnlabel.Text = resources.GetString("readOnlyWarnlabelText");
			this.readOnlyWarnlabel.Location = new Point(17, 6);
			this.readOnlyWarnlabel.Size = new Size(311, 17);
			this.readOnlyWarnlabel.TabIndex = 0;
			// 
			// radioButActCopy
			// 
			this.radioButActCopy.Name = "radioButActCopy";
			this.radioButActCopy.UseVisualStyleBackColor = true;
			this.radioButActCopy.AutoSize = true;
			this.radioButActCopy.Enabled = false;
			this.radioButActCopy.Location = new Point(9, 21);
			this.radioButActCopy.TabIndex = 1;
			// 
			// radioButActOrig
			// 
			this.radioButActOrig.Name = "radioButActOrig";
			this.radioButActOrig.Checked = true;
			this.radioButActOrig.TabStop = true;
			this.radioButActOrig.UseVisualStyleBackColor = true;
			this.radioButActOrig.AutoSize = true;
			this.radioButActOrig.Enabled = false;
			this.radioButActOrig.Location = new Point(9, 3);
			this.radioButActOrig.TabIndex = 0;
			// 
			// panel2
			// 
			this.panel2.Name = "panel2";
			this.panel2.Location = new Point(36, 60);
			this.panel2.Size = new Size(315, 37);
			this.panel2.TabIndex = 2;
			this.panel2.Controls.Add(this.radioButActOrig);
			this.panel2.Controls.Add(this.radioButActCopy);
			// 
			// panel1
			// 
			this.panel1.Name = "panel1";
			this.panel1.Location = new Point(20, 24);
			this.panel1.Size = new Size(334, 33);
			this.panel1.TabIndex = 1;
			this.panel1.Controls.Add(this.radioButSave);
			this.panel1.Controls.Add(this.radioButDontSave);
			// 
			// SaveChangesDialog
			// 
			this.Name = "SaveChangesDialog";
			this.CancelButton = this.buttonCancel;
			this.AutoScaleMode = AutoScaleMode.Font;
			this.AutoScaleDimensions = new Size(6, 13);
			this.ClientSize = new Size(355, 163);
			this.StartPosition = FormStartPosition.CenterParent;
			this.Controls.Add(this.panel1);
			this.Controls.Add(this.panel2);
			this.Controls.Add(this.readOnlyWarnlabel);
			if (_canOpenCopy)
			{
				this.Controls.Add(this.chBoxOpenCopy);
			}
			this.Controls.Add(this.buttonCancel);
			this.Controls.Add(this.buttonOk);
			this.Controls.Add(this.buttonAbortedOk);
			this.Controls.Add(this.savingLabel);
			this.Controls.Add(this.abortedLabel);
			this.FormBorderStyle = FormBorderStyle.FixedDialog;
			this.KeyPreview = true;
			this.MaximizeBox = false;
			this.MinimizeBox = false;
			this.TopMost = true;
			this.FormClosed += SaveChangesDialog_FormClosed;
			this.Load += SaveChangesDialog_Load;
			this.panel2.ResumeLayout(false);
			this.panel2.PerformLayout();
			this.panel1.ResumeLayout(false);
			this.panel1.PerformLayout();
			this.ResumeLayout(false);
			this.PerformLayout();
		}

		private void SaveChangesDialog_Load(object sender, EventArgs e)
		{
			string opt;
			opt = _options?.LoadStringOption("ChangeOrig", radioButSave.Checked.ToString());
			radioButSave.Checked = Convert.ToBoolean(opt);
			radioButDontSave.Checked = !radioButSave.Checked;
			radioButActOrig.Enabled = radioButActCopy.Enabled = radioButDontSave.Checked;

			opt = _options?.LoadStringOption("SaveOrig", radioButActOrig.Checked.ToString());
			radioButActOrig.Checked = Convert.ToBoolean(opt);
			radioButActCopy.Checked = !radioButActOrig.Checked;
			chBoxOpenCopy.Enabled = radioButActCopy.Checked;

			if(!_readOnly)
			{
				readOnlyWarnlabel.Visible = false;

				int delta = panel1.Location.Y - readOnlyWarnlabel.Location.Y;
				panel1.Location = new Point(panel1.Location.X, panel1.Location.Y - delta);
				panel2.Location = new Point(panel2.Location.X, panel2.Location.Y - delta);
				chBoxOpenCopy.Location = new Point(chBoxOpenCopy.Location.X, chBoxOpenCopy.Location.Y - delta);
			}
			else
			{
				radioButSave.Checked = radioButSave.Enabled = false;
				radioButDontSave.Checked = true;
				radioButActOrig.Enabled = radioButActCopy.Enabled = radioButDontSave.Checked;
				readOnlyWarnlabel.Text = DocumentEnvironment.StringResources.GetString("DocControl_ReadOnlyFile");
			}

			if(_act == DocumentEnvironment.ActionBefore.None || _act == DocumentEnvironment.ActionBefore.LeaveFile || _act == DocumentEnvironment.ActionBefore.DelPart || _act == DocumentEnvironment.ActionBefore.DelPartAfterSave)
			{
				panel2.Visible = false;

				int delta = chBoxOpenCopy.Location.Y - panel2.Location.Y;
				chBoxOpenCopy.Location = new Point(chBoxOpenCopy.Location.X, chBoxOpenCopy.Location.Y - delta);
				chBoxOpenCopy.Enabled = radioButDontSave.Checked;
			}
			//else if (_act == Environment.ActionBefore.Save)
			//    chBoxOpenCopy.Visible = false;

			opt = _options?.LoadStringOption("OpenCopy", chBoxOpenCopy.Checked.ToString());
			chBoxOpenCopy.Checked = 
				_canOpenCopy &&
				Convert.ToBoolean(opt) && 
				chBoxOpenCopy.Visible && 
				chBoxOpenCopy.Enabled &&
				(panel2.Visible && radioButActCopy.Checked || !panel2.Visible && radioButDontSave.Checked);

			string file = (_docId > 0 ? DocumentEnvironment.StringResources.GetString("Document") : DocumentEnvironment.StringResources.GetString("File")).ToLower();
			radioButDontSave.Text += file;

			this.Text = StringResources.DocControl_image_NeedSave_Message1;
			switch(_act)
			{
				case DocumentEnvironment.ActionBefore.None:
				case DocumentEnvironment.ActionBefore.LeaveFile:
					radioButSave.Text = StringResources.SaveChangesDialog_Change + StringResources.SaveChangesDialog_Source + file;
					break;
				case DocumentEnvironment.ActionBefore.Save:
				case DocumentEnvironment.ActionBefore.SavePart:
					radioButSave.Text = StringResources.SaveChangesDialog_SaveToArchive + StringResources.SaveChangesDialog_Changed + StringResources.SaveChangesDialog_Source + file;
					radioButActOrig.Text = StringResources.SaveChangesDialog_SaveToArchive + StringResources.SaveChangesDialog_Source + file;
					radioButActCopy.Text = StringResources.SaveChangesDialog_SaveToArchive + StringResources.SaveChangesDialog_ChangesCopy;
					break;
				case DocumentEnvironment.ActionBefore.Print:
					radioButSave.Text = StringResources.SaveChangesDialog_Print + StringResources.SaveChangesDialog_Changed + StringResources.SaveChangesDialog_Source + file;
					radioButActOrig.Text = StringResources.SaveChangesDialog_Print + StringResources.SaveChangesDialog_Source + file;
					radioButActCopy.Text = StringResources.SaveChangesDialog_Print + StringResources.SaveChangesDialog_ChangesCopy;
					break;
				case DocumentEnvironment.ActionBefore.SendFaxAndMail:
					radioButSave.Text = StringResources.SaveChangesDialog_SendMail + StringResources.SaveChangesDialog_Changed + StringResources.SaveChangesDialog_Source + file;
					radioButActOrig.Text = StringResources.SaveChangesDialog_SendMail + StringResources.SaveChangesDialog_Source + file;
					radioButActCopy.Text = StringResources.SaveChangesDialog_SendMail + StringResources.SaveChangesDialog_ChangesCopy;
					break;
				case DocumentEnvironment.ActionBefore.DelPart:
					radioButSave.Text = StringResources.SaveChangesDialog_DeleteInSource + (_docId > 0 ? StringResources.SaveChangesDialog_Doc1 : StringResources.SaveChangesDialog_File1);
					string[] ss = StringResources.DocControl_DelPartQuery.Split(' ');
					this.Text = ss[0] + " " + ss[1];
					break;
				case DocumentEnvironment.ActionBefore.DelPartAfterSave:
					radioButSave.Text = StringResources.SaveChangesDialog_DeleteInSource + (_docId > 0 ? StringResources.SaveChangesDialog_Doc1 : StringResources.SaveChangesDialog_File1);
					radioButActOrig.Text = StringResources.SaveChangesDialog_SaveToArchive + StringResources.SaveChangesDialog_Source + file;
					radioButActCopy.Text = StringResources.SaveChangesDialog_SaveToArchive + StringResources.SaveChangesDialog_ChangesCopy;
					this.Text = StringResources.DocControl_DelPartQuery_1.Substring(0, StringResources.DocControl_DelPartQuery_1.Length - 5) + "?";
					break;
			}

			this.radioButDontSave.CheckedChanged += RadioButDontSave_CheckedChanged;
			this.radioButActCopy.CheckedChanged += RadioButActCopy_CheckedChanged;
		}
		
		private void RadioButDontSave_CheckedChanged(object sender, EventArgs e)
		{
			radioButActOrig.Enabled = radioButActCopy.Enabled = radioButDontSave.Checked;
			radioButActOrig.Checked = true;

			if(!panel2.Visible)
			{
				chBoxOpenCopy.Enabled = radioButDontSave.Checked;
				chBoxOpenCopy.Checked = false;
			}
		}

		private void RadioButActCopy_CheckedChanged(object sender, EventArgs e)
		{
			chBoxOpenCopy.Enabled = radioButActCopy.Checked;
			chBoxOpenCopy.Checked = false;
		}

		private void SaveChangesDialog_FormClosed(object sender, FormClosedEventArgs e)
		{
			//if(e.CloseReason != CloseReason.UserClosing)
			//    return;
			if(DialogResult == DialogResult.Yes)
				SaveOptions();

			if(radioButSave.Checked)
				Result = DelPartDialogResult.Yes;
			else //if(radioButDontSave.Checked)
			{
				Result = DelPartDialogResult.No;
				if(radioButActCopy.Visible && radioButActCopy.Checked)
					Result = DelPartDialogResult.CreateCopy;
				if(chBoxOpenCopy.Visible && chBoxOpenCopy.Checked)
					Result = DelPartDialogResult.ShowCopy;
			}
		}

		public void SaveOptions()
		{
			if (_options is not null)
			{
				_options.Option("ChangeOrig").Value = radioButSave.Checked.ToString();
				_options.Option("SaveOrig").Value = radioButActOrig.Checked.ToString();
				_options.Option("OpenCopy").Value = chBoxOpenCopy.Checked.ToString();

				_options.Save();
			}
		}

		private void SavingProcess(object _, EventArgs __)
		{
			var saveChangesTask =
				radioButSave.Checked && SaveTask is not null ? SaveTask :
				chBoxOpenCopy.Checked && NotSaveAndShowCopyTask is not null ? NotSaveAndShowCopyTask :
				radioButDontSave.Checked && NotSaveTask is not null ? NotSaveTask :
				new Task<bool>(() => true);

			panel1.Visible = false;
			panel2.Visible = false;
			chBoxOpenCopy.Visible = false;
			buttonCancel.Visible = false;
			buttonOk.Visible = false;
			savingLabel.Visible = true;
			this.ControlBox = false;
			this.Cursor = Cursors.WaitCursor;
			savingLabelTimer.Start();

			saveChangesTask.ContinueWith(t =>
			{
				this.SafeThreadInvoke(() =>
				{
					savingLabelTimer.Stop();
					savingLabelTimer.Dispose();

					if (t.Result)
					{
						this.DialogResult = DialogResult.Yes;
						Close();
					}
					else
					{
						this.Cursor = Cursors.Default;
						savingLabel.Visible = false;
						abortedLabel.Visible = true;
						buttonAbortedOk.Visible = true;
					}
				});
			});

			saveChangesTask.Start();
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
	}

	public enum DelPartDialogResult
	{
		None,
		Yes,
		No,
		CreateCopy,
		ShowCopy
	}
}