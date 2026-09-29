using System;
using System.CodeDom;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Windows.Forms;

using Kesco.Lib.Log;
using Kesco.Lib.Win.Data.DALC.Documents;
using Kesco.Lib.Win.Document.Blocks;
using Kesco.Lib.Win.Document.Components;
using Kesco.Lib.Win.Document.Controls;
using Kesco.Lib.Win.Document.Extentions;
using Kesco.Lib.Win.Document.Items;
using Kesco.Lib.Win.Document.Select;
using Kesco.Lib.Win.DocumentImageEditor;
using Kesco.Lib.Win.DocumentImageEditor.Models;
using Kesco.Lib.Win.Error;
using Kesco.Lib.Win.ExtraLog;
using Kesco.Lib.Win.Trees;

using Timer = System.Timers.Timer;

namespace Kesco.Lib.Win.Document.Dialogs
{
	/// <summary>
	/// Диалог сохранения изображения в документ
	/// </summary>
	public partial class AddDBDocDialog : FreeDialog
	{
		private int depth = 0;//для отладки глубины вызовов DoEvents
		private DocumentModel documentModel = null;
		private ImageModel imageModelToSave = null;
		private ImageModel imageModelAfterSave = null;
		private Task<bool> presaveTask = null;
		private string saveingImpossibleName;

		private bool saveAfterColor = true;
		private int maxWidth = 592;
		private int maxHeight = 399;

		private int faxID;

		private ServerInfo server;
		private string docString;

		private bool faxMode;
		private bool scanMode;
		private string oldFileName;
		private FileInfo oldFI;

		private int docID;
		private int typeID;

		private int archiveID;
		private int imageID;
		private int oldImageID;

		private int minPage;
		private int maxPage;
		private int pagesCount = -1;

		private DateTime createDate;
		private bool printed;

		private Timer timer;
		private bool buttonPush;
		private string pushedButton = "";

		private bool canAddEForm;
		private bool canAddSlaveEForm;

		internal SynchronizedCollection<int> ParentDocIDs;
		internal SynchronizedCollection<int> ChildDocIDs;

		private bool baseEdit = true;

		private string numberStr = "";
		private DateTime docDate = DateTime.MinValue;
		private bool protect;

		private bool messageNeeded;
		private SaveFaxInfo saveFaxInfo;

		private TypeSave typeSaveImage;

		public AddDBDocDialog(ServerInfo server, TypeSave typeSaveImage, DateTime scanDate, bool messageNeeded, int faxID, bool isNewImage, DocumentModel dm, ImageModel im, bool faxMode, bool scanMode, SaveFaxInfo saveFaxInfo, int pagesCount) :
			this(
				server, typeSaveImage, scanDate, messageNeeded, faxID, dm?.DocumentName,
				!isNewImage && dm is not null && dm.ItemSelected is not null ? dm.ItemSelected.ID : 0,
				isNewImage && dm is not null && dm.ItemSelected is not null ? dm.ItemSelected.ID : 0,
				faxMode, scanMode, null, 0, im is null ? 0 : im.Count - 1, im is null ? 0 : im.Count)
		{
			this.saveFaxInfo = saveFaxInfo;

			if (!this.saveFaxInfo.Equals(SaveFaxInfo.Empty))
			{
				if (this.saveFaxInfo.SenderId != 0)
					personBlock.AddPerson(this.saveFaxInfo.SenderId, this.saveFaxInfo.SenderName);
				if (this.saveFaxInfo.RecipId != 0)
					personBlock.AddPerson(this.saveFaxInfo.RecipId, this.saveFaxInfo.RecipName);
			}

			documentModel = dm;

			if (documentModel is not null)
			{
				newWindowDocumentButton.Set(documentModel);
			}

			UpdatePagesCount(im);
			SetAndStartPresaveTask(im);
		}

		private AddDBDocDialog(ServerInfo server,  TypeSave typeSaveImage, DateTime createDate, bool messageNeeded, int faxID, string docString, int imageID, int oldImageID, bool faxMode, bool scanMode, string oldFileName, int minPage, int maxPage, int pagesCount)
		{
			InitializeComponent();
			DoubleBuffered = true;

			backgroundWorker1.WorkerSupportsCancellation = true;
			this.typeSaveImage = typeSaveImage;
			checkBoxOpenDoc.Checked = false;

			this.server = server?? DocumentEnvironment.GetRandomLocalServer();
			this.faxID = faxID;
			this.docString = docString;

			this.faxMode = faxMode;
			this.scanMode = scanMode;
			this.oldFileName = oldFileName;
			if (!string.IsNullOrEmpty(oldFileName))
				oldFI = new FileInfo(oldFileName);

			this.minPage = minPage;
			this.maxPage = maxPage;
			this.oldImageID = oldImageID;
			this.pagesCount = pagesCount;

			this.createDate = createDate;
			this.messageNeeded = messageNeeded;

			// get settings
			{
				DataRow dr = DocumentEnvironment.SettingsData.GetSettings();
				if (dr != null)
				{
					object obj = dr[DocumentEnvironment.SettingsData.SaveAddToWorkField];
					if (obj is bool)
						checkAddToWork.Checked = (bool)obj;

					obj = dr[DocumentEnvironment.SettingsData.SaveOpenSavedField];
					if (obj is bool)
						checkGotoDoc.Checked = checkAddToWork.Checked && (bool)obj;

					if (!messageNeeded)
					{
						obj = dr[DocumentEnvironment.SettingsData.SaveSendMessageField];
						if (obj is bool)
							checkSendMessage.Checked = (bool)obj;
					}
				}
				dr = null;
			}
			if (TemplateClass.Template())
			{
				typeID = TemplateClass.DocTypeID;
				docDate = TemplateClass.DocDateTime;

				if (docDate > DateTime.MinValue)
				{
					dateBlock.Value = docDate;
					personBlock.HandleDateBlockEvent(this, new DateBlockEventArgs(docDate, true));
				}
				else
					personBlock.HandleDateBlockEvent(this, new DateBlockEventArgs(DateTime.Now, false));

				int[] pids = TemplateClass.DocPersonsIDs;
				if (pids != null && pids.Length > 0)
					for (int i = 0; i < pids.Length; i++)
						personBlock.AddPerson(pids[i], DocumentEnvironment.GetPersonName(pids[i]));

				checkTemplate.Checked = true;
				docTypeBlock.ID = typeID;
			}

			if (imageID > 0)
			{
				this.imageID = imageID;
				DataRow dr = DocumentEnvironment.DocImageData.GetDocImage(imageID);
				if (dr != null)
				{
					object obj = dr[DocumentEnvironment.DocImageData.DocIDField];
					if (obj is int)
						docID = (int)obj;

					// archive
					obj = dr[DocumentEnvironment.DocImageData.ArchiveIDField];
					if (obj is int)
						archiveID = (int)obj;
					if (archiveID > 0)
						original.Checked = true; // not enough?

					// scan date
					obj = dr[DocumentEnvironment.DocImageData.CreateDateField];
					if (obj is DateTime)
						this.createDate = (DateTime)obj;

					obj = dr[DocumentEnvironment.DocImageData.CreateDateField];
					if (obj != null)
						printed = obj.Equals((byte)1);
				}
				dr = null;
			}

			if (this.createDate != null && this.createDate != DateTime.MinValue)
				labelScanDate.Text += this.createDate.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss");
			ParentDocIDs = new SynchronizedCollection<int>();
			ChildDocIDs = new SynchronizedCollection<int>();

			docLinksBlock.Added += docLinksBlock_Added;
			dateBlock.RaiseDateBlockEvent += HandleDateBlockEvent;
		}

		#region Accessors
		public DocumentModel DocumentModel => documentModel;
		public ImageModel ImageModelAfterSave => imageModelAfterSave;
		public bool NeedOpenDoc => checkBoxOpenDoc.Checked;
		public int FaxID => faxID;
		public int DocID => docID;
		public int ImageID => imageID;
		public int DocTypeID => typeID;
		public int OldImageID => oldImageID;
		public bool AddToWork => checkAddToWork.Checked;
		public bool CreateEForm => canAddEForm;
		public bool CreateSlaveEForm => canAddSlaveEForm;
		public bool SendMessage => checkSendMessage.Checked;
		public bool GotoDoc => checkGotoDoc.Checked;
		public string DocString => docString;
		public bool FaxMode => faxMode;
		public bool ScanMode => scanMode;
		public string OldFileName => oldFileName;
		public int MinPage => minPage;
		public int MaxPage => maxPage;
		public ServerInfo Server => server;
		#endregion

		public enum TypeSave
		{
			None,
			SavePart,
			SaveAll,
			SaveSelected
		}

		private void SetAndStartPresaveTask(ImageModel im)
		{
			presaveTask = new Task<bool>(() =>
			{
				try
				{
					//подготовка модели для сохранения
					if (typeSaveImage == AddDBDocDialog.TypeSave.SavePart)//выделенные страницы, либо мультивыделение либо текущая
					{
						imageModelToSave =
							im.IsSelectedMultiple ?
							im.BuildUnsafeCopy(BuildCopySettings.OnlySelectedMultiple) :
							im.BuildUnsafeCopy(BuildCopySettings.OnlySelectedSingle);

						imageModelAfterSave = im.IsSelectedMultiple ?
							im.BuildUnsafeCopy(BuildCopySettings.OnlySelectedMultiple) :
							im.BuildUnsafeCopy(BuildCopySettings.OnlySelectedSingle);
						imageModelAfterSave.InvertDeletedPages();

						return true;
					}
					else if (typeSaveImage == AddDBDocDialog.TypeSave.SaveSelected)//выделенный фрагмент, проверить, что выделен фрагмент
					{
						imageModelToSave = im.BuildUnsafeCopy(BuildCopySettings.OnlyFragmentSelected);

						return true;
					}
					else if (typeSaveImage == AddDBDocDialog.TypeSave.SaveAll)//всё изображение
					{
						imageModelToSave =
							im.HasBeenModified ?
							im.BuildUnsafeCopy(BuildCopySettings.Simple) :
							im.BuildUnsafeCopy(BuildCopySettings.RawCopy);

						return true;
					}
					else
					{
						return false;
					}
				}
				catch (Exception ex)
				{
					Logger.WriteEx(ex);
					return false;
				}
			});

			presaveTask.Start();
		}

		private void UpdatePagesCount(ImageModel im)
		{
			try
			{
				if (typeSaveImage == AddDBDocDialog.TypeSave.SavePart)//выделенные страницы, либо мультивыделение либо текущая
				{
					pagesCount = im.IsSelectedMultiple ?
						im.PagesSelectedMultiple.Count :
						1;
				}
				else if (typeSaveImage == AddDBDocDialog.TypeSave.SaveSelected)//выделенный фрагмент, проверить, что выделен фрагмент
				{
					pagesCount = 1;
				}
				else if (typeSaveImage == AddDBDocDialog.TypeSave.SaveAll)//всё изображение
				{
					pagesCount = im.PagesChosenCount;
				}
			}
			catch (Exception ex)
			{
				Logger.WriteEx(ex);
			}

		}

		private void UpdateControls()
		{
			for (int i = 0; i < groupDocument.Controls.Count; i++)
				groupDocument.Controls[i].Enabled = baseEdit;

			checkBoxName.Enabled = docTypeBlock.Enabled && docTypeBlock.ID > 0 && DocumentEnvironment.DoesDocTypeNameExist(docTypeBlock.ID);
			textBox1.Enabled = checkBoxName.Enabled && checkBoxName.Checked;

			buttonChange.Visible = !baseEdit;
			buttonChange.Enabled = !baseEdit;
			buttonChange.Left = docTypeBlock.Left + docTypeBlock.buttonSelect.Left;
			buttonChange.Size = docTypeBlock.buttonSelect.Size;

			groupImage.Enabled = !baseEdit;
			groupImage.Visible = !baseEdit;

			groupDescription.Enabled = !baseEdit;
			groupDescription.Visible = !baseEdit;

			groupLinks.Enabled = !baseEdit;
			groupLinks.Visible = !baseEdit;

			checkAddToWork.Enabled = !baseEdit;
			checkAddToWork.Visible = !baseEdit;

			checkSendMessage.Enabled = !baseEdit && !messageNeeded;
			checkSendMessage.Visible = checkSendMessage.Enabled;

			if (!checkAddToWork.Checked)
			{
				checkGotoDoc.Enabled = false;
				checkGotoDoc.Checked = false;
				checkSendMessage.Enabled = false;
				checkSendMessage.Checked = true;
			}

			checkTemplate.Enabled = !baseEdit;
			checkTemplate.Visible = !baseEdit;

			checkGotoDoc.Enabled = !baseEdit;
			checkGotoDoc.Visible = !baseEdit;

			archiveLabel.Enabled = original.Checked;
			archive.Enabled = original.Checked;
			buttonSelectArchive.Enabled = original.Checked;

			if (baseEdit)
			{
				maxWidth = Width;
				maxHeight = Height;
				Width = groupDocument.Width + 28;
				Height = groupPersons.Height + groupDocument.Height + buttonOK.Height + 60;
			}
			else
			{
				Width = maxWidth;
				Height = maxHeight;
			}

			checkMain.Enabled = checkMain.Enabled && docID > 0;
			checkMain.Visible = !baseEdit;

			checkBoxProtected.Enabled = !baseEdit;
			checkBoxProtected.Visible = !baseEdit;
		}

		private void DocProperties_Load(object sender, EventArgs e)
		{
			var t1 = this;
			var t2 = buttonCancel;
			var t3 = buttonOK;

			groupPersons.Text = DocumentEnvironment.PersonWord.GetForm(Cases.I, true, true);
			UpdateControls();
		}

		private void original_CheckedChanged(object sender, EventArgs e)
		{
			if (original.Checked && (archiveID == 0))
				SelectArchiveDialog();

			buttonSelectArchive.Enabled = original.Checked;
			archiveLabel.Enabled = original.Checked;
			archive.Enabled = original.Checked;
		}

		private void SelectArchiveDialog()
		{
			var dialog = new SelectArchiveDialog(archiveID, false);
			dialog.DialogEvent += SelectArchiveDialog_DialogEvent;
			this.OpenFormAsPseudoModalDialog(dialog);
		}

		private void SelectArchiveDialog_DialogEvent(object source, DialogEventArgs e)
		{
			Enabled = true;
			Focus();

			var dialog = e.Dialog as SelectArchiveDialog;
			if (dialog != null && dialog.DialogResult == DialogResult.OK)
			{
				DTreeNode node = dialog.ArchiveNode;
				if (node != null)
				{
					archiveID = node.ID;
					archive.Text = node.Text;
				}
			}

			if (original.Checked && (archiveID == 0))
				original.Checked = false;
		}

		private void buttonSelectArchive_Click(object sender, EventArgs e)
		{
			SelectArchiveDialog();
		}

		private void buttonOK_Click(object sender, EventArgs e)
		{
			buttonOK.Enabled = false;
			string fileName = "";

			try
			{
				if (baseEdit)
				{
					typeID = docTypeBlock.ID;

					canAddEForm = false;

					if (typeID == 0)
					{
						docTypeBlock.SelectDialog();
						return;
					}
					else
					{
						DataRow dr = DocumentEnvironment.GetDocTypeProperties(typeID);
						if (dr != null)
						{
							canAddEForm = dr[DocumentEnvironment.DocTypeData.FormPresentField] is byte && dr[DocumentEnvironment.DocTypeData.FormPresentField].Equals((byte)2);

							if (dr[DocumentEnvironment.DocTypeData.ProtectedField] is byte)
							{
								protect = dr[DocumentEnvironment.DocTypeData.ProtectedField].Equals((byte)1);
								checkBoxProtected.Checked = protect;
							}
						}
					}

					if ((!checkBoxName.Checked || textBox1.Text.Trim().Length == 0) && DocumentEnvironment.DoesDocTypeNameExist(typeID))
					{
						var dialog = new CheckTypeDialog();
						dialog.SetStartPosition(this, 0, 60);
						if (dialog.ShowDialog() != DialogResult.Yes)
						{
							checkBoxName.Checked = true;
							textBox1.Focus();
							return;
						}
						else
							textBox1.Text = "";
					}

					if (!checkBoxNoNumber.Checked)
					{
						numberStr = number.Text.TrimStart().TrimEnd();

						if (numberStr == "")
						{
							if (MessageBox.Show(DocumentEnvironment.StringResources.GetString("Dialog_AddDBDocDialog_buttonOK_Click_Warning1"), DocumentEnvironment.StringResources.GetString("InputError"), MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.No)
							{
								number.Focus();
								return;
							}
							else
							{
								checkBoxNoNumber.Checked = true;
								numberStr = "";
								number.Text = "";
							}
						}
						else if (!Regex.IsMatch(numberStr, @"\d+"))
						{
							switch (new NumberConfirmDialog(numberStr).ShowDialog())
							{
								case DialogResult.No:
									number.Text = "";
									numberStr = "";
									checkBoxNoNumber.Checked = true;
									break;
								case DialogResult.Yes:
									break;
								default:
									number.Focus();
									return;
							}
						}
					}
					else
						numberStr = "";

					if (dateBlock.IsEmpty())
					{
						if (MessageBox.Show(DocumentEnvironment.StringResources.GetString("Dialog_AddDBDocDialog_buttonOK_Click_Warning3"), DocumentEnvironment.StringResources.GetString("InputError"), MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.No)
						{
							dateBlock.Focus();
							return;
						}
						else
							docLinksBlock.DocDate = DateTime.MinValue;
					}
					else if (!dateBlock.Check())
					{
						MessageBox.Show(dateBlock.Error + System.Environment.NewLine + DocumentEnvironment.StringResources.GetString("RepeatInput"), DocumentEnvironment.StringResources.GetString("InputError"));
						dateBlock.Focus();
						return;
					}
					else if (dateBlock.Value > DateTime.Now.Date)
					{
						var dialog = new CheckDateDialog();
						dialog.SetStartPosition(this, 0, 60);
						if (dialog.ShowDialog() != DialogResult.Yes)
						{
							dateBlock.Focus();
							return;
						}
					}
					else
					{
						docDate = dateBlock.Value;
						docLinksBlock.DocDate = docDate;
					}

					string personIDs = "";
					for (int i = 0; i < personBlock.PersonIDs.Length; i++)
						personIDs += (((personIDs.Length > 0 && personBlock.PersonIDs[i] > 0) ? "," : "") + ((personBlock.PersonIDs[i] > 0) ? personBlock.PersonIDs[i].ToString() : ""));

					// Проверка соответствия типов документа контрагентам (резидент/нерезидент -> счет/инвойс)
					if (!string.IsNullOrEmpty(personIDs))
					{
						bool ret1 = typeID == DocTypeDALC.TYPE_ID_SCHET || typeID == DocTypeDALC.TYPE_ID_SCHET_FACTURA;
						bool ret2 = typeID == DocTypeDALC.TYPE_ID_INVOICE || typeID == DocTypeDALC.TYPE_ID_INVOICE_PROFORMA;
						int ret = 0;
						if (ret1 && (ret = Lib.Win.Document.DocumentEnvironment.PersonData.CheckPersonsCountry(personIDs, ret1)) != Lib.Win.Data.DALC.Directory.PersonDALC.AREA_CODE_RUSSIAN_FEDERATION && ret != 0)
						{
							// для типов счёт/счёт-фактура только резиденты
							var checkCountryDialog = new CheckTypeDialogCountry();
							checkCountryDialog.Controls["lblConfirmationDescription"].Text = String.Format("{0}", Lib.Win.Document.DocumentEnvironment.StringResources.GetString("CheckTypeDialogCountry_OnlyRussianCompany"));
							checkCountryDialog.Controls["lblConfirmationQuestion"].Text += String.Format(" {0}", Lib.Win.Document.DocumentEnvironment.DocTypeData.GetDocType(typeID, Lib.Win.Document.DocumentEnvironment.CurCultureInfo.TwoLetterISOLanguageName));
							checkCountryDialog.ShowDialog();
							if (checkCountryDialog.DialogResult == DialogResult.No)
								return;
						}
						else if (ret2 && Lib.Win.Document.DocumentEnvironment.PersonData.CheckPersonsCountry(personIDs, ret2) == 0)
						{
							// для типов инвойс/инвойс-проформа одна из компаний должна быть нерезидентом
							var checkCountryDialog = new CheckTypeDialogCountry();
							checkCountryDialog.Controls["lblConfirmationDescription"].Text = String.Format("{0}", Lib.Win.Document.DocumentEnvironment.StringResources.GetString("CheckTypeDialogCountry_MustHaveNotResident"));
							checkCountryDialog.Controls["lblConfirmationQuestion"].Text += String.Format(" {0}", Lib.Win.Document.DocumentEnvironment.DocTypeData.GetDocType(typeID, Lib.Win.Document.DocumentEnvironment.CurCultureInfo.TwoLetterISOLanguageName));
							checkCountryDialog.ShowDialog();
							if (checkCountryDialog.DialogResult == DialogResult.No)
								return;
						}
					}

					byte type = docTypeBlock.SearchType;
					// проверяем, есть ли похожий документ уже
					using (DataTable dt = DocumentEnvironment.DocData.GetSimilarDocs(typeID, numberStr, docDate, personIDs, 0, -1))
					{
						if (dt.Rows.Count > 0)
						{
							SelectDocDialog dialog = new SelectDocDialog(dt, typeID, docTypeBlock.Text, numberStr, docDate, personIDs, docID, description.Text);
							dialog.SearchType = type;
							dialog.DialogEvent += SelectDocDialog_DialogEvent;
							this.OpenFormAsPseudoModalDialog(dialog);
						}
						else
						{
							if (imageID > 0)
								docID = 0;
							EndBaseEdit();
						}
						dt.Dispose();
					}
				}
				else    // not baseEdit
				{
					DialogResult currentResult = DialogResult.OK;
					var ok = true;

					if (presaveTask is not null && !presaveTask.IsCompleted)
					{
						var schd = new SaveChangesDialog(
						false,
						DocumentEnvironment.ActionBefore.None,
						docID,
						null,
						false);

						schd.SaveTask = new Task<bool>(() => 
							presaveTask.ContinueWith(t => t.Result).Result);
						
						schd.ForceSaving();
						
						ok = schd.ShowDialog() == DialogResult.Yes;
					}

					if(!ok)
					{
						MessageBox.Show(saveingImpossibleName, DocumentEnvironment.StringResources.GetString("Error"));
						DialogResult = DialogResult.Cancel;
						Close();

						return;
					}

					if (imageModelToSave.IsPlainImage)
					{
						imageModelToSave.ImageFileFormatChosen = ImageFileFormat.Tiff;
					}

					string extension = DocumentEnvironment.DocImageData.GetStandardExtensionName(imageModelToSave.ImageFileFormatChosen);

					fileName = Path.Combine(Path.GetTempPath(), DocumentEnvironment.GenerateTempFileNameOnGUID(extension));

					var colorCorrectDialog = new CorrectImageBeforeSavingDialog(imageModelToSave, typeSaveImage);
					colorCorrectDialog.ShowDialog();

					if (colorCorrectDialog?.ImageModelResult is ImageModel im)
					{
						if (colorCorrectDialog.DialogResult == DialogResult.OK)
						{
							var cursor = this.Cursor;
							this.Cursor = Cursors.WaitCursor;
							im.SaveFile(fileName, false, null, TiffAnnotationView.NotFiltering);
							pagesCount = im.PagesChosenCount;
							this.Cursor = cursor;
						}
						else
						{
							return;
						}
					}
					else
					{
						MessageBox.Show(saveingImpossibleName, DocumentEnvironment.StringResources.GetString("Error"));
						Logger.WriteEx(new Exception("СolorCorrectDialog is null или модель изображения диалога is null"));
						DialogResult = DialogResult.Cancel;
						Close();
						return;
					}

					var docName = checkBoxName.Checked && textBox1.Text.Length > 0 ? textBox1.Text.Trim() : "";

					if (string.IsNullOrEmpty(fileName) && imageID == 0)
					{
						MessageBox.Show(
							DocumentEnvironment.StringResources.GetString("File") + 	" " + 
							DocumentEnvironment.StringResources.GetString("NotFound") + System.Environment.NewLine +
							DocumentEnvironment.StringResources.GetString("Dialog_AddDBDocDialog_buttonOK_Click_Error1") + System.Environment.NewLine + 
							DocumentEnvironment.StringResources.GetString("Dialog_AddDBDocDialog_buttonOK_Click_Error6"),
							DocumentEnvironment.StringResources.GetString("Error"));
					
						DialogResult = DialogResult.Cancel;
						Close();
						
						return;
					}

					int personCount = personBlock.Count;

					if (personCount == 0)
					{
						MessageBox.Show(DocumentEnvironment.StringResources.GetString("Dialog_AddDBDocDialog_buttonOK_Click_Warning4") + " " +
							DocumentEnvironment.PersonWord.GetForm(Cases.R, false, false), DocumentEnvironment.StringResources.GetString("InputError"));
						return;
					}

					if (!DocumentEnvironment.PersonData.CheckPersons(personBlock.PersonIDs))
					{
						if (MessageBox.Show(
							DocumentEnvironment.StringResources.GetString("Dialog_AddDBDocDialog_buttonOK_Click_Warning5") + " " + DocumentEnvironment.PersonWord.GetForm(Cases.R, true, false) + " " + DocumentEnvironment.StringResources.GetString("Dialog_AddDBDocDialog_buttonOK_Click_Warning6") + System.Environment.NewLine +
							DocumentEnvironment.StringResources.GetString("Dialog_AddDBDocDialog_buttonOK_Click_Warning7") + " " + DocumentEnvironment.PersonWord.GetForm(Cases.R, true, false) + " " + DocumentEnvironment.StringResources.GetString("Dialog_AddDBDocDialog_buttonOK_Click_Warning8") + System.Environment.NewLine +
							DocumentEnvironment.StringResources.GetString("Dialog_AddDBDocDialog_buttonOK_Click_Warning9"), DocumentEnvironment.PersonWord.GetForm(Cases.I, true, true),
							MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.No)
							return;
					}

					string personIDs = "";

					for (int i = 0; i < personBlock.PersonIDs.Length; i++)
						personIDs += (((personIDs.Length > 0 && personBlock.PersonIDs[i] > 0) ? "," : "") + ((personBlock.PersonIDs[i] > 0) ? personBlock.PersonIDs[i].ToString() : ""));

					//Проверка соответствия типов документа контрагентам (резидент/нерезидент -> счет/инвойс)
					if (!string.IsNullOrEmpty(personIDs))
					{
						if (!string.IsNullOrEmpty(personIDs))
						{
							bool ret1 = typeID == DocTypeDALC.TYPE_ID_SCHET || typeID == DocTypeDALC.TYPE_ID_SCHET_FACTURA;
							bool ret2 = typeID == DocTypeDALC.TYPE_ID_INVOICE || typeID == DocTypeDALC.TYPE_ID_INVOICE_PROFORMA;
							int ret = 0;
							if (ret1 && (ret = Lib.Win.Document.DocumentEnvironment.PersonData.CheckPersonsCountry(personIDs, ret1)) != Lib.Win.Data.DALC.Directory.PersonDALC.AREA_CODE_RUSSIAN_FEDERATION && ret != 0)
							{
								// для типов счёт/счёт-фактура только резиденты
								var checkCountryDialog = new CheckTypeDialogCountry();
								checkCountryDialog.Controls["lblConfirmationDescription"].Text = String.Format("{0}", Lib.Win.Document.DocumentEnvironment.StringResources.GetString("CheckTypeDialogCountry_OnlyRussianCompany"));
								checkCountryDialog.Controls["lblConfirmationQuestion"].Text += String.Format(" {0}", Lib.Win.Document.DocumentEnvironment.DocTypeData.GetDocType(typeID, Lib.Win.Document.DocumentEnvironment.CurCultureInfo.TwoLetterISOLanguageName));
								checkCountryDialog.ShowDialog();
								if (checkCountryDialog.DialogResult == DialogResult.No)
									return;
							}
							else if (ret2 && Lib.Win.Document.DocumentEnvironment.PersonData.CheckPersonsCountry(personIDs, ret2) == 0)
							{
								// для типов инвойс/инвойс-проформа одна из компаний должна быть нерезидентом
								var checkCountryDialog = new CheckTypeDialogCountry();
								checkCountryDialog.Controls["lblConfirmationDescription"].Text = String.Format("{0}", Lib.Win.Document.DocumentEnvironment.StringResources.GetString("CheckTypeDialogCountry_MustHaveNotResident"));
								checkCountryDialog.Controls["lblConfirmationQuestion"].Text += String.Format(" {0}", Lib.Win.Document.DocumentEnvironment.DocTypeData.GetDocType(typeID, Lib.Win.Document.DocumentEnvironment.CurCultureInfo.TwoLetterISOLanguageName));
								checkCountryDialog.ShowDialog();
								if (checkCountryDialog.DialogResult == DialogResult.No)
									return;
							}
						}
					}

					// add code
					if (personCount == 1 && typeID != DocTypeDALC.TYPE_ID_CITIZEN_PASSPORT)
					{
						if (MessageBox.Show(
							DocumentEnvironment.StringResources.GetString("Dialog_AddDBDocDialog_buttonOK_Click_Warning10") + " " + DocumentEnvironment.PersonWord.GetForm(Cases.V, false, false) + "." + System.Environment.NewLine +
							DocumentEnvironment.StringResources.GetString("Dialog_AddDBDocDialog_buttonOK_Click_Warning11") + " " + DocumentEnvironment.PersonWord.GetForm(Cases.R, true, false) + "." + System.Environment.NewLine + System.Environment.NewLine +
							DocumentEnvironment.StringResources.GetString("Dialog_AddDBDocDialog_buttonOK_Click_Warning12") + " " + DocumentEnvironment.PersonWord.GetForm(Cases.T, false, false) + "?",
							DocumentEnvironment.PersonWord.GetForm(Cases.I, true, true), MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
							return;
					}

					// saving image
					bool faxSave = false;

					if (faxID > 0 && faxMode)
					{
						faxSave = DocumentEnvironment.FaxData.FaxHasDocImage(faxID);
					}

					if (!faxSave)
					{
						canAddSlaveEForm = docID == 0;
						bool retValue = false;

						if (imageID == 0)
						{
							if (oldImageID > 0)
							{
								if (DocumentEnvironment.DocSignatureData.IsImageSigned(oldImageID))
								{
									MessageBox.Show(StringResources.Dialog_AddDBDocDialog_buttonOK_Click_Error1 + System.Environment.NewLine +
										StringResources.Dialog_AddDBDocDialog_buttonOK_Click_Error7, StringResources.Warning);
									DialogResult = DialogResult.Cancel;
									Close();
									Owner = null;
								}
							}

							string fileNameOnServerShort = DocumentEnvironment.GenerateTempFileNameOnGUID(extension);
							string fileNameOnServerFull = server.Path + "\\Temp\\" + fileNameOnServerShort;

							while (File.Exists(fileNameOnServerFull))
							{
								fileNameOnServerShort = DocumentEnvironment.GenerateTempFileNameOnGUID(extension);
								fileNameOnServerFull = server.Path + "\\Temp\\" + fileNameOnServerShort;
							}

							File.Copy(fileName, fileNameOnServerFull);

							while (!File.Exists(fileNameOnServerFull))
								throw new Exception(DocumentEnvironment.StringResources.GetString("Dialog_AddDBDocDialog_buttonOK_Click_Error2") + " " + fileNameOnServerShort);

							Console.WriteLine("{0}: File to save: {1}", DateTime.Now.ToString("HH:mm:ss fff"), fileNameOnServerFull);
							retValue = DocumentEnvironment.DocImageData.DocImageInsert(server.ID, fileNameOnServerShort, ref imageID, ref docID,
								typeID, docName, docDate, numberStr, description.Text.TrimStart().TrimEnd(),
								protect, createDate, archiveID, checkMain.Checked, 0, extension, pagesCount);
						}
						else
						{
							retValue = DocumentEnvironment.DocImageData.DocImageInsert(ref imageID, ref docID, typeID, docName, 
								docDate, numberStr, description.Text.TrimStart().TrimEnd(), protect, createDate, 
								archiveID, checkMain.Checked, extension, pagesCount);
						}

						if (!retValue || imageID == 0 || docID == 0)
						{
							MessageBox.Show(DocumentEnvironment.StringResources.GetString("Dialog_AddDBDocDialog_buttonOK_Click_Error3") + System.Environment.NewLine +
								DocumentEnvironment.StringResources.GetString("DocumentID") + ": " + docID + System.Environment.NewLine +
								DocumentEnvironment.StringResources.GetString("ImageID") + ": " + imageID, DocumentEnvironment.StringResources.GetString("Error"));
							return;
						}
						else
						{
							Slave.DeleteFile(fileName);
							fileName = string.Empty;
						}

						if (canAddEForm)
							canAddEForm = !DocumentEnvironment.DocDataData.IsDataPresent(docID);

						// saving persons
						if (personCount > 0 && !DocumentEnvironment.DocData.SetDocPersons(docID, personBlock.PersonIDs))
						{
							MessageBox.Show(DocumentEnvironment.StringResources.GetString("Dialog_AddDBDocDialog_buttonOK_Click_Error4") + " " +
								DocumentEnvironment.PersonWord.GetForm(Cases.V, true, false) + ".",
								DocumentEnvironment.StringResources.GetString("Error"));
							return;
						}
					}
					else
					{
						MessageBox.Show(docString + " " + DocumentEnvironment.StringResources.GetString("Dialog_AddDBDocDialog_buttonOK_Click_Error5"), DocumentEnvironment.StringResources.GetString("Error"));
						return;
					}

					// добавляем связи к документу
					for (int j = 0; j < docLinksBlock.Count; j++)
						if (docLinksBlock[j].SubItems[1].Text.Equals("True"))
						{
							if (ParentDocIDs == null)
								ParentDocIDs = new SynchronizedCollection<int>();
							ParentDocIDs.Add(docLinksBlock[j].ID);
						}
						else
						{
							if (ChildDocIDs == null)
								ChildDocIDs = new SynchronizedCollection<int>();
							ChildDocIDs.Add(docLinksBlock[j].ID);
						}
					if (ParentDocIDs.Count > 0 && canAddSlaveEForm)
					{
						List<int> dIDs = DocumentEnvironment.DocTypeData.GetContarcts(typeID);
						canAddSlaveEForm = dIDs.Count > 0 && ParentDocIDs.FirstOrDefault(x => dIDs.Contains(x)) > 0;
					}
					else
						canAddSlaveEForm = false;
					// setting options
					if (checkTemplate.Checked)
					{
						TemplateClass.DocTypeID = typeID;
						TemplateClass.DocDateTime = docDate;

						int count = personBlock.Count;
						if (count > 0)
						{
							TemplateClass.DocPersonsIDs = new int[count];
							for (int i = 0; i < count; i++)
								TemplateClass.DocPersonsIDs[i] = personBlock[i].ID;
						}
					}
					else
					{
						TemplateClass.ClearAll();
					}

					// сохраняем настройки
					DocumentEnvironment.SettingsData.SetSaveSettings(new UserSaveSettings
					{
						AddToWork = checkAddToWork.Checked,
						OpenSaved = checkAddToWork.Checked && checkGotoDoc.Checked,
						SendMessage = checkSendMessage.Checked,
						SendMessageNeeded = checkSendMessage.Enabled
					});

					// слава тебе, Господи
					DialogResult = currentResult;
					Close();
					Owner = null;
				}
			}
			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex, "server: " + (server == null ? "пусто" : server.Name) + " server paht: " + (server == null ? "пусто" : server.Path) + " filename: " + fileName);
				ErrorShower.OnShowError(this, ex.Message, DocumentEnvironment.StringResources.GetString("Error"));
			}
			finally
			{
				if (!IsDisposed)
					buttonOK.Enabled = true;
			}
		}

		private void EndBaseEdit()
		{
			number.Text = number.Text.TrimStart().TrimEnd();
			baseEdit = false;
			UpdateControls();
		}

		private void SelectDocDialog_DialogEvent(object source, DialogEventArgs e)
		{
			Enabled = true;
			Focus();
			docID = 0;
			var dialog = e.Dialog as SelectDocDialog;
			if (dialog != null)
			{
				if (dialog.DialogResult == DialogResult.OK)
				{
					DocListItem docItem = dialog.SelectedItem;
					if (docItem != null)
					{
						docID = docItem.ID; // добавление нового изображения
						AddImage();
					}
					EndBaseEdit();
				}
				else if (dialog.DialogResult == DialogResult.Yes)//потом доделать
				{
					ListItem docItem = dialog.SelectedItem;
					if (docItem != null)
					{
						// добавление нового изображения
						var docInitParams = new DocumentInitParameters(DocumentSource.DataBase, "")
						{
							DocumentID = docItem.ID,
						};

						var dm = new DocumentModel(docInitParams);
						dm.Tune();
						var cdialog = new SelectImageDialog(dm, imageModelToSave);
						cdialog.DialogEvent += cdialog_DialogEvent;
						this.OpenFormAsPseudoModalDialog(cdialog);
					}
				}
			}
		}

		private void HandleDateBlockEvent(object sender, DateBlockEventArgs d)
		{
			personBlock.HandleDateBlockEvent(sender, d);
		}

		private void LoadPropertiesPersons()
		{
			using (DataTable dt = DocumentEnvironment.DocData.GetDocPersons(docID, dateBlock.Value))
			using (DataTableReader dr = dt.CreateDataReader())
			{
				if (dr.HasRows)
				{
					while (dr.Read())
					{
						var personID = (int)dr[DocumentEnvironment.PersonData.IDField];
						string person = DocumentEnvironment.PersonData.GetPerson(personID);
						bool isValid = 0 < (int)dr[DocumentEnvironment.DocData.PersonIsValidField];

						int position = 0;
						if (dr[DocumentEnvironment.DocData.PersonPositionField] is byte)
							position = (byte)dr[DocumentEnvironment.DocData.PersonPositionField];
						if (person != null)
							personBlock.AddPerson(personID, person, position, isValid);
					}
				}
				dr.Close();
				dr.Dispose();
				dt.Dispose();
			}
		}

		private void AddImage()
		{
			if (docID != 0)
			{
				DataRow row = DocumentEnvironment.DocData.GetDocProperties(docID, DocumentEnvironment.CurCultureInfo.TwoLetterISOLanguageName);

				// description
				object obj = row[DocumentEnvironment.DocData.DescriptionField];
				description.Text = !obj.Equals(DBNull.Value) ? obj.ToString() : "";

				obj = row[DocumentEnvironment.DocData.ProtectedField];
				if (obj is byte)
					protect = obj.Equals((byte)1);
				checkBoxProtected.Checked = protect;
				//type
				obj = row[DocumentEnvironment.DocData.DocTypeIDField];
				
				if (!obj.Equals(DBNull.Value))
				{
					typeID = (int)obj;
					string docType = DocumentEnvironment.DocTypeData.GetDocType(typeID, DocumentEnvironment.CurCultureInfo.TwoLetterISOLanguageName);
					if (docType != null)
						docTypeBlock.Text = docType;
				}
				else
					docTypeBlock.Text = "";

				// main
				obj = row[DocumentEnvironment.DocData.MainImageIDField];

				if (obj.Equals(DBNull.Value))
				{
					checkMain.Checked = true;
					checkMain.Enabled = false;
				}
				else
				{
					checkMain.Enabled = true;
				}

				// persons
				personBlock.Clear();
				LoadPropertiesPersons();

				//links
				docLinksBlock.Added -= docLinksBlock_Added;
				docLinksBlock.LoadDocLinks(docID);
				docLinksBlock.Added += docLinksBlock_Added;
			}
		}

		void cdialog_DialogEvent(object source, DialogEventArgs e)
		{
			if (e.Dialog is SelectImageDialog cd && cd.DialogResult == DialogResult.OK)
			{
				End(DialogResult.Yes);
			}
		}

		public static string GetFile(int imageID, string extension)
		{
			string filename = "";
			List<int> servers = DocumentEnvironment.DocImageData.GetLocalDocImageServers(imageID, DocumentEnvironment.GetLocalServersString());
			foreach (int t in servers)
			{
				filename = Path.Combine(DocumentEnvironment.GetLocalServer(t).Path, DocumentEnvironment.GetFileNameFromID(imageID)) + extension;
				if (File.Exists(filename))
					break;
				filename = "";
			}
			return filename;
		}

		public static bool SaveAfterAdd(int documentID, int addImageID, int imageID, ServerInfo server, string tmpFileName, string type)
		{
			string name = DocumentEnvironment.GenerateTempFileNameOnGUID(type.ToLower());
			string newFileName = server.Path + "\\Temp\\" + name;
			while (File.Exists(newFileName))
			{
				name = DocumentEnvironment.GenerateTempFileNameOnGUID(type.ToLower());
				newFileName = server.Path + "\\Temp\\" + name;
			}
			File.Move(tmpFileName, newFileName);
			if (!File.Exists(newFileName))
				throw new Exception(DocumentEnvironment.StringResources.GetString("Dialog_AddDBDocDialog_buttonOK_Click_Error2") + " " + name);
			Console.WriteLine("{0}: File to save: {1}", DateTime.Now.ToString("HH:mm:ss fff"), newFileName);
			int count = 0;

			var PDFextension = DocumentEnvironment.DocImageData.GetStandardExtensionName(ImageFileFormat.Pdf);
			var TIFextension = DocumentEnvironment.DocImageData.GetStandardExtensionName(ImageFileFormat.Tiff);

			try
			{
				using var im = new ImageModel(newFileName);
				count = im.Count;
			}
			catch 
			{ 
				count = 0; 
			}

			if (count < 1)
				throw new Exception("отсутсвуют страницы в сохраняемом файле");

			if (DocumentEnvironment.DocImageData.DocImageFileUpdate(server.ID, name, documentID, addImageID, type, count))
			{
				if (imageID > 0)
					DocumentEnvironment.DocImageData.Delete(imageID);
				return true;
			}
			else
				return false;
		}

		private void check_CheckedChanged(object sender, EventArgs e)
		{
			UpdateControls();
		}

		private void checkAddToWork_CheckedChanged(object sender, EventArgs e)
		{
			checkGotoDoc.Enabled = checkAddToWork.Checked;

			if (!checkAddToWork.Checked)
			{
				checkSendMessage.Checked = true;
				checkGotoDoc.Checked = false;
			}

			if (!messageNeeded)
				checkSendMessage.Enabled = checkAddToWork.Checked;
		}

		private void buttonCancel_Click(object sender, EventArgs e)
		{
			End(DialogResult.Cancel);
		}

		private void buttonChange_Click(object sender, EventArgs e)
		{
			if (!baseEdit)
			{
				baseEdit = true;
				UpdateControls();
			}
		}

		private void personBlock_CountChanged(object source, EventArgs e)
		{
			docLinksBlock.PersonIDs = personBlock.PersonIDs;
		}

		private void docLinksBlock_Added(object source, BlockEventArgs e)
		{
			if (e.ID > 0)
			{
				// loading persons
				using (DataTable dt = DocumentEnvironment.DocData.GetDocPersons(e.ID, dateBlock.Value))
				{
					var res = dt.Rows.Cast<DataRow>().Where(x => (byte)x[DocumentEnvironment.DocData.PersonPositionField] > 0).Select(x => new KeyValuePair<int, string>((int)x[DocumentEnvironment.PersonData.IDField], x[DocumentEnvironment.PersonData.NameField].ToString()));
					if (res != null && res.Any())
						foreach (KeyValuePair<int, string> dr in res)
						{
							if (!string.IsNullOrEmpty(dr.Value))
								personBlock.AddPerson(dr.Key, dr.Value);
						}
					else
						using (DataTableReader dr = dt.CreateDataReader())
						{
							while (dr.Read())
							{
								var personID = (int)dr[DocumentEnvironment.PersonData.IDField];
								var person = (string)dr[DocumentEnvironment.PersonData.NameField];

								if (!string.IsNullOrEmpty(person))
									personBlock.AddPerson(personID, person);
							}
							dr.Close();
							dr.Dispose();
						}
					dt.Dispose();
				}
			}
		}

		private void AddDBDocDialog_KeyDown(object sender, KeyEventArgs e)
		{
			switch (e.KeyData)
			{
				case Keys.OemPeriod:
					buttonPush = true;
					if (timer == null)
					{
						timer = new Timer(50);
						timer.Elapsed += timer_Elapsed;
						timer.Enabled = true;
					}
					else
						timer.Interval = 50;
					timer.AutoReset = false;
					timer.Start();
					break;
				case Keys.D0:
				case Keys.D1:
				case Keys.D2:
				case Keys.D3:
				case Keys.D4:
				case Keys.D5:
				case Keys.D6:
				case Keys.D7:
				case Keys.D8:
				case Keys.D9:
					if (buttonPush)
					{
						e.Handled = true;
						if (timer != null)
							timer.Interval = 50;
						pushedButton += e.KeyData.ToString().TrimStart("D".ToCharArray());
					}
					break;
				case Keys.Enter:
					if (buttonPush)
					{
						buttonPush = false;
						e.Handled = true;
						try
						{
							int templateDocID = int.Parse(pushedButton);
							DataRow dr = DocumentEnvironment.DocData.GetDocProperties(templateDocID, DocumentEnvironment.CurCultureInfo.TwoLetterISOLanguageName);
							if (dr != null)
							{
								typeID = (int)dr[DocumentEnvironment.DocData.DocTypeIDField];
								docTypeBlock.Text = dr[DocumentEnvironment.DocData.DocTypeField].ToString();
								docTypeBlock.ID = typeID;
								number.Text = dr[DocumentEnvironment.DocData.NumberField].ToString();
								if (!dr.IsNull(DocumentEnvironment.DocData.DateField))
									dateBlock.Value = (DateTime)dr[DocumentEnvironment.DocData.DateField];

								using (DataTable dt = DocumentEnvironment.DocData.GetDocPersons(templateDocID, dateBlock.Value))
								using (DataTableReader row = dt.CreateDataReader())
								{
									while (row.Read())
									{
										var personID = (int)row[DocumentEnvironment.PersonData.IDField];
										string person = DocumentEnvironment.PersonData.GetPerson(personID);
										if (person != null)
											personBlock.AddPerson(personID, person);
									}
									row.Close();
									row.Dispose();
									dt.Dispose();
								}
							}
							buttonOK.Select();
						}
						catch { }
						pushedButton = "";
					}
					break;
			}
		}

		private void timer_Elapsed(object sender, ElapsedEventArgs e)
		{
			buttonPush = false;
			pushedButton = "";
			if (sender is Timer)
			{
				var timer = sender as Timer;
				timer.Elapsed -= timer_Elapsed;
				timer.Stop();
				timer.Dispose();
				if (timer == this.timer)
				{
					this.timer = null;
					timer = null;
				}
			}
		}

		private void checkBoxProtected_CheckedChanged(object sender, EventArgs e)
		{
			protect = checkBoxProtected.Checked;
		}

		private void checkBoxNoNumber_CheckedChanged(object sender, EventArgs e)
		{
			number.Enabled = !checkBoxNoNumber.Checked && baseEdit;
		}

		private void docTypeBlock_Selected(object source, BlockEventArgs e)
		{
			checkBoxName.Enabled = docTypeBlock.ID > 0 && DocumentEnvironment.DoesDocTypeNameExist(docTypeBlock.ID);
			if (!checkBoxName.Enabled)
			{
				textBox1.Text = "";
			}
		}

		private void checkBoxName_CheckedChanged(object sender, EventArgs e)
		{
			if (backgroundWorker1.IsBusy)
				backgroundWorker1.CancelAsync();

			textBox1.Enabled = checkBoxName.Checked;
			if (docTypeBlock.ID > 0 && checkBoxName.Checked)
			{
				if (textBox1.AutoCompleteCustomSource.Count > 0)
					textBox1.AutoCompleteCustomSource.Clear();

				textBox1.AutoCompleteCustomSource.Add(docTypeBlock.Text);

				while (backgroundWorker1.IsBusy)
				{
					//Application.DoEvents();
					ConsoleLogger.DoEventsConsoled("AddDBDDialog", "checkBoxName_CheckedChanged", ref depth);
				}

				ConsoleLogger.DoEventsConsoled("AddDBDDialog", "checkBoxName_CheckedChanged.1", ref depth);

				backgroundWorker1.RunWorkerAsync();
			}
			else
			{
				textBox1.Text = "";
				textBox1.AutoCompleteCustomSource.Clear();
			}
		}

		private void docTypeBlock_DocTypeTextChanged(object sender, EventArgs e)
		{
			checkBoxName.Enabled = docTypeBlock.ID > 0 && DocumentEnvironment.DoesDocTypeNameExist(docTypeBlock.ID);
			if (!checkBoxName.Enabled)
			{
				checkBoxName.Checked = false;
				textBox1.Text = "";
			}
		}

		private void backgroundWorker1_DoWork(object sender, DoWorkEventArgs e)
		{
			if (backgroundWorker1.CancellationPending)
				return;
			var titles = new List<string>();
			using (var cmd = new SqlCommand(DocumentEnvironment.DocData.GetTitliesQuery(), new SqlConnection(DocumentEnvironment.DocData.GetAsyncConnectionString())))
			{
				cmd.Parameters.Add(new SqlParameter("@TypeID", SqlDbType.Int) { Value = docTypeBlock.ID });
				cmd.Parameters.Add(new SqlParameter("@EmpID", SqlDbType.Int) { Value = DocumentEnvironment.CurEmp.ID });

				if (backgroundWorker1.CancellationPending)
					return;
				try
				{
					cmd.Connection.Open();

					IAsyncResult asyncResult = cmd.BeginExecuteReader();
					while (!asyncResult.IsCompleted && !backgroundWorker1.CancellationPending)
					{
						asyncResult.AsyncWaitHandle.WaitOne(300);
					}

					using (SqlDataReader dr = cmd.EndExecuteReader(asyncResult))
					{
						while (dr.Read() && !backgroundWorker1.CancellationPending)
						{
							if (dr[0] != DBNull.Value)
								titles.Add(dr.GetString(0));
						}
						dr.Close();
					}
				}
				catch (Exception ex)
				{
					Data.Env.WriteToLog(ex);
				}
				finally
				{
					cmd.Connection.Close();
					e.Cancel = backgroundWorker1.CancellationPending;
				}
			}
			e.Result = titles;
		}

		private void backgroundWorker1_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
		{
			if (!e.Cancelled && e.Result != null && e.Result is List<string>)
			{
				var res = e.Result as List<string>;
				if (res != null && res.Count > 0)
				{
					try
					{
						if (InvokeRequired)
							Invoke(new Action<string[]>(textBox1.AutoCompleteCustomSource.AddRange), res.ToArray());
						else
							textBox1.AutoCompleteCustomSource.AddRange(res.ToArray());
					}
					catch (Exception ex)
					{
						Data.Env.WriteToLog(ex);
					}
				}
			}
		}

		private void dateBlock_Leave(object sender, EventArgs e)
		{
			if (!dateBlock.IsEmpty() && dateBlock.Check())
			{
				docDate = dateBlock.Value;
				docLinksBlock.DocDate = docDate;
			}
		}
	}
}