namespace Kesco.Lib.Win.Document.Controls
{
	partial class TextEditControlA
	{
		/// <summary> 
		/// Required designer variable.
		/// </summary>
		private System.ComponentModel.IContainer components = null;

		/// <summary> 
		/// Clean up any resources being used.
		/// </summary>
		/// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
		protected override void Dispose(bool disposing)
		{
			if(disposing && (components != null))
			{
				components.Dispose();
			}
			base.Dispose(disposing);
		}

		#region Component Designer generated code

		/// <summary> 
		/// Required method for Designer support - do not modify 
		/// the contents of this method with the code editor.
		/// </summary>
		private void InitializeComponent()
		{
			this.htmlEditorControl1 = new MSDN.Html.Editor.HtmlEditorControl();
			this.SuspendLayout();
			// 
			// htmlEditorControl1
			// 
			this.htmlEditorControl1.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
			this.htmlEditorControl1.Dock = System.Windows.Forms.DockStyle.Fill;
			this.htmlEditorControl1.InnerText = null;
			this.htmlEditorControl1.Location = new System.Drawing.Point(0, 0);
			this.htmlEditorControl1.Name = "htmlEditorControl1";
			this.htmlEditorControl1.Size = new System.Drawing.Size(522, 331);
			this.htmlEditorControl1.TabIndex = 0;
			// 
			// TextEditControl
			// 
			this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
			this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.Controls.Add(this.htmlEditorControl1);
			this.Name = "TextEditControl";
			this.Size = new System.Drawing.Size(522, 331);
			this.ResumeLayout(false);

		}

		#endregion

		private MSDN.Html.Editor.HtmlEditorControl htmlEditorControl1;
	}
}
