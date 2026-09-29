using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Windows.Forms;

using Kesco.Lib.Win.Document.Components;
using Kesco.Lib.Win.Document.Controls;
using Kesco.Lib.Win.Document.Extentions;
using Kesco.Lib.Win.Options;
using Kesco.Lib.Win.Web;

namespace Kesco.Lib.Win.Document.Dialogs
{
	public class PersonContactDialog : FreeDialog
	{
		private Folder subLayout;

		private Panel panel2;
		private Button buttonCancel;
		private Button buttonAdd;
		private TableLayoutPanel panelControl;
		private Panel panel3;
		private Label label1;
		private Label label2;
		private Button buttonOK;
		private bool useFaxContacts = false;

		private Container components;

		public PersonContactDialog(int personID, string personName, bool useFaxContacts = false) : this(personID, personName, null, useFaxContacts)
		{
		}

		public PersonContactDialog(int personID, string personName, string phoneNumber, bool useFaxContacts = false)
		{
			InitializeComponent();

			this.useFaxContacts = useFaxContacts;
			subLayout = DocumentEnvironment.Layout.Folders.Add(Name);
			Width = subLayout.LoadIntOption("Width", Width);
			Height = subLayout.LoadIntOption("Heigth", Height);

			Collection = new CheckedControlCollection(panelControl);
			Collection.Checked += collection_Checked;

			this.PersonID = personID;
			this.PersonName = personName;

			Text += " " + personName;

			AddPersonContact(personID, phoneNumber);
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

		#region Windows Form Designer generated code

		/// <summary>
		///   Required method for Designer support - do not modify the contents of this method with the code editor.
		/// </summary>
		private void InitializeComponent()
		{
			var resources =
			    new ComponentResourceManager(typeof(PersonContactDialog));
			this.panel2 = new Panel();
			this.buttonAdd = new Button();
			this.buttonOK = new Button();
			this.buttonCancel = new Button();
			this.panelControl = new TableLayoutPanel();
			this.label2 = new Label();
			this.panel3 = new Panel();
			this.label1 = new Label();
			this.panel2.SuspendLayout();
			this.panelControl.SuspendLayout();
			this.panel3.SuspendLayout();
			this.SuspendLayout();
			// 
			// panel2
			// 
			resources.ApplyResources(this.panel2, "panel2");
			this.panel2.Controls.Add(this.buttonAdd);
			this.panel2.Controls.Add(this.buttonOK);
			this.panel2.Controls.Add(this.buttonCancel);
			this.panel2.Name = "panel2";
			// 
			// buttonAdd
			// 
			resources.ApplyResources(this.buttonAdd, "buttonAdd");
			this.buttonAdd.Name = "buttonAdd";
			this.buttonAdd.Click += new System.EventHandler(this.buttonAdd_Click);
			// 
			// buttonOK
			// 
			resources.ApplyResources(this.buttonOK, "buttonOK");
			this.buttonOK.DialogResult = System.Windows.Forms.DialogResult.OK;
			this.buttonOK.Name = "buttonOK";
			this.buttonOK.Click += new System.EventHandler(this.buttonOK_Click);
			// 
			// buttonCancel
			// 
			resources.ApplyResources(this.buttonCancel, "buttonCancel");
			this.buttonCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
			this.buttonCancel.Name = "buttonCancel";
			this.buttonCancel.Click += new System.EventHandler(this.buttonCancel_Click);
			// 
			// panelControl
			// 
			resources.ApplyResources(this.panelControl, "panelControl");
			this.panelControl.Controls.Add(this.label2);
			this.panelControl.Name = "panelControl";
			// 
			// label2
			// 
			resources.ApplyResources(this.label2, "label2");
			this.label2.Name = "label2";
			// 
			// panel3
			// 
			resources.ApplyResources(this.panel3, "panel3");
			this.panel3.Controls.Add(this.label1);
			this.panel3.Name = "panel3";
			// 
			// label1
			// 
			resources.ApplyResources(this.label1, "label1");
			this.label1.Name = "label1";
			// 
			// PersonContactDialog
			// 
			resources.ApplyResources(this, "$this");
			this.CancelButton = this.buttonCancel;
			this.Controls.Add(this.panel3);
			this.Controls.Add(this.panelControl);
			this.Controls.Add(this.panel2);
			this.MaximizeBox = false;
			this.MinimizeBox = false;
			this.Name = "PersonContactDialog";
			this.ShowInTaskbar = false;
			this.Closed += new System.EventHandler(this.PersonContactDialog_Closed);
			this.panel2.ResumeLayout(false);
			this.panelControl.ResumeLayout(false);
			this.panel3.ResumeLayout(false);
			this.ResumeLayout(false);
		}

		#endregion

		#region Accessesors

		public CheckedControlCollection Collection
		{
			get; private set;
		}

		public int PersonID
		{
			get; private set;
		}

		public string PersonName
		{
			get; private set;
		}

		public bool AddEmployee { get; set; } = false;

		#endregion

		private void buttonOK_Click(object sender, EventArgs e)
		{
			End(DialogResult.OK);
		}

		private void buttonCancel_Click(object sender, EventArgs e)
		{
			Close();
		}

		#region Load Contact

		/// <summary>
		///   полная перезагрузка контактов от определенного лица
		/// </summary>
		/// <param name="id"> код лица </param>
		/// <param name="phoneNumber"> номер телефона </param>
		private void AddPersonContact(int id, string phoneNumber)
		{
			if (id <= 0)
				return;
			Collection.Clear();

			using (DataTable dt = DocumentEnvironment.PersonData.GetContacts(id))
			{
				foreach (DataRow dr in dt.Rows)
				{
					AddContact(new ContactHolder(dr), false, phoneNumber);
				}

				dt.Dispose();
			}

			UpdateButton();
		}

		/// <summary>
		///   перезагрузка контактов текущего лица с полной проверкой на удаление и перегрузкой измененых
		/// </summary>
		private void ReloadContact()
		{
			if (PersonID <= 0)
			{
				return;
			}

			using (DataTable dt = DocumentEnvironment.PersonData.GetContacts(PersonID))
			{
				ProcessContacts(dt);
			}

			UpdateButton();
		}

		private void ProcessContacts(DataTable dt)
		{
			foreach (DataRow dr in dt.Rows)
			{
				AddContact(new ContactHolder(dr));
			}

			dt.Dispose();
		}

		#endregion

		#region Contact Work
		///// <summary>
		/////   Добавление контакта из строки контакта
		///// </summary>
		///// <param name="dr"> строка таблицы контакта </param>
		///// <param name="check"> Помечать или нет </param>
		//private void AddContact(DataRow dr, bool check = false, string phoneNumber = null)
		//{
		//	var cont = new CheckControl();
		//	var id = (int)dr[Environment.FaxRecipientData.IDField];
		//	cont.Name += id.ToString();
		//	cont.Collection = Collection;
		//	cont.EditPush += cont_EditPush;
		//	cont.CheckedChanged += cont_CheckedChanged;

		//	if (!(dr[Environment.FaxRecipientData.PersonLinkIDField] is DBNull))
		//	{
		//		KeyValuePair<int, string> res = Environment.PersonLinkData.GetFormatedLink((int)dr[Environment.FaxRecipientData.PersonLinkIDField], PersonID);
		//		cont.InsertLink(res.Value, Environment.PersonURL + res.Key.ToString());
		//		cont.SelectedText = ": ";
		//	}

		//	if (!(dr[Environment.FaxRecipientData.DescriptionField] is DBNull) &&
		//		!string.IsNullOrEmpty(dr[Environment.FaxRecipientData.DescriptionField].ToString()))
		//		cont.SelectedText = dr[Environment.FaxRecipientData.DescriptionField] + " ";
		//	cont.InsertLink(dr[Environment.FaxRecipientData.ContactField].ToString(), "#Edit", cont.Text.Length);


		//	cont.Tag = dr;
		//	cont.ID = id;
		//	Collection.Add(cont);
		//	if (!check && dr[Environment.FaxRecipientData.ContactField].ToString().Equals(phoneNumber))
		//		cont.Checked = true;
		//	else
		//		cont.Checked = check;
		//	cont.ShowEdit = true;
		//}

		/// <summary>
		///   Добавление контакта из строки контакта
		/// </summary>
		/// <param name="dr"> строка таблицы контакта </param>
		/// <param name="check"> Помечать или нет </param>
		private void AddContact(ContactHolder ch, bool check = false, string phoneNumber = null)
		{
			var cont = new CheckControl();
			var id = (int)ch.ContactID;
			cont.Name += id.ToString();
			cont.Collection = Collection;
			cont.EditPush += cont_EditPush;
			cont.CheckedChanged += cont_CheckedChanged;

			if (ch.ContactType == ContactType.SubordinatePersonEmail)
			{
				KeyValuePair<int, string> res = new KeyValuePair<int, string>(
					(int)ch.PersonID,
					!(ch.EmailAddress is null) && string.IsNullOrEmpty(ch.EmailAddress.Name) ? $"#{(int)ch.PersonID}" : ch.EmailAddress.Name);

				cont.InsertLink(res.Value, DocumentEnvironment.PersonURL + res.Key.ToString());
				cont.SelectedText = ": ";
			}

			cont.SelectedText = $"{ch.SubordinateDescription} ";
			cont.InsertLink(ch.EmailAddress.Address, "#Edit", cont.Text.Length);
			cont.Tag = ch;
			cont.ID = id;
			Collection.Add(cont);

			if (!check && ch.EmailAddress.Address.Equals(phoneNumber))//legacy
			{
				cont.Checked = true;
			}
			else
			{
				cont.Checked = check;
			}

			cont.ShowEdit = true;
		}

		void cont_CheckedChanged(object sender, EventArgs e)
		{
			if (!(sender is CheckControl))
			{
				return;
			}
		}

		private void cont_EditPush(object sender, EventArgs e)
		{
			if (!(sender is CheckControl))
			{
				return;
			}

			var cont = sender as CheckControl;

			var ccDialog = new ContactDialog(
				DocumentEnvironment.CreateContactString, 
				$"docview=yes&id={cont.ID}&idclient={PersonID}",
				DocumentEnvironment.StringResources.GetString("ContactEdit"));
			
			ccDialog.DialogEvent += ccDialog_DialogEvent;
			ccDialog.Show();
		}

		private void ccDialog_DialogEvent(object source, DialogEventArgs e)
		{
			var ccDialog = e.Dialog as ContactDialog;
			ccDialog.DialogEvent -= ccDialog_DialogEvent;
			ReloadContact();
		}

		#endregion

		private void UpdateButton()
		{
			bool exist = PersonID > 0;
			label2.Visible = (Collection.Count == 0);
			buttonAdd.Enabled = exist;
			buttonOK.Enabled = exist && Collection.CheckedCount > 0;
		}

		private void buttonAdd_Click(object sender, EventArgs e)
		{
			if (DocumentEnvironment.PersonData.CanAddContact(PersonID))
			{
				var paramStr = 
					useFaxContacts ? 
					$"idClient={PersonID}&personContactCategor=3,4&docview=yes" : 
					$"idClient={PersonID}&personContactCategor=4&docview=yes";
				
				var dialog = new ContactDialog(DocumentEnvironment.CreateContactString, paramStr);
				dialog.DialogEvent += createContactDialog_DialogEvent;
				this.OpenFormAsPseudoModalDialog(dialog);
			}
			else
			{
				MessageForm.Show(
				    DocumentEnvironment.StringResources.GetString("Dialog_PersonContactDialog_buttonAdd_Click_Warning1") +
				    System.Environment.NewLine + PersonName + System.Environment.NewLine +
				    DocumentEnvironment.StringResources.GetString("Dialog_PersonContactDialog_buttonAdd_Click_Warning2"),
				    DocumentEnvironment.StringResources.GetString("Warning"));
			}
		}

		private void collection_Checked(object sender, EventArgs e)
		{
			UpdateButton();
		}

		private void createContactDialog_DialogEvent(object source, DialogEventArgs e)
		{
			if (e.Dialog.DialogResult == DialogResult.OK)
			{
				if (e.Dialog is ContactDialog dialog)
				{
					dialog.DialogEvent -= createContactDialog_DialogEvent;
				}

				ReloadContact();
			}
		}

		private void PersonContactDialog_Closed(object sender, EventArgs e)
		{
			if (subLayout != null)
			{
				subLayout.Option("Width").Value = Width.ToString();
				subLayout.Option("Heigth").Value = Height.ToString();
				subLayout.Save();
			}
		}
	}
}