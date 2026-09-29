using System.Drawing;
using System.Windows.Forms;

using static Microsoft.WindowsAPICodePack.Shell.PropertySystem.SystemProperties.System;

namespace Kesco.Lib.Win.Document.PropertiesDialogs
{
	/// <summary>
	/// Summary description for PropertiesImageDialog.
	/// </summary>
	public partial class PropertiesImageDialog : Kesco.Lib.Win.FreeDialog
	{
		/// <summary>
		/// Clean up any resources being used.
		/// </summary>
		protected override void Dispose( bool disposing )
		{
			if( disposing )
			{
				if(components != null)
				{
					components.Dispose();
				}
			}
			base.Dispose( disposing );
		}

		#region Windows Form Designer generated code
		/// <summary>
		/// Required method for Designer support - do not modify
		/// the contents of this method with the code editor.
		/// </summary>
		private void InitializeComponent()
		{
			System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(PropertiesImageDialog));
			this.label0 = new System.Windows.Forms.Label();
			this.labelFF = new System.Windows.Forms.Label();
			this.labelFS = new System.Windows.Forms.Label();
			this.buttonOK = new System.Windows.Forms.Button();
			this.labelName = new System.Windows.Forms.Label();
			this.labelFormat = new System.Windows.Forms.Label();
			this.labelSize = new System.Windows.Forms.Label();
			this.labelPageSize = new System.Windows.Forms.Label();
			this.label4 = new System.Windows.Forms.Label();
			this.label5 = new System.Windows.Forms.Label();
			this.labelPR = new System.Windows.Forms.Label();
			this.labelPageFormat = new System.Windows.Forms.Label();
			this.labelResolution = new System.Windows.Forms.Label();
			this.labelPageCount = new System.Windows.Forms.Label();
			this.labelPC = new System.Windows.Forms.Label();
			this.descr = new System.Windows.Forms.TextBox();
			this.label7 = new System.Windows.Forms.Label();
			this.buttonCancel = new System.Windows.Forms.Button();
			this.tableLayoutPanel1 = new System.Windows.Forms.TableLayoutPanel();
			this.labelScanDate = new System.Windows.Forms.Label();
			this.scanDate = new System.Windows.Forms.Label();
			this.label1 = new System.Windows.Forms.Label();
			this.labelPage = new System.Windows.Forms.Label();
			this.tableLayoutPanel1.SuspendLayout();
			this.SuspendLayout();
			// 
			// label0
			// 
			resources.ApplyResources(this.label0, "label0");
			this.label0.Name = "label0";
			// 
			// labelFF
			// 
			resources.ApplyResources(this.labelFF, "labelFF");
			this.labelFF.Name = "labelFF";
			// 
			// labelFS
			// 
			resources.ApplyResources(this.labelFS, "labelFS");
			this.labelFS.Name = "labelFS";
			// 
			// labelName
			// 
			resources.ApplyResources(this.labelName, "labelName");
			this.labelName.Name = "labelName";
			// 
			// labelFormat
			// 
			resources.ApplyResources(this.labelFormat, "labelFormat");
			this.labelFormat.Name = "labelFormat";
			// 
			// labelSize
			// 
			resources.ApplyResources(this.labelSize, "labelSize");
			this.labelSize.Name = "labelSize";
			// 
			// labelPageSize
			// 
			resources.ApplyResources(this.labelPageSize, "labelPageSize");
			this.labelPageSize.Name = "labelPageSize";
			// 
			// label4
			// 
			resources.ApplyResources(this.label4, "label4");
			this.label4.Name = "label4";
			// 
			// label5
			// 
			resources.ApplyResources(this.label5, "label5");
			this.label5.Name = "label5";
			// 
			// labelPR
			// 
			resources.ApplyResources(this.labelPR, "labelPR");
			this.labelPR.Name = "labelPR";
			// 
			// labelPageFormat
			// 
			resources.ApplyResources(this.labelPageFormat, "labelPageFormat");
			this.labelPageFormat.Name = "labelPageFormat";
			// 
			// labelResolution
			// 
			resources.ApplyResources(this.labelResolution, "labelResolution");
			this.labelResolution.Name = "labelResolution";
			// 
			// labelPageCount
			// 
			resources.ApplyResources(this.labelPageCount, "labelPageCount");
			this.labelPageCount.Name = "labelPageCount";
			// 
			// labelPC
			// 
			resources.ApplyResources(this.labelPC, "labelPC");
			this.labelPC.Name = "labelPC";
			// 
			// descr
			// 
			this.tableLayoutPanel1.SetColumnSpan(this.descr, 2);
			resources.ApplyResources(this.descr, "descr");
			this.descr.Name = "descr";
			// 
			// label7
			// 
			this.label7.FlatStyle = System.Windows.Forms.FlatStyle.System;
			resources.ApplyResources(this.label7, "label7");
			this.label7.Name = "label7";
			// 
			// buttonOK
			// 
			resources.ApplyResources(this.buttonOK, "buttonOK");
			this.buttonOK.DialogResult = System.Windows.Forms.DialogResult.Cancel;
			this.buttonOK.Name = "buttonOK";
			this.buttonOK.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
			this.buttonOK.Location = new Point(188, 192);
			this.buttonOK.Size = new Size(75, 23);
			this.buttonOK.TabIndex = 1;
			this.buttonOK.Text = "OK";
			this.buttonOK.Click += new System.EventHandler(this.buttonOK_Click);
			// 
			// buttonCancel
			// 
			resources.ApplyResources(this.buttonCancel, "buttonCancel");
			this.buttonCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
			this.buttonCancel.Name = "buttonCancel";
			this.buttonCancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
			this.buttonCancel.Location = new Point(buttonOK.Right + 10, 192);
			this.buttonCancel.Size = new Size(75, 23);
			this.buttonCancel.TabIndex = 2;
			this.buttonCancel.Visible = false;
			this.buttonCancel.Click += new System.EventHandler(this.buttonCancel_Click);
			// 
			// tableLayoutPanel1
			// 
			resources.ApplyResources(this.tableLayoutPanel1, "tableLayoutPanel1");
			this.tableLayoutPanel1.Controls.Add(this.labelScanDate, 1, 1);
			this.tableLayoutPanel1.Controls.Add(this.scanDate, 0, 1);
			this.tableLayoutPanel1.Controls.Add(this.label0, 0, 0);
			this.tableLayoutPanel1.Controls.Add(this.label7, 0, 2);
			this.tableLayoutPanel1.Controls.Add(this.labelPageCount, 1, 6);
			this.tableLayoutPanel1.Controls.Add(this.descr, 0, 3);
			this.tableLayoutPanel1.Controls.Add(this.labelFF, 0, 4);
			this.tableLayoutPanel1.Controls.Add(this.labelFS, 0, 5);
			this.tableLayoutPanel1.Controls.Add(this.labelPC, 0, 6);
			this.tableLayoutPanel1.Controls.Add(this.labelFormat, 1, 4);
			this.tableLayoutPanel1.Controls.Add(this.labelName, 1, 0);
			this.tableLayoutPanel1.Controls.Add(this.labelSize, 1, 5);
			this.tableLayoutPanel1.Controls.Add(this.labelPR, 0, 10);
			this.tableLayoutPanel1.Controls.Add(this.label5, 0, 9);
			this.tableLayoutPanel1.Controls.Add(this.label4, 0, 8);
			this.tableLayoutPanel1.Controls.Add(this.labelPageFormat, 1, 9);
			this.tableLayoutPanel1.Controls.Add(this.label1, 0, 7);
			this.tableLayoutPanel1.Controls.Add(this.labelPageSize, 1, 8);
			this.tableLayoutPanel1.Controls.Add(this.labelResolution, 1, 10);
			this.tableLayoutPanel1.Controls.Add(this.labelPage, 1, 7);
			this.tableLayoutPanel1.Name = "tableLayoutPanel1";
			// 
			// labelScanDate
			// 
			resources.ApplyResources(this.labelScanDate, "labelScanDate");
			this.labelScanDate.Name = "labelScanDate";
			// 
			// scanDate
			// 
			resources.ApplyResources(this.scanDate, "scanDate");
			this.scanDate.FlatStyle = System.Windows.Forms.FlatStyle.System;
			this.scanDate.Name = "scanDate";
			// 
			// label1
			// 
			resources.ApplyResources(this.label1, "label1");
			this.label1.Name = "label1";
			// 
			// labelPage
			// 
			resources.ApplyResources(this.labelPage, "labelPage");
			this.labelPage.Name = "labelPage";
			// 
			// PropertiesImageDialog
			// 
			this.AcceptButton = this.buttonOK;
			resources.ApplyResources(this, "$this");
			this.CancelButton = this.buttonCancel;
			this.Controls.Add(this.tableLayoutPanel1);
			this.Controls.Add(this.buttonCancel);
			this.Controls.Add(this.buttonOK);
			this.MaximizeBox = false;
			this.MinimizeBox = false;
			this.Name = "PropertiesImageDialog";
			this.ShowInTaskbar = false;
			this.Load += new System.EventHandler(this.PropertiesImageDialog_Load);
			this.tableLayoutPanel1.ResumeLayout(false);
			this.tableLayoutPanel1.PerformLayout();
			this.ResumeLayout(false);

		}
		#endregion

		/// <summary>
		/// Required designer variable.
		/// </summary>
		private System.ComponentModel.Container components = null;
		private System.Windows.Forms.Label label0;
		private System.Windows.Forms.Label labelFF;
		private System.Windows.Forms.Label labelFS;
		private System.Windows.Forms.Label labelPC;
		private System.Windows.Forms.Label label4;
		private System.Windows.Forms.Label label5;
		private System.Windows.Forms.Label labelPR;
		private System.Windows.Forms.Button buttonOK;
		private System.Windows.Forms.Label labelName;
		private System.Windows.Forms.Label labelFormat;
		private System.Windows.Forms.Label labelSize;
		private System.Windows.Forms.Label labelPageCount;
		private System.Windows.Forms.Label labelPageSize;
		private System.Windows.Forms.Label labelPageFormat;
		private System.Windows.Forms.Label labelResolution;
		private System.Windows.Forms.TextBox descr;
		private System.Windows.Forms.Label label7;
		private System.Windows.Forms.Button buttonCancel;
		private System.Windows.Forms.TableLayoutPanel tableLayoutPanel1;
		private System.Windows.Forms.Label scanDate;
		private System.Windows.Forms.Label labelScanDate;
		private System.Windows.Forms.Label label1;
		private System.Windows.Forms.Label labelPage;
	}
}
