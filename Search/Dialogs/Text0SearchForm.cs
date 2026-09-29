using System;
using System.ComponentModel;
using System.Windows.Forms;

namespace Kesco.Lib.Win.Document.Search.Dialogs
{
    public class Text0SearchForm : BaseSearchForm
    {
        private TextBox tb;
        private Label label1;
        private Label label2;

        private Container components;

        public Text0SearchForm()
        {
            InitializeComponent();
        }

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
        ///   Required method for Designer support - do not modify the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
			System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Text0SearchForm));
			this.tb = new System.Windows.Forms.TextBox();
			this.label1 = new System.Windows.Forms.Label();
			this.label2 = new System.Windows.Forms.Label();
			this.SuspendLayout();
			// 
			// tb
			// 
			resources.ApplyResources(this.tb, "tb");
			this.tb.Name = "tb";
			// 
			// label1
			// 
			resources.ApplyResources(this.label1, "label1");
			this.label1.Name = "label1";
			// 
			// label2
			// 
			resources.ApplyResources(this.label2, "label2");
			this.label2.Name = "label2";
			// 
			// Text0SearchForm
			// 
			resources.ApplyResources(this, "$this");
			this.Controls.Add(this.label2);
			this.Controls.Add(this.label1);
			this.Controls.Add(this.tb);
			this.Name = "Text0SearchForm";
			this.Load += new System.EventHandler(this.Text0_Load);
			this.Controls.SetChildIndex(this.tb, 0);
			this.Controls.SetChildIndex(this.label1, 0);
			this.Controls.SetChildIndex(this.label2, 0);
			this.ResumeLayout(false);
			this.PerformLayout();

        }

        #endregion

        protected override void FillElement()
        {
            elOption.SetAttribute("value", tb.Text);
            base.FillElement();
        }

        protected override void FillForm()
        {
            tb.Text = elOption.GetAttribute("value");
            base.FillForm();
        }

        private void Text0_Load(object sender, EventArgs e)
        {
        }
    }
}