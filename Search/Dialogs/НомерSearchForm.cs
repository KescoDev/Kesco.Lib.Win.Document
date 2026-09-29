using System;
using System.ComponentModel;
using System.Windows.Forms;

namespace Kesco.Lib.Win.Document.Search.Dialogs
{
    public class НомерSearchForm : BaseSearchForm
    {
        public TextBox пТекст;
        private CheckBox checkBoxNoNumber;
        private Label label;

        private void InitializeComponent()
        {
			System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(НомерSearchForm));
			this.пТекст = new System.Windows.Forms.TextBox();
			this.label = new System.Windows.Forms.Label();
			this.checkBoxNoNumber = new System.Windows.Forms.CheckBox();
			this.SuspendLayout();
			// 
			// пТекст
			// 
			resources.ApplyResources(this.пТекст, "пТекст");
			this.пТекст.Name = "пТекст";
			// 
			// label
			// 
			resources.ApplyResources(this.label, "label");
			this.label.Name = "label";
			// 
			// checkBoxNoNumber
			// 
			resources.ApplyResources(this.checkBoxNoNumber, "checkBoxNoNumber");
			this.checkBoxNoNumber.Name = "checkBoxNoNumber";
			this.checkBoxNoNumber.UseVisualStyleBackColor = true;
			// 
			// НомерSearchForm
			// 
			resources.ApplyResources(this, "$this");
			this.Controls.Add(this.checkBoxNoNumber);
			this.Controls.Add(this.label);
			this.Controls.Add(this.пТекст);
			this.Name = "НомерSearchForm";
			this.Controls.SetChildIndex(this.пТекст, 0);
			this.Controls.SetChildIndex(this.label, 0);
			this.Controls.SetChildIndex(this.checkBoxNoNumber, 0);
			this.ResumeLayout(false);
			this.PerformLayout();

        }

        public НомерSearchForm()
        {
            InitializeComponent();
        }

        protected override void FillElement()
        {
            elOption.SetAttribute("value", пТекст.Text);
            elOption.SetAttribute("mode", checkBoxNoNumber.Checked ? "No" : "");
        }

        protected override void FillForm()
        {
            пТекст.Text = elOption.GetAttribute("value");
            checkBoxNoNumber.Checked = elOption.GetAttribute("mode").ToLower().Equals("no");
            пТекст.Enabled = !checkBoxNoNumber.Checked;
        }

        private void checkBoxNoNumber_CheckedChanged(object sender, EventArgs e)
        {
            пТекст.Enabled = !checkBoxNoNumber.Checked;
        }
    }
}