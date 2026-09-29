using Kesco.Lib.Win.Document.Checkers;
using Kesco.Lib.Win.Document.Components;
using Kesco.Lib.Win.Document.Controls;
using Kesco.Lib.Win.DocumentImageEditor;
using Kesco.Lib.Win.DocumentImageEditor.Models;
using Kesco.Lib.Win.DocumentImageEditor.Tools;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Printing;
using System.Linq;
using System.Windows.Forms;
using System.Threading.Tasks;
using Kesco.Lib.Log;

namespace Kesco.Lib.Win.Document.Dialogs
{
	/// <summary>
	/// Диалог настройки печати
	/// </summary>
	public partial class DocPrintDialog : FreeDialog
	{
		private Options.Folder options; // все настройки

		private string printer = null;
		private string defPrn = null;
		private bool printImage;
		private int _ttIndex = -1; // индекс в списке типов эл. форм, на котором мышь
		private int _checkedCnt = 0;
		private bool _dialogActivated = false;
		private ListViewItem _lastItemChecked; // последний выбранный item
		private int _lastItemCheckedIndex; // его же индекс
		private bool _reallyChecked; // флаг - мы сменили текущий item
		private bool _uncheckBox; // сняли галку (используем, чтобы избежать StackOverflow)
		private bool _isChecking;

		private readonly PrintContentMode printContentMode = PrintContentMode.Image;
		private ImageModel imageModeBasic = null;
		private ImageModel imageModeForPrint= null;
		private readonly DocumentModel documentModel = null;
		private readonly DocumentModelItem documentModelItem = null;
		private readonly TiffAnnotationView tiffAnnotationView = new TiffAnnotationView();
		private readonly DocControlImageEditor editor = new DocControlImageEditor(
			ImageEditorControlSettings.Primitive | ImageEditorControlSettings.UseViewTools, 0){ Visible = false };
		private readonly ImagePreviewState imagePreviewStateCurrent = new ImagePreviewState();
		private readonly ImagePreviewState imagePrintStateLast = new ImagePreviewState();
		private PrintDocument printDocument = new PrintDocument();
		private PageSettingsQuick pageSettingsCurrent = null;
		private bool setupPrintPrevieForce = true;
		private object lastSelectedItem;
		private bool canEnd = true;//чтобы блокировать кнопку ОК при выборе страниц по Enter

		public DocumentModel DocumentModel => documentModel;
		public DocumentModelItem DocumentModelItem => documentModelItem;

		public DocPrintDialog(PrintContentMode mode, DocumentModel dm, DocumentModelItem dmi, ImageModel im, TiffAnnotationView tav = null)//печать страницы, иконка
		{
			var currentCursor = Cursor.Current;
			Cursor.Current = Cursors.WaitCursor;
			this.tiffAnnotationView = tav ?? new TiffAnnotationView();
			this.printContentMode = mode;
			this.documentModel = dm;
			this.newWindowDocumentButton.Set(documentModel);

			InitializeComponent();

			var sync = true;//способ загрузки принтеров
			if (sync)
			{
				StartPrintersSetup();
			}

			OptionsSetup();

			labelDocumentName.Text = dm?.DocumentName;

			if (printContentMode == PrintContentMode.Image)
			{
				SetupImagePrintContent(dmi, im);
			}
			else //(printContentMode != PrintContentMode.Image)
			{
				SetupDocumentOrEFormPrintContent(dm);
			}

			if (!sync)
			{
				//работает быстро, но в дебаге некорректно
				var task = new Task(() => this.SafeThreadInvoke(() =>
				{
					StartPrintersSetup();
				}));

				task.Start();
			}
		}

		public DocPrintDialog()//настройки для печати списка доков
		{
			InitializeComponent();
			SetDefaultPrintSettings();
			StartPrintersSetup();
			OptionsSetup();
			labelDocumentName.Text = DocumentEnvironment.StringResources.GetString("Dialog_PrintAllDialog_Title1");
		}

		#region Accessors
		public static string Printer { get; private set; }

		public PrintOrientation Orientation { get; private set; } // ориентация страницы

		public PrintScale ScaleMode { get; private set; } // масштаб печати (два режима)

		//public bool TiffAnnotations { get; private set; } // печатать ли аннотации

		public bool PrintBarCode { get; private set; } // Печать штрихкода

		public bool AlwaysShow { get; private set; } // показывать ли всегда это окно

		public bool WebMode { get; private set; } = false;

		public int DocID { get; private set; } = 0; //Код документа

		public int ImageID { get; private set; } = 0; // Код изображения документа

		public int DocTypeID { get; private set; } = 0; //Код типа документа

		public bool PrintEForm { get; private set; }

		public bool PrintOnlyMain { get; private set; } // Печать изображения (основное / все)

		public bool PrintImage// Печатать изображения (чекбокс)
		{
			get { return printImage; }
			set
			{
				printImage = value;
				checkPrintImage.Checked = value;
			}
		}

		public bool PrintSelectedPages { get; private set; }

		public string FileName { get; private set; } = "";

		public short CopiesCount { get; private set; } = 1; // Количество копий

		public List<PrinterObjectClass> PrinterObjectsList { get; private set; } = new List<PrinterObjectClass>();

		private bool IsNotDoc = false;

		/// <summary>
		/// Строка причины печати
		/// </summary>
		public string ReasonString { get; set; }
		#endregion

		#region public methods
		/// <summary>
		/// печатает документ или изображение с выбранными настройками
		/// </summary>
		/// <param name="newAttempt"></param>
		public void Print(bool newAttempt = true)
		{
			try
			{
				Visible = false;

				if (printer == null)
				{
					if (string.IsNullOrEmpty(DocumentEnvironment.UserSettings.PersonPrinter))
					{
						MessageBox.Show(
							DocumentEnvironment.StringResources.GetString("Dialog_DocPrintDialog_Print_Error1"),
							DocumentEnvironment.StringResources.GetString("Error"));
						return;
					}
					else
					{
						printer = DocumentEnvironment.UserSettings.PersonPrinter;
					}
				}

				if (!WebMode)
				{
					if (ImageID > 0)
					{
						DocumentEnvironment.LogPrintData.Log(ImageID, Environment.MachineName, DocumentEnvironment.UserSettings.PersonPrinter, ReasonString);
					}

					if (imageModeForPrint is null)//если не открывали диалог, а печатаем сразу
					{
						panelSelectionMultiple.SelectMultiplePagesSafeThread();
						imageModeForPrint = imageModeBasic.BuildUnsafeCopy(
						BuildCopySettings.OnlySelectedMultiple | BuildCopySettings.KeepPageFragmentSelection);
					}

					var pages = imageModeForPrint.GetSortedPages().ToList();

					var pd = printDocument;
					pd.DocumentName = documentModel.IsDBDocument ? $" #{documentModel.DocumentID}" : $" {documentModel.FileName}";
					pd.PrinterSettings.PrinterName = printer;
					pd.PrinterSettings.MinimumPage = 1;
					pd.PrinterSettings.MaximumPage = pages.Count;
					pd.PrinterSettings.Copies = CopiesCount;
					pd.DefaultPageSettings.Margins = new Margins(
						(int)pd.DefaultPageSettings.HardMarginX,
						(int)pd.DefaultPageSettings.HardMarginX,
						(int)pd.DefaultPageSettings.HardMarginY,
						(int)pd.DefaultPageSettings.HardMarginY);

					pageSettingsCurrent = new PageSettingsQuick(pd.DefaultPageSettings); 

					if (pd.PrinterSettings.IsValid && pages.Count > 0)
					{
						var i = 0;

						pd.PrintPage += (o, e) =>
						{
							var pea = new PaintEventArgs(e.Graphics, e.PageBounds);
							var pm = pages[i];
							var printTiffAnnotationView = new TiffAnnotationView()
							{
								FilteringTiffAnnotations = 
									imagePreviewStateCurrent.PrintTiffAnnotations ? 
									tiffAnnotationView.FilteringTiffAnnotations : 
									FilteringTiffAnnotationsType.HideAll,
								TiffAnnotationOiGroupCurrentUser = tiffAnnotationView.TiffAnnotationOiGroupCurrentUser,
								TiffAnnotationOiGroups = tiffAnnotationView.TiffAnnotationOiGroups
							};
							var fitScale = imagePreviewStateCurrent.FitScale;
							var printArea = imagePreviewStateCurrent.PrintArea;
							var printOrientation = imagePreviewStateCurrent.PrintOrientation;

							pea.PrintPageModel(pageSettingsCurrent, pm, fitScale, printOrientation, printArea, printTiffAnnotationView, true, false, out _);
							i++;
							e.HasMorePages = i < pages.Count;
						};

						pd.Print();
					}
				}
			}
			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex, "Printer: " + printer);
				string mess = ex.Message;

				if (string.Compare(mess, "overflow error", true) == 0)
				{
					mess = DocumentEnvironment.StringResources.GetString("Error") + " печати";
				}

				if (newAttempt)
				{
					Print(false);
				}
				else
				{
					MessageForm.Show(mess, DocumentEnvironment.StringResources.GetString("Error"));
				}
			}
		}

		/// <summary>
		/// устанавливает число копий
		/// </summary>
		/// <param name="copiesCount"></param>
		public void SetCopiesCount(short copiesCount)
		{
			this.CopiesCount = copiesCount;
			numericUpDownCopy.Value = copiesCount;
		}
		#endregion

		#region setup
		private void StartPrintersSetup()
		{
			checkListPrinters.CheckBoxes = true; // используем чекбоксы
			checkListPrinters.Columns.Add(DocumentEnvironment.StringResources.GetString("DefaultPrinter"), 130, HorizontalAlignment.Left);
			checkListPrinters.Columns.Add(DocumentEnvironment.StringResources.GetString("Name"), 120, HorizontalAlignment.Left);
			checkListPrinters.Columns.Add(DocumentEnvironment.StringResources.GetString("Place"), 200, HorizontalAlignment.Left);
			checkListPrinters.Columns.Add(DocumentEnvironment.StringResources.GetString("Comment"), 100, HorizontalAlignment.Left);

			checkListPrinters.Columns[0].DisplayIndex = checkListPrinters.Columns.Count - 1;  // откидываем чекбоксы последним столбцом
			checkListPrinters.Invalidate();

			if (!DocumentEnvironment.Printers.LoadComplete && !DocumentEnvironment.Printers.LoadStarted)
			{
				DocumentEnvironment.Printers.Load();
			}

			DocumentEnvironment.Printers.Updated += PrintList_Updated;
			DocumentEnvironment.Printers.Loaded += PrintList_Loaded;

			LoadPrinters();
		}

		private void OptionsSetup()
		{
			options = DocumentEnvironment.Settings.Folders.Add("Print");

			// ориентация
			string opt = options.LoadStringOption("Orientation", PrintOrientation.Auto.ToString());
			switch (opt)
			{
				case "Book":
					radioButtonPortrait.Checked = true;
					Orientation = PrintOrientation.Book;
					break;

				case "Album":
					radioButtonLandscape.Checked = true;
					Orientation = PrintOrientation.Album;
					break;

				case "Auto":
					radioButtonAutoOrientation.Checked = true;
					Orientation = PrintOrientation.Auto;
					break;
			}

			// масштаб
			opt = options.LoadStringOption("ScaleMode", PrintScale.InchToInch.ToString());
			switch (opt)
			{
				case "InchToInch":
					radioButtonOriginal.Checked = true;
					ScaleMode = PrintScale.InchToInch;
					break;

				case "FitToPage":
					radioButtonFit.Checked = true;
					ScaleMode = PrintScale.FitToPage;
					break;
			}

			// печатать ли заметки
			opt = options.LoadStringOption("Annotations", checkBoxTiffAnnotations.Checked.ToString());
			checkBoxTiffAnnotations.Checked = Convert.ToBoolean(opt);
			//TiffAnnotations = checkBoxTiffAnnotations.Checked;

			// всегда ли отображать
			opt = options.LoadStringOption("AlwaysShow", checkBoxAlwaysShow.Checked.ToString());
			checkBoxAlwaysShow.Checked = Convert.ToBoolean(opt);
			AlwaysShow = checkBoxAlwaysShow.Checked;

			// печатать изображения
			opt = options.LoadStringOption("PrintImage", checkPrintImage.Checked.ToString());
			checkPrintImage.Checked = Convert.ToBoolean(opt);
			printImage = checkPrintImage.Checked;
			radioButtonOnlyMain.Enabled = checkPrintImage.Checked;
			radioButtonAll.Enabled = checkPrintImage.Checked;

			// печатать изображения (все / только основное)
			opt = options.LoadStringOption("PrintOnlyMain", radioButtonOnlyMain.Checked.ToString());
			radioButtonOnlyMain.Checked = Convert.ToBoolean(opt);
			radioButtonAll.Checked = !radioButtonOnlyMain.Checked;
			PrintOnlyMain = radioButtonOnlyMain.Checked;

			// печать изображения (все страницы / диапазон)
			opt = options.LoadStringOption("PrintSelectedPages", radioButtonSelectedPages.Checked.ToString());
			radioButtonSelectedPages.Checked = Convert.ToBoolean(opt);
			radioButtonAllPages.Checked = !radioButtonSelectedPages.Checked;
			PrintSelectedPages = radioButtonSelectedPages.Checked;
		}

		private void UISetup(PageModel pageCurrent)
		{
			var area = pageCurrent is null ? new Rectangle() : pageCurrent.RectangleSelectionInner;

			if (imageModeBasic.PagesSelectedMultiple.Count == 0 && !area.IsEmpty)//выбрана единственная страница
			{
				groupBoxPrintArea.Enabled = true;
				radioButtonPrintAreaFragment.Checked = true;
				groupBoxPages.Enabled = false;
				radioButtonSelectedPages.Checked = true;
			}
			else//выбрано несколько страниц
			{
				radioButtotPrintAreaPage.Checked = true;
				groupBoxPrintArea.Enabled = false;
			}

			SetCopiesCount(printDocument.PrinterSettings.Copies);
		}

		private void LoadPrinters()
		{
			buttonRefresh.Enabled = false;

			if(checkListPrinters.Items.Count > 0)
			{
				checkListPrinters.Items.Clear();
				_lastItemChecked = null;
				_lastItemCheckedIndex = -1;
			}

			// принтер по умолчанию
			var prnSet = new PrinterSettings();

			if (prnSet.IsDefaultPrinter)
			{
				defPrn = prnSet.PrinterName;
			}

			var param = new string[4];

			// инициализация списка принтеров
			int selectedIndex = -1;
			int defaultIndex = -1;

			try
			{
				int n = 0;

				foreach(string prnName in PrinterSettings.InstalledPrinters)
				{
					int pos = prnName.LastIndexOf(@"\");
					param[1] = prnName.Substring(pos + 1);

					if(DocumentEnvironment.Printers.List.ContainsKey(prnName))
					{
						var prnInfo = DocumentEnvironment.Printers.List[prnName] as PrinterInfo;
						
						if(prnInfo != null)
						{
							param[2] = prnInfo.Location;
							param[3] = prnInfo.Comment;
						}
					}
					else
					{
						param[2] = "";
						param[3] = "";
					}

					if(!WebMode)
					{
						if(param[1] != DocumentEnvironment.PrinterName && param[1] != "Печать в PDF")
						{
							if(prnName.StartsWith("\\\\") || IsNotDoc)
							{
								checkListPrinters.Items.Add(new ListViewItem(param) { Tag = prnName });
								n++;
							}
							else
							{
								var prn = new Dialogs.PrinterOp(prnName, null);
								PrinterInfo prnInfo = prn.GetInfo();
								
								if(DocumentEnvironment.AccessbyPrintersDriverName != null && DocumentEnvironment.AccessbyPrintersDriverName.Contains(prnInfo.DriverName))
								{
									param[2] = prnInfo.Location;
									param[3] = prnInfo.Comment;
									checkListPrinters.Items.Add(new ListViewItem(param) { Tag = prnName });
									n++;
								}
							}
						}
					}
					else
					{
						if (param[1] != DocumentEnvironment.PrinterName && param[1] != "Печать в PDF" && !prnName.StartsWith("\\\\"))
						{
							continue;
						}

						checkListPrinters.Items.Add(new ListViewItem(param) { Tag = prnName });
						n++;
					}
				}

				var personPrinter = DocumentEnvironment.UserSettings.PersonPrinter;

				foreach(ListViewItem item in checkListPrinters.Items)
				{
					if(!string.IsNullOrEmpty(personPrinter))
					{
						if ((string)item.Tag == personPrinter)
						{
							selectedIndex = item.Index;
						}

						if ((string)item.Tag == defPrn)
						{
							defaultIndex = item.Index;
						}
					}
					else
					{
						if((string)item.Tag == defPrn)
						{
							defaultIndex = item.Index;
							selectedIndex = item.Index;
						}
					}
				}

				if(checkListPrinters.Items.Count > 0 && checkListPrinters.SelectedItems.Count == 0)
				{
					bool isSelect = checkListPrinters.Items.Cast<ListViewItem>().Any(item => item.Selected);
					
					foreach(ListViewItem item in checkListPrinters.Items.Cast<ListViewItem>().Where(item => item.Selected))
					{
						printer = (string)item.Tag;
						break;
					}
					
					buttonOK.Enabled = isSelect;
					buttonProperties.Enabled = isSelect;
				}
			}
			catch(Exception ex)
			{
				Data.Env.WriteToLog(ex);
			}

			if (checkListPrinters.Items.Count > 0)
			{
				if (checkListPrinters.SelectedItems.Count == 0)
				{
					checkListPrinters.HideSelection = false;
					checkListPrinters.Focus();

					if (selectedIndex >= 0)
					{
						checkListPrinters.Items[selectedIndex].Selected = true;
					}

					if (defaultIndex >= 0)
					{
						checkListPrinters.Items[defaultIndex].Checked = true;
					}

					if (selectedIndex < 0 && defaultIndex >= 0)
					{
						checkListPrinters.Items[defaultIndex].Selected = true;
					}

					if (defaultIndex < 0 && selectedIndex < 0)
					{
						checkListPrinters.Items[0].Selected = true;
					}
				}
			}
			else
			{
				MessageBox.Show(DocumentEnvironment.StringResources.GetString("Dialog_DocPrintDialog_LoadPrinters_Error1"));
			}

			if (checkListPrinters.ListViewItemSorter == null)
			{
				checkListPrinters.ListViewItemSorter = new SorterClass(checkListPrinters, 0);
			}

			checkListPrinters.Sort();
			buttonRefresh.Enabled = DocumentEnvironment.Printers.LoadComplete;
		}

		private void OptionsSave()
		{
			if (!WebMode)
			{
				options.Option("Orientation").Value = Orientation.ToString();
			}

			options.Option("ScaleMode").Value = ScaleMode.ToString();
			options.Option("Annotations").Value = checkBoxTiffAnnotations.Checked.ToString();
			options.Option("AlwaysShow").Value = AlwaysShow.ToString();
			options.Option("PrintOnlyMain").Value = radioButtonOnlyMain.Checked.ToString();
			options.Option("PrintImage").Value = checkPrintImage.Checked.ToString();
			options.Option("PrintSelectedPages").Value = radioButtonSelectedPages.Checked.ToString();

			options.Save();
		}

		private void SetupImagePrintContent(DocumentModelItem dmi, ImageModel im)
		{
			if (im is null)//вызываем только для печати без открытия диалога 
			{
				imageModeBasic = editor.BuildImageModelWithStampsAndSelectPageAsDBImage(dmi);
				SetDefaultPrintSettings();
				SelectAllPagesIfNecessary(null, null);
			}
			else
			{
				imageModeBasic = im.BuildUnsafeCopy(
					BuildCopySettings.KeepSelectionMultiple |
					BuildCopySettings.KeepPageFragmentSelection |
					BuildCopySettings.BurnStamps |
					BuildCopySettings.BurnTiffAnnotations);
			}

			var pageCurrent = imageModeBasic.GetPageModelCurrent();

			panelSelectionMultiple.ImageModelCurrent = imageModeBasic;

			UISetup(pageCurrent);

			if (!imageModeBasic.PagesSelectedMultiple.Any())
			{
				var isSelectedPages = $"{options.Option("PrintSelectedPages").Value}" == "True";

				if (isSelectedPages)
				{
					pageCurrent.IsSelectedMultiple = true;
				}
				else
				{
					imageModeBasic.SelectMultipleAllPages();
				}
			}

			if (imageModeBasic.PagesSelectedMultiple.Count == 0)//нет выбранных для печати страниц. невероятное событие
			{
				return;
			}

			panelSelectionMultiple.SetTextBoxPagesMulipleSelectedTextSafeThread();
			imageModeBasic.SelectedMultiplePagesChanged += panelSelectionMultiple.SetTextBoxPagesMulipleSelectedTextSafeThread;
		}

		private void SetupDocumentOrEFormPrintContent(DocumentModel dm)
		{
			WebMode = true;
			DocID = dm.DocumentID;
			DocTypeID = DocumentEnvironment.DocData.GetField(DocumentEnvironment.DocData.DocTypeIDField, DocID) is int dtid ? dtid : 0;

			if (DocTypeID > 0)
			{
				using (DataTable dt = DocumentEnvironment.PrintData.GetEFormPrintTypeData(DocTypeID, DocID))
				{
					Data.DALC.Documents.SettingsPrintForm[] settings = DocumentEnvironment.SettingsPrintForm.GetSettings(DocTypeID);
					bool isOneItemSelect = false;

					if (dt.Rows.Count > 0)
					{
						foreach (DataRow dr in dt.Rows)
						{
							var po = new PrinterObjectClass(
								(int)dr[DocumentEnvironment.PrintData.IDField],
								dr[DocumentEnvironment.PrintData.NameField].ToString(),
								dr[DocumentEnvironment.PrintData.URL].ToString(),
								Convert.ToInt32(dr[DocumentEnvironment.PrintData.PrintIDField]),
								(short)dr[DocumentEnvironment.PrintData.PaperSizeField]);

							bool isAdd = false;

							if (settings.Any(t => t.PrintID == po.TypeID && t.TypeID == DocTypeID))
							{
								typeBox.Items.Add(po, CheckState.Checked);
								isOneItemSelect = true;
								isAdd = true;
							}
							if (!isAdd)
							{
								typeBox.Items.Add(po, CheckState.Unchecked);
							}
						}

						ChangeStateControl(settings.Length < 2);

						if (!isOneItemSelect)
						{
							typeBox.SetItemChecked(0, true);
						}
					}
					else if (!dm.HasImages)
					{
						var message = $"{DocumentEnvironment.StringResources.GetString("Dialog_DocPrintDialog_Error1")}: {dm.DocumentID}";
						Logger.WriteEx(new Exception(message));
						Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: {message}");
						MessageBox.Show(message);

						Close();
					}

					dt.Dispose();
				}

				typeBox.SelectedIndexChanged += TypeBox_SelectedIndexChanged;
				typeBox.ItemCheck += TypeBox_ItemCheck;
			}
			else
			{
				IsNotDoc = false;
			}

			var hasEForm = typeBox.Items.Count > 0;

			typeBox.Visible = hasEForm;
			checkBoxEform.Checked = hasEForm;
			checkBoxEform.Visible = hasEForm;
			PrintEForm = hasEForm;

			radioButtonAutoOrientation.Checked = true;
			imagePreviewStateCurrent.PrintOrientation = DocumentImageEditor.Models.PrintOrientation.Auto;
			groupBoxOrientation.Enabled = false;

			var isDocument = printContentMode == PrintContentMode.Document;
			var hasImages = isDocument && dm.HasImages;
			var imagesCount = dm.ImagesForView.Count;

			checkPrintImage.Checked = hasImages;
			checkPrintImage.Visible = hasImages;

			radioButtonAllPages.Checked = isDocument;
			radioButtonOnlyMain.Visible = isDocument && imagesCount > 1;
			radioButtonAll.Visible = isDocument && imagesCount > 1;
		}

		private void SetDefaultPrintSettings()
		{
			radioButtonAllPages.Checked = true;
			radioButtonAutoOrientation.Checked = true;
			radioButtonFit.Checked = true;
			radioButtotPrintAreaPage.Checked = true;
			checkBoxTiffAnnotations.Checked = true;
		}
		#endregion

		#region preview
		private void StartPrintPreview(object _, EventArgs __)
		{
			editor.Visible = !editor.Visible;

			if (!editor.Visible)
			{
				imagePrintStateLast.Update(imagePreviewStateCurrent);
			}
			else if (!timerUI.Enabled && (imagePreviewStateCurrent != imagePrintStateLast || setupPrintPrevieForce))
			{
				SetupPrintPreviewAsync();
			}
		}

		private void PrestartSetupPrintPreview(object _ = null, EventArgs __ = null)
		{
			buttonPreview.Enabled = false;
			Cursor.Current = Cursors.WaitCursor;
			timerUI.Stop();
			timerUI.Start();
		}

		private Bitmap GetBitmapForPrint(PageModel pm)
		{
			var printRectangle = pageSettingsCurrent.Bounds;
			var inchHeight = pageSettingsCurrent.PaperSize.Height / 100F;
			var inchWidth = pageSettingsCurrent.PaperSize.Width / 100F;
			var yDpi = printRectangle.Height / inchHeight;
			var xDpi = printRectangle.Width / inchWidth;

			var fitScale = imagePreviewStateCurrent.FitScale;
			var printArea = imagePreviewStateCurrent.PrintArea;
			var printOrientation = imagePreviewStateCurrent.PrintOrientation;
			var printTiffAnnotationView = new TiffAnnotationView()
			{
				FilteringTiffAnnotations = 
					imagePreviewStateCurrent.PrintTiffAnnotations ? 
					tiffAnnotationView.FilteringTiffAnnotations : 
					FilteringTiffAnnotationsType.HideAll,
				TiffAnnotationOiGroupCurrentUser = tiffAnnotationView.TiffAnnotationOiGroupCurrentUser,
				TiffAnnotationOiGroups = tiffAnnotationView.TiffAnnotationOiGroups
			};

			using var bm = new Bitmap(printRectangle.Width, printRectangle.Height);
			bm.SetResolution(xDpi, yDpi);
			using var bmGraphics = Graphics.FromImage(bm);
			bmGraphics.Clear(Color.White);

			using var pea = new PaintEventArgs(
				bmGraphics, new Rectangle(new Point(), bm.Size));

			pea.PrintPageModel(
				pageSettingsCurrent, pm, fitScale, printOrientation, printArea, 
				printTiffAnnotationView, true, true, out bool needToRotate);

			if (needToRotate)
			{
				bm.RotateFlip(RotateFlipType.Rotate270FlipNone);
			}

			return bm.GetDeepCopy();
		}

		private void SetupPrintPreviewAsync()
		{
			if (
				editor.Visible &&
				imageModeBasic is ImageModel imBasic &&
				imBasic.PagesSelectedMultiple is List<PageModel> pages &&
				pages.Any())
			{
				setupPrintPrevieForce = false;
				Cursor.Current = Cursors.WaitCursor;

				var makeImageModelShow = new Task(() => 
					imageModeForPrint = imageModeBasic.BuildUnsafeCopy(
						BuildCopySettings.OnlySelectedMultiple | BuildCopySettings.KeepPageFragmentSelection));

				var load = new Task(() =>
					editor.LoadImageModelAsync(imageModeForPrint));

				editor.BatchProcessing([makeImageModelShow, load], false);
			}
		}
		#endregion

		#region Printer List
		private void PrintList_Updated(object source, InfoArgs e)
		{
			if (InvokeRequired)
			{
				BeginInvoke(new PrinterList.InfoEventHandler(PrintList_Updated), new[] { source, e });
			}
			else
			{
				for (int i = 0; i < checkListPrinters.Items.Count; i++)
				{
					var prnName = checkListPrinters.Items[i].Tag as string;

					if (prnName == e.Info.Name)
					{
						checkListPrinters.Items[i].SubItems[2].Text = e.Info.Location;
						checkListPrinters.Items[i].SubItems[3].Text = e.Info.Comment;
						return;
					}
				}
			}
		}

		private void PrintList_Loaded(object source, EventArgs e)
		{
			DocumentEnvironment.Printers.Updated -= PrintList_Updated;
			DocumentEnvironment.Printers.Loaded -= PrintList_Loaded;

			if (InvokeRequired)
			{
				BeginInvoke(new PrinterList.SimpleEventHandler(PrintList_Loaded), new[] { source, e });
			}
			else
			{
				buttonRefresh.Enabled = true;
			}
		}

		private void SetupPrinterProperties()
		{
			printDocument.PrinterSettings.PrinterName = printer;

			var pd = printDocument;
			pd.DocumentName = documentModel.IsDBDocument ? $" #{documentModel.DocumentID}" : $" {documentModel.FileName}";
			pd.PrinterSettings.PrinterName = printer;
			pd.PrinterSettings.MinimumPage = 1;
			pd.DefaultPageSettings.Margins = new Margins(
				(int)pd.DefaultPageSettings.HardMarginX,
				(int)pd.DefaultPageSettings.HardMarginX,
				(int)pd.DefaultPageSettings.HardMarginY,
				(int)pd.DefaultPageSettings.HardMarginY);

			pageSettingsCurrent = new PageSettingsQuick(pd.DefaultPageSettings);
			SetCopiesCount(pageSettingsCurrent.Copies);

			if (editor.Visible)
			{
				editor.RedrawPage();
			}
		}

		private void CheckListPrinters_SelectedIndexChanged(object sender, EventArgs e)
		{
			bool selected = (checkListPrinters.SelectedItems.Count > 0);
			printer = selected ? checkListPrinters.SelectedItems[0].Tag as string : null;

			if (selected)
			{
				SetupPrinterProperties();
			}

			buttonOK.Enabled = selected;
			buttonProperties.Enabled = selected;
		}

		private void CheckListPrinters_ColumnClick(object sender, ColumnClickEventArgs e)
		{
			checkListPrinters.ListViewItemSorter = new SorterClass(checkListPrinters, e.Column);
			checkListPrinters.Sort();
		}
		#endregion

		private void SaveSettingsPrintForms()
		{
			var settingsForRemove = new Data.DALC.Documents.SettingsPrintForm[typeBox.Items.Count - typeBox.CheckedItems.Count];
			var settingsForInsert = new Data.DALC.Documents.SettingsPrintForm[typeBox.CheckedItems.Count];
			int nr = 0;
			int ni = 0;

			for (int n = 0; n < typeBox.Items.Count; n++)
			{
				var po = typeBox.Items[n] as PrinterObjectClass;
				bool isChecked = typeBox.GetItemChecked(n);

				if (isChecked)
				{
					settingsForInsert[ni] = new Data.DALC.Documents.SettingsPrintForm(DocTypeID, po.TypeID);
					ni++;
				}
				else
				{
					settingsForRemove[nr] = new Data.DALC.Documents.SettingsPrintForm(DocTypeID, po.TypeID);
					nr++;
				}
			}

			if (settingsForRemove.Length > 0)
			{
				DocumentEnvironment.SettingsPrintForm.DeleteSettings(settingsForRemove);
			}

			if (settingsForInsert.Length > 0)
			{
				DocumentEnvironment.SettingsPrintForm.SetSettings(settingsForInsert);
			}
		}

		private void End()
		{
			OptionsSave();
			Printer = printer;
			CopiesCount = (short)numericUpDownCopy.Value;

			if (WebMode)
			{
				foreach (var po in from object item in typeBox.CheckedItems select item as PrinterObjectClass)
				{
					if (po.PrintID == 0)
					{
						//if(albumRButton.Checked)
						//	po.PrintType = 3;
						//else if(bookRButton.Checked)
						//	po.PrintType = 2;
					}
					else
					{
						po.PrintType = po.PrintID;
					}

					PrinterObjectsList.Add(po);
				}
			}

			// сохраняем принтер по умолчанию в базу
			DocumentEnvironment.UserSettings.PersonPrinter = printer;
			DocumentEnvironment.UserSettings.Save();

			if (Printer == DocumentEnvironment.PrinterName)
			{
				DocumentEnvironment.SetPrinterDocParams(ImageID, FileName, labelDocumentName.Text);
			}

			SaveSettingsPrintForms();
			End(DialogResult.OK);
		}

		#region ui
		private void ResetUI(object _, EventArgs __)
		{
			timerUI.Stop();
			Cursor.Current = Cursors.WaitCursor;
			buttonPreview.Enabled = true;

			if (imagePreviewStateCurrent != imagePrintStateLast)
			{
				imagePrintStateLast.Update(imagePreviewStateCurrent);
				SetupPrintPreviewAsync();
			}
		}

		private void SetupUIAfterPagesSelected(object _, SelectedPageNumbersEventArgs e)
		{
			this.SafeThreadInvoke(() =>
			{
				var all = false;

				if (e.Selected.Any())
				{
					imagePreviewStateCurrent.Pages = [.. e.Selected];
					all = imageModeBasic.PagesChosenCount == imageModeBasic.PagesSelectedMultiple.Count;
					checkBoxTiffAnnotations.Enabled = imageModeBasic.PagesSelectedMultiple.Any(x => x.HasTiffAnnotations);
				}
				else
				{
					checkBoxTiffAnnotations.Enabled = false;
				}

				if (all)
				{
					radioButtonAllPages.Checked = true;
				}
				else
				{
					radioButtonSelectedPages.Checked = true;
				}

				PrestartSetupPrintPreview();
			});
		}

		private void SelectAllPagesIfNecessary(object o, EventArgs e)
		{
			if (radioButtonAllPages.Checked)
			{
				if (imageModeBasic is ImageModel im)
				{
					foreach (var pm in im.PagesNOTSelectedMultiple)
					{
						pm.IsSelectedMultiple = true;
					}
				}
			}
		}

		private void SavePreviewStateAndUpdateView()
		{
			if (imagePreviewStateCurrent != imagePrintStateLast)
			{
				imagePrintStateLast.Update(imagePreviewStateCurrent);

				if (editor.Visible)
				{
					editor.RedrawPage();
				}
			}
		}

		private void RadioButtonPortrait_CheckedChanged(object sender, EventArgs e)
		{
			if (radioButtonPortrait.Checked)
			{
				imagePreviewStateCurrent.PrintOrientation = DocumentImageEditor.Models.PrintOrientation.Portrait;
				pictureBoxOrientation.Image = imageListOrintation.Images["portrait"];
				SavePreviewStateAndUpdateView(); //PrestartSetupPrintPreview();
				Orientation = PrintOrientation.Book;
			}
		}

		private void RadioButtonLandscape_CheckedChanged(object sender, EventArgs e)
		{
			if (radioButtonLandscape.Checked)
			{
				imagePreviewStateCurrent.PrintOrientation = DocumentImageEditor.Models.PrintOrientation.Landscape;
				pictureBoxOrientation.Image = imageListOrintation.Images["landscape"];
				SavePreviewStateAndUpdateView();//PrestartSetupPrintPreview();
				Orientation = PrintOrientation.Album;
			}
		}

		private void RadioButtonAutoOrientation_CheckedChanged(object sender, EventArgs e)
		{
			if (radioButtonAutoOrientation.Checked)
			{
				imagePreviewStateCurrent.PrintOrientation = DocumentImageEditor.Models.PrintOrientation.Auto;
				pictureBoxOrientation.Image = imageListOrintation.Images["auto"];
				SavePreviewStateAndUpdateView();//PrestartSetupPrintPreview();
				Orientation = PrintOrientation.Auto;
			}
		}

		private void RadioButtonOriginal_CheckedChanged(object sender, EventArgs e)
		{
			if (radioButtonOriginal.Checked)
			{
				imagePreviewStateCurrent.FitScale = false;
				SavePreviewStateAndUpdateView();//PrestartSetupPrintPreview();
				ScaleMode = PrintScale.InchToInch;
			}
		}

		private void RadioButtonFit_CheckedChanged(object sender, EventArgs e)
		{
			if (radioButtonFit.Checked)
			{
				imagePreviewStateCurrent.FitScale = true;
				SavePreviewStateAndUpdateView();//PrestartSetupPrintPreview();
				ScaleMode = PrintScale.FitToPage;
			}
		}

		private void TiffAnnotationCheck_CheckedChanged(object sender, EventArgs e)
		{
			imagePreviewStateCurrent.PrintTiffAnnotations = checkBoxTiffAnnotations.Checked;
			SavePreviewStateAndUpdateView();//PrestartSetupPrintPreview();
			//TiffAnnotations = checkBoxTiffAnnotations.Checked;
		}

		private void CheckBoxAlwaysShow_CheckedChanged(object sender, EventArgs e) => 
			AlwaysShow = checkBoxAlwaysShow.Checked;

		private void DocPrintDialog_Activated(object sender, EventArgs e)
		{
			if (!WebMode)
			{
				for (int i = 0; i < checkListPrinters.Items.Count; i++)
				{
					if (checkListPrinters.Items[i].SubItems[1].Text == DocumentEnvironment.PrinterName || checkListPrinters.Items[i].SubItems[1].Text == "Печать в PDF")
					{
						TestPrinter.SetPrinterProfile(ProfileType.TiffProfile);
						checkListPrinters.Items.RemoveAt(i);
						break;
					}
				}
			}

			else if (!TestPrinter.CheckPrinterProfile())
			{
				TestPrinter.SetPrinterProfile(ProfileType.TiffProfile);
			}

			checkListPrinters.Focus();

			if (checkListPrinters.SelectedItems.Count > 0)
			{
				checkListPrinters.SelectedItems[0].EnsureVisible();
			}

			//_dialogActivated = true;
		}

		private void DocPrintDialog_KeyUp(object sender, KeyEventArgs e)
		{
			newWindowDocumentButton.ProcessKey(e.KeyData);
		}

		private void ButtonProperties_Click(object sender, EventArgs e)
		{
			var prn = new PrinterOp(printer, this);
			prn.PrinterPropertiesPrintUI(printer);
			SetupPrinterProperties();
		}

		private void ButtonOK_Click(object sender, EventArgs e)
		{
			if (canEnd)
			{
				End();
			}

			canEnd = true;
		}

		private void ButtonCancel_Click(object sender, EventArgs e) =>
			End(DialogResult.Cancel);

		private void CheckBoxPrintImage_CheckedChanged(object sender, EventArgs e)
		{
			printImage = checkPrintImage.Checked;
			radioButtonOnlyMain.Enabled = printImage;
			radioButtonAll.Enabled = printImage;
			checkBoxTiffAnnotations.Enabled = printImage;
		}

		private void CheckBoxEform_CheckedChanged(object sender, EventArgs e)
		{
			PrintEForm = checkBoxEform.Checked;
			typeBox.Visible = WebMode && PrintEForm;
		}

		private void RadioButtonOnlyMain_CheckedChanged(object sender, EventArgs e) =>
			PrintOnlyMain = radioButtonOnlyMain.Checked;

		private void TypeBox_ItemCheck(object sender, ItemCheckEventArgs e)
		{
			if (typeBox.CheckedItems.Count == 0)
			{
				e.NewValue = CheckState.Checked;
			}
			else if (typeBox.CheckedItems.Count == 1 && e.NewValue != CheckState.Checked)
			{
				e.NewValue = CheckState.Checked;
			}

			ChangeStateControl(typeBox.CheckedItems.Count < 3 && (typeBox.CheckedItems.Count < 1 || e.CurrentValue == CheckState.Checked || e.NewValue != CheckState.Checked));
		}

		private void TypeBox_SelectedIndexChanged(object sender, EventArgs e)
		{
			if(typeBox.CheckedItems.Count == 0)
			{
				typeBox.SetItemChecked(typeBox.SelectedIndex, true);
				ChangeStateControl(typeBox.CheckedItems.Count == 1);
			}
			else if(lastSelectedItem != typeBox.SelectedItem)
			{
				bool isChecked = false;

				if (typeBox.CheckedItems.Count > 0)
				{
					foreach (object selItem in typeBox.CheckedItems)
					{
						if (selItem == typeBox.SelectedItem)
						{
							isChecked = true;
						}
					}
				}

				typeBox.SetItemChecked(typeBox.SelectedIndex, !isChecked);
			}

			lastSelectedItem = typeBox.SelectedItem;
		}

		private void ButtonRefresh_Click(object sender, EventArgs e)
		{
			buttonRefresh.Enabled = false;

			var prnSet = new PrinterSettings();

			if (printer != null && prnSet.IsDefaultPrinter && prnSet.PrinterName == printer)
			{
				defPrn = printer;
			}

			if (!DocumentEnvironment.Printers.LoadStarted)
			{
				DocumentEnvironment.Printers.Updated -= PrintList_Updated;
				DocumentEnvironment.Printers.Loaded -= PrintList_Loaded;
				DocumentEnvironment.Printers.Updated += PrintList_Updated;
				DocumentEnvironment.Printers.Loaded += PrintList_Loaded;
				DocumentEnvironment.Printers.Load();
			}

			LoadPrinters();
		}

		/// <summary>
		/// Отслеживаем, на какой элемент списка типов пользователь навёл мышь.
		/// Если текст элемента не умещается в окне списка, показываем всплывающую подсказку.
		/// </summary>
		private void TypeBox_MouseMove(object sender, MouseEventArgs e)
		{
			var listControl = (CheckedListBox)sender;
			int index = listControl.IndexFromPoint(e.Location);

			if (index != _ttIndex)
			{
				if ((_ttIndex = index) > -1)
				{
					Rectangle controlRect = listControl.GetItemRectangle(_ttIndex);
					string itemText = listControl.Items[_ttIndex].ToString();

					using (var g = listControl.CreateGraphics())
					{
						if (g.MeasureString(itemText, listControl.Font).ToSize().Width >= controlRect.Width)
						{
							toolTip.SetToolTip(listControl, itemText);
						}
						else
						{
							toolTip.RemoveAll();
						}
					}
				}
				else
				{
					toolTip.RemoveAll();
				}
			}
		}

		private void CheckListPrinters_ItemCheck(object sender, ItemCheckEventArgs e)
		{
			if ((_lastItemChecked != null && _lastItemChecked.Checked && _lastItemChecked != checkListPrinters.Items[e.Index]) || (_lastItemChecked != null && _uncheckBox))
			{
				_lastItemCheckedIndex = _lastItemChecked.Index;
				_lastItemChecked.Checked = false;
				_reallyChecked = true;
				_uncheckBox = false;
			}

			_lastItemChecked = checkListPrinters.Items[e.Index];

			if ((e.NewValue == CheckState.Checked && _reallyChecked && _lastItemChecked != checkListPrinters.Items[_lastItemCheckedIndex]) || (_checkedCnt == 0 && _dialogActivated))
			{
				switch (MessageBox.Show(
					DocumentEnvironment.StringResources.GetString("SetPrinterDefault_Question"),
					DocumentEnvironment.StringResources.GetString("Confirmation"),
					MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
				{
					case true:
						{
							checkListPrinters.ItemCheck -= CheckListPrinters_ItemCheck;

							if (!_isChecking)
							{
								_isChecking = true;

								foreach (ListViewItem item in checkListPrinters.Items)
								{
									item.Checked = false;
								}

								checkListPrinters.Items[e.Index].Checked = true;
								e.NewValue = CheckState.Checked;
								Win32.SystemPrinters.SetDefaultPrinter((string)checkListPrinters.Items[e.Index].Tag);
								_isChecking = false;
							}

							checkListPrinters.ItemCheck += CheckListPrinters_ItemCheck;
							break;
						}
					case false:
						{
							e.NewValue = CheckState.Unchecked;

							if (_checkedCnt > 0)
							{
								if (_lastItemChecked != null)
								{
									_lastItemChecked.Checked = false;
								}

								if (_lastItemCheckedIndex >= 0)
								{
									_lastItemChecked = checkListPrinters.Items[_lastItemCheckedIndex];
								}

								_lastItemChecked.Checked = true;
							}

							break;
						}
				}

				_uncheckBox = false;
			}
			else if (e.NewValue == CheckState.Unchecked)
			{
				if (e.Index == _lastItemChecked.Index)
				{
					e.NewValue = CheckState.Checked;
				}
				else
				{
					_uncheckBox = true;
				}
			}

			_reallyChecked = false;
		}

		private void CheckListPrinters_ItemChecked(object sender, ItemCheckedEventArgs e)
		{
			if (checkListPrinters.CheckedItems.Count > 0 && _checkedCnt > 0)
			{
				return;
			}
			if (e.Item.Checked)
			{
				_checkedCnt++;
			}
		}

		private void ChangeStateControl(bool isSelectedOne)
		{
			if(isSelectedOne && typeBox.Items.Count > 0)
			{
				object selItem = typeBox.CheckedItems.Count == 0 ? typeBox.Items[0] : typeBox.CheckedItems[0];

				if(selItem is PrinterObjectClass)
				{
					var po = selItem as PrinterObjectClass;

					switch(po.PrintID)
					{
						case 0:
						case 1:
						case 2:
						case 3:
							numericUpDownCopy.Value = 1;
							break;
					}
				}
			}
		}

		private void DocPrintDialog_Load(object sender, EventArgs e)
		{
			if (!WebMode)
			{
				for (int i = 0; i < checkListPrinters.Items.Count; i++)
				{
					if (checkListPrinters.Items[i].SubItems[1].Text == DocumentEnvironment.PrinterName)
					{
						checkListPrinters.Items.RemoveAt(i);

						if (TestPrinter.CheckPrinterExists())
						{
							TestPrinter.SetPrinterProfile(ProfileType.TiffProfile);
						}

						break;
					}
				}
			}
			else if (TestPrinter.CheckPrinterExists())
			{
				TestPrinter.SetPrinterProfile(ProfileType.TiffProfile);
			}

			if (typeBox.Visible && !groupBoxDocument.Visible)
			{
				typeBox.Location = new Point(16, 0);
			}

			buttonProperties.Location = new Point(checkListPrinters.Right - buttonProperties.Size.Width, checkListPrinters.Bottom + 8);
			buttonRefresh.Location = new Point(buttonProperties.Left - buttonRefresh.Width - 8, buttonProperties.Top);
		}
		#endregion
	}

	public class ImagePreviewState()
	{
		public DocumentImageEditor.Models.PrintOrientation PrintOrientation { get; set; } = DocumentImageEditor.Models.PrintOrientation.Auto;
		public bool PrintTiffAnnotations { get; set; } = true;
		public bool FitScale { get; set; } = true;
		public List<int> Pages { get; set; } = [0];
		public PrintArea PrintArea { get; set; } = PrintArea.Page;

		public void Update(ImagePreviewState sample)
		{
			PrintOrientation = sample.PrintOrientation;
			PrintTiffAnnotations = sample.PrintTiffAnnotations;
			FitScale = sample.FitScale;
			Pages = [..sample.Pages];
			PrintArea = sample.PrintArea;
		}

		public override bool Equals(object obj)
		{
			return 
				obj is ImagePreviewState ips &&
				PrintOrientation == ips.PrintOrientation &&
				PrintTiffAnnotations == ips.PrintTiffAnnotations &&
				FitScale == ips.FitScale &&
				ListEquals(Pages, ips.Pages) &&
				(Pages.Count != 1 || PrintArea == ips.PrintArea);
		}

		public static bool operator ==(ImagePreviewState a, ImagePreviewState b)
		{
			return a.Equals(b);
		}

		public static bool operator !=(ImagePreviewState a, ImagePreviewState b)
		{
			return !a.Equals(b);
		}

		private static bool ListEquals(List<int> a, List<int> b)
		{
			if (a is null && b is null)
			{
				return true;
			}
			else if (a is null || b is null)
			{
				return false;
			}
			else if (a.Count != b.Count)
			{
				return false;
			}
			else
			{
				var a1 = a.OrderBy(x => x).ToList();
				var b1 = b.OrderBy(x => x).ToList();

				for (var i = 0; i < a.Count; i++)
				{
					if (a1[i] != b1[i])
					{
						return false;
					}
				}

				return true;
			}
		}
	}

	#region Sorters
	public class SorterClass : IComparer
	{
		private static int col = -1;
		private static int direct;

		public SorterClass(ListView listView, int col)
		{
			direct = col == SorterClass.col ? (direct == 1 ? -1 : 1) : 1;
			SorterClass.col = col;
		}

		public int Compare(object x, object y)
		{
			var item1 = (ListViewItem)x;
			var item2 = (ListViewItem)y;

			int result = string.Compare(item1.SubItems[col].Text, item2.SubItems[col].Text);
			if (result == 0)
				result = string.Compare(item1.SubItems[0].Text, item2.SubItems[0].Text);
			return result < 0 ? -1 * direct : (result > 0 ? direct : 0);
		}
	}

	public class DoubleSorterClass : IComparer
	{
		private int col1;
		private int col2 = 1;

		public DoubleSorterClass(int col1, int col2)
		{
			this.col1 = col1;
			this.col2 = col2;
		}

		public int Compare(object x, object y)
		{
			var item1 = (ListViewItem)x;
			var item2 = (ListViewItem)y;

			int result = string.Compare(item1.SubItems[col1].Text, item2.SubItems[col1].Text);

			if (result < 0)
				return -1;
			if (result > 0)
				return 1;
			result = string.Compare(item1.SubItems[col2].Text, item2.SubItems[col2].Text);

			return result < 0 ? -1 : (result > 0 ? 1 : 0);
		}
	}
	#endregion

	public enum PrintContentMode
	{
		Image,
		EForm,
		Document,
	}
}