using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Web;
using System.Windows.Forms;

using Kesco.Lib.Win.Document.Components;
using Kesco.Lib.Win.Document.Controls;
using Kesco.Lib.Win.Document.Dialogs;
using Kesco.Lib.Win.Document.Extentions;
using Kesco.Lib.Win.Document.Win32;
using Kesco.Lib.Win.Web;

namespace Kesco.Lib.Win.Document.Blocks
{
	/// <summary>
	/// контрол для поиска контактов
	/// </summary>
	public class PersonSearchBlock : UserControl
	{
		#region fields
		private readonly ComponentResourceManager resources = new ComponentResourceManager(typeof(PersonSearchBlock));
		private readonly ComboBox comboBoxPerson = new ComboBox();
		private readonly RichTextBox textBoxPerson = new RichTextBox();
		private readonly SynchronizedCollection<Keys> keyLocker = new SynchronizedCollection<Keys>();
		private readonly int basicMarginSize;
		private DataTable backDS;

		private static readonly string paramStr = "return=1&clid=27&_personwheresearch=1&_personhowsearch=2&_personforsend=1&personemployee=-2&_personvalidat=";
		private bool canRemove = false;
		private string searchText = string.Empty;
		private TextType textType = TextType.SimpleText;
		private Cursor currentCursor;
		private bool canStopSend = true;
		#endregion

		#region public properties
		public RichTextBox TextBoxPerson => textBoxPerson;
		public int MinWidth { get; set; } = 200;
		public int MinHeight { get; private set; } = 0;
		public bool CanSendToEmployee { get; set; }
		public bool ForSend { get; set; }
		public bool ProcessFaxes { get; set; } = false;
		public Font GetFont() => this.textBoxPerson.Font;
		#endregion

		/// <summary>
		/// Событие оповещения об остановке отправки эл.почты
		/// </summary>
		public event EventHandler StopSend;

		/// <summary>
		/// Событие оповещения о начале поиска
		/// </summary>
		public event EventHandler StartSearchEvent;

		/// <summary>
		/// Событие оповещения о наличии признаков лица при осуществлении поиска (для управления поиском снаружи класса)
		/// </summary>
		public event FoundObjectEventHandler PreFoundPerson;

		/// <summary>
		/// Событие оповещения о наличии признаков номера факса при осуществлении поиска (для управления поиском снаружи класса)
		/// </summary>
		public event FoundObjectEventHandler PreFoundFaxNumber;

		/// <summary>
		/// Событие оповещения о наличии признаков адреса эл.почты при осуществлении поиска (для управления поиском снаружи класса)
		/// </summary>
		public event FoundObjectEventHandler PreFoundEmailAddress;

		/// <summary>
		/// Событие оповещения о создании контакта-номера факса (для управления поиском снаружи класса)
		/// </summary>
		public event FoundObjectEventHandler CreateFaxContact;

		/// <summary>
		/// Событие оповещения о создании контакта-адреса эл.почты (для управления поиском снаружи класса)
		/// </summary>
		public event FoundObjectEventHandler CreateEmailContact;

		/// <summary>
		/// Событие оповещения о создании компании клиента (для управления поиском снаружи класса)
		/// </summary>
		public event FoundObjectEventHandler CreateClientCompany;

		/// <summary>
		/// Событие оповещения о создании лица клиента (для управления поиском снаружи класса)
		/// </summary>
		public event FoundObjectEventHandler CreateClientPerson;

		/// <summary>
		/// Событие оповещения о найденном контакте
		/// </summary>
		public event FoundObjectEventHandler FoundContact;

		/// <summary>
		/// Событие оповещения о ненайденном контакте 
		/// </summary>
		public event FoundObjectEventHandler FoundNothing;

		/// <summary>
		/// Событие оповещения о необходимости удаления контакта из списка контактов для отправки сообщения эл.почты 
		/// </summary>
		public event FoundObjectEventHandler RemovelastContact;

		/// <summary>
		/// контрол для поиска контактов
		/// </summary>
		/// <param name="emptyBackColor">цвет фона панелей</param>
		/// <param name="basicMarginSize">размер отступов</param>
		public PersonSearchBlock(Color emptyBackColor, int basicMarginSize)
		{
			this.basicMarginSize = basicMarginSize;
			this.BackColor = emptyBackColor;
			InitializeComponent();
		}

		#region Public methods
		/// <summary>
		/// Проверка поля ввода для поиска контакта на основании введённого в поле текста
		/// </summary>
		public void CheckForNewContact()
		{
			if (string.IsNullOrEmpty(textBoxPerson.Text.Trim()))
			{
				OnFoundNothing();
			}
			else
			{
				OnStartSearch();

				if (InvokeRequired)
				{
					BeginInvoke((MethodInvoker)StartSearch);
				}
				else
				{
					StartSearch();
				}
			}
		}

		/// <summary>
		/// Запуск поиска лица по имени
		/// </summary>
		/// <param name="name"></param>
		public void StartSearchPerson(string name)
		{
			string searchStr = $"{paramStr}{DateTime.UtcNow:dd.MM.yyyy}";
			string text = name;

			if (textType == TextType.FaxNumber)
			{
				text = searchText.TrimStart("+".ToCharArray());
			}

			if (searchText.Length > 0)
			{
				searchStr += $"&search={HttpUtility.UrlEncode(text)}";
			}

			searchStr = searchStr.Replace("+", "%20");
			var personDialog = new PersonDialog(DocumentEnvironment.PersonSearchString, searchStr);
			personDialog.DialogEvent += SelectPerson;

			this.OpenFormAsPseudoModalDialog(personDialog);
		}

		/// <summary>
		/// Очистка поля ввода
		/// </summary>
		public void Clear()
		{
			textType = TextType.SimpleText;
			textBoxPerson.Text = string.Empty;
			textBoxPerson.Width = MinWidth;
		}
		#endregion

		#region Events methods
		private void OnStartSearch()
		{
			currentCursor = Cursor.Current;
			Cursor = Cursors.WaitCursor;
			StartSearchEvent?.Invoke(this, EventArgs.Empty);
		}

		private void OnPreFoundPerson(int personId)
		{
			InvokeEventWithContinuation(PreFoundPerson, () => StartSearchPersonContact(personId), personId);
		}

		private void OnPreFoundEmailAddress(string emailAddress)
		{
			InvokeEventWithContinuation(PreFoundEmailAddress, () => StartSearchEmailAddress(emailAddress), emailAddress);
		}

		private void OnPreFoundFaxNumber(string phoneNumber)
		{
			InvokeEventWithContinuation(PreFoundFaxNumber, () => StartSearchPhoneNumber(phoneNumber), phoneNumber);
		}

		private void OnCreateEmailContact(string emailAddress)
		{
			InvokeEventWithContinuation(
				CreateEmailContact,
				() => MakeContactDialog($"personContactCategor=4&personContactText={emailAddress}&docview=yes"),
				emailAddress);
		}

		private void OnCreateFaxNumberContact(string phoneNumber)
		{
			InvokeEventWithContinuation(
				CreateFaxContact,
				() => MakeContactDialog($"personContactCategor=3&personContactText={phoneNumber}&docview=yes"),
				phoneNumber);
		}

		private void MakeContactDialog(string paramStr)
		{
			ContactDialog createContactDialog = new ContactDialog(DocumentEnvironment.CreateContactString, paramStr);
			createContactDialog.DialogEvent += CreateContact;
			this.OpenFormAsPseudoModalDialog(createContactDialog);
		}

		private void OnCreateClientCompany(string text)
		{
			InvokeEventWithContinuation(CreateClientCompany, () => StartCreateClient(text, true), text);
		}

		private void OnCreateClientPerson(string text)
		{
			InvokeEventWithContinuation(CreateClientPerson, () => StartCreateClient(text), text);
		}

		private void OnFoundContact(ContactHolder contact)
		{
			FoundContact?.Invoke(this, new FoundObjectEventArgs(contact));
			Cursor = currentCursor;
		}

		private void OnFoundNothing()
		{
			FoundNothing?.Invoke(this, new FoundObjectEventArgs(null));
			Cursor = currentCursor;
		}

		private void OnRemoveLastContact()
		{
			RemovelastContact?.Invoke(this, new FoundObjectEventArgs(null));
		}

		private void InvokeEventWithContinuation(FoundObjectEventHandler eh, Action action, object parameter)
		{
			var e = new FoundObjectEventArgs(parameter);
			eh?.Invoke(this, e);

			if (eh is null || e.ContinueSearch)
			{
				action.Invoke();
			}
			else
			{
				Cursor = currentCursor;
			}
		}
		#endregion

		#region Design methods
		private void InitializeComponent()
		{
			var minComboboxWidth = GetComboboxMinWidth();

			this.textBoxPerson.Name = "textBoxPerson";
			this.textBoxPerson.Multiline = false;
			this.textBoxPerson.BackColor = this.BackColor;
			this.textBoxPerson.SimplifyTextFormatAndFitLines(basicMarginSize);
			this.textBoxPerson.KeyUp += StartSearchOnEnterAndRemoveContactOnBackspace;
			this.textBoxPerson.MouseUp += ShowContextMenuCopyPaste;
			this.textBoxPerson.SizeChanged += (o, e) =>
			{
				comboBoxPerson.Size = textBoxPerson.Size;
				this.Size = textBoxPerson.Size;
			};

			this.MinHeight = textBoxPerson.Height;

			this.comboBoxPerson.Name = "comboBoxPerson";
			this.comboBoxPerson.DropDownStyle = ComboBoxStyle.DropDownList;
			this.comboBoxPerson.Margin = textBoxPerson.Margin;
			this.comboBoxPerson.Enabled = false;
			this.comboBoxPerson.Visible = false;
			this.comboBoxPerson.ItemHeight = textBoxPerson.Height;
			this.comboBoxPerson.MaxDropDownItems = 12;
			this.comboBoxPerson.Width = minComboboxWidth;
			this.comboBoxPerson.BackColor = this.BackColor;
			this.comboBoxPerson.Font = textBoxPerson.Font;
			this.comboBoxPerson.DropDown += SetDefaultCursor;
			this.comboBoxPerson.DropDown += (o, e) => canStopSend = true;
			this.comboBoxPerson.DropDownClosed += (o, e) => 
			{
				if (canStopSend)
				{
					StopSend?.Invoke(this, EventArgs.Empty);
				}
			};
			this.comboBoxPerson.KeyDown += ReleaseComboBoxPersonHandled;
			
			this.Name = "personSearchBlock";
			this.Controls.Add(this.textBoxPerson);
			this.Controls.Add(this.comboBoxPerson);
			this.Margin = textBoxPerson.Margin;
			this.ClientSize = new Size(textBoxPerson.Width, textBoxPerson.Height);
			this.SizeChanged += This_SizeChanged;
		}

		private int GetComboboxMinWidth()
		{
			var str1 = DocumentEnvironment.StringResources.GetString("Create artificial person");
			var str2 = DocumentEnvironment.StringResources.GetString("Create natural person");
			var str3 = DocumentEnvironment.StringResources.GetString("CreateContact");
			var str4 = DocumentEnvironment.StringResources.GetString("NoContact");
			var str5 = resources.GetString("Not found. Specify the request");

			var width1 = TextRenderer.MeasureText(str1, comboBoxPerson.Font).Width + 10;
			var width2 = TextRenderer.MeasureText(str2, comboBoxPerson.Font).Width + 10;
			var width3 = TextRenderer.MeasureText(str3, comboBoxPerson.Font).Width + 10;
			var width4 = TextRenderer.MeasureText(str4, comboBoxPerson.Font).Width + 10;
			var width5 = TextRenderer.MeasureText(str5, comboBoxPerson.Font).Width + 10;

			return Math.Max(Math.Max(Math.Max(Math.Max(width1, width2), width3), width4), width5);
		}

		private void This_SizeChanged(object sender, EventArgs e)
		{
			if (this.Width < this.MinWidth)
			{
				this.Width = this.MinWidth;
			}

			this.Height = textBoxPerson.Height;
			textBoxPerson.Width = this.Width;
		}

		private void ShowContextMenuCopyPaste(object sender, MouseEventArgs e)
		{
			if (e.Button == MouseButtons.Right)
			{
				var cm = new ContextMenuStrip() { ShowImageMargin = false, BackColor = SystemColors.Control };
				var oldText = textBoxPerson.Text;
				var selectionStart = textBoxPerson.SelectionStart;
				var selectionLength = textBoxPerson.SelectionLength;

				if (oldText.Length > 0)
				{
					var menuCopy = new ToolStripMenuItem() { Text = resources.GetString("Copy") };
					cm.Items.Add(menuCopy);
					menuCopy.Click += (_, __) =>
					{
						var selectedText = oldText.Substring(selectionStart, selectionLength);
						Clipboard.SetText(string.IsNullOrEmpty(selectedText) ? oldText : selectedText);
					};
				}

				if (Clipboard.ContainsText())
				{
					var menuPaste = new ToolStripMenuItem() { Text = resources.GetString("Paste") };
					cm.Items.Add(menuPaste);

					menuPaste.Click += (_, __) =>
					{
						var pasteText = Clipboard.GetText();
						var pasteTextLength = pasteText.Length;
						var newText =
							oldText.Substring(0, selectionStart) +
							pasteText +
							oldText.Substring(selectionStart + selectionLength);

						textBoxPerson.Text = newText;
						textBoxPerson.SelectionStart = selectionStart;
						textBoxPerson.SelectionLength = pasteTextLength;
					};
				}

				if (cm.Items.Count > 0)
				{
					cm.Show(textBoxPerson, new Point(e.X, e.Y + textBoxPerson.Height));
				}
			}
		}
		#endregion

		#region Search
		private void StartSearch()
		{
			Cursor = Cursors.WaitCursor;

			string testText = textBoxPerson.Text.Trim();
			textType = GetTextType();

			if (textType == TextType.FaxNumber)
			{
				testText = Regex.Replace(testText, "[^+0-9]", "");
			}

			if (textType == TextType.EmailAddress)
			{
				Match match = Regex.Match(testText, "([a-z0-9]+([-+._][a-z0-9]+)*@[a-z0-9]+([-._][a-z0-9]+)*)", RegexOptions.IgnoreCase);
				testText = match.Groups[0].Value;
			}

			DataTable dt;

			if (searchText != testText)
			{
				searchText = testText;

				if (textType == TextType.EmailAddress)
				{
					testText = searchText.TrimStart("+".ToCharArray());
				}

				if (backDS != null)
				{
					backDS.Dispose();
				}

				dt = DocumentEnvironment.PersonData.FindPersons(testText, 5, true, ForSend);
				backDS = dt.Copy();
			}
			else
			{
				dt = backDS.Copy();

				if (comboBoxPerson.DroppedDown)
				{
					return;
				}
			}

			Cursor = Cursors.Default;
			Cursor.Current = Cursors.Default;

			if (dt is null)
			{
				dt = new DataTable();
			}

			if (dt.Rows.Count >= 11) //слишком много нашли -- выкидываем на форму поиска
			{
				StartSearchPerson(searchText);
			}
			else if (dt.Rows.Count == 1) //нашли единственного
			{
				var personId = (int)dt.Rows[0][0];
				OnPreFoundPerson(personId);
			}
			else if (dt.Rows.Count == 0 && textType == TextType.EmailAddress) //ничего не нашли и это емейл-адрес
			{
				OnPreFoundEmailAddress(searchText);
			}
			else if (ProcessFaxes && dt.Rows.Count == 0 && textType == TextType.FaxNumber) //ничего не нашли и это факс
			{
				OnPreFoundFaxNumber(searchText);
			}
			else //ничего не нашли и текст -- не email или нашли < 11
			{
				comboBoxPerson.SelectedIndexChanged -= ReleaseComboBoxPerson;

				if (ProcessFaxes && textType != TextType.SimpleText || !ProcessFaxes && textType == TextType.EmailAddress)
				{
					if (DocumentEnvironment.EmpData.IsSecretary())
					{
						AddRow(dt, DocumentEnvironment.StringResources.GetString("NoContact"), -4);
					}

					AddRow(dt, DocumentEnvironment.StringResources.GetString("CreateContact"), -1);
				}
				else
				{
					if (dt.Rows.Count == 0)
					{
						AddRow(dt, resources.GetString("Not found. Specify the request"), -5);
					}

					AddRow(dt, DocumentEnvironment.StringResources.GetString("Create artificial person"), -2);
					AddRow(dt, DocumentEnvironment.StringResources.GetString("Create natural person"), -3);
				}

				comboBoxPerson.Enabled = true;
				comboBoxPerson.DisplayMember = DocumentEnvironment.PersonData.NameField;
				comboBoxPerson.ValueMember = DocumentEnvironment.PersonData.IDField;
				comboBoxPerson.DataSource = dt;
				comboBoxPerson.SelectedValue = 0;
				comboBoxPerson.SelectionChangeCommitted -= ChooseContactFromComboBoxPerson;
				comboBoxPerson.SelectionChangeCommitted += ChooseContactFromComboBoxPerson;
				comboBoxPerson.SelectedIndexChanged += ReleaseComboBoxPerson;
				Console.WriteLine($"{DateTime.Now:HH: mm:ss fff}: cursor: {comboBoxPerson.Cursor}");
				comboBoxPerson.Focus();
				comboBoxPerson.DroppedDown = true;
			}
		}

		private void AddRow(DataTable table, string name, int id)
		{
			DataRow dr = table.NewRow();
			dr[DocumentEnvironment.PersonData.NameField] = name;
			dr[DocumentEnvironment.PersonData.IDField] = id;
			table.Rows.Add(dr);
		}

		private void SelectPerson(object _, DialogEventArgs e)
		{
			if (!(e.Dialog is PersonDialog personDialog))
			{
				return;
			}

			personDialog.DialogEvent -= SelectPerson;

			if (personDialog.DialogResult == DialogResult.OK)
			{
				personDialog.DialogEvent -= SelectPerson;
				var person = (PersonInfo)personDialog.Persons[0];
				var personId = person.ID;
				OnPreFoundPerson(personId);
			}
			else
			{
				if (textType == TextType.FaxNumber)
				{
					OnPreFoundFaxNumber(searchText);
				}
				if (textType == TextType.EmailAddress)
				{
					OnPreFoundEmailAddress(searchText);
				}
			}
		}

		private void StartSearchPersonContact(int id)
		{
			if (id > 0)
			{
				string name = DocumentEnvironment.PersonData.GetFullPerson(id);
				PersonContactDialog personContactDialog;

				personContactDialog = new PersonContactDialog(id, name)
				{
					AddEmployee = CanSendToEmployee,
				};

				if (
					(Text.IndexOf('@') >= 0 && DocumentEnvironment.PersonData.PersonType == 2) ||
					personContactDialog.Collection.Count == 1)
				{
					if (personContactDialog.Collection.Count == 1)
					{
						personContactDialog.Collection[0].Checked = true;
					}
					else
					{
						for (int i = 0; i < personContactDialog.Collection.Count; i++)
						{
							if (personContactDialog.Collection[i].Text.IndexOf(Text) != -1)
							{
								personContactDialog.Collection[i].Checked = true;
								break;
							}
						}
					}
				}

				personContactDialog.DialogEvent += SelectPersonContact;
				this.OpenFormAsPseudoModalDialog(personContactDialog);
			}
		}

		private void SelectPersonContact(object _, DialogEventArgs e)
		{
			if (e.Dialog.DialogResult != DialogResult.OK || !(e.Dialog is PersonContactDialog personContactDialog))
			{
				OnFoundNothing();
				return;
			}

			var success = false;

			foreach (CheckControl control in personContactDialog.Collection)
			{
				if (!control.Checked)
				{
					continue;
				}

				if (control.Tag is ContactHolder contact)
				{
					OnFoundContact(contact);
					success = true;
				}
			}

			if (!success)
			{
				OnFoundNothing();
			}
		}

		private void StartSearchEmailAddress(string emailAddress)
		{
			var create = !DocumentEnvironment.EmpData.IsSecretary();

			if (create)
			{
				OnCreateEmailContact(emailAddress);
			}
			else
			{
				Select.SelectSenderDialog selectSenderDialog = new Select.SelectSenderDialog(emailAddress);
				selectSenderDialog.DialogEvent += SelectSender;
				this.OpenFormAsPseudoModalDialog(selectSenderDialog);
			}
		}

		private void StartSearchPhoneNumber(string phoneNumber)
		{
			var create = !DocumentEnvironment.EmpData.IsSecretary();

			if (!phoneNumber.StartsWith("+"))
			{
				String name = null;

				if (SystemInformation.TerminalServerSession)
				{
					try
					{
						bool sessionInfo = wtsapi32.GetWTSQuerySessionInformation(
							IntPtr.Zero, wtsapi32.WTS_CURRENT_SESSION, wtsapi32.WTSInfoClass.WTSClientName, out name, out uint bytesReturned);
					}
					catch { }
				}
				else
				{
					name = SystemInformation.ComputerName;
				}

				phoneNumber = $"+{DocumentEnvironment.PhoneData.GetInternationalNumber(phoneNumber, name)}";

				if (string.IsNullOrEmpty(phoneNumber) || phoneNumber == "+")
				{
					return;
				}
			}

			if (create)
			{
				OnCreateFaxNumberContact(phoneNumber);
			}
			else
			{
				Select.SelectSenderDialog selectSenderDialog = new Select.SelectSenderDialog(phoneNumber);
				selectSenderDialog.DialogEvent += SelectSender;
				this.OpenFormAsPseudoModalDialog(selectSenderDialog);
			}
		}

		private void SelectSender(object _, DialogEventArgs e)
		{
			try
			{
				if (e.Dialog is Select.SelectSenderDialog selectSenderDialog)
				{
					var contactContent = selectSenderDialog.ContactContent;

					switch (selectSenderDialog.DialogResult)
					{
						case DialogResult.OK:
							{
								if (textType == TextType.EmailAddress)
								{
									OnCreateEmailContact(contactContent);
								}
								else if (textType == TextType.FaxNumber)
								{
									OnCreateFaxNumberContact(contactContent);
								}

								return;
							}
						default:
							if (selectSenderDialog.DialogResult == DialogResult.Yes)
							{
								OnFoundContact(new ContactHolder(contactContent, selectSenderDialog.ContactName));

								return;
							}
							break;
					}
				}

				OnFoundNothing();
			}
			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex);
			}
		}

		private void StartCreateClient(string text, bool isCompany = false)
		{
			var message = 
				isCompany ? 
				DocumentEnvironment.StringResources.GetString("Dialog_SendFaxDialog_SendFax_Error3") :
				DocumentEnvironment.StringResources.GetString("Dialog_SendFaxDialog_SendFax_Error4");

			var url =
				isCompany ?
				$"{DocumentEnvironment.CreateClientString}{text}" :
				$"{DocumentEnvironment.CreateClientPersonString}{text}";

			var urlBowseDialog = new UrlBrowseDialog(url, message);
			urlBowseDialog.DialogEvent += SelectCreatedClient;
			this.OpenFormAsPseudoModalDialog(urlBowseDialog);
		}

		private void SelectCreatedClient(object _, DialogEventArgs e)
		{
			if (e.Dialog.DialogResult == DialogResult.OK)
			{
				UrlBrowseDialog urlDialog = e.Dialog as UrlBrowseDialog;
				urlDialog.DialogEvent -= SelectCreatedClient;
				Cookie retVal = urlDialog.Collection.GetCookie("RetVal");

				if ((retVal != null) && (retVal.Value != null))
				{
					int personID;
					string retstr = retVal.Value;

					try
					{
						personID = int.Parse(retstr.Substring(0, retstr.IndexOf("%")));
					}
					catch
					{
						personID = 0;
					}

					if (personID > 0)
					{
						OnPreFoundPerson(personID);
					}
				}
			}
		}

		private void CreateContact(object _, DialogEventArgs e)
		{
			ContactDialog contactDialog = e.Dialog as ContactDialog;
			contactDialog.DialogEvent -= CreateContact;

			if (contactDialog.DialogResult == DialogResult.OK)
			{
				if (contactDialog.ContactID > 0)
				{
					DataRow dr = DocumentEnvironment.PersonData.GetContact(contactDialog.ContactID);

					if (dr != null)
					{
						var contact = new ContactHolder(dr);
						OnFoundContact(contact);
					}
					else
					{
						MessageForm.Show(
							DocumentEnvironment.StringResources.GetString("Dialog_SendFaxDialog_SendFax_Error2"),
							DocumentEnvironment.StringResources.GetString("Error"));
					}
				}
			}
		}
		#endregion

		#region Edit text field
		private void StartSearchOnEnterAndRemoveContactOnBackspace(object _, KeyEventArgs e)
		{
			if (!keyLocker.Contains(e.KeyData))
			{
				keyLocker.Add(e.KeyData);
				try
				{
					if (e.KeyData == Keys.Enter)
					{
						OnStartSearch();

						if (textBoxPerson.Text.Length > 0)
						{
							if (InvokeRequired)
							{
								BeginInvoke((MethodInvoker)StartSearch);
							}
							else
							{
								StartSearch();
							}
						}
						else
						{
							if (InvokeRequired)
							{
								BeginInvoke((MethodInvoker)(() => StartSearchPerson(string.Empty)));
							}
							else
							{
								StartSearchPerson(string.Empty);
							}
						}
					}
					else if (e.KeyCode == Keys.Back && textBoxPerson.SelectionStart == 0)
					{
						if (canRemove)
						{
							OnRemoveLastContact();
							canRemove = false;
						}
						else
						{
							canRemove = true;
						}
					}
					else
					{
						canRemove = false;
					}
				}
				catch (Exception ex) { Data.Env.WriteToLog(ex); }
				finally
				{
					keyLocker.Remove(e.KeyData);
				}
			}
		}

		private TextType GetTextType()
		{
			if (textBoxPerson.Text.Trim().Length > 0)
			{
				if (Regex.IsMatch(
					textBoxPerson.Text.Trim(),
					"([A-Za-z0-9]+([-+._][A-Za-z0-9]+)*@[A-Za-z0-9]+([-._][A-Za-z0-9]+)*.[A-Za-z]{2,})"))
				{
					return TextType.EmailAddress;
				}
				else if (Regex.IsMatch(
					textBoxPerson.Text.Trim()
					.Replace(" ", ""), "^(\\+\\d|\\d).*\\d.*\\d"))
				{
					return TextType.FaxNumber;
				}
			}

			return TextType.SimpleText;
		}
		#endregion

		#region Combobox events
		private void ReleaseComboBoxPersonHandled(object _, KeyEventArgs e)
		{
			if (comboBoxPerson.DroppedDown)
			{
				return;
			}

			comboBoxPerson.SelectionChangeCommitted -= ChooseContactFromComboBoxPerson;
			e.Handled = false;
			comboBoxPerson.Enabled = false;
			comboBoxPerson.SelectedValue = 0;
			textBoxPerson.Focus();
		}

		private void ReleaseComboBoxPerson(object _, EventArgs __)
		{
			if (comboBoxPerson.DroppedDown)
			{
				return;
			}

			comboBoxPerson.SelectionChangeCommitted -= ChooseContactFromComboBoxPerson;
			comboBoxPerson.Enabled = false;
			comboBoxPerson.SelectedValue = 0;
			textBoxPerson.Focus();
		}

		private void SetDefaultCursor(object _, EventArgs __) =>
			Cursor.Current = Cursors.Default;

		private void ChooseContactFromComboBoxPerson(object _, EventArgs __)
		{
			canStopSend = false;
			comboBoxPerson.SelectionChangeCommitted -= ChooseContactFromComboBoxPerson;
			textBoxPerson.Focus();
			comboBoxPerson.Enabled = false;

			if (comboBoxPerson.SelectedValue is int)
			{
				var testID = (int)comboBoxPerson.SelectedValue;

				if (testID > 0)
				{
					var personId = testID;
					OnPreFoundPerson(personId);
				}
				else
				{
					switch (testID)
					{
						case -1:
							if (textType == TextType.FaxNumber)
								OnCreateFaxNumberContact(searchText);
							else if (textType == TextType.EmailAddress)
								OnCreateEmailContact(searchText);
							break;
						case -2:
							OnCreateClientCompany(searchText);
							break;
						case -3:
							OnCreateClientPerson(searchText);
							break;
						case -4:
							OnFoundContact( new ContactHolder(searchText, null));
							break;
						case -5:
							break;
						default:
							StartSearchPerson(searchText);
							break;
					}
				}
			}
		}
		#endregion
	}

	public enum TextType
	{
		SimpleText,
		EmailAddress,
		FaxNumber,
	}

	/// <summary>
	/// Параметры оповещения о найденном объекте и условии продолжения/прекращения поиска внутри класса. 
	/// При прекращении дальнейший поиск осуществляет объект, подписавшийся на событие
	/// </summary>
	public class FoundObjectEventArgs : EventArgs
	{
		public object FoundObject { get; set; }
		public bool ContinueSearch { get; set; } = false;
		public bool IsContact => FoundObject is ContactHolder;

		public FoundObjectEventArgs(object foundObject)
		{
			FoundObject = foundObject;
		}
	}

	/// <summary>
	/// Делегат оповещения о найденном объекте с возможностью перехвата выполнения дальнейшего поиска
	/// </summary>
	/// <param name="sender"></param>
	/// <param name="args"></param>
	public delegate void FoundObjectEventHandler(object sender, FoundObjectEventArgs args);
}