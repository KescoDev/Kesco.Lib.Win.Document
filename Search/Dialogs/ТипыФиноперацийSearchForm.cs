using System.ComponentModel;
using System.Data;
using System.Windows.Forms;

namespace Kesco.Lib.Win.Document.Search.Dialogs
{
    public class ÒèïûÔèíîïåğàöèéSearchForm : BaseSearchForm
    {
        private ColumnHeader cHName;
        private ListView lvÒèïû;

        /// <summary>
        ///   Required designer variable.
        /// </summary>
        private Container components;

        public ÒèïûÔèíîïåğàöèéSearchForm()
        {
            InitializeComponent();
        }

        /// <summary>
        ///   Clean up any resources being used.
        /// </summary>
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

        #region Component Designer generated code

        /// <summary>
        ///   Required method for Designer support - do not modify the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
			System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(ÒèïûÔèíîïåğàöèéSearchForm));
			this.lvÒèïû = new System.Windows.Forms.ListView();
			this.cHName = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
			this.SuspendLayout();
			// 
			// lvÒèïû
			// 
			resources.ApplyResources(this.lvÒèïû, "lvÒèïû");
			this.lvÒèïû.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.cHName});
			this.lvÒèïû.HeaderStyle = System.Windows.Forms.ColumnHeaderStyle.None;
			this.lvÒèïû.HideSelection = false;
			this.lvÒèïû.MultiSelect = false;
			this.lvÒèïû.Name = "lvÒèïû";
			this.lvÒèïû.UseCompatibleStateImageBehavior = false;
			this.lvÒèïû.View = System.Windows.Forms.View.Details;
                        // 
                        // ÒèïûÔèíîïåğàöèéSearchForm
                        // 
                        resources.ApplyResources(this, "$this");
			this.Controls.Add(this.lvÒèïû);
			this.Name = "ÒèïûÔèíîïåğàöèéSearchForm";
			this.Controls.SetChildIndex(this.lvÒèïû, 0);
			this.ResumeLayout(false);

        }

        #endregion

        protected override void FillElement()
        {
            if (lvÒèïû.SelectedItems.Count > 0)
                elOption.SetAttribute("value", lvÒèïû.SelectedItems[0].Tag.ToString());
        }

        protected override void FillForm()
        {
            string id = elOption.GetAttribute("value");
            using (
                DataTable dt =
                    DocumentEnvironment.TransactionTypeData.GetData(DocumentEnvironment.CurCultureInfo.TwoLetterISOLanguageName))
            using (DataTableReader dr = dt.CreateDataReader())
            {
                while (dr.Read())
                {
                    ListViewItem item = new ListViewItem(dr[DocumentEnvironment.TransactionTypeData.NameField].ToString())
                                            {Tag = dr[DocumentEnvironment.TransactionTypeData.IDField]};
                    lvÒèïû.Items.Add(item);
                    if (id.Equals(item.Tag))
                        item.Selected = true;
                }
                cHName.Width = dt.Rows.Count < 9
                                   ? lvÒèïû.Width - 5
                                   : lvÒèïû.Width - SystemInformation.VerticalScrollBarWidth - 4;

                dr.Close();
                dr.Dispose();
                dt.Dispose();
            }
        }
    }
}