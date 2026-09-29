using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

using Kesco.Lib.Win.Document.Blocks;
using Kesco.Lib.Win.Document.Components;
using Kesco.Lib.Win.Document.Dialogs;
using Kesco.Lib.Win.Document.Extentions;

namespace Kesco.Lib.Win.Document.Controls
{
	/// <summary>
	/// контрол управления контактами и их отображения при создании писем эл.почты 
	/// </summary>
	public class ContactControl : FlexibleFlowLayoutPanel
	{
		#region fields
		private readonly ComponentResourceManager resources = new ComponentResourceManager(typeof(ContactControl));
		private readonly ToolTip toolTip = new ToolTip();
		private readonly PersonSearchBlock personSearchBlock;
		private readonly Timer contactMenuTimer = new Timer() { Interval = 300 };
		private bool checkingIsStarted = false;
		private Cursor currentCursor;
		#endregion

		#region public properties
		/// <summary>
		/// все контакты
		/// </summary>
		public List<ContactHolder> AllContacts => 
			InnerFlowLayoutPanel.Controls.OfType<RichTextBox>()
			.Select(x => x.Tag).OfType<ContactHolder>().ToList();

		public bool CanSendToEmployee
		{
			get => personSearchBlock.CanSendToEmployee;
			set { personSearchBlock.CanSendToEmployee = value; }
		}
		#endregion

		/// <summary>
		/// Событие оповещения о начале поиска
		/// </summary>
		public event EventHandler StartSearchEvent;

		/// <summary>
		/// Событие оповещения о готовности контактов для отправки эл.почты
		/// </summary>
		public event EventHandler ReadyToSend;

		/// <summary>
		/// Событие оповещения об остановке отправки эл.почты
		/// </summary>
		public event EventHandler StopSend;

		/// <summary>
		/// контрол управления контактами и их отображения при создании писем эл.почты 
		/// </summary>
		/// <param name="personSearchBlock">блок поиска контактов</param>
		/// <param name="emptyBackColor">цвет фона панелей</param>
		/// <param name="basicMarginSize">размер отступов</param>
		public ContactControl(PersonSearchBlock personSearchBlock, Color emptyBackColor, int basicMarginSize, int maxLinesCount) 
			: base(personSearchBlock.MinHeight, basicMarginSize, maxLinesCount, personSearchBlock)
		{
			this.personSearchBlock = personSearchBlock;
			this.BackColor = emptyBackColor;
			this.contactMenuTimer.Tick += (o, e) => contactMenuTimer.Stop();

			InitializeComponent();
		}

		private void InitializeComponent()
		{
			this.personSearchBlock.RemovelastContact += RemoveLastContact;
			this.personSearchBlock.FoundNothing += StopSendIfStarted;
			this.personSearchBlock.FoundContact += AddNewContact;
			this.personSearchBlock.StartSearchEvent += (o, e) => StartSearchEvent?.Invoke(this, e);
			this.personSearchBlock.StopSend += (o, e) => StopSend?.Invoke(this, EventArgs.Empty);
			this.InnerFlowLayoutPanel.Name = "flowLayoutPanelSelectedContacts";
			this.InnerFlowLayoutPanel.BackColor = this.BackColor;
			this.Name = "contactControl";
		}

		#region Public Methods
		/// <summary>
		/// Проверка поля ввода для поиска контакта на основании введённого в поле текста в блоке ввода
		/// </summary>
		public void CheckForSend()
		{
			checkingIsStarted = true;

			if (string.IsNullOrEmpty(personSearchBlock.TextBoxPerson.Text.Trim()))
			{
				checkingIsStarted = false;
				ReadyToSend?.Invoke(this, EventArgs.Empty);
			}

			personSearchBlock.CheckForNewContact();
		}

		/// <summary>
		/// Запуск нового поиска контакта
		/// </summary>
		public void StartSearchPerson()
		{
			currentCursor = Cursor.Current;
			personSearchBlock.StartSearchPerson(personSearchBlock.TextBoxPerson.Text);
		}

		/// <summary>
		/// Управление доступностью объектов контактов, отображаемых в форме
		/// </summary>
		/// <param name="able"></param>
		public void EnabledAll(bool able)
		{
			personSearchBlock.Visible = able;

			foreach (Control control in InnerFlowLayoutPanel.Controls)
			{
				control.Enabled = able;
			}
		}
		#endregion

		#region Common metods
		private void StopSendIfStarted(object _, FoundObjectEventArgs __)
		{
			Cursor = currentCursor;

			if (checkingIsStarted)
			{
				checkingIsStarted = false;
				StopSend?.Invoke(this, EventArgs.Empty);
			}
		}

		private void AddNewContact(object _, FoundObjectEventArgs e)
		{
			Cursor = currentCursor;

			if (e.FoundObject is ContactHolder ch)
			{
				if (AllContacts.Exists(x => x.Equals(ch)))
				{
					#region не делаем
					//var messageText = resources.GetString("DubleAddressWarning");
					//MessageBox.Show(messageText);
					#endregion
				}
				else
				{
					AddContactLabel(CreateContactLabel(ch));
				}
			}

			if (checkingIsStarted)
			{
				checkingIsStarted = false;
				ReadyToSend?.Invoke(this, EventArgs.Empty);
			}
		}

		private void UpdateContact(Control control, ContactHolder newCh)
		{
			if (control is RichTextBox lab)
			{
				string emailContent = newCh.EmailAddress.Address;
				string emailName = newCh.EmailAddress.Name ?? string.Empty;

				lab.Text = string.IsNullOrWhiteSpace(emailName) ? $"{emailContent};" : $"{emailName};";
				lab.Width = lab.PreferredSize.Width;
				lab.Tag = newCh;
				newCh.Tag = lab;

				if (!string.IsNullOrEmpty(emailContent))
				{
					toolTip.SetToolTip(lab, emailContent);
				}
			}
		}

		private void RemoveLastContact(object _, FoundObjectEventArgs __)
		{
			if (InnerFlowLayoutPanel.Controls.Count > 1)
			{
				var lab = InnerFlowLayoutPanel.Controls[InnerFlowLayoutPanel.Controls.Count - 2];

				RemoveContact(lab);
			}
		}

		private void RemoveContact(Control lab)
		{
			InnerFlowLayoutPanel.Controls.Remove(lab);
		}
		#endregion

		#region ContacLabels
		private void AddContactLabel(RichTextBox lab)
		{
			var index = InnerFlowLayoutPanel.Controls.Count - 1;
			InnerFlowLayoutPanel.Controls.Add(lab);
			InnerFlowLayoutPanel.Controls.SetChildIndex(lab, index);

			personSearchBlock.Clear();
			personSearchBlock.Focus();
			base.ScrollToMainControl();
		}

		private RichTextBox CreateContactLabel(ContactHolder ch)
		{
			string emailContent = ch.EmailAddress.Address;
			string emailName = ch.EmailAddress.Name ?? string.Empty;

			RichTextBox lab = new RichTextBox
			{
				Text = string.IsNullOrWhiteSpace(emailName) ? $"{emailContent};" : $"{emailName};",
				Tag = ch,
				Cursor = Cursors.Hand,
				BackColor = personSearchBlock.BackColor,
				ForeColor = SystemColors.HotTrack,
				Font = new Font(personSearchBlock.GetFont(), FontStyle.Underline),
				Multiline = false,
				ReadOnly = true,
			};

			lab.Width = lab.PreferredSize.Width;
			ch.Tag = lab;
			lab.SimplifyTextFormatAndFitLines(BasicMarginSize);

			if (!string.IsNullOrEmpty(emailContent))
			{
				toolTip.SetToolTip(lab, emailContent);
			}

			lab.MouseUp += ContactLabelContextMenu;
			lab.MouseUp += ContactLabelClickEditContact;
			lab.MouseDown += (o, e) =>
			{
				contactMenuTimer.Stop();
				contactMenuTimer.Start();
			};

			return lab;
		}

		private void ContactLabelClickEditContact(object sender, MouseEventArgs e)
		{
			if (e.Button == MouseButtons.Left && sender is RichTextBox contactLabel && contactLabel.Tag is ContactHolder ch && ch.PersonID is int)
			{
				if (contactMenuTimer.Enabled)
				{
					EditContact(ch);
				}
			}
		}

		private void EditContact(ContactHolder ch)
		{
			if (ch.Tag is Control control)
			{
				if (ch.ContactID is int cid && ch.PersonID is int pid)//контакт из справочника, вызываем диалог редактирования контакта
				{
					var contactDialog = new Web.ContactDialog(DocumentEnvironment.CreateContactString,
						$"docview=yes&id={cid}",
						DocumentEnvironment.StringResources.GetString("ContactEdit"));

					contactDialog.DialogEvent += (o, e) =>
					{
						if (e.Dialog is Web.ContactDialog cd)
						{
							var newCh =
								ContactHolder.GetAllPersonContacts(pid)
								.Where(x => x.ContactID == cid)
								.FirstOrDefault();

							if (newCh is null)
							{
								if (InnerFlowLayoutPanel.Controls.Contains(control))
								{
									InnerFlowLayoutPanel.Controls.Remove(control);
								}
							}
							else if (cd.DialogResult == DialogResult.OK || cd.DialogResult == DialogResult.Yes)
							{
								UpdateContact(control, newCh);
							}
						}
					};

					this.OpenFormAsPseudoModalDialog(contactDialog);
				}
				else if (ch.ContactID is null)//контакт создан руками. удаляем лейбл и заново вводим емейл
				{
					InnerFlowLayoutPanel.Controls.Remove(control);
					personSearchBlock.TextBoxPerson.Text = ch.EmailAddress.Address;
					personSearchBlock.TextBoxPerson.SelectionStart = personSearchBlock.TextBoxPerson.Text.Length;
					personSearchBlock.Focus();
					base.ScrollToMainControl();
				}
			}
		}

		private void OpenPersonProfile(int personID)
		{
			Process.Start($"{DocumentEnvironment.PersonURL}{personID}");
		}

		private void SelectPersonContacts(int personID, string personName)
		{
			var dialog = new PersonContactDialog(personID, personName);

			dialog.DialogEvent += (o, e) => 
			{
				if (e.Dialog is PersonContactDialog pcd)
				{
					var selected = pcd.Collection
						.Where(x => x.Checked && x.Tag is ContactHolder)
						.Select(x => x.Tag as ContactHolder);

					foreach (var ch in selected)
					{
						AddNewContact(null, new FoundObjectEventArgs(ch));
					}
				}
			};

			this.OpenFormAsPseudoModalDialog(dialog);
		}

		private void ContactLabelContextMenu(object sender, MouseEventArgs e)
		{
			if (e.Button == MouseButtons.Right && sender is RichTextBox label && label.Tag is ContactHolder ch)
			{
				var cm = new ContextMenuStrip() { ShowImageMargin = false, BackColor = SystemColors.Control };

				var menuEditContact = new ToolStripMenuItem { Text = resources.GetString("Edit the contact") };
				cm.Items.Add(menuEditContact);
				menuEditContact.Click += (_, __) =>
				{
					EditContact(ch);
				};

				cm.Items.Add(new ToolStripSeparator());

				if (ch.ContactID is int contactID)
				{
					if (ch.PersonID is int pid && ch.PersonName is string pn)
					{
						var personLabel = new ToolStripLabel()
						{
							Text = pn,
							Font = new Font(cm.Font, FontStyle.Italic), //| FontStyle.Bold), 
						};
						cm.Items.Add(personLabel);

						var menuOpenPerson = new ToolStripMenuItem { Text = resources.GetString("Open person's profile") };
						cm.Items.Add(menuOpenPerson);
						menuOpenPerson.Click += (_, __) =>
						{
							OpenPersonProfile(pid);
						};

						var menuSelectPersonContacts =
							new ToolStripMenuItem { Text = resources.GetString("Select person's contacts") };
						cm.Items.Add(menuSelectPersonContacts);
						menuSelectPersonContacts.Click += (_, __) =>
						{
							SelectPersonContacts(pid, pn);
						};

						cm.Items.Add(new ToolStripSeparator());

						if (ch.SubordinatePersonID is int spid && ch.SubordinatePersonName is string spn)
						{
							var subordinatePersonLabel = new ToolStripLabel()
							{
								Text = spn,
								Font = new Font(cm.Font, FontStyle.Italic), //| FontStyle.Bold), 
							};
							cm.Items.Add(subordinatePersonLabel);

							var menuOpenSubordinatePerson =
								new ToolStripMenuItem { Text = resources.GetString("Open person's profile") };
							cm.Items.Add(menuOpenSubordinatePerson);
							menuOpenSubordinatePerson.Click += (_, __) =>
							{
								OpenPersonProfile(spid);
							};

							var menuSelectSubordinatePersonContacts =
								new ToolStripMenuItem { Text = resources.GetString("Select person's contacts") };
							cm.Items.Add(menuSelectSubordinatePersonContacts);
							menuSelectSubordinatePersonContacts.Click += (_, __) =>
							{
								SelectPersonContacts(spid, spn);
							};

							cm.Items.Add(new ToolStripSeparator());
						}
					}
				}

				var menuCopyText = new ToolStripMenuItem { Text = resources.GetString("Copy text") };
				cm.Items.Add(menuCopyText);
				menuCopyText.Click += (_, __) =>
				{
					var copyText = label.SelectedText;
					Clipboard.SetText(string.IsNullOrEmpty(copyText) ? label.Text : copyText);
				};

				var menuCopyEmail = new ToolStripMenuItem { Text = resources.GetString("Copy email") };
				cm.Items.Add(menuCopyEmail);
				menuCopyEmail.Click += (_, __) =>
				{
					var copyEmail = ((ContactHolder)label.Tag).EmailAddress.Address;
					Clipboard.SetText(copyEmail);
				};

				var menuRemove = new ToolStripMenuItem { Text = resources.GetString("Remove the contact from the list") };
				cm.Items.Add(menuRemove);
				menuRemove.Click += (_, __) =>
				{
					RemoveContact(label);
					personSearchBlock.Focus();
				};

				cm.Show(label, new Point(e.X, e.Y + label.Height));
			}
		}
		#endregion
	}
}