using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Kesco.Lib.Win.Document.Classes;
using Kesco.Lib.Win.Document.Components;
using Kesco.Lib.Win.Document.Controls;
using System.ComponentModel;
using System.Collections.Generic;
using System.Diagnostics;
using Kesco.Lib.Win.Document.Blocks;
using Kesco.Lib.Win.DocumentImageEditor;
using System.IO;
using Kesco.Lib.Win.Data.DALC.Documents;
using System.Threading.Tasks;
using Kesco.Lib.Win.Document.Extentions;

namespace Kesco.Lib.Win.Document.Dialogs
{
	/// <summary>
	/// Диалог для отправки изображений документов из архива (по эл.почте и на выгрузку на диск)
	/// </summary>
	public class SendDocumentsFromArchiveDialog : FreeDialog
	{
		#region fields
		private static readonly ComponentResourceManager resources = new ComponentResourceManager(typeof(SendDocumentsFromArchiveDialog));
		private readonly SendType sendType;
		private readonly string folderName = null;

		private readonly Microsoft.WindowsAPICodePack.Dialogs.CommonOpenFileDialog openFilesDialog =
			new Microsoft.WindowsAPICodePack.Dialogs.CommonOpenFileDialog() { IsFolderPicker = false, EnsureFileExists = true, Multiselect = true };

		private readonly static int basicMarginSize = 4;
		private readonly Pen borderPen = new Pen(Brushes.Gray, 1);
		private readonly Color emptyBackColor = Color.White;
		private readonly ToolTip toolTip = new ToolTip();

		private readonly TableLayoutPanel tableLayoutPanelMain = new TableLayoutPanel();
		private readonly SplitContainer splitContainerMain = new SplitContainer();
		private readonly SelectImagesControl selectImagesControl; //выбор для отправки
		private readonly TabControl tabControlMain = new TabControl();

		private readonly FlowLayoutPanel flowLayoutPanelTools = new FlowLayoutPanel();
		private readonly Button buttonSaveSelectedImagesWithParameters = new Button();
		private readonly Button buttonAddDocumentsToSend = new Button();
		private readonly Button buttonAddFilesToSend = new Button();
		private readonly Label labelIndication = new Label();
		private readonly Button helpButton = new Button();

		private readonly bool canAddFiles = false;

		#region EditFiles
		private readonly TabPage tabPageEditFiles = new TabPage();
		private readonly SendFromArchiveDialogImageEditor editor = 
			new SendFromArchiveDialogImageEditor(ImageEditorControlSettings.All ^
				ImageEditorControlSettings.CanDeletePages ^
				ImageEditorControlSettings.CanAddExtraFiles ^
				ImageEditorControlSettings.CanSetStamps ^
				ImageEditorControlSettings.CanCrop ^
				ImageEditorControlSettings.CanFlipPage ^
				ImageEditorControlSettings.SavePageView ^
				ImageEditorControlSettings.CanSelectPagesMultiple);
		#endregion

		#region Email
		private readonly TabPage tabPageSendEmail = new TabPage();
		private readonly CreateEmailControl createEmailControl; //отправка по Email
		#endregion

		#region SaveToDisk
		private readonly TabPage tabPageSaveToDisk = new TabPage(); 
		private readonly CreateDownloadControl createDownloadControl; //сохранение на диск
		#endregion

		#region model fields
		private readonly SynchronizedObservableCollectionOfCollections<DocumentModelToSend> documents = [];
		private Options.Folder settings;
		#endregion
		#endregion

		//временно, чтобы заглушить загрузку и сохранение параметров отправки 
		public readonly static bool UseParametersToSave = false;

		/// <summary>
		/// Событие сохранения параметров отправки
		/// </summary>
		public event NotifyOfImagesToSendSaveParametersEventHandler NotifyOfImagesToSendSaveParameters;
		
		/// <summary>
		/// Событие открытия документа 
		/// </summary>
		public event SelectDocumentEventHandler AskToOpenDocumentInSubForm;

		/// <summary>
		/// Диалог для отправки изображений документов из архива (по эл.почте и на выгрузку на диск)
		/// </summary>
		/// <param name="sendType">типа отправки</param>
		private SendDocumentsFromArchiveDialog(SendType sendType, string folderName = null)
		{
			this.folderName = folderName;
			this.sendType = sendType;
			this.canAddFiles = sendType == SendType.Email;
			this.selectImagesControl = new SelectImagesControl(documents, sendType, editor, 
				emptyBackColor, borderPen, basicMarginSize);

			var personSearchBlock = new PersonSearchBlock(emptyBackColor, basicMarginSize) { ForSend = true };

			if (sendType.HasFlag(SendType.Email))
			{
				this.createEmailControl = new CreateEmailControl(
					documents, editor, 
					personSearchBlock, emptyBackColor, borderPen, basicMarginSize);
			}
			else if (sendType.HasFlag(SendType.Disk))
			{
				this.createDownloadControl = new CreateDownloadControl(
					documents, editor, 
					personSearchBlock, emptyBackColor, borderPen, basicMarginSize);
			}

			InitializeComponent();
			SetupHelp();
			SetDocumentsNotifyDelegates();
			Show();
		}

		[Obsolete]
		public SendDocumentsFromArchiveDialog(SendType sendType, IEnumerable<ImageToSendSaveParameters> imagesToSendSaveParameters, string folderName = null) : 
			this(sendType, folderName)
		{
			var currentCursor = Cursor.Current;
			Cursor.Current = Cursors.WaitCursor;
			selectImagesControl.UpdateDocumentsWithImagesToSendSaveParameters(imagesToSendSaveParameters);
			editor.Enabled = !selectImagesControl.NoSelectedNodes;
			Cursor.Current = currentCursor;
		}

		public SendDocumentsFromArchiveDialog(SendType sendType, DocumentsCollection dsc, string folderName = null) : this(sendType, folderName)
		{
			var currentCursor = Cursor.Current;
			Cursor.Current = Cursors.WaitCursor;
			selectImagesControl.UpdateDocumentsWithDocumentsCollection(dsc);
			editor.Enabled = !selectImagesControl.NoSelectedNodes;
			Cursor.Current = currentCursor;
		}

		public bool CanSendToEmployee
		{
			get => !(createEmailControl is null) && createEmailControl.CanSendToEmployee;
			set
			{
				if (!(createEmailControl is null))
				{
					createEmailControl.CanSendToEmployee = value;
				}
			}
		}

		#region Common methods
		private void InitializeComponent()
		{
			this.Size = new Size(800, 600);//размер при самом первом открытии формы пользователем

			this.tableLayoutPanelMain.Name = "tableLayoutPanelMain";
			this.tableLayoutPanelMain.Dock = DockStyle.Fill;
			this.tableLayoutPanelMain.Controls.Add(flowLayoutPanelTools, 0, 0);
			this.tableLayoutPanelMain.Controls.Add(splitContainerMain, 0, 1);

			#region stripbar
			this.flowLayoutPanelTools.Name = "flowLayoutPanelTools";
			this.flowLayoutPanelTools.AutoSize = true;
			this.flowLayoutPanelTools.Dock = DockStyle.Fill;

			if (UseParametersToSave)
			{
				this.flowLayoutPanelTools.Controls.Add(this.buttonSaveSelectedImagesWithParameters);
			}

			this.flowLayoutPanelTools.Controls.Add(this.buttonAddDocumentsToSend);

			if (canAddFiles)
			{
				this.flowLayoutPanelTools.Controls.Add(this.buttonAddFilesToSend);
			}

			this.flowLayoutPanelTools.Controls.Add(this.labelIndication);

			var buttonHeight = 21;

			if (UseParametersToSave)
			{
				this.buttonSaveSelectedImagesWithParameters.Name = "buttonSaveSelectedImagesWithParameters";
				this.buttonSaveSelectedImagesWithParameters.FlatStyle = FlatStyle.Popup;
				this.buttonSaveSelectedImagesWithParameters.Margin = new Padding(0, 0, basicMarginSize, 0);
				this.buttonSaveSelectedImagesWithParameters.Text = resources.GetString("Save parameters");
				this.buttonSaveSelectedImagesWithParameters.Width = TextRenderer.MeasureText(
					buttonSaveSelectedImagesWithParameters.Text, buttonSaveSelectedImagesWithParameters.Font).Width + 20;
				this.buttonSaveSelectedImagesWithParameters.Height = buttonHeight;
				this.buttonSaveSelectedImagesWithParameters.Click += SaveParametrizedImagesToSend;
				this.toolTip.SetToolTip(buttonSaveSelectedImagesWithParameters, resources.GetString("Save send parameters"));
			}

			this.buttonAddDocumentsToSend.Name = "buttonAddDocumentsToSend";
			this.buttonAddDocumentsToSend.FlatStyle = FlatStyle.Popup;
			this.buttonAddDocumentsToSend.Margin = new Padding(0, 0, basicMarginSize, 0);
			this.buttonAddDocumentsToSend.Text = resources.GetString("Add documents");
			this.buttonAddDocumentsToSend.Width = TextRenderer.MeasureText(
				buttonAddDocumentsToSend.Text, buttonAddDocumentsToSend.Font).Width + 20;
			this.buttonAddDocumentsToSend.Height = buttonHeight;
			this.buttonAddDocumentsToSend.Click += (o, e) => selectImagesControl.SelectSearchOptions(null, null);
			this.toolTip.SetToolTip(buttonAddDocumentsToSend, resources.GetString("Add documents from search"));

			if (canAddFiles)
			{
				this.buttonAddFilesToSend.Name = "buttonAddFilesToSend";
				this.buttonAddFilesToSend.FlatStyle = FlatStyle.Popup;
				this.buttonAddFilesToSend.Margin = new Padding(0, 0, basicMarginSize, 0);
				this.buttonAddFilesToSend.Image = new Bitmap(new MemoryStream((byte[])resources.GetObject("clip")));
				this.buttonAddFilesToSend.ImageAlign = ContentAlignment.MiddleCenter;
				this.buttonAddFilesToSend.Size = new Size(buttonHeight, buttonHeight);
				this.buttonAddFilesToSend.Click += AddFilesFromComputer;
				this.toolTip.SetToolTip(buttonAddFilesToSend, resources.GetString("Add files from computer"));
			}

			this.labelIndication.Name = "labelIndication";
			this.labelIndication.Dock = DockStyle.Fill;
			this.labelIndication.AutoSize = true;
			this.labelIndication.Margin = new Padding(basicMarginSize, 0, 0, 0);
			this.labelIndication.TextAlign = ContentAlignment.MiddleLeft;
			#endregion

			#region main panel
			this.tabControlMain.Name = "tabControlMain";
			this.tabControlMain.Margin = new Padding(0);
			this.tabControlMain.Dock = DockStyle.Fill;
			this.tabControlMain.SelectedIndexChanged += (o, e) => this.selectImagesControl.SelectCurrentDocument();

			this.tabPageEditFiles.Name = "tabPageEditFiles";
			resources.ApplyResources(this.tabPageEditFiles, "tabPageEditFiles");
			this.tabPageEditFiles.Dock = DockStyle.Fill;
			this.tabPageEditFiles.Margin = new Padding(0);

			this.tabPageEditFiles.Controls.Add(this.editor);
			this.tabControlMain.Controls.Add(tabPageEditFiles);

			this.splitContainerMain.Name = "splitContainerMain";
			this.splitContainerMain.Dock = DockStyle.Fill;
			this.splitContainerMain.Panel1MinSize = 75;
			this.splitContainerMain.Panel2MinSize = 75;
			this.splitContainerMain.SplitterWidth = 5;
			this.splitContainerMain.FixedPanel = FixedPanel.Panel1;

			this.splitContainerMain.Panel1.Controls.Add(this.selectImagesControl);
			this.selectImagesControl.Name = "selectImagesControl";
			this.selectImagesControl.Dock = DockStyle.Fill;
			this.selectImagesControl.NotifyOfSelectedImage += SelectImage;
			this.selectImagesControl.AskToOpenDocumentInSubForm += 
				(o, e) => AskToOpenDocumentInSubForm?.Invoke(this, e);
			this.splitContainerMain.Panel2.Controls.Add(this.tabControlMain);

			this.editor.Name = "documentImageEditorControl";
			this.editor.Dock = DockStyle.Fill;
			this.editor.ApplyChanges += ApplyChanges;
			this.editor.FileOperationFinished += ReturnFocusOnTreeAfterTreeNavigation;
			#endregion

			#region Email
			if (sendType.HasFlag(SendType.Email))
			{
				this.createEmailControl.Name = "createEmailControl";
				this.createEmailControl.Dock = DockStyle.Fill;
				this.createEmailControl.SelectImageToSend += SelectFileToSend;
				this.createEmailControl.HasFinished += OnHasFinished;
				this.createEmailControl.AddDocumentsByDropping += 
					(o, e) => selectImagesControl.AddDroppedDocs(o, e);

				this.tabPageSendEmail.Name = "tabPageSendEmail";
				resources.ApplyResources(this.tabPageSendEmail, "tabPageSendEmail");
				this.tabPageSendEmail.Name = "tabPageSendEmail";
				this.tabPageSendEmail.Dock = DockStyle.Fill;
				this.tabPageSendEmail.Margin = new Padding(0);
				this.tabPageSendEmail.Controls.Add(createEmailControl);
				this.tabControlMain.Controls.Add(tabPageSendEmail);
			}
			#endregion

			#region SaveToDisk
			if (sendType.HasFlag(SendType.Disk))
			{
				this.createDownloadControl.Name = "createDownloadControl";
				this.createDownloadControl.Dock = DockStyle.Fill;
				this.createDownloadControl.SelectImageToDownload += SelectFileToSend;
				this.createDownloadControl.HasFinished += OnHasFinished;
				this.createDownloadControl.AddDocumentsByDropping +=
					(o, e) => selectImagesControl.AddDroppedDocs(o, e);

				this.tabPageSaveToDisk.Name = "tabPageSaveToDisk";
				resources.ApplyResources(this.tabPageSaveToDisk, "tabPageSaveToDisk");
				this.tabPageSaveToDisk.Dock = DockStyle.Fill;
				this.tabPageSaveToDisk.Margin = new Padding(0);
				this.tabPageSaveToDisk.Controls.Add(createDownloadControl);
				this.tabControlMain.Controls.Add(tabPageSaveToDisk);
			}
			#endregion

			this.helpButton.Name = "helpButton";
			this.helpButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
			this.helpButton.FlatStyle = FlatStyle.Popup;
			this.helpButton.Text = "?";
			this.helpButton.Size = new Size(buttonHeight, buttonHeight);
			this.helpButton.TextAlign = ContentAlignment.MiddleCenter;
			this.helpButton.Margin = new Padding(0, 0, basicMarginSize, 0);
			this.toolTip.SetToolTip(helpButton, resources.GetString("help"));

			this.Name = "sendDocumentsFromArchiveDialog";
			resources.ApplyResources(this, "sendDocumentsFromArchiveDialog");
			var header = resources.GetString("Send files");

			if (!string.IsNullOrEmpty(folderName))
			{
				header += $" {resources.GetString("from the folder")} \"{folderName}\"";
			}
			
			this.Text = header;
			this.MinimumSize = new Size(300, 300);
			this.AutoScaleMode = AutoScaleMode.Font;
			this.Controls.Add(helpButton);
			this.Controls.Add(this.tableLayoutPanelMain);
			this.helpButton.Location = new Point(
				this.tableLayoutPanelMain.Right - basicMarginSize - helpButton.Margin.Right - helpButton.Width, 
				flowLayoutPanelTools.Top);

			this.FormClosing += this.CheckEmailStartSend;
			this.FormClosed += this.SaveOptions;
			this.Load += SetSavedOptions;
		}

		public static void ShowContextMenuCopyPaste(object sender, MouseEventArgs e)
		{
			if (e.Button == MouseButtons.Right && sender is RichTextBox textBox)
			{
				var cm = new ContextMenuStrip() { ShowImageMargin = false, BackColor = SystemColors.Control };
				var oldText = textBox.Text;
				var selectionStart = textBox.SelectionStart;
				var selectionLength = textBox.SelectionLength;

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

						textBox.Text = newText;
						textBox.SelectionStart = selectionStart;
						textBox.SelectionLength = pasteTextLength;
					};
				}

				if (cm.Items.Count > 0)
				{
					cm.Show(textBox, new Point(e.X, e.Y + textBox.Height));
				}
			}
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

		private void SetDocumentsNotifyDelegates()
		{
			documents.CollectionChanged += (o, e) =>
			{
				SafeInvoke(editor, () =>
				{
					editor.Enabled = !selectImagesControl.NoSelectedNodes;

					var haveToSendCount = documents.SelectMany(x => x.ValidImages.Where(y => y.HaveToSend)).Count();
					editor.SetDocumentsCount(haveToSendCount);

					if (haveToSendCount == 0)
					{
						editor.LoadImageModelAsync(null);//так как нет события на выделение ноды=null
					}
				});

				SafeInvoke(this, RecalculateStatistics);
			};

			documents.CollectionItemCollectionItemPropertyChanged += (o, e) =>
			{
				SafeInvoke(editor, () =>
				{
					var propertyName = e.CollectionItemPropertyChangedEventArgs.PropertyChangedEventArgs.PropertyName;

					if (
						propertyName == $"{DocumentModelItemToSend.PropertyType.CustomFileToSendName}" ||
						propertyName == $"{DocumentModelItemToSend.PropertyType.UseAutoFileToSendName}")
					{
						return;//игнорим событие обновления имени документа, чтобы лишний раз не перерисовывать
					}

					editor.Enabled = !selectImagesControl.NoSelectedNodes;
					var haveToSendCount = documents.SelectMany(x => x.ValidImages.Where(y => y.HaveToSend)).Count();
					editor.SetDocumentsCount(haveToSendCount);
				});

				SafeInvoke(this, RecalculateStatistics);
			};
		}

		private void SetSavedOptions(object _, EventArgs __)
		{
			settings = DocumentEnvironment.Layout.Folders.Add(this.Name);

			int l = settings.LoadIntOption("WindowX", 50);// координата X окна
			int t = settings.LoadIntOption("WindowY", 50);// координата Y окна
			int h = settings.LoadIntOption("WindowHeight", 600);// высота окна
			int w = settings.LoadIntOption("WindowWidth", 800);// ширина окна

			var sr = Screen.AllScreens.FirstOrDefault(x => x.Bounds.IntersectsWith(new Rectangle(l, t, w, h)));

			if (!(sr is null))
			{
				Width = w;
				Height = h;
				Top = t;
				Left = l;
			}

			splitContainerMain.SplitterDistance = settings.LoadIntOption("SplitterDistance", 250);
		}

		private void SaveOptions(object _, FormClosedEventArgs __)
		{
			settings.Option("WindowHeight").Value = Height;
			settings.Option("WindowWidth").Value = Width;
			settings.Option("WindowX").Value = Left;
			settings.Option("WindowY").Value = Top;
			settings.Option("SplitterDistance").Value = splitContainerMain.SplitterDistance;
			settings.Save();
		}

		private void ProcessWikiAddressHelp(string address)
		{
			if (string.IsNullOrEmpty(address))
			{
				Data.Env.WriteToLog("В БД Документы в таблице URLs по идентификатору 200 отсутствует адрес корпоративной википедии");
			}
			else
			{
				try
				{
					Process.Start(address);
				}
				catch (Exception) 
				{
					MessageBox.Show(resources.GetString("Help is unavailable now"));
				}
			}
		}

		private void SetupHelp()
		{
			var address = $"{DocumentEnvironment.WikiPrefix}{GetType().FullName}";//полный адрес диалога в корпоративной википедии

			this.helpButton.Click += (o, e) => ProcessWikiAddressHelp(address);

			void help(object o, KeyEventArgs e)
			{
				if (e.KeyCode == Keys.F1)
				{
					e.Handled = true;
					ProcessWikiAddressHelp(address);
				}
			}

			this.KeyPreview = true;
			this.KeyDown += help;
		}
		#endregion

		#region communication methods
		private void ApplyChanges(object o, ApplyChangesEventArgs e)
		{
			var state = e.ApplyChangesState;

			List<Task> tasks = [];

			var iisToSend = documents.SelectMany(x => x.ValidImages).Where(y => y.HaveToSend);

			foreach (var dmi in iisToSend)
			{
				tasks.Add(new Task(() => 
					editor.GetImageModelFromCacheOrBuildIt(dmi)?.ApplyChanges(state)));
			}

			editor.BatchProcessing(tasks, true);
		}

		private void AddFilesFromComputer(object _, EventArgs __)
		{
			if (openFilesDialog.ShowDialog() == Microsoft.WindowsAPICodePack.Dialogs.CommonFileDialogResult.Ok)
			{
				var fis = openFilesDialog.FileNames.Select(x => new FileInfo(x)).Where(y => y.Exists);
				if (fis.Any())
				{
					var dcs = new DocumentsCollection(DocumentSource.FreeFolder);

					foreach (var fi in fis)
					{
						dcs.AddDocumentAsFile(fi.Name, fi.FullName, SendRight.CanEmail);
					}

					selectImagesControl.UpdateDocumentsWithDocumentsCollection(dcs);
				}
			}
		}

		private void RecalculateStatistics()
		{
			var totalFiles = 0;
			var totalSize = 0L;

			foreach (var doc in documents.ToList())
			{
				foreach (var its in doc.ValidImages)
				{
					if (its.HaveToSend && its.EditedFileSize > 0)
					{
						totalFiles++;
						totalSize += its.EditedFileSize;
					}
				}
			}

			labelIndication.Text =
				$"{resources.GetString("Total files")} {totalFiles}, " +
				$"{resources.GetString("total size")} {DocumentModelItemToSend.GetFileSizeAsString(totalSize)}";

			if (totalSize > 20 * 1024 * 1024 && sendType == SendType.Email)
			{
				labelIndication.ForeColor = Color.Red;

				toolTip.SetToolTip(
					labelIndication, 
					$"{resources.GetString("Files size warning")}{System.Environment.NewLine}" +
					$"{labelIndication.Text}");
			}
			else
			{
				labelIndication.ForeColor = Control.DefaultForeColor;
				toolTip.SetToolTip(labelIndication, null);
			}
		}

		private void SelectImage(object _, NotifyOfSelectedImageEventArgs e)
		{
			editor.Enabled = !(e.ImageToSend is null);
			editor.LoadDocumantModelItemToSend(e.ImageToSend);
		}

		private void ReturnFocusOnTreeAfterTreeNavigation(object _, EventArgs e)
		{
			SafeInvoke(selectImagesControl, () => selectImagesControl.Focus());
		}

		private void SelectFileToSend(object _, NotifyOfSelectedImageEventArgs e)
		{
			tabControlMain.SelectedIndex = tabControlMain.Controls.GetChildIndex(tabPageEditFiles);

			if (e.ImageToSend is DocumentModelItemToSend its)
			{
				selectImagesControl.SetSelectedNodeOnImageToSend(its);
			}
		}

		private void CheckEmailStartSend(object _, FormClosingEventArgs e)
		{
			if (!this.Disposing)
			{
				e.Cancel = !(this.createEmailControl is null) && this.createEmailControl.SendStarted;
			}
		}

		private void OnHasFinished(object _, EventArgs e)
		{
			SafeInvoke(this, () => 
			{
				this.editor.Dispose();
				this.Close(); 
			});
		}
		#endregion

		#region Save and Upload Parameters
		private void SaveParametrizedImagesToSend(object _, EventArgs __)
		{
			if (UseParametersToSave)
			{
				var e =
					new NotifyOfImagesToSendSaveParametersEventArgs(GetListOfParametrizedImagesToSendToSave(), sendType);
				NotifyOfImagesToSendSaveParameters?.Invoke(this, e);
			}
		}

		private List<ImageToSendSaveParameters> GetListOfParametrizedImagesToSendToSave()
		{
			var res = new List<ImageToSendSaveParameters>();

			foreach (var doc in documents)
			{
				foreach (var its in doc.ValidImages)
				{
					if (its.HaveToSend)
					{
						//res.Add(new ImageToSendSaveParameters(its));///////////////////////////////////////
					}
				}
			}

			return res;
		}
		#endregion
	}

	/// <summary>
	/// Делегат оповещения о сохранении параметров отправки изображений документов из Архива
	/// </summary>
	/// <param name="sender">sender</param>
	/// <param name="e">параметры сохранения отправки изображений из Архива</param>
	public delegate void NotifyOfImagesToSendSaveParametersEventHandler(object sender, NotifyOfImagesToSendSaveParametersEventArgs e);

	/// <summary>
	/// Параметры сохранения отправки изображений из Архива
	/// </summary>
	public class NotifyOfImagesToSendSaveParametersEventArgs
	{
		public List<ImageToSendSaveParameters> ImagesToSendSaveParameters;
		public SendType SendType;

		public NotifyOfImagesToSendSaveParametersEventArgs(IEnumerable<ImageToSendSaveParameters> parametersToSave, SendType sendType)
		{
			this.ImagesToSendSaveParameters = parametersToSave.ToList();
			this.SendType = sendType;
		}
	}

	/// <summary> 
	/// типы отправки из Архива
	/// </summary>
	[Flags]
	public enum SendType
	{
		None = 0,
		Email = 1,
		Disk = 2,
	}
}