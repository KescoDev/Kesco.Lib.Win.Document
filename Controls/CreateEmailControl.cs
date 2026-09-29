using Kesco.Lib.Win.Document.Blocks;
using Kesco.Lib.Win.Document.Classes;
using Kesco.Lib.Win.Document.Components;
using Kesco.Lib.Win.Document.Dialogs;

using Microsoft.Exchange.WebServices.Data;
using MSDN.Html.Editor;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Task = System.Threading.Tasks.Task;
using Timer = System.Windows.Forms.Timer;

using static Kesco.Lib.Win.Data.DALC.Corporate.EmployeeDALC;
using System.Threading;
using Kesco.Lib.Win.DocumentImageEditor;

namespace Kesco.Lib.Win.Document.Controls
{
	/// <summary>
	/// контрол для управления отправкой документов по email
	/// </summary>
	public class CreateEmailControl : UserControl
	{
		#region fields
		private readonly ComponentResourceManager resources = new ComponentResourceManager(typeof(CreateEmailControl));

		private readonly SendFromArchiveDialogImageEditor editor;
		private readonly ContactControl contactControl;

		private readonly Pen borderPen;
		private readonly Color emptyBackColor;
		private readonly int basicMarginSize;
		private readonly int minFlowLayoutPanelHeight;

		private readonly TableLayoutPanel tableLayoutPanelSendEmail = new TableLayoutPanel();
		private readonly FlowLayoutPanel flowLayoutPanelSendEmail = new FlowLayoutPanel();
		private readonly Button buttonSend = new Button();
		private readonly Label labelSendIndication = new Label();

		private readonly Label labelFrom = new Label();
		private readonly ComboBox comboBoxFrom = new ComboBox();
		private readonly LinkLabel labelTo = new LinkLabel();
		private readonly Label labelTitle = new Label();
		private readonly RichTextBox richTextBoxTitle = new RichTextBox();
		private readonly FlexibleFlowLayoutPanel titlePanel;
		private readonly Label labelAttachments = new Label();
		private readonly AttachmentsCollectionControl attachmentsCollectionControl;
		private readonly HtmlEditorControl emailTextHTMLeditor = new HtmlEditorControl();

		private List<DocumentEnvironment.EmailAddressHolder> senders;
		private DocumentEnvironment.EmailAddressHolder selectedSender = null;
		private readonly Timer toolStripButtonSendIndicationTimer = new Timer() { Interval = 500 };
		private readonly ExchangeService service = GetExchangeService();
		private readonly ExtendedPropertyDefinition uidExtendedPropertyDefinition = new ExtendedPropertyDefinition(1, MapiPropertyType.String);
		private StreamingSubscription subscription = null;
		private StreamingSubscriptionConnection connection = null;
		private ExtendedProperty uidExtendedProperty;
		private readonly List<int> loggedIDs = new List<int>();

		private bool useManySenders = true;
		private bool preSendStarted = false;
		private bool sendStarted = false;
		private string subject = null;
		private readonly int minutesToSeekSentLetter = 2;
		private bool hasBeenStartedWriteToLog = false;
		#endregion

		/// <summary>
		/// Событие оповещения о завершении отправки писем
		/// </summary>
		public event EventHandler HasFinished;

		/// <summary>
		/// Событие оповещения о выборе подлежащего к отправке изображения
		/// </summary>
		public event NotifyOfSelectedImageEventHandler SelectImageToSend;

		/// <summary>
		/// Событие оповещения о перетаскивании документов в панель ссылок на файлы
		/// </summary>
		public event DragEventHandler AddDocumentsByDropping;

		#region public properties
		public int MinFlowLayoutPanelHeight => minFlowLayoutPanelHeight;
		public bool SendStarted => sendStarted;
		public bool CanSendToEmployee
		{
			get => contactControl.CanSendToEmployee;
			set { contactControl.CanSendToEmployee = value; }
		}
		#endregion

		/// <summary>
		/// контрол для управления отправкой документов по email
		/// </summary>
		/// <param name="documents">главная коллекция документов</param>
		/// <param name="personSearchBlock">блок поиска и используется для стандартного вычисления базовых высот панелей</param>
		/// <param name="emptyBackColor">цвет фона панелей</param>
		/// <param name="borderPen">линия для рамок</param>
		/// <param name="basicMarginSize">размер отступов</param>
		public CreateEmailControl(
			SynchronizedObservableCollectionOfCollections<DocumentModelToSend> documents, 
			SendFromArchiveDialogImageEditor editor, 
			PersonSearchBlock personSearchBlock,
			Color emptyBackColor, Pen borderPen, int basicMarginSize)
		{
			this.editor = editor;
			this.borderPen = borderPen;
			this.basicMarginSize = basicMarginSize;
			this.emptyBackColor = emptyBackColor;
			this.minFlowLayoutPanelHeight = personSearchBlock.MinHeight;
			this.contactControl = new ContactControl(personSearchBlock, emptyBackColor, basicMarginSize, 3);
			this.attachmentsCollectionControl = new AttachmentsCollectionControl(
				documents, SendType.Email, editor, emptyBackColor, minFlowLayoutPanelHeight, borderPen, basicMarginSize, 5);
			this.titlePanel = new FlexibleFlowLayoutPanel(minFlowLayoutPanelHeight, basicMarginSize, 1, richTextBoxTitle);

			SetupSenders();
			InitializeComponent();
		}

		#region Sender
		private void SetupSenders()
		{
			senders = 
				useManySenders ? 
				DocumentEnvironment.AllAllowedMailBoxes : 
				new List<DocumentEnvironment.EmailAddressHolder>()
				{
					new DocumentEnvironment.EmailAddressHolder(
						new EmailAddress(DocumentEnvironment.MailMainNickname, DocumentEnvironment.MailMainAddress),
						DocumentEnvironment.EmailTypeEnum.Main)
				};

			if (senders.Count != 1)
			{
				var mainEmailAddress = senders.Where(x => x.EmailType == DocumentEnvironment.EmailTypeEnum.Main).FirstOrDefault().EmailAddress.Address;
				var mainFIO = DocumentEnvironment.EmpData.GetFullNameByEmail(mainEmailAddress)??string.Empty;

				foreach (var sender in senders)
				{
					sender.EmailAddress.Name = 
						sender.EmailType == DocumentEnvironment.EmailTypeEnum.External ? 
						DocumentEnvironment.EmpData.GetFullNameByEmail(sender.EmailAddress.Address)??string.Empty :
						mainFIO;
				}

				senders.Sort((x, y) => x.EmailAddress.Address.CompareTo(y.EmailAddress.Address));
				senders.Sort((x, y) => x.EmailAddress.Name.CompareTo(y.EmailAddress.Name));
				senders.Sort((x, y) => x.EmailType.CompareTo(y.EmailType));

				comboBoxFrom.DataSource = senders;
				comboBoxFrom.DisplayMember = "EmailAddress";
			}

			selectedSender = senders[0];
		}

		private void SelectSender(object o, EventArgs e)
		{
			selectedSender = comboBoxFrom.SelectedItem as DocumentEnvironment.EmailAddressHolder;
			contactControl.Focus();
		}
		#endregion

		#region Common methods
		private void InitializeComponent()
		{
			this.tableLayoutPanelSendEmail.Name = "tableLayoutPanelSendEmail";
			this.tableLayoutPanelSendEmail.Dock = DockStyle.Fill;
			this.tableLayoutPanelSendEmail.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
			this.tableLayoutPanelSendEmail.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
			this.tableLayoutPanelSendEmail.Controls.Add(this.flowLayoutPanelSendEmail, 0, 0);
			this.tableLayoutPanelSendEmail.SetColumnSpan(this.flowLayoutPanelSendEmail, 2);
			if (!(senders is null) && senders.Count > 1)
			{
				this.tableLayoutPanelSendEmail.Controls.Add(this.labelFrom, 0, 1);
				this.tableLayoutPanelSendEmail.Controls.Add(this.comboBoxFrom, 1, 1);
			}
			this.tableLayoutPanelSendEmail.Controls.Add(this.labelTo, 0, 2);
			this.tableLayoutPanelSendEmail.Controls.Add(this.contactControl, 1, 2);
			this.tableLayoutPanelSendEmail.Controls.Add(this.labelTitle, 0, 3);
			this.tableLayoutPanelSendEmail.Controls.Add(this.titlePanel, 1, 3);
			this.tableLayoutPanelSendEmail.Controls.Add(this.labelAttachments, 0, 4);
			this.tableLayoutPanelSendEmail.Controls.Add(this.attachmentsCollectionControl, 1, 4);
			this.tableLayoutPanelSendEmail.Controls.Add(this.emailTextHTMLeditor, 0, 5);
			this.tableLayoutPanelSendEmail.SetColumnSpan(this.emailTextHTMLeditor, 2);

			this.flowLayoutPanelSendEmail.Name = "flowLayoutPanelSendEmail";
			this.flowLayoutPanelSendEmail.AutoSize = true;
			this.flowLayoutPanelSendEmail.AutoSizeMode = AutoSizeMode.GrowAndShrink;
			this.flowLayoutPanelSendEmail.Dock = DockStyle.Fill;
			this.flowLayoutPanelSendEmail.Controls.Add(this.buttonSend);
			this.flowLayoutPanelSendEmail.Controls.Add(this.labelSendIndication);

			this.buttonSend.Name = "buttonSend";
			this.buttonSend.FlatStyle = FlatStyle.Popup;
			resources.ApplyResources(this.buttonSend, "buttonSend");
			this.buttonSend.Margin = new Padding(basicMarginSize);
			this.buttonSend.AutoSize = true;
			this.buttonSend.TextImageRelation = TextImageRelation.ImageBeforeText;
			this.buttonSend.Image =
				new Bitmap(resources.GetObject("buttonSendImage") as Image, new Size(16, 16));
			this.buttonSend.AutoSize = false;
			this.buttonSend.Width = buttonSend.Width + buttonSend.Image.Width;
			this.buttonSend.Click += this.StartSend;
			new ToolTip().SetToolTip(buttonSend, resources.GetString("buttonSend.ToolTipText"));

			this.labelSendIndication.Name = "labelSendIndication";
			this.labelSendIndication.Margin = new Padding(basicMarginSize);
			this.labelSendIndication.TextAlign = ContentAlignment.MiddleLeft;
			this.labelSendIndication.Visible = false;
			this.labelSendIndication.AutoSize = true;
			this.labelSendIndication.Dock = DockStyle.Fill;
			this.labelSendIndication.Enabled = false;

			this.toolStripButtonSendIndicationTimer.Tick += (o, e) => 
				this.labelSendIndication.Visible = !this.labelSendIndication.Visible;

			this.labelTo.Name = "labelTo";
			resources.ApplyResources(this.labelTo, "labelTo");
			this.labelTo.AutoSize = true;
			this.labelTo.Margin = new Padding(basicMarginSize, basicMarginSize, 0, 0);
			this.labelTo.Dock = DockStyle.Top;
			this.labelTo.ImeMode = ImeMode.NoControl;
			this.labelTo.TextAlign = ContentAlignment.MiddleLeft;
			this.labelTo.LinkClicked += (o, e) => contactControl.StartSearchPerson(); 

			this.contactControl.Name = "contactControl";
			this.contactControl.AutoSize = true;
			this.contactControl.Dock = DockStyle.Fill;
			this.contactControl.Margin = new Padding(0, 0, 0, basicMarginSize);
			this.contactControl.PartialBordering(borderPen);
			this.contactControl.ReadyToSend += Send;
			this.contactControl.StopSend += (o, e) => 
			{ 
				sendStarted = false;
				preSendStarted = false;
			};

			if (!(senders is null) && senders.Count > 1)
			{
				this.labelFrom.Name = "labelFrom";
				resources.ApplyResources(this.labelFrom, "labelFrom");
				this.labelFrom.AutoSize = true;
				this.labelFrom.ImeMode = ImeMode.NoControl;
				this.labelFrom.Dock = DockStyle.Top;
				this.labelFrom.Margin = new Padding(basicMarginSize, basicMarginSize, 0, 0);
				this.labelFrom.TextAlign = ContentAlignment.MiddleLeft;

				this.comboBoxFrom.Name = "comboBoxFrom";
				this.comboBoxFrom.Font = this.contactControl.Font;
				this.comboBoxFrom.FlatStyle = FlatStyle.Flat;
				this.comboBoxFrom.BackColor = emptyBackColor;
				this.comboBoxFrom.ItemHeight = this.minFlowLayoutPanelHeight;
				this.comboBoxFrom.DropDownStyle = ComboBoxStyle.DropDownList;
				this.comboBoxFrom.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top | AnchorStyles.Bottom;
				this.comboBoxFrom.Enabled = true;
				this.comboBoxFrom.Margin = new Padding(0, basicMarginSize, 0, basicMarginSize);
				this.comboBoxFrom.PartialBordering(borderPen);
				this.comboBoxFrom.KeyUp += (_, __) => comboBoxFrom.DroppedDown = true;
				this.comboBoxFrom.SelectionChangeCommitted += SelectSender;
				this.comboBoxFrom.SizeChanged += (o, e) => this.comboBoxFrom.Refresh();//исправляет глюк отображения комбобокса
			}

			this.labelTitle.Name = "labelTitle";
			resources.ApplyResources(this.labelTitle, "labelTitle");
			this.labelTitle.Name = "labelTitle";
			this.labelTitle.AutoSize = true;
			this.labelTitle.Dock = DockStyle.Top;
			this.labelTitle.Margin = new Padding(basicMarginSize, basicMarginSize, 0, 0);
			this.labelTitle.ImeMode = ImeMode.NoControl;
			this.labelTitle.TextAlign = ContentAlignment.MiddleLeft;

			this.richTextBoxTitle.Name = "richTextBoxTitle";
			this.richTextBoxTitle.Multiline = false;
			this.richTextBoxTitle.MaxLength = 255; //according to RFC 2822
			this.richTextBoxTitle.SimplifyTextFormatAndFitLines(basicMarginSize);
			this.richTextBoxTitle.MouseUp += SendDocumentsFromArchiveDialog.ShowContextMenuCopyPaste;

			this.titlePanel.BackColor = richTextBoxTitle.BackColor;
			this.titlePanel.Margin = new Padding(0, 0, 0, basicMarginSize);
			this.titlePanel.PartialBordering(borderPen);

			this.labelAttachments.Name = "labelAttachments";
			resources.ApplyResources(this.labelAttachments, "labelAttachments");
			this.labelAttachments.AutoSize = true;
			this.labelAttachments.Dock = DockStyle.Top;
			this.labelAttachments.Margin = new Padding(basicMarginSize, basicMarginSize, 0, 0);
			this.labelAttachments.ImeMode = ImeMode.NoControl;
			this.labelAttachments.TextAlign = ContentAlignment.MiddleLeft;

			this.attachmentsCollectionControl.SelectImageToSend += 
				(o, e) => SelectImageToSend(o, e);
			this.attachmentsCollectionControl.Dock = DockStyle.Fill;
			this.attachmentsCollectionControl.Margin = new Padding(0, 0, 0, basicMarginSize);
			this.attachmentsCollectionControl.AutoSize = true;
			this.attachmentsCollectionControl.AddDocumentsByDropping +=
				(o, e) => { this.AddDocumentsByDropping?.Invoke(o, e); };

			this.emailTextHTMLeditor.Name = "emailTextHTMLeditor";
			this.emailTextHTMLeditor.InnerText = null;
			this.emailTextHTMLeditor.Dock = DockStyle.Fill;
			this.emailTextHTMLeditor.SmoothToolStripPanelEdge();
			this.emailTextHTMLeditor.Margin = new Padding(basicMarginSize * 3, basicMarginSize, basicMarginSize * 3, basicMarginSize * 3);
			this.emailTextHTMLeditor.PartialBordering(borderPen);

			this.Name = "createEmailControl";
			this.Controls.Add(tableLayoutPanelSendEmail);
			this.ActiveControl = richTextBoxTitle;
			this.AutoScaleMode = AutoScaleMode.Font;
			this.Load += SetHtmEditorParameters;
		}

		private void SafeInvoke(Control control, Action action)
		{
			if (control is null || control.Disposing || control.IsDisposed)
			{
				return;
			}
			else
			{
				if (control.InvokeRequired)
				{
					control.Invoke(action);
				}
				else
				{
					action();
				}
			}
		}
		#endregion

		#region HTMLEditor
		private void SetHtmEditorParameters(object _, EventArgs __)
		{
			var autoAddSign = false;
			var signatureHTML = string.Empty;

			try
			{
				if (!(service is null))
				{
					UserConfiguration uc = UserConfiguration.Bind(
						service,
						"OWA.UserOptions",
						WellKnownFolderName.Root,
						UserConfigurationProperties.Dictionary);

					uc.Load(UserConfigurationProperties.Dictionary);

					if (uc.Dictionary.ContainsKey("signaturehtml"))
					{
						signatureHTML = $"{uc.Dictionary["signaturehtml"]}";
					}

					if (uc.Dictionary.ContainsKey("autoaddsignature"))
					{
						autoAddSign = Convert.ToBoolean(uc.Dictionary["autoaddsignature"]);
					}

					this.emailTextHTMLeditor.SetupHTMLEditorDragDrop(this);
				}
			}
			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex);
			}

			if (autoAddSign)
			{
				emailTextHTMLeditor.InnerHtml += RemoveHTMLBody(signatureHTML);
			}
		}

		private string RemoveHTMLBody(string html)
		{
			string retVal = html;

			if (html.StartsWith("<html"))
			{
				retVal = Regex.Replace(html, "<[\\/ ]?html\\s*>", "").Trim();
			}

			if (retVal.StartsWith("<body"))
			{
				retVal = Regex.Replace(retVal, "<[\\/ ]?body\\s*>", "").Trim();
			}

			return retVal;
		}
		#endregion

		#region Exchange service
		private static ExchangeService GetExchangeService()
		{
			var exchangePath = DocumentEnvironment.FullExchangeServerEwsUrl;
			ExchangeService service = null;

			if (!string.IsNullOrEmpty(exchangePath))
			{
				service = new ExchangeService(ExchangeVersion.Exchange2010_SP1)
				{
					Url = new Uri(exchangePath),
					UseDefaultCredentials = true,
				};
			}

			return service;
		}

		private void CreateSubscribtion()
		{
			subscription = service.SubscribeToStreamingNotifications(new FolderId[] { WellKnownFolderName.SentItems }, EventType.Created);
			connection = new StreamingSubscriptionConnection(service, 1);
			connection.AddSubscription(subscription);
			connection.OnNotificationEvent += Subscription_OnNotificationEvent;
			connection.OnSubscriptionError += Subscription_OnSubscriptionError;
			connection.OnDisconnect += Subscription_OnDisconnect;
			connection.Open();
		}

		private void Subscription_OnDisconnect(object _, SubscriptionErrorEventArgs __)
		{
			if (!sendStarted)
			{
				return;
			}

			try
			{
				RemoveSubscription();
				FinishSendOperations(false);
			}
			catch { }
		}

		private void Subscription_OnSubscriptionError(object sender, SubscriptionErrorEventArgs e)
		{
			if (e.Exception is null)
			{
				return;
			}

			Data.Env.WriteToLog(e.Exception);
			Subscription_OnDisconnect(sender, e);
		}

		private void Subscription_OnNotificationEvent(object _, NotificationEventArgs e)
		{
			if (hasBeenStartedWriteToLog)
			{
				return;
			}

			var newMails = e.Events
				.OfType<ItemEvent>()
				.Where(ie => ie.EventType == EventType.Created)
				.Select(ie => ie.ItemId);

			if (newMails is null || !newMails.Any())
			{
				return;
			}

			var item = service
				.BindToItems(
					newMails,
					new PropertySet(
						BasePropertySet.FirstClassProperties,
						ItemSchema.HasAttachments,
						uidExtendedPropertyDefinition))
				.Select(a => a.Item)
				.Where(it => it is EmailMessage)
				.Cast<EmailMessage>()
				.First(em => !ItemIsNotValidLetter(em));

			if (!(item is null))
			{
				var conversationId = item.ConversationId.UniqueId;
				var itemId = item.Id.UniqueId;
				hasBeenStartedWriteToLog = true;

				try
				{
					foreach (var lid in loggedIDs)
					{
						DocumentEnvironment.LogEmailData.SetConversationIdAndEmailId(lid, conversationId, itemId);
					}

					RemoveAttachment(item);
					FinishSendOperations(true);
				}
				catch (Exception ex)
				{
					Data.Env.WriteToLog(ex);
				}
			}
		}

		private void RemoveSubscription()
		{
			if (connection != null)
			{
				try
				{
					if (subscription != null)
						subscription.Unsubscribe();
				}
				finally
				{
					Disconnect();
				}
			}

			subscription = null;
			connection = null;
		}

		private void Disconnect()
		{
			if (!(connection is null) && connection.IsOpen)
			{
				connection.Close();
				connection = null;
			}
		}
		#endregion

		#region Send process
		private void StartSend(object _, EventArgs __)
		{
			if (preSendStarted)
			{
				return;
			}

			preSendStarted = true;
			contactControl.CheckForSend();
		}

		private bool CheckForEmptyTitle()
		{
			var title = richTextBoxTitle.Text;

			if ( string.IsNullOrEmpty(title) || title.Trim().Length < 3 )
			{
				var form = new MessageForm(
					DocumentEnvironment.StringResources.GetString("SendDocumentsFromArchiveDialogNoTitleMessage"),
					DocumentEnvironment.StringResources.GetString("Warning"),
					MessageBoxButtons.YesNo)
				{
					StartPosition = FormStartPosition.CenterParent
				};

				form.ShowDialog(FindForm());

				if (form.DialogResult != DialogResult.Yes)
				{
					contactControl.Focus();
					preSendStarted = false;
					sendStarted = false;
					return true;
				}
				else
				{
					return false;
				}
			}

			return false;
		}

		private bool CheckForEmptyContacts()
		{
			if (!contactControl.AllContacts.Any())
			{
				var form = new MessageForm(
					DocumentEnvironment.StringResources.GetString("SendDocumentsFromArchiveDialogNoRecipientMessage"),
					DocumentEnvironment.StringResources.GetString("Warning"),
					MessageBoxButtons.OK)
				{
					StartPosition = FormStartPosition.CenterParent
				};

				form.ShowDialog(FindForm());
				contactControl.Focus();
				preSendStarted = false;
				sendStarted = false;
				return true;
			}

			return false;
		}

		private bool CheckForEmptyAttachments()
		{
			if (!attachmentsCollectionControl.SortedImagesToSend.Any())
			{
				var mf = new MessageForm(
					DocumentEnvironment.StringResources.GetString("SendDocumentsFromArchiveDialogNoAttachmentsMessage"),
					DocumentEnvironment.StringResources.GetString("Warning"),
					MessageBoxButtons.YesNo, MessageBoxDefaultButton.Button2);

				if (mf.ShowDialog(FindForm()) != DialogResult.Yes)
				{
					attachmentsCollectionControl.Focus();
					preSendStarted = false;
					sendStarted = false;
					return true;
				}
			}

			return false;
		}

		private bool TrySetTemporaryPrimaryEmailAddress(DocumentEnvironment.EmailAddressHolder selectedSender)//временная замена прокси адреса на основной
		{
			EmailSubstitutionResult substitutionResult;

			if (selectedSender.EmailType == DocumentEnvironment.EmailTypeEnum.Proxy)
			{
				try
				{
					substitutionResult = DocumentEnvironment.EmpData.SubstituteEmailAddressAsMain(selectedSender.EmailAddress.Address, out _);
				}
				catch 
				{
					substitutionResult = EmailSubstitutionResult.FailSubstitution;
				}
			}
			else
			{
				substitutionResult = EmailSubstitutionResult.CancelSubstitution;
			}

			if (substitutionResult == EmailSubstitutionResult.FailSubstitution)
			{
				var messageText = string.Format(resources.GetString("ImpossibleToUseEmailAddressWarning"), selectedSender.EmailAddress.Address);
				//$"Данный адрес эл.почты отправителя ({selectedSender.EmailAddress.Address}) использовать невозможно. " +
				//$"Попробуйте использовать другой адрес или обратитесь в службу поддержки");

				MessageBox.Show(messageText);
				
				return false;
			}

			return true;
		}

		private bool TryReturnMainEmailAddressAsPrimary()
		{
			EmailSubstitutionResult substitutionResult;
			var mainSender = senders.Where(x => x.EmailType == DocumentEnvironment.EmailTypeEnum.Main).FirstOrDefault();
			string resultEmailAddress = resources.GetString("unknown");

			try
			{
				substitutionResult = DocumentEnvironment.EmpData.SubstituteEmailAddressAsMain(mainSender.EmailAddress.Address, out resultEmailAddress);
			}
			catch
			{
				substitutionResult = EmailSubstitutionResult.FailSubstitution;
			}

			if (substitutionResult == EmailSubstitutionResult.FailSubstitution)
			{
				var messageText = string.Format(resources.GetString("ReturnMainEmailAddressManuallyPrompt"), resultEmailAddress);
				//$"Внимание! Обратный адрес эл.почты был изменён на {resultEmailAddress}. " +
				//$"Вернуть основной обратный адрес можно на главной странице браузера в разделе \"Личная информация\"");

				MessageBox.Show(messageText);

				return false;
			}

			return true;
		}

		private Task AttachFileBytesTask(EmailMessage cit, DocumentModelItemToSend indexedImage, CancellationTokenSource cts)
		{
			var ct = cts.Token;

			return new Task(() => 
			{
				if (ct.IsCancellationRequested)
				{
					return;
				}

				try
				{
					_ = GenerateAttachment(cit, indexedImage);
				}
				catch (Exception ex)
				{
					Data.Env.WriteToLog(ex, "cannot attach file");

					Error.ErrorShower.OnShowError(
						this,
						$"{DocumentEnvironment.StringResources.GetString("Dialogs_SendFaxDialog_FileAttachError")}\n{indexedImage.DocumentName}",
						DocumentEnvironment.StringResources.GetString("Error"));

					sendStarted = false;
					Freeze(false);
					SendResultIndication(false);
					TryReturnMainEmailAddressAsPrimary();
					cts.Cancel();
				}
			}, ct);
		}

		private void Send(object _, EventArgs __)
		{
			if (sendStarted)
			{
				return;
			}

			sendStarted = true;

			if (CheckForEmptyContacts() || CheckForEmptyAttachments() || CheckForEmptyTitle())
			{
				SendResultIndication(false);
				sendStarted = false;
				return;
			}

			Freeze(true);
			preSendStarted = false;

			if (!(service is null))
			{
				if (!TrySetTemporaryPrimaryEmailAddress(selectedSender))
				{
					sendStarted = false;
					Freeze(false);
					SendResultIndication(false);
					return;
				}

				var cit = new EmailMessage(service);
				subject = richTextBoxTitle.Text;

				cit.Subject = subject;
				cit.Body = new MessageBody(BodyType.HTML, emailTextHTMLeditor.DocumentHtml);
				cit.IsRead = true;
				cit.From = selectedSender.EmailAddress;

				var resipients = contactControl.AllContacts.Select(x => x.EmailAddress).ToList();
				cit.ToRecipients.AddRange(resipients);

				int loggedID = 0;
				loggedIDs.Clear();

				var currentEmployeeId = DocumentEnvironment.CurEmp.ID;

				foreach (var its in attachmentsCollectionControl.SortedImagesToSend.Where(x => !x.IsNotFromDB))
				{
					foreach (var ch in contactControl.AllContacts)
					{
						loggedID = DocumentEnvironment.LogEmailData.LogEmail(
							its.DocumentID,
							its.ID,
							currentEmployeeId,
							selectedSender.EmailAddress.Name,
							selectedSender.EmailAddress.Address,
							ch.EmailAddress.Name,
							ch.EmailAddress.Address,
							ch.PersonID,
							ch.SubordinatePersonID,
							cit.Subject,
							cit.Body.Text);

						if (loggedID > 0)
						{
							loggedIDs.Add(loggedID);
							its.LogId = loggedID;//будет переписано при каждом проходе. останется последний
						}
						else
						{
							sendStarted = false;
							Freeze(false);
							SendResultIndication(false);
							TryReturnMainEmailAddressAsPrimary();

							return;
						}
					}

					its.SendType = SendType.Email;
				}

				var cts = new CancellationTokenSource();
				var attachTasks = attachmentsCollectionControl.SortedImagesToSend.Select(x => AttachFileBytesTask(cit, x, cts)).ToList();
				
				editor.BatchProcessing(attachTasks, false, () =>
				{
					if (cts.IsCancellationRequested)
					{
						return;
					}
					else
					{
						var uid = Guid.NewGuid().ToString();
						cit.SetExtendedProperty(uidExtendedPropertyDefinition, uid);
						uidExtendedProperty = cit.ExtendedProperties[0];//по этой проперти потом ищем в подписке от эксч.сервера письмо, из которого берём conversationId и itemId 

						try
						{
							CreateSubscribtion();
							cit.SendAndSaveCopy();
							Freeze(true);
						}
						catch (Exception ex)
						{
							if (!ex.Message.Contains("Insufficient Storage"))
							{
								Data.Env.WriteToLog(ex, DocumentEnvironment.FullExchangeServerEwsUrl);
								Error.ErrorShower.OnShowError(this, ex.Message, DocumentEnvironment.StringResources.GetString("Error"));
							}
							else
							{
								Error.ErrorShower.OnShowError(
									this,
									"Не удалось присоеденить документ. Превышен объём сообщения или не доступен почтовый ящик.",
									DocumentEnvironment.StringResources.GetString("Error"));
							}

							Freeze(false);
							SendResultIndication(false);
							TryReturnMainEmailAddressAsPrimary();
							sendStarted = false;

							return;
						}
					}
				});
			}

			{
				foreach (var its in attachmentsCollectionControl.SortedImagesToSend.Where(x => x.FaxID > 0))
					System.Threading.Tasks.Task.Factory.StartNew(() => { DocumentEnvironment.FaxOutData.MarkResend(its.FaxID); });

				foreach (var its in attachmentsCollectionControl.SortedImagesToSend.Where(x => x.EditedFileName != null))
					Slave.DeleteFile(its.EditedFileName);
			}
		}

		private bool ItemIsNotValidLetter(Item item)
		{
			return
				uidExtendedProperty is null ||
				item is null ||
				item.ExtendedProperties is null ||
				!item.ExtendedProperties.Contains(uidExtendedProperty) ||
				item.ConversationId is null ||
				string.IsNullOrEmpty(item.ConversationId.UniqueId) ||
				item.Id is null ||
				string.IsNullOrEmpty(item.Id.UniqueId);
		}

		private FileAttachment GenerateAttachment(EmailMessage mail, DocumentModelItemToSend its)
		{
			var im = editor.GetImageModelFromCacheOrBuildIt(its);
			var extension = im.GetExtension();
			var attachmentName = $"{its.BuildFileToSendName()}.{extension}";

			byte[] bytes;

			if (its.IsNotFromDB)
			{
				bytes = im.GetSavedBytes(false, null,new TiffAnnotationView());
			}
			else
			{
				var mark = ImageToSendLogParameters.BuildMark(its);
				bytes = im.GetSavedBytes(true, mark, new TiffAnnotationView());
			}

			FileAttachment fat = mail.Attachments.AddFileAttachment(attachmentName, bytes);

			var contentType = $"application/{extension}";

			switch (im.ImageFileFormatChosen)
			{
				case DocumentImageEditor.Models.ImageFileFormat.Tiff:
					contentType = "image/tiff";
					break;
				case DocumentImageEditor.Models.ImageFileFormat.Bmp:
					contentType = "image/bmp";
					break;
				case DocumentImageEditor.Models.ImageFileFormat.Gif:
					contentType = "image/gif";
					break;
				case DocumentImageEditor.Models.ImageFileFormat.Jpg:
					contentType = "image/jpeg";
					break;
				case DocumentImageEditor.Models.ImageFileFormat.Png:
					contentType = "image/png";
					break;
				default:
					break;
			}

			fat.ContentType = contentType;

			return fat;
		}

		private void ControlsEnabled(bool able)
		{
			this.buttonSend.Enabled = able;
			this.comboBoxFrom.Enabled = able;
			this.labelTo.Enabled = able;
			this.contactControl.EnabledAll(able);
		}

		private void Freeze(bool yes)
		{
			SafeInvoke(this, () =>
			{
				this.Cursor = yes ? Cursors.WaitCursor : Cursors.Default;
				labelSendIndication.Text = yes ? resources.GetString("The emails are being sent") : string.Empty;
				ControlsEnabled(!yes);

				if (yes)
				{
					toolStripButtonSendIndicationTimer.Start();
				}
				else
				{
					toolStripButtonSendIndicationTimer.Stop();
				}
			});
		}

		private void OnHasFinished() => HasFinished?.Invoke(this, EventArgs.Empty);

		private void SendResultIndication(bool success)
		{
			SafeInvoke(this, () =>
			{

				labelSendIndication.Visible = true;
				labelSendIndication.Text =
					success ?
					resources.GetString("The emails have been sent") :
					resources.GetString("The emails have not been sent");

				var toolStripButtonSendIndicationReleaseTimer = new Timer() { Interval = 5000 };

				toolStripButtonSendIndicationReleaseTimer.Tick += (o, e) =>
				{
					labelSendIndication.Visible = false;
					toolStripButtonSendIndicationReleaseTimer.Stop();
					toolStripButtonSendIndicationReleaseTimer.Dispose();
				};

				toolStripButtonSendIndicationReleaseTimer.Start();
			});
		}

		private void FinishSendOperations(bool success)
		{
			if (!success)
			{
				Data.Env.WriteToLog(new Log.LogicalException(
					$"прошло {(int)(minutesToSeekSentLetter * 60)} секунд проверки. Сообщение не найдено",
					$"Ожидаемый uid = {(uidExtendedProperty is null ? "" : uidExtendedProperty.Value)}\n{DocumentEnvironment.FullExchangeServerEwsUrl}",
					Assembly.GetExecutingAssembly().GetName(),
					MethodBase.GetCurrentMethod().ToString()));
			}

			RemoveSubscription();
			uidExtendedProperty = null;
			hasBeenStartedWriteToLog = false;
			sendStarted = false;
			Freeze(false);
			SendResultIndication(success);
			TryReturnMainEmailAddressAsPrimary();
			OnHasFinished();
		}

		private bool RemoveAttachment(EmailMessage message)
		{
			if(message is null)
			{
				return false;
			}

			if (message.HasAttachments)
			{
				message.Load();
			}

			for (int i = message.Attachments.Count; i > 0; i--)
			{
				try
				{
					message.Attachments.RemoveAt(i - 1);
				}
				catch (Exception ex)
				{
					Cursor = Cursors.Default;
					Data.Env.WriteToLog(ex, DocumentEnvironment.FullExchangeServerEwsUrl);
					Error.ErrorShower.OnShowError(this, ex.Message, DocumentEnvironment.StringResources.GetString("Error"));
				}
			}

			foreach (var its in attachmentsCollectionControl.SortedImagesToSend)
			{
				try
				{
					var documentLinkName = its.BuildFileToSendName();

					if(its.IsNotFromDB)//подменяем на текстовый файл с названием файла
					{
						FileAttachment fat = message.Attachments.AddFileAttachment(
							$"{documentLinkName}.txt", Encoding.UTF8.GetBytes(documentLinkName));

						fat.ContentType = "text/plain";
					}
					else//подменяем на ссылку, которая открывается в архиве
					{
						var url = LinkAndProtocolHolder.MakeUrl(its.DocumentID, its.ID);//  Environment.MakeDocviewProtocolUrl(its.DocID, its.ImageID);
						var documentLinkHTMLContent = LinkAndProtocolHolder.MakeLinkContent(documentLinkName, url);//  Environment.MakeDocumentLinkContentAsHTMLtext(documentLinkName, url);

						FileAttachment fat = message.Attachments.AddFileAttachment(
							$"{documentLinkName}.htm", Encoding.UTF8.GetBytes(documentLinkHTMLContent));

						fat.ContentType = "text/html";
					}
				}
				catch (Exception ex)
				{
					Data.Env.WriteToLog(ex, DocumentEnvironment.FullExchangeServerEwsUrl);
					Error.ErrorShower.OnShowError(this, ex.Message, DocumentEnvironment.StringResources.GetString("Error"));
				}
			}

			message.Update(ConflictResolutionMode.AlwaysOverwrite);

			return true;
		}
		#endregion
	}
}