using Kesco.Lib.Win.Document.Blocks;
using Kesco.Lib.Win.Document.Classes;
using Kesco.Lib.Win.Document.Components;
using Kesco.Lib.Win.Document.Dialogs;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Management;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Kesco.Lib.Win.DocumentImageEditor;
using Kesco.Lib.Log;

namespace Kesco.Lib.Win.Document.Controls
{
	/// <summary>
	/// контрол для управления выгрузкой документов на диск
	/// </summary>
	public class CreateDownloadControl : UserControl
	{
		#region fields
		private readonly ComponentResourceManager resources = new ComponentResourceManager(typeof(CreateDownloadControl));
		private readonly Microsoft.WindowsAPICodePack.Dialogs.CommonOpenFileDialog openFolderDialog =
			new Microsoft.WindowsAPICodePack.Dialogs.CommonOpenFileDialog() { IsFolderPicker = true, EnsurePathExists = true };

		private readonly SendFromArchiveDialogImageEditor editor;

		private readonly Pen borderPen;
		private readonly Color emptyBackColor;
		private readonly int basicMarginSize;
		private readonly int minFlowLayoutPanelHeight;

		private readonly TableLayoutPanel tableLayoutPanelDownload = new TableLayoutPanel();

		private readonly FlowLayoutPanel flowLayoutPanelButtonDownload = new FlowLayoutPanel();
		private readonly Button buttonDownload = new Button();
		private readonly Label labelDownloadIndication = new Label();
		private readonly LinkLabelEx labelPath = new LinkLabelEx();
		private readonly RichTextBox richTextBoxPath = new RichTextBox();
		private readonly FlexibleFlowLayoutPanel pathPanel;
		private readonly Label labelReason = new Label();
		private readonly RichTextBox richTextBoxReason = new RichTextBox();
		private readonly FlexibleFlowLayoutPanel reasonPanel;
		private readonly Label labelFiles = new Label();
		private readonly AttachmentsCollectionControl attachmentsCollectionControl;

		private readonly Timer toolStripButtonDownloadIndicationTimer = new Timer() { Interval = 500 };
		private readonly List<DocumentModelItemToSend> undownloadedFiles = new List<DocumentModelItemToSend>();
		private readonly List<DocumentModelItemToSend> unlogedFiles = new List<DocumentModelItemToSend>();

		private bool overwriteFiles = false;//потом добавить опционное изменение параметра
		private bool choosePathStarted = false;
		private bool downloadStarted = false;
		#endregion

		/// <summary>
		/// Событие оповещения о завершении сохранения файлов
		/// </summary>
		public event EventHandler HasFinished;

		/// <summary>
		/// Событие оповещения о выборе сохраняемого изображения
		/// </summary>
		public event NotifyOfSelectedImageEventHandler SelectImageToDownload;

		/// <summary>
		/// Событие оповещения о перетаскивании документов в панель ссылок на файлы
		/// </summary>
		public event DragEventHandler AddDocumentsByDropping;

		/// <summary>
		/// контрол для управления выгрузкой документов на диск
		/// </summary>
		/// <param name="documents">главная коллекция документов</param>
		/// <param name="personSearchBlock">нужен только для стандартного вычисления базовых высот панелей</param>
		/// <param name="emptyBackColor">цвет фона панелей</param>
		/// <param name="borderPen">линия для рамок</param>
		/// <param name="basicMarginSize">размер отступов</param>
		public CreateDownloadControl(
			SynchronizedObservableCollectionOfCollections<DocumentModelToSend> documents, 
			SendFromArchiveDialogImageEditor editor, PersonSearchBlock personSearchBlock,
			Color emptyBackColor, Pen borderPen, int basicMarginSize)
		{
			this.editor = editor;
			this.minFlowLayoutPanelHeight = personSearchBlock.MinHeight;
			this.borderPen = borderPen;
			this.basicMarginSize = basicMarginSize;
			this.emptyBackColor = emptyBackColor;
			this.attachmentsCollectionControl = new AttachmentsCollectionControl(
				documents, SendType.Disk, editor, emptyBackColor, minFlowLayoutPanelHeight, borderPen, basicMarginSize, 15);
			this.pathPanel = new FlexibleFlowLayoutPanel(minFlowLayoutPanelHeight, basicMarginSize, 1, richTextBoxPath);
			this.reasonPanel = new FlexibleFlowLayoutPanel(minFlowLayoutPanelHeight, basicMarginSize, 1, richTextBoxReason);

			InitializeComponent();
		}

		#region Common methods
		private void InitializeComponent()
		{
			this.tableLayoutPanelDownload.Name = "tableLayoutPanelDownload";
			this.tableLayoutPanelDownload.Dock = DockStyle.Fill;
			this.tableLayoutPanelDownload.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
			this.tableLayoutPanelDownload.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
			this.tableLayoutPanelDownload.Controls.Add(this.flowLayoutPanelButtonDownload, 0, 0);
			this.tableLayoutPanelDownload.SetColumnSpan(this.flowLayoutPanelButtonDownload, 2);
			this.tableLayoutPanelDownload.Controls.Add(this.labelPath, 0, 1);
			this.tableLayoutPanelDownload.Controls.Add(this.pathPanel, 1, 1);
			this.tableLayoutPanelDownload.Controls.Add(this.labelReason, 0, 2);
			this.tableLayoutPanelDownload.Controls.Add(this.reasonPanel, 1, 2);
			this.tableLayoutPanelDownload.Controls.Add(this.labelFiles, 0, 3);
			this.tableLayoutPanelDownload.Controls.Add(this.attachmentsCollectionControl, 1, 3);

			this.flowLayoutPanelButtonDownload.Name = "flowLayoutPanelButtonDownload";
			this.flowLayoutPanelButtonDownload.AutoSize = true;
			this.flowLayoutPanelButtonDownload.AutoSizeMode = AutoSizeMode.GrowAndShrink;
			this.flowLayoutPanelButtonDownload.Dock = DockStyle.Fill;
			this.flowLayoutPanelButtonDownload.Controls.Add(this.buttonDownload);
			this.flowLayoutPanelButtonDownload.Controls.Add(this.labelDownloadIndication);

			this.buttonDownload.Name = "buttonDownload";
			this.buttonDownload.FlatStyle = FlatStyle.Popup;
			resources.ApplyResources(this.buttonDownload, "buttonDownload");
			this.buttonDownload.Margin = new Padding(basicMarginSize);
			this.buttonDownload.AutoSize = true;
			this.buttonDownload.TextImageRelation = TextImageRelation.ImageBeforeText;
			this.buttonDownload.Image = 
				new Bitmap(resources.GetObject("buttonDownloadImage") as Image, new Size(16, 16));
			this.buttonDownload.AutoSize = false;
			this.buttonDownload.Width = buttonDownload.Width + buttonDownload.Image.Width;
			this.buttonDownload.Click += this.StartDownload;
			new ToolTip().SetToolTip(buttonDownload, resources.GetString("buttonDownload.ToolTipText"));

			this.labelDownloadIndication.Name = "labelDownloadIndication";
			this.labelDownloadIndication.Margin = new Padding(basicMarginSize);
			this.labelDownloadIndication.TextAlign = ContentAlignment.MiddleLeft;
			this.labelDownloadIndication.Visible = false;
			this.labelDownloadIndication.AutoSize = true;
			this.labelDownloadIndication.Dock = DockStyle.Fill;
			this.labelDownloadIndication.Enabled = false;

			this.toolStripButtonDownloadIndicationTimer.Tick += (o, e) => 
				this.labelDownloadIndication.Visible = !this.labelDownloadIndication.Visible;

			this.labelPath.Name = "labelPath";
			resources.ApplyResources(this.labelPath, "labelPath");
			this.labelPath.AutoSize = true;
			this.labelPath.Dock = DockStyle.Fill;
			this.labelPath.ImeMode = ImeMode.NoControl;
			this.labelPath.TextAlign = ContentAlignment.MiddleLeft;
			this.labelPath.LinkClicked += ChoosePath;

			this.richTextBoxPath.Name = "richTextBoxPath";
			this.richTextBoxPath.Multiline = false;
			this.richTextBoxPath.DetectUrls = false;
			this.richTextBoxPath.SimplifyTextFormatAndFitLines(basicMarginSize);
			this.richTextBoxPath.PartialBordering(borderPen);
			this.richTextBoxPath.KeyUp += ChoosePathByEnter;
			this.richTextBoxPath.MouseUp += SendDocumentsFromArchiveDialog.ShowContextMenuCopyPaste;

			this.pathPanel.BackColor = richTextBoxPath.BackColor;
			this.pathPanel.Margin = new Padding(0, 0, 0, basicMarginSize);
			this.pathPanel.PartialBordering(borderPen);

			this.labelReason.Name = "labelReason";
			resources.ApplyResources(this.labelReason, "labelReason");
			this.labelReason.AutoSize = true;
			this.labelReason.Dock = DockStyle.Top;
			this.labelReason.ImeMode = ImeMode.NoControl;
			this.labelReason.TextAlign = ContentAlignment.MiddleLeft;

			this.richTextBoxReason.Name = "richTextBoxReason";
			this.richTextBoxReason.Anchor = AnchorStyles.Right;
			this.richTextBoxReason.DetectUrls = false;
			this.richTextBoxReason.Multiline = false;
			this.richTextBoxReason.WordWrap = false;
			this.richTextBoxReason.SimplifyTextFormatAndFitLines(basicMarginSize);
			this.richTextBoxReason.PartialBordering(borderPen);
			this.richTextBoxReason.MouseUp += SendDocumentsFromArchiveDialog.ShowContextMenuCopyPaste;

			this.reasonPanel.BackColor = richTextBoxReason.BackColor;
			this.reasonPanel.Margin = new Padding(0, 0, 0, basicMarginSize);
			this.reasonPanel.PartialBordering(borderPen);

			this.labelFiles.Name = "labelFiles";
			resources.ApplyResources(this.labelFiles, "labelFiles");
			this.labelFiles.AutoSize = true;
			this.labelFiles.Dock = DockStyle.Top;
			this.labelFiles.ImeMode = ImeMode.NoControl;
			this.labelFiles.TextAlign = ContentAlignment.MiddleLeft;

			this.attachmentsCollectionControl.Name = "attachmentsCollectionControl";
			this.attachmentsCollectionControl.SelectImageToSend +=
				(o, e) => SelectImageToDownload(o, e);
			this.attachmentsCollectionControl.Dock = DockStyle.Fill;
			this.attachmentsCollectionControl.Margin = new Padding(0, 0, 0, basicMarginSize);
			this.attachmentsCollectionControl.AutoSize = true;
			this.attachmentsCollectionControl.AddDocumentsByDropping +=
				(o, e) => this.AddDocumentsByDropping?.Invoke(o, e);

			this.Name = "createDownloadControl";
			this.Controls.Add(tableLayoutPanelDownload);
			this.ActiveControl = richTextBoxPath;
			this.AutoScaleMode = AutoScaleMode.Font;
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

		#region Save process
		private void ChoosePathByEnter(object o, KeyEventArgs e)
		{
			if (e.KeyData == Keys.Enter)
			{
				ChoosePath(o, EventArgs.Empty);
			}
		}

		private void ChoosePath(object _, EventArgs __)
		{
			if (choosePathStarted)
			{
				return;
			}

			choosePathStarted = true;

			if (!string.IsNullOrWhiteSpace(richTextBoxPath.Text))
			{
				openFolderDialog.DefaultDirectory = richTextBoxPath.Text.Trim();
			}

			if (openFolderDialog.ShowDialog() == Microsoft.WindowsAPICodePack.Dialogs.CommonFileDialogResult.Ok)
			{
				richTextBoxPath.Text = openFolderDialog.FileName;
				richTextBoxReason.Focus();
				richTextBoxReason.Select();
			}
			else
			{
				richTextBoxPath.Focus();
				richTextBoxPath.Select();
			}

			choosePathStarted = false;
		}

		private bool IsDirectoryWritable(string dirPath)//проверка, что в папку можно писать
		{
			var myCompFolder = $"{System.Environment.GetFolderPath(System.Environment.SpecialFolder.ApplicationData)}\\Microsoft\\Windows\\Network Shortcuts";

			if (dirPath == myCompFolder)
			{
				return false;
			}

			try
			{
				var testPath = Path.Combine(dirPath, Path.GetRandomFileName());
				using FileStream fs = File.Create(testPath, 1, FileOptions.DeleteOnClose);

				return true;
			}
			catch
			{
				return false;
			}
		}

		private bool CheckPath()
		{
			string messageText = "";
			string controlText = DocumentEnvironment.StringResources.GetString("DocControl_Page_Error1").TrimEnd('.');
			var res = true;
			var path = richTextBoxPath.Text.Trim();

			if (string.IsNullOrEmpty(path))
			{
				messageText = DocumentEnvironment.StringResources.GetString("NoSavePath");
			}
			else if (!IsDirectoryWritable(path))
			{
				messageText = resources.GetString("CannotWriteToDirectory");
			}
			else
			{
				res = false;
			}

			if (res)
			{
				var mf = new MessageForm(messageText, controlText);
				mf.ShowDialog(FindForm());
				choosePathStarted = false;
				downloadStarted = false;
			}

			return res;
		}

		private bool CheckForEmptyReason()
		{
			if (richTextBoxReason.Text.Trim().Length < 2)
			{
				var messageText = DocumentEnvironment.StringResources.GetString("NoDownloadReason");
				var controlText = DocumentEnvironment.StringResources.GetString("DocControl_Page_Error1").TrimEnd('.');
				var mf = new MessageForm(messageText, controlText);

				mf.ShowDialog(FindForm());

				richTextBoxReason.Focus();
				choosePathStarted = false;
				downloadStarted = false;

				return true;
			}

			return false;
		}

		private bool CheckForEmptyAttachments()
		{
			if (!attachmentsCollectionControl.SortedImagesToSend.Any())
			{
				var messageText = resources.GetString("There are no files to download. Do you want to select files?");
				var controlText = DocumentEnvironment.StringResources.GetString("DocControl_Page_Error1").TrimEnd('.');
				var mf = new MessageForm(messageText, controlText, MessageBoxButtons.YesNo);

				if (mf.ShowDialog(FindForm()) == DialogResult.Yes)
				{
					SelectImageToDownload?.Invoke(this, new NotifyOfSelectedImageEventArgs(null));
				}

				choosePathStarted = false;
				downloadStarted = false;

				return true;
			}

			return false;
		}

		private string GetPathToDownload()
		{
			var path = richTextBoxPath.Text.Trim();

			SelectQuery query = new SelectQuery("select Name, ProviderName from win32_logicaldisk where drivetype=4");
			ManagementObjectSearcher searcher = new ManagementObjectSearcher(query);

			string testpath = string.Empty;
			string networkpath = string.Empty;

			foreach (var val in searcher.Get())
			{
				var valName = val["Name"].ToString();
				var valProviderName = val["ProviderName"].ToString();

				if (path.StartsWith(valName, StringComparison.CurrentCultureIgnoreCase) && valName.Length > testpath.Length)
				{
					networkpath = valProviderName;
					testpath = valName;
				}
			}

			return string.IsNullOrEmpty(testpath) ? path : Regex.Replace(path, testpath, networkpath, RegexOptions.IgnoreCase);
		}

		private string GetReasonToDownload() => 
			Data.DALC.Documents.Search.SearchOptionsHandler.PrepareTextParameter(richTextBoxReason.Text.Trim());

		private bool TryToDownloadFile(DocumentModelItemToSend its, string path)
		{
			try
			{
				var im = editor.GetImageModelFromCacheOrBuildIt(its);
				var extension = im.GetExtension();
				var downloadFileName = its.BuildFileToSendName();
				var namePlusExtension = $"{downloadFileName}.{extension}";
				var newFileName = Path.Combine(path, namePlusExtension);

				if (!overwriteFiles)//добавляем индекс для имён файлов, если в директории, куда пишем, уже есть файлы с такими именами
				{
					int i = 1;

					while (File.Exists(newFileName))
					{
						namePlusExtension = $"{downloadFileName}_copy_{i++}.{extension}";
						newFileName = Path.Combine(path, namePlusExtension);
					}
				}


				if (its.IsNotFromDB)
				{
					if (
						im.ImageFileFormatOrigin == DocumentImageEditor.Models.ImageFileFormat.Unknown || //неформатный файл
						!im.HasBeenModified || //не было изменений
						im.IsPlainImage && //не преобразованный в тифф или пдф файл изображения
							!(im.ImageFileFormatChosen == DocumentImageEditor.Models.ImageFileFormat.Tiff || im.ImageFileFormatChosen == DocumentImageEditor.Models.ImageFileFormat.Pdf)
						)
					{
						im.CopyFile(newFileName, false);
					}
					else
					{
						im.SaveFile(newFileName, false, null, new TiffAnnotationView());
					}
				}
				else
				{
					var mark = ImageToSendLogParameters.BuildMark(its);
					im.SaveFile(newFileName, true, mark, new TiffAnnotationView());
				}

				return File.Exists(newFileName);
			}
			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex, "cannot download file");
				Console.WriteLine($"{DateTime.Now:HH: mm:ss fff}: exception: {ex}");
				return false;
			}
		}

		private int LogDownloadedFile(int DocID, int ImageID, string path, string reason)
		{
			int id = DocumentEnvironment.LogDownloadData.Log(DocID, ImageID, System.Environment.MachineName, path, reason);
			return id;
		}

		private void StartDownload(object _, EventArgs __)
		{
			if (downloadStarted || choosePathStarted)
			{
				return;
			}

			downloadStarted = true;

			if (CheckPath() || CheckForEmptyReason() || CheckForEmptyAttachments())
			{
				DownloadResultIndication(false);
				downloadStarted = false;
				return;
			}

			Freeze(true);
			choosePathStarted = false;

			var path = GetPathToDownload();
			var reason = GetReasonToDownload();
			undownloadedFiles.Clear();
			unlogedFiles.Clear();

			var downloadTasks = attachmentsCollectionControl.SortedImagesToSend.Select(x => MakeDownloadTask(x, path, reason)).ToList();
			
			void downLoadFinish()
			{
				Freeze(false);
				FinishDownloadOperations(path);
				downloadStarted = false;
			}

			editor.BatchProcessing(downloadTasks, false, downLoadFinish);
		}

		private Task MakeDownloadTask(DocumentModelItemToSend its, string path, string reason)
		{
			return new Task(() => 
			{
				try
				{
					if (its.IsNotFromDB)//не пишем в лог, если док не из архива
					{
						if (!TryToDownloadFile(its, path))
						{
							undownloadedFiles.Add(its);
						}
					}
					else
					{
						var logId = LogDownloadedFile(its.DocumentID, its.ID, path, reason);

						if (logId < 0)
						{
							unlogedFiles.Add(its);
						}
						else
						{
							its.LogId = logId;
							its.SendType = SendType.Disk;

							if (!TryToDownloadFile(its, path))
							{
								undownloadedFiles.Add(its);
							}
						}
					}
				}
				catch (Exception ex) { }
			});
		}

		private void ControlsEnabled(bool able)
		{
			this.buttonDownload.Enabled = able;
			this.labelPath.Enabled = able;
			this.richTextBoxPath.Enabled = able;
		}

		private void Freeze(bool yes)
		{
			SafeInvoke(this, () =>
			{
				this.Cursor = yes ? Cursors.WaitCursor : Cursors.Default;
				labelDownloadIndication.Text = yes ? resources.GetString("The files are being downloaded") : string.Empty;
				ControlsEnabled(!yes);

				if (yes)
				{
					toolStripButtonDownloadIndicationTimer.Start();
				}
				else
				{
					toolStripButtonDownloadIndicationTimer.Stop();
				}
			});
		}

		private void OnHasFinished()
		{
			HasFinished?.Invoke(this, EventArgs.Empty);
		}

		private void DownloadResultIndication(bool success)
		{
			SafeInvoke(this, () =>
			{
				labelDownloadIndication.Visible = true;
				labelDownloadIndication.Text =
					success ?
					resources.GetString("The files have been downloaded") :
					resources.GetString("The files have not been downloaded");

				var toolStripButtonDownloadIndicationReleaseTimer = new System.Windows.Forms.Timer() { Interval = 5000 };

				toolStripButtonDownloadIndicationReleaseTimer.Tick += (o, e) =>
				{
					labelDownloadIndication.Visible = false;
					toolStripButtonDownloadIndicationReleaseTimer.Stop();
					toolStripButtonDownloadIndicationReleaseTimer.Dispose();
				};

				toolStripButtonDownloadIndicationReleaseTimer.Start();
			});
		}

		private void FinishDownloadOperations(string path)
		{
			if (unlogedFiles.Any())
			{
				var imageIDsString = unlogedFiles
					.Aggregate(string.Empty, (res, x) => 
						$"{res}{(x.IsNotFromDB ? x.OriginFileName : $"{x.ID}")}{System.Environment.NewLine}");

				try//иначе нет трассировки
				{
					throw new Log.DetailedException("сохраняемые изображения не были записаны в logDownloaded",
						null,
						imageIDsString);
				}
				catch (Exception ex)
				{
					Logger.WriteEx(ex);
				}
			}

			if (undownloadedFiles.Any())
			{
				var imageIDsString = undownloadedFiles
					.Aggregate(string.Empty, (res, x) =>
						$"{res}{(x.IsNotFromDB ? x.OriginFileName : $"{x.ID}")}{System.Environment.NewLine}");

				try//иначе нет трассировки
				{
					throw new Log.DetailedException("сохраняемые изображения не были выгружены",
						null,
						imageIDsString);
				}
				catch (Exception ex) 
				{
					Logger.WriteEx(ex);
				}

				var messageText =
					$"{resources.GetString("The files have not been downloaded")}:" +
					$"{undownloadedFiles.Aggregate("", (res, x) => $"{res}{System.Environment.NewLine}{x.BuildFileToSendName()}.{x.GetOriginalExtension()}")}";
				var controlText = DocumentEnvironment.StringResources.GetString("Warning");
				var messageForm = new MessageForm(messageText, controlText);

				var parentForm = FindForm();
				SafeInvoke(parentForm, () => messageForm.ShowDialog(parentForm));
			}
			else
			{
				System.Diagnostics.Process.Start(path);
			}

			DownloadResultIndication(!undownloadedFiles.Any());
			OnHasFinished();
		}
		#endregion
	}
}