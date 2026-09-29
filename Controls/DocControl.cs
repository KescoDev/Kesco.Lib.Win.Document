using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Design;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Timers;
using System.Windows.Forms;
using Microsoft.Exchange.WebServices.Data;

using Kesco.Lib.Win.Document.Items;
using Kesco.Lib.Win.Document.Items.VarListItem;
using Kesco.Lib.Win.Document.Objects;
using Kesco.Lib.Win.Document.Select;
using Kesco.Lib.Win.Error;
using Kesco.Lib.Win.Web;
using Kesco.Lib.Win;

using Exception = System.Exception;
using Kesco.Lib.Win.Document.Dialogs;
using Timer = System.Windows.Forms.Timer;
using Kesco.Lib.Win.Document.Components;
using Kesco.Lib.Win.Data.DALC.Documents;
using Kesco.Lib.Win.Document.DragDropper;
using Kesco.Lib.Win.DocumentImageEditor;
using Kesco.Lib.Win.DocumentImageEditor.Models;

using Task = System.Threading.Tasks.Task;
using System.Reflection;
using System.Drawing.Drawing2D;
using System.Threading.Tasks;
using Kesco.Lib.Win.Document.Extentions;
using Kesco.Lib.Log;
using Kesco.Lib.Win.ExtraLog;

namespace Kesco.Lib.Win.Document.Controls
{
	/// <summary>
	///   Контрол для отображения документа.
	/// </summary>
	public class DocControl : UserControl
	{
		private int depth = 0;//для отладки глубины вызовов DoEvents
		public delegate bool CheckLinkDocMethod(int parentID, int childID);
		public event EventHandler NeedToRefresh;
		public event EventHandler FileOperationFinished;

		#region Fields
		private DocumentModel documentModelCurrent = null;
		private DocumentModelItem documentModelItemCurrent = null;
		public bool CannotPromptToSave = false; 

		private bool newEForm;
		private bool addEForm;
		private bool showWebPanel;
		private bool hasImage;
		private bool hasData;
		private bool canPrintEForm;
		private bool compliteLoading;
		private Guid subscribe = Guid.Empty;
		private readonly object lockObj = new object();
		internal static int templateDocTypeID = -1;
		public DocControlComponent docComponent = new DocControlComponent();
		// инфа по открытым диалогам сохранения части
		private static SynchronizedCollection<KeyValuePair<string, SavePartDialog>> savePartTable;
		private System.Threading.Timer timer;
		private System.Timers.Timer webTimer;
		private System.Timers.Timer transTimer;
		private System.Timers.Timer docChangedTimer = new System.Timers.Timer(3000);
		private const int webTimerInterval = 2000;
		private const int transTimerInterval = 3000;
		private delegate void ImageIndexChangedDelegate(VariantListItem item, int index);
		private bool force;
		private bool sendMail;
		private SynchronizedCollection<int> parentDocIDs;
		private SynchronizedCollection<int> childDocIDs;
		private string sendString;
		private const int FileChanged_PAUSE = 3000;
		private readonly FileSystemWatcher watcher = new FileSystemWatcher();
		private bool isWatchOnFile;
		private readonly System.Timers.Timer reloadTm = new System.Timers.Timer(FileChanged_PAUSE);

		private ImageList varImageList;

		private FileSystemWatcher faxWatcher;

		private readonly DocControlImageEditor docControlImageEditor = 
			new DocControlImageEditor(ImageEditorControlSettings.All
				^ ImageEditorControlSettings.UseSaveTools
				^ ImageEditorControlSettings.UseViewTools
				^ ImageEditorControlSettings.UseInfoTools
				^ ImageEditorControlSettings.CanFlipPage
				^ ImageEditorControlSettings.CanChangeFileName
				^ ImageEditorControlSettings.CanAddExtraFiles
				^ ImageEditorControlSettings.CanSetStamps
				^ ImageEditorControlSettings.ShowSaveStamps,
				1
				);

		private SplitContainer splitContainerWhole;
		private SplitContainer splitContainerDocument;
		private SplitContainer splitContainerImage;
		private SplitContainer splitContainerBrowser;

		private bool showAdditionalIcons = false;
		private ImageList varImageListAdditional;
		private ImageList conversationImageList;
		private ListView variantList;
		private bool selectionJustHasBeenCanceled = false;//индикатор отмены смены компонента докумнета при несохранённом изображении документа
		private VariantListItem lastSelectedVariantListItem = null;//сохранённый объект ссылки на текущее изображение документа
		private readonly Timer reselectedLastVariantListItemTimer = new Timer() { Interval = 50 };//таймер запуска возврата на несохранённое изображение

		private bool useConversations = true;
		private Label conversationEmptyLabel;
		private TreeView conversationTree;
		private TreeNode lastSelectedNode;

		static ExchangeService exchangeService;
		static StreamingSubscriptionConnection exchangeConnection;
		static StreamingSubscription exchangeSubscription;
		static bool canReconnectExchangeConnection;
		static HashSet<Folder> validFolders = new HashSet<Folder>();

		private readonly Dictionary<string, HashSet<VariantListItem>> conversated = new Dictionary<string, HashSet<VariantListItem>>();
		private readonly ConcurrentQueue<string> exchangeSubscriptionsEvents = new ConcurrentQueue<string>();
		private Timer exchangeSubscriptionsEventsTimer;

		private int variantListItemMargin;
		private char variantListItemBasicChar;
		private int variantListItemBasicTextLength;
		private TextFormatFlags variantListItemTextFormat;
		private Size variantListItemBasicTextBlock;
		private bool variantListItemBasicTextBlockHasMesured;
		private AdditionalIconsArrangement additionalIconsArrangement;

		private ExtendedBrowserControl browser;
		private Panel panelMain;
		private TransactionControl transactionControl;
		private ExtendedBrowserControl exportBrowser;
		private ExtendedBrowserControl printBrowser;

		private ContextMenuStrip contextMenuStripBrowser;
		private ToolStripMenuItem toolStripMenuItemRefresh;
		private ToolStripMenuItem toolStripMenuItemText;
		private ToolStripMenuItem toolStripMenuItemProperties;
		private ToolStripMenuItem ToolStripMenuItemCut;
		private ToolStripMenuItem ToolStripMenuItemCopy;
		private ToolStripMenuItem ToolStripMenuItemPaste;
		private ToolStripMenuItem ToolStripMenuItemSelectAll;
		private SplitContainer splitContainerDocumentSign;
		private SignDocumentPanel signDocumentPanel;
		private IContainer components;
		#endregion

		#region Properites
		[Browsable(false)]
		[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
		public bool CanPrint
		{
			get
			{
				try
				{
					return
						canPrintEForm ||
						(
							(!IsDBImage || !IsSignInternal) &&
							(
								(!(docControlImageEditor is null || docControlImageEditor.ImageModelCurrent is null))////////////////////////////////////////
							) &&
							!(IsDBDocument && !IsDBImage)
						);
				}
				catch
				{
					return false;
				}
			}
		}

		[Browsable(false)]
		[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
		public bool CanSendOut => documentModelCurrent is DocumentModel dm && dm.SendRight is SendRight sr && (sr.HasFlag(SendRight.CanEmail) || sr.HasFlag(SendRight.CanDownload)); //ImageID < 0 || (!signDocumentPanel.IsSignInternal && !signDocumentPanel.IsSignCancel);

		[Browsable(false)]
		[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
		public bool IsSignInternal => DmiImageID > 1 && signDocumentPanel.IsSignInternal;

		public Point SplitterPlace
		{
			get
			{
				return new Point(docControlImageEditor.SplitterPlace, variantList.Height); 
			}
			set
			{
				docControlImageEditor.SplitterPlace = value.X;
				variantList.Height = value.Y;
			}
		}

		public bool Modified => docControlImageEditor.HasBeenModified;

		public bool ImageDisplayed =>
			(!IsDBDocument || showWebPanel || IsDBImage) &&
			(
				docControlImageEditor.ImageDisplayed
			);

		public int Page => docControlImageEditor.PageModelCurrent is PageModel pm ? pm.PageNumberSorted + 1 : 0;

		public int PageCount => docControlImageEditor.PageCount;

		public int ImageCount => variantList.Items.Count;

		public Guid Subscribe
		{
			get
			{
				return subscribe;
			}
			set
			{
				subscribe = value;
			}
		}

		[DefaultValue(null), Editor("Design.FileNameEditor, System.Design", typeof(UITypeEditor))]
		public string FileName => documentModelCurrent is null ? null : documentModelCurrent.FileNameCurrent;

		public DocControlImageEditor DocControlImageEditor => docControlImageEditor;

		public Task WaitImageModelHasBeenUpdatedTask { get; private set; } = null;

		public DocumentModel DocumentModelCurrent => documentModelCurrent;

		public ImageModel ImageModelCurrent => docControlImageEditor?.ImageModelCurrent;

		public DocumentModelItem DocumentModelItemCurrent => documentModelItemCurrent;

		private void ReloadDBImageFile(object o, EventArgs e)
		{
			if (documentModelCurrent is DocumentModel dm && dm.IsDBDocument && documentModelItemCurrent is DocumentModelItem dmi && dmi.ID > 0)
			{
				List<int> serverIDs = DocumentEnvironment.DocImageData.GetLocalDocImageServers(dmi.ID, DocumentEnvironment.GetLocalServersString());

				if (serverIDs != null && serverIDs.Count > 0)
				{
					docControlImageEditor.LoadImageModelUsingCacheAsync(dmi.ParentDocument, dmi);
				}
				else
				{
					if (!DocumentEnvironment.DocImageData.DocImageCopy(DocumentEnvironment.GetRandomLocalServer().ID, dmi.ID))
					{
						docControlImageEditor.LoadImageModelUsingCacheAsync(dmi.ParentDocument, dmi);
					}
				}
			}
		}

		public void SetTiffAnnotationOiGroupCurrentUser(string name) => docControlImageEditor.TiffAnnotationOiGroupCurrentUser = name;

		public void ResetLastSelectedVariantListItem() => lastSelectedVariantListItem = null;

		public void SetDocumentModelAsCurrent(DocumentModel dm)
		{
			var lastDocumentModel = documentModelCurrent;
			documentModelCurrent = dm;
			documentModelItemCurrent = dm?.ItemSelected;

			if (dm is null)
			{
				faxWatcher.Filter = "";
				faxWatcher.Created -= faxWatcher_Created;
				faxWatcher.Renamed -= faxWatcher_Renamed;
				WatchOnFile = false;

				ClearDoc();
				return;
			}

			transactionControl.SetDocumentIdAndLoadTransactionsTaskRun(dm.DocumentID);

			if (dm.IsDBDocument)
			{
				if (!dm.HasItems)
				{
					compliteLoading = true;
					RefreshDoc();
				}
				else//вместо SetDocumentId
				{
					compliteLoading = false;
					CursorSleep();

					if (timer != null)
					{
						timer.Change(Timeout.Infinite, Timeout.Infinite);
						timer.Dispose();
						timer = null;
					}

					hasImage = false;

					if (lastDocumentModel is null || lastDocumentModel.DocumentID != dm.DocumentID)
					{
						subscribe = Guid.Empty;
						addEForm = false;
						RefreshDoc();
					}
				}
			}
			else if (dm.IsFile) //вместо SetFileName
			{
				faxWatcher.Filter = "";
				faxWatcher.Created -= faxWatcher_Created;
				faxWatcher.Renamed -= faxWatcher_Renamed;

				WatchOnFile = false;

				if (string.IsNullOrEmpty(dm.FileNameCurrent))
				{
					ClearDoc();
					return;
				}

				if (File.Exists(dm.FileNameCurrent))
				{
					try
					{
						ResetLastSelectedVariantListItem();
						subscribe = Guid.Empty;
						panelMain.Visible = true;
						docControlImageEditor.SplitterPlace = SplitterPlace.X;
						docControlImageEditor.LoadImageModelUsingCacheAsync(dm, null);
						var isPDF = DocumentEnvironment.IsPdf(dm.FileNameCurrent);

						int fType = GetFileType.GetType(dm.FileNameCurrent);
						switch (fType)
						{
							case (int)GetFileType.SFIndex.CatalogScan:
								CreateScanerComponent(isPDF);
								break;
							case (int)GetFileType.SFIndex.FaxIn:
								break;
							default:
								CreateFileComponent(isPDF, fType == (int)GetFileType.SFIndex.Outlook);
								break;
						}

					}
					catch (Exception ex)
					{
						Data.Env.WriteToLog(ex, string.Concat("FileName: ", dm.FileNameCurrent));
					}
				}
				else//файл сейчас не доступен
				{
					try
					{
						if (!string.IsNullOrEmpty(dm.FileNameCurrent))
						{
							var fi = new FileInfo(dm.FileNameCurrent);
							faxWatcher.Filter = fi.Name;
							faxWatcher.Path = fi.DirectoryName;
						}
					}
					catch (Exception ex)
					{
						Data.Env.WriteToLog(ex);
					}

					ClearDoc();
				}
			}
			else if (dm.IsFileBytes)
			{
				if (dm.FileBytes is null)
				{
					ClearDoc();
					return;
				}

				try
				{
					subscribe = Guid.Empty;
					panelMain.Visible = true;
					docControlImageEditor.SplitterPlace = SplitterPlace.X;
					docControlImageEditor.LoadImageModelUsingCacheAsync(dm, null);
				}
				catch (Exception ex)
				{
					Data.Env.WriteToLog(ex, string.Concat("FileName: ", dm.FileNameCurrent));
				}
			}
		}

		public void SetFileName(string value, SendRight sendRight)//оставили для некоторых вызовов, но в основном заменяем на SetDocumentModelAsCurrent
		{
			var fileName = value ?? string.Empty;
			faxWatcher.Filter = "";
			faxWatcher.Created -= faxWatcher_Created;
			faxWatcher.Renamed -= faxWatcher_Renamed;

			WatchOnFile = false;

			if (string.IsNullOrEmpty(FileName))
			{
				ClearDoc();
				return;
			}

			if (File.Exists(FileName))
			{
				try
				{
					string real_fileName = FileName;
					subscribe = Guid.Empty;
					panelMain.Visible = true;
					docControlImageEditor.SplitterPlace = SplitterPlace.X;
				}
				catch (Exception ex)
				{
					Data.Env.WriteToLog(ex, string.Concat("FileName: ", value));
				}
			}
			else
			{
				try
				{
					if (!string.IsNullOrEmpty(FileName))
					{
						var fi = new FileInfo(FileName);
						faxWatcher.Filter = fi.Name;
						faxWatcher.Path = fi.DirectoryName;
						Data.Env.WriteToLog(new Log.LogicalException($"Не найден файл {fileName}.", $"Не найден файл {fileName}. Он переименован или удален", Assembly.GetExecutingAssembly().GetName(), "Kesco.Lib.Win.Document.Controls.LoadFile"));
						ErrorShower.OnShowError(this, String.Format(DocumentEnvironment.StringResources.GetString("ErrorNoFile"), fi.Name), DocumentEnvironment.StringResources.GetString("Error"));
					}
					CursorWake();
				}
				catch (Exception ex)
				{
					Data.Env.WriteToLog(ex);
				}

				ClearDoc();
			}
		}

		public int DocumentID => documentModelCurrent is DocumentModel dm && dm.IsDBDocument ? (int)dm.DocumentID : 0;
		public bool IsDBDocument => DocumentID > 0;

		public void SetDocumentID(int value, SendRight sendRight)
		{
			compliteLoading = false;
			CursorSleep();

			if (timer != null)
			{
				timer.Change(Timeout.Infinite, Timeout.Infinite);
				timer.Dispose();
				timer = null;
			}

			hasImage = false;
			transactionControl.SetDocumentIdAndLoadTransactionsTaskRun(value);

			if (DocumentID != value && value >= 0)
			{
				subscribe = Guid.Empty;
				addEForm = false;
				RefreshDoc();
			}
		}

		public int DmiImageID => documentModelCurrent is DocumentModel dm && dm.IsDBDocument && documentModelItemCurrent is DocumentModelItem dmi && dmi.IsImage ? dmi.ID : 0;
		public int DmiCapturedPage => documentModelCurrent is DocumentModel dm && dm.IsDBDocument && documentModelItemCurrent is DocumentModelItem dmi && dmi.IsImage ? dmi.CapturedPage : 0;
		public int DmMainImageID => documentModelCurrent is DocumentModel dm && dm.MainImage is DocumentModelItem dmi ? dmi.ID : 0;
		public bool IsDBImage => DmiImageID is int iid && iid > 0;

		public void SetImageID(int value)
		{
			if (value < 0)
				return;

			if (variantList is null || variantList.Items.Count <= 0)
				return;

			if (value == 0 && showWebPanel)
			{
				variantList.Items[0].Selected = true;
			}
			else
				for (int i = 0; i < variantList.Items.Count; i++)
				{
					if (!(variantList.Items[i] is VariantListItem item))
						continue;

					if (value > 0)
						switch (item.Type)
						{
							case VariantType.MainImageOriginal:
							case VariantType.ImageOriginal:
							case VariantType.MainImage:
							case VariantType.Image:
								if (item.ID == DmiImageID)
								{
									//imgID = value;
									if (item.Selected)
										item.Selected = false;
									item.Selected = true;
								}
								break;
						}
					else
						switch (item.Type)
						{
							case VariantType.Data:
								item.Selected = true;
								ShowHTMLDoc();
								break;
						}
				}
		}

		public SendRight SendRight => documentModelCurrent is DocumentModel dm && dm.SendRight is SendRight sr ? sr : SendRight.CanNone;

		public DateTime ImageDate
		{
			get; internal set;
		}

		public string EmpName
		{
			get
			{
				return DocumentEnvironment.EmpName;
			}
			set
			{
				DocumentEnvironment.EmpName = value;
			}
		}

		public ListView VariantList => variantList;

		public string PersonParamStr
		{
			get
			{
				return DocumentEnvironment.PersonParamStr;
			}
			set
			{
				DocumentEnvironment.PersonParamStr = value;
			}
		}

		public bool Is1CItem =>
			variantList.SelectedItems.Count > 0 &&
			variantList.SelectedItems[0] is VariantListItem item &&
			item.Type == VariantType.ICConnect;

		public bool ShowWebPanel
		{
			get
			{
				return showWebPanel;
			}
			set
			{
				showWebPanel = value;

				if (!hasData)
				{
					if (IsDBDocument)
					{
						int docTypeID = DocumentEnvironment.DocData.GetDocIntField(DocumentEnvironment.DocData.DocTypeIDField, (int)DocumentID,
																		   -1);
						if (DocumentEnvironment.DocTypeData.GetDocBoolField(DocumentEnvironment.DocTypeData.FormPresentField, docTypeID))
						{
							string url =
								DocumentEnvironment.DocTypeData.GetField(DocumentEnvironment.DocTypeData.URLField, docTypeID).ToString();
							if (string.IsNullOrEmpty(url))
								url = DocumentEnvironment.SettingsURLString;

							try
							{
								url = url.IndexOf("id=") > 0
										  ? url.Replace("id=", $"id={DocumentID}")
										  : (url + ((url.IndexOf("?") > 0) ? "&" : "?") + $"id={DocumentID}");
							}
							catch
							{
								url = url.IndexOf("id=") > 0
										  ? url.Replace("id=",
														$"id={DocumentID}" + "&docview=" + (IsMain ? "1" : "2"))
										  : (url + ((url.IndexOf("?") > 0) ? "&" : "?") + $"id={DocumentID}");
							}
							DocumentEnvironment.IEOpenOnURL(url);
						}
					}
				}

				WebShow();
			}
		}

		public string CurDocString => documentModelCurrent?.DocumentName;

		[Browsable(false)]
		[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
		public bool CompliteLoading => compliteLoading;

		[Browsable(false)]
		[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
		public int VarListHeight => splitContainerWhole.Panel1.Height;

		[Browsable(false)]
		[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
		public int ScrollPositionX
		{
			get; set;
		}

		[Browsable(false)]
		[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
		public int ScrollPositionY
		{
			get; set;
		}

		[Browsable(false)]
		[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
		public bool HasData => showWebPanel && (hasData || addEForm);

		[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
		public bool HasDocLinks
		{
			get; private set;
		}

		/// <summary>
		///   Указавает на запуск в основном окне
		/// </summary>
		public bool IsMain
		{
			get; set;
		}// конторл загружен в основной форме. для передачи в электронную.

		[Browsable(false)]
		[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
		public bool IsSigned => signDocumentPanel.IsSigned;

		public bool IsSignedIncludingDSP => signDocumentPanel.IsSignedIncludingDSP;

		[Browsable(false)]
		[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
		public bool IsReadonly => 
			documentModelCurrent is DocumentModel dm && 
			(dm.IsFileBytes || dm.IsFile && !DocumentEnvironment.IsAccessible(dm.FileNameCurrent));

		/// <summary>
		///   Всегда отображать окно настроек печати
		/// </summary>
		public bool AlwaysShow
		{
			get
			{
				return Convert.ToBoolean(new Options.Root("DocView\\Document\\Print").LoadStringOption("AlwaysShow", true.ToString()));
			}
			set
			{
				Microsoft.Win32.Registry.SetValue("HKEY_CURRENT_USER\\Software\\Kesco\\DocView\\Document\\Print", "AlwaysShow", value);
			}
		}
		#endregion

		#region Component Designer generated code
		/// <summary>
		///   Required method for Designer support - do not modify the contents of this method with the code editor.
		/// </summary>
		private void InitializeComponent()
		{
			//updateTimer.Tick += MakeDocControlEditorEnableAfterUpdate;
			reselectedLastVariantListItemTimer.Tick += ReselectLastSelectedVariantListItem;

			this.docControlImageEditor.AskToReloadImageFile += ReloadDBImageFile;
			this.components = new Container();
			ComponentResourceManager resources = new ComponentResourceManager(typeof(DocControl));
			this.splitContainerWhole = new SplitContainer();
			this.splitContainerDocumentSign = new SplitContainer();
			this.variantList = new ListView();
			this.varImageList = new ImageList(this.components);
			this.signDocumentPanel = new SignDocumentPanel();
			this.splitContainerDocument = new SplitContainer();
			this.splitContainerImage = new SplitContainer();
			this.conversationTree = new TreeView();
			this.conversationImageList = new ImageList(this.components);
			this.conversationEmptyLabel = new Label();
			this.splitContainerBrowser = new SplitContainer();
			this.browser = new Kesco.Lib.Win.Web.ExtendedBrowserControl();
			this.contextMenuStripBrowser = new ContextMenuStrip(this.components);
			this.ToolStripMenuItemCut = new ToolStripMenuItem();
			this.ToolStripMenuItemCopy = new ToolStripMenuItem();
			this.ToolStripMenuItemPaste = new ToolStripMenuItem();
			this.toolStripMenuItemRefresh = new ToolStripMenuItem();
			this.toolStripMenuItemText = new ToolStripMenuItem();
			this.exportBrowser = new Kesco.Lib.Win.Web.ExtendedBrowserControl();
			this.varImageListAdditional = new ImageList(this.components);
			this.ToolStripMenuItemSelectAll = new ToolStripMenuItem();
			this.toolStripMenuItemProperties = new ToolStripMenuItem();
			this.panelMain = new Panel();
			this.printBrowser = new Kesco.Lib.Win.Web.ExtendedBrowserControl();
			this.transactionControl = new Kesco.Lib.Win.Document.Controls.TransactionControl();
			this.faxWatcher = new System.IO.FileSystemWatcher();
			((System.ComponentModel.ISupportInitialize)(this.splitContainerWhole)).BeginInit();
			this.splitContainerWhole.Panel1.SuspendLayout();
			this.splitContainerWhole.Panel2.SuspendLayout();
			this.splitContainerWhole.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.splitContainerDocumentSign)).BeginInit();
			this.splitContainerDocumentSign.Panel1.SuspendLayout();
			this.splitContainerDocumentSign.Panel2.SuspendLayout();
			this.splitContainerDocumentSign.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.splitContainerDocument)).BeginInit();
			this.splitContainerDocument.Panel1.SuspendLayout();
			this.splitContainerDocument.Panel2.SuspendLayout();
			this.splitContainerDocument.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.splitContainerImage)).BeginInit();
			this.splitContainerImage.Panel1.SuspendLayout();
			this.splitContainerImage.Panel2.SuspendLayout();
			this.splitContainerImage.SuspendLayout();
			this.conversationTree.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.splitContainerBrowser)).BeginInit();
			this.splitContainerBrowser.Panel1.SuspendLayout();
			this.splitContainerBrowser.Panel2.SuspendLayout();
			this.splitContainerBrowser.SuspendLayout();
			this.contextMenuStripBrowser.SuspendLayout();
			this.panelMain.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.faxWatcher)).BeginInit();
			this.SuspendLayout();
			// 
			// splitContainerWhole
			// 
			resources.ApplyResources(this.splitContainerWhole, "splitContainerWhole");
			this.splitContainerWhole.FixedPanel = FixedPanel.Panel1;
			this.splitContainerWhole.Name = "splitContainerWhole";
			// 
			// splitContainerWhole.Panel1
			// 
			this.splitContainerWhole.Panel1.Controls.Add(this.splitContainerDocumentSign);
			this.splitContainerWhole.Panel1.Padding = new Padding(3, 0, 3, 0) ;
			this.splitContainerWhole.Panel1Collapsed = true;
			// 
			// splitContainerWhole.Panel2
			// 
			this.splitContainerWhole.Panel2.Controls.Add(this.splitContainerDocument);
			this.splitContainerWhole.SplitterMoved += new SplitterEventHandler(this.splitContainerWhole_SplitterMoved);
			// 
			// splitContainerDocumentSign
			// 
			resources.ApplyResources(this.splitContainerDocumentSign, "splitContainerDocumentSign");
			this.splitContainerDocumentSign.FixedPanel = FixedPanel.Panel2;
			this.splitContainerDocumentSign.Name = "splitContainerDocumentSign";
			// 
			// splitContainerDocumentSign.Panel1
			// 
			this.splitContainerDocumentSign.Panel1.Controls.Add(this.variantList);
			// 
			// splitContainerDocumentSign.Panel2
			// 
			this.splitContainerDocumentSign.Panel2.Controls.Add(this.signDocumentPanel);
			this.splitContainerDocumentSign.Panel2Collapsed = true;
			this.splitContainerDocumentSign.SizeChanged += splitContainerDocumentSign_SizeChanged;
			this.splitContainerDocumentSign.MouseDoubleClick += splitContainerDocumentSign_MouseDoubleClick;
			// 
			// variantList
			// 
			resources.ApplyResources(this.variantList, "variantList");
			this.variantList.HideSelection = false;
			this.variantList.MultiSelect = false;
			this.variantList.Name = "variantList";
			this.variantList.SmallImageList = this.varImageList;
			this.variantList.StateImageList = this.varImageList;
			this.variantList.UseCompatibleStateImageBehavior = false;
			this.variantList.SelectedIndexChanged += variantList_SelectedIndexChanged;
			this.variantList.MouseUp += variantList_MouseUp;
			this.variantList.MouseDown += (o, e) => 
			{
				if (e.Button == DragDropper.DragDropper.MouseToDrag)
				{
					PrestartDragDropFromVariantList(variantList);
				}
			};
			this.variantList.MouseUp += DragDropper.DragDropper.CancelDragDrop;
			// 
			// varImageList
			// 
			this.varImageList.ImageStream = ((ImageListStreamer)(resources.GetObject("varImageList.ImageStream")));
			this.varImageList.TransparentColor = System.Drawing.Color.Transparent;
			this.varImageList.Images.SetKeyName(0, "docImageIcon_0.png");
			this.varImageList.Images.SetKeyName(1, "docImageIcon_1.png");
			this.varImageList.Images.SetKeyName(2, "docImageIcon_2.png");
			this.varImageList.Images.SetKeyName(3, "docImageIcon_3.png");
			this.varImageList.Images.SetKeyName(4, "docImageIcon_4.png");
			this.varImageList.Images.SetKeyName(5, "docImageIcon_5.png");
			this.varImageList.Images.SetKeyName(6, "docImageIcon_6.png");
			this.varImageList.Images.SetKeyName(7, "docImageIcon_7.png");
			this.varImageList.Images.SetKeyName(8, "docImageIcon_8.png");
			this.varImageList.Images.SetKeyName(9, "docImageIcon_9.png");
			this.varImageList.Images.SetKeyName(10, "docImageIcon_10.png");
			this.varImageList.Images.SetKeyName(11, "docImageIcon_11.png");
			this.varImageList.Images.SetKeyName(12, "docImageIcon_12.png");
			this.varImageList.Images.SetKeyName(13, "docImageIcon_13.png");
			this.varImageList.Images.SetKeyName(14, "docImageIcon_14.png");
			this.varImageList.Images.SetKeyName(15, "docImageIcon_15.png");
			this.varImageList.Images.SetKeyName(16, "docImageIcon_16.png");
			this.varImageList.Images.SetKeyName(17, "docImageIcon_17.png");
			this.varImageList.Images.SetKeyName(18, "docImageIcon_18.png");
			this.varImageList.Images.SetKeyName(19, "docImageIcon_19.png");
			this.varImageList.Images.SetKeyName(20, "docImageIcon_20.png");
			this.varImageList.Images.SetKeyName(21, "docImageIcon_21.png");
			// 
			// signDocumentPanel
			// 
			this.signDocumentPanel.BackColor = System.Drawing.Color.White;
			this.signDocumentPanel.BorderStyle = BorderStyle.FixedSingle;
			resources.ApplyResources(this.signDocumentPanel, "signDocumentPanel");
			this.signDocumentPanel.Name = "signDocumentPanel";
			// 
			// splitContainerDocument
			// 
			resources.ApplyResources(this.splitContainerDocument, "splitContainerDocument");
			this.splitContainerDocument.FixedPanel = FixedPanel.Panel1;
			this.splitContainerDocument.Name = "splitContainerDocument";
			var splitContainerDocumentColor = splitContainerDocument.BackColor;
			this.splitContainerDocument.BackColor = SystemColors.ControlLight;
			this.splitContainerDocument.Panel1.BackColor = splitContainerDocumentColor;
			this.splitContainerDocument.Panel2.BackColor = splitContainerDocumentColor;
			// 
			// splitContainerDocument.Panel1
			// 
			this.splitContainerDocument.Panel1.Controls.Add(this.splitContainerImage);
			// 
			// splitContainerDocument.Panel2
			// 
			this.splitContainerDocument.Panel2.Controls.Add(this.splitContainerBrowser);
			this.splitContainerDocument.Panel2Collapsed = true;
			this.splitContainerDocument.SplitterMoved += SplitContainerDocument_SplitterMoved;
			// 
			// splitContainerImage
			// 
			resources.ApplyResources(this.splitContainerImage, "splitContainerImage");
			this.splitContainerImage.FixedPanel = FixedPanel.Panel1;
			this.splitContainerImage.Name = "splitContainerImage";
			// 
			// splitContainerImage.Panel1
			// 
			this.splitContainerImage.Panel1.Controls.Add(this.conversationTree);
			// 
			// docControlImageEditor
			// 
			this.docControlImageEditor.Dock = DockStyle.Fill;
			this.docControlImageEditor.AfterChangeCurrentPageModel += (o, e) =>
			{
				if (e.PageModel is PageModel pm)
				{
					if (DocumentModelCurrent is DocumentModel dm && dm.IsFile)
					{
						dm.CapturedFilePage = pm.PageNumberSorted;
					}
					else if (DocumentModelItemCurrent is DocumentModelItem dmi && dmi.IsImage)
					{
						dmi.CapturedPage = pm.PageNumberSorted;
					}
				}

				this.PageChanged?.Invoke(this, EventArgs.Empty);
			};
			this.docControlImageEditor.AfterChangeCurrentImageModel += (o, e) =>
			{
				this.PageChanged?.Invoke(this, EventArgs.Empty);
				docControlImageEditor.RestrictSetTiffAnnotations = 
					docControlImageEditor.ImageModelCurrent is null || 
					docControlImageEditor.ImageModelCurrent.ImageFileFormatChosen != ImageFileFormat.Tiff;
			};
			this.docControlImageEditor.AfterChangeCurrentImageModel += image_ImageLoad;
			this.docControlImageEditor.FileOperationFinished += (o, e) => 
				docControlImageEditor.SafeThreadInvoke(() => docControlImageEditor.Visible = true);
			this.docControlImageEditor.ButtonUndo.Visible = false;
			this.docControlImageEditor.ButtonRedo.Visible = false;
			this.splitContainerImage.Panel2.Controls.Add(this.docControlImageEditor);
			this.docControlImageEditor.ListViewThumbnails.MouseDown += (o, e) =>
			{
				if (e.Button == DragDropper.DragDropper.MouseToDrag && o is ListView lv && lv.GetItemAt(e.X, e.Y) is ListViewItem lvi && lvi.Tag is PageModel pm)
				{
					PrestartDragDropFromVariantList(lv, pm.PageNumberCurrent + 1);
				}
			};
			this.docControlImageEditor.ListViewThumbnails.MouseUp += DragDropper.DragDropper.CancelDragDrop;
			
			this.docControlImageEditor.FileOperationFinished += (o, e) => FileOperationFinished?.Invoke(this, EventArgs.Empty);
			//
			// conversationTree
			// 
			this.conversationTree.Controls.Add(this.conversationEmptyLabel);
			resources.ApplyResources(this.conversationTree, "conversationTree");
			this.conversationTree.ImageList = this.conversationImageList;
			this.conversationTree.Name = "conversationTree";
			// 
			// conversationImageList
			// 
			this.conversationImageList.ImageStream = ((ImageListStreamer)(resources.GetObject("conversationImageList.ImageStream")));
			this.conversationImageList.TransparentColor = System.Drawing.Color.Transparent;
			this.conversationImageList.Images.SetKeyName(0, "Conversation.png");
			this.conversationImageList.Images.SetKeyName(1, "FromAny.png");
			// 
			// conversationEmptyLabel
			// 
			resources.ApplyResources(this.conversationEmptyLabel, "conversationEmptyLabel");
			this.conversationEmptyLabel.Name = "conversationEmptyLabel";

			resources.ApplyResources(this.splitContainerBrowser, "splitContainerBrowser");
			this.splitContainerBrowser.FixedPanel = FixedPanel.Panel1;
			this.splitContainerBrowser.Name = "splitContainerBrowser";
			var splitContainerBrowserColor = splitContainerBrowser.BackColor;
			this.splitContainerBrowser.BackColor = SystemColors.ControlLight;
			this.splitContainerBrowser.Panel1.BackColor = splitContainerBrowserColor;
			this.splitContainerBrowser.Panel2.BackColor = splitContainerBrowserColor;
			// 
			// splitContainerBrowser.Panel1
			// 
			this.splitContainerBrowser.Panel1.Controls.Add(this.browser);
			// 
			// splitContainerBrowser.Panel2
			// 
			this.splitContainerBrowser.Panel2.Controls.Add(this.exportBrowser);
			this.splitContainerBrowser.Panel2Collapsed = true;
			this.splitContainerBrowser.SplitterMoved += new SplitterEventHandler(this.splitContainerBrowser_SplitterMoved);
			// 
			// browser
			// 
			this.browser.AllowWebBrowserDrop = false;
			this.browser.ContextMenuStrip = this.contextMenuStripBrowser;
			resources.ApplyResources(this.browser, "browser");
			this.browser.EnableInternalReloader = true;
			this.browser.IsWebBrowserContextMenuEnabled = false;
			this.browser.Name = "browser";
			this.browser.SelfNavigate = false;
			this.browser.DocumentCompleted += new WebBrowserDocumentCompletedEventHandler(this.browser_DocumentCompleted);
			// 
			// contextMenuStripBrowser
			// 
			this.contextMenuStripBrowser.Items.AddRange(new ToolStripItem[] {
				this.ToolStripMenuItemCut,
				this.ToolStripMenuItemCopy,
				this.ToolStripMenuItemPaste,
				this.toolStripMenuItemRefresh,
				this.toolStripMenuItemText});
			this.contextMenuStripBrowser.Name = "contextMenuStripBrowser";
			this.contextMenuStripBrowser.ShowImageMargin = false;
			resources.ApplyResources(this.contextMenuStripBrowser, "contextMenuStripBrowser");
			this.contextMenuStripBrowser.Opening += new System.ComponentModel.CancelEventHandler(this.contextMenuStripBrowser_Opening);
			// 
			// ToolStripMenuItemCut
			// 
			this.ToolStripMenuItemCut.Name = "ToolStripMenuItemCut";
			resources.ApplyResources(this.ToolStripMenuItemCut, "ToolStripMenuItemCut");
			// 
			// ToolStripMenuItemCopy
			// 
			this.ToolStripMenuItemCopy.Name = "ToolStripMenuItemCopy";
			resources.ApplyResources(this.ToolStripMenuItemCopy, "ToolStripMenuItemCopy");
			this.ToolStripMenuItemCopy.Click += new System.EventHandler(this.ToolStripMenuItemCopy_Click);
			// 
			// ToolStripMenuItemPaste
			// 
			this.ToolStripMenuItemPaste.Name = "ToolStripMenuItemPaste";
			resources.ApplyResources(this.ToolStripMenuItemPaste, "ToolStripMenuItemPaste");
			// 
			// toolStripMenuItemRefresh
			// 
			this.toolStripMenuItemRefresh.Name = "toolStripMenuItemRefresh";
			resources.ApplyResources(this.toolStripMenuItemRefresh, "toolStripMenuItemRefresh");
			this.toolStripMenuItemRefresh.Click += new System.EventHandler(this.toolStripMenuItemRefresh_Click);
			// 
			// toolStripMenuItemText
			// 
			this.toolStripMenuItemText.Name = "toolStripMenuItemText";
			resources.ApplyResources(this.toolStripMenuItemText, "toolStripMenuItemText");
			this.toolStripMenuItemText.Click += new System.EventHandler(this.toolStripMenuItemText_Click);
			// 
			// exportBrowser
			// 
			this.exportBrowser.AllowWebBrowserDrop = false;
			resources.ApplyResources(this.exportBrowser, "exportBrowser");
			this.exportBrowser.EnableInternalReloader = true;
			this.exportBrowser.Name = "exportBrowser";
			this.exportBrowser.ScrollBarsEnabled = false;
			this.exportBrowser.SelfNavigate = false;
			// 
			// varImageListAdditional
			// 
			this.varImageListAdditional.ImageStream = ((ImageListStreamer)(resources.GetObject("varImageListAdditional.ImageStream")));
			this.varImageListAdditional.TransparentColor = System.Drawing.Color.Transparent;
			this.varImageListAdditional.Images.SetKeyName(0, "HasBeenSent.png");
			this.varImageListAdditional.Images.SetKeyName(1, "HasBeenDownloaded.png");
			this.varImageListAdditional.Images.SetKeyName(2, "HasBeenPrinted.png");
			this.varImageListAdditional.Images.SetKeyName(3, "HasBeenFaxed.png");
			this.varImageListAdditional.Images.SetKeyName(4, "HasBeenSpreadOut.png");
			this.varImageListAdditional.Images.SetKeyName(5, "HasBeenSpreadOut1.png");
			this.varImageListAdditional.Images.SetKeyName(6, "HasBeenSpreadOut2.png");
			this.varImageListAdditional.Images.SetKeyName(7, "HasBeenSpreadOut3.png");
			this.varImageListAdditional.Images.SetKeyName(8, "HasBeenSpreadOut4.png");
			this.varImageListAdditional.Images.SetKeyName(9, "HasBeenSpreadOut5.png");
			this.varImageListAdditional.Images.SetKeyName(10, "HasBeenSpreadOut6.png");
			this.varImageListAdditional.Images.SetKeyName(11, "HasBeenSpreadOut7.png");
			this.varImageListAdditional.Images.SetKeyName(12, "HasBeenSpreadOut8.png");
			this.varImageListAdditional.Images.SetKeyName(13, "HasBeenSpreadOut9.png");
			this.varImageListAdditional.Images.SetKeyName(14, "HasBeenSpreadOut10.png");
			this.varImageListAdditional.Images.SetKeyName(15, "HasBeenSpreadOut11.png");
			// 
			// ToolStripMenuItemSelectAll
			// 
			this.ToolStripMenuItemSelectAll.Name = "ToolStripMenuItemSelectAll";
			resources.ApplyResources(this.ToolStripMenuItemSelectAll, "ToolStripMenuItemSelectAll");
			this.ToolStripMenuItemSelectAll.Click += new System.EventHandler(this.ToolStripMenuItemSelectAll_Click);
			// 
			// toolStripMenuItemProperties
			// 
			this.toolStripMenuItemProperties.Name = "toolStripMenuItemProperties";
			resources.ApplyResources(this.toolStripMenuItemProperties, "toolStripMenuItemProperties");
			this.toolStripMenuItemProperties.Click += new System.EventHandler(this.toolStripMenuItemProperties_Click);
			// 
			// panelMain
			// 
			this.panelMain.Controls.Add(this.splitContainerWhole);
			resources.ApplyResources(this.panelMain, "panelMain");
			this.panelMain.Name = "panelMain";
			// 
			// printBrowser
			// 
			this.printBrowser.EnableInternalReloader = false;
			resources.ApplyResources(this.printBrowser, "printBrowser");
			this.printBrowser.Name = "printBrowser";
			this.printBrowser.SelfNavigate = false;
			// 
			// transactionControl
			// 
			resources.ApplyResources(this.transactionControl, "transactionControl");
			this.transactionControl.SetDocumentIdAndLoadTransactionsTaskRun(0);
			this.transactionControl.Name = "transactionControl";
			// 
			// faxWatcher
			// 
			this.faxWatcher.EnableRaisingEvents = true;
			this.faxWatcher.NotifyFilter = System.IO.NotifyFilters.FileName;
			this.faxWatcher.SynchronizingObject = this.docControlImageEditor;// this.imageShowControl;
			// 
			// DocControl
			// 
			this.Controls.Add(this.panelMain);
			this.Controls.Add(this.transactionControl);
			this.Controls.Add(this.printBrowser);
			this.DoubleBuffered = true;
			this.Name = "DocControl";
			resources.ApplyResources(this, "$this");
			this.Load += new System.EventHandler(this.DocControl_Load);
			this.HandleDestroyed += new System.EventHandler(this.DocControl_HandleDestroyed);
			this.KeyUp += new KeyEventHandler(this.DocControl_KeyUp);
			this.splitContainerWhole.Panel1.ResumeLayout(false);
			this.splitContainerWhole.Panel2.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)(this.splitContainerWhole)).EndInit();
			this.splitContainerWhole.ResumeLayout(false);
			this.splitContainerDocumentSign.Panel1.ResumeLayout(false);
			this.splitContainerDocumentSign.Panel2.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)(this.splitContainerDocumentSign)).EndInit();
			this.splitContainerDocumentSign.ResumeLayout(false);
			this.splitContainerDocument.Panel1.ResumeLayout(false);
			this.splitContainerDocument.Panel2.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)(this.splitContainerDocument)).EndInit();
			this.splitContainerDocument.ResumeLayout(false);
			this.splitContainerImage.Panel1.ResumeLayout(false);
			this.splitContainerImage.Panel2.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)(this.splitContainerImage)).EndInit();
			this.splitContainerImage.ResumeLayout(false);
			this.conversationTree.ResumeLayout(false);
			this.conversationTree.PerformLayout();
			this.splitContainerBrowser.Panel1.ResumeLayout(false);
			this.splitContainerBrowser.Panel2.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)(this.splitContainerBrowser)).EndInit();
			this.splitContainerBrowser.ResumeLayout(false);
			this.contextMenuStripBrowser.ResumeLayout(false);
			this.panelMain.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)(this.faxWatcher)).EndInit();
			this.ResumeLayout(false);
		}
		#endregion

		public DocControl()
		{
			try
			{
				InitializeComponent();

				if (DesignMode)
				{
					return;
				}

				DocumentEnvironment.Init();

				splitContainerWhole.SplitterDistance = DocumentEnvironment.Layout.LoadIntOption("SpliterImagePlace", splitContainerWhole.SplitterDistance);
				splitContainerDocument.SplitterDistance = DocumentEnvironment.Layout.LoadIntOption("SpliterDataPlace", splitContainerDocument.SplitterDistance);
				splitContainerBrowser.SplitterDistance = DocumentEnvironment.Layout.LoadIntOption("SplitterExportPlace", splitContainerBrowser.SplitterDistance);
				variantList.Height = splitContainerWhole.SplitterDistance;

				ClearDoc();

				signDocumentPanel.NeedRefresh += signDocumentPanel_NeedRefresh;
				signDocumentPanel.MinSizeChanged += signDocumentPanel_MinSizeChanged;
				signDocumentPanel.AddingDocSign += signDocumentPanel_AddingDocSign;
				signDocumentPanel.RemovingDocSign += signDocumentPanel_RemovingDocSign;
				signDocumentPanel.AddedDocSign += signDocumentPanel_edDocSign;
				signDocumentPanel.RemovedDocSign += signDocumentPanel_edDocSign;

				watcher.NotifyFilter = NotifyFilters.LastAccess | NotifyFilters.LastWrite | NotifyFilters.FileName;

				reloadTm.AutoReset = false;
				reloadTm.Enabled = false;
				reloadTm.Elapsed += reloadTm_Elapsed;

				browser.WBWantsToClose += ReinitBrowser;

				//настройка параметров отображения VariantList
				VariantListSetup();

				//показываем или не показываем доп.иконки
				var showAdditionalIcons = DocumentEnvironment.Layout.LoadIntOption("ShowAdditionalIcons", 0);
				ShowDocImageAdditionalIcons(showAdditionalIcons == 1, true);

				//отображаем или не отображаем диалоги
				var use = DocumentEnvironment.Layout.LoadIntOption("UseConversations", 0);
				use = 0; //включениe бесед. пока не используем
				UseDocImageConversations(use == 1, true);
				docControlImageEditor.MessageReceivedEvent += GotImageChange;
			}
			catch (Exception ex)
			{
				ErrorShower.OnShowError(this, ex.Message, "");
			}
		}

		/// <summary>
		///   Clean up any resources being used.
		/// </summary>
		protected override void Dispose(bool disposing)
		{
			if (disposing)
			{
				if (timer != null)
				{
					timer.Dispose();
					timer = null;
				}

				if (webTimer != null)
				{
					webTimer.Elapsed -= webTimer_Elapsed;
					webTimer.Stop();
					webTimer.Dispose();
					webTimer = null;
				}

				if (components != null)
				{
					components.Dispose();
				}

				browser.WBWantsToClose -= ReinitBrowser;
			}

			if (docControlImageEditor is not null)
			{
				docControlImageEditor.MessageReceivedEvent -= GotImageChange;
				docControlImageEditor.Dispose();
			}

			base.Dispose(disposing);
		}

		#region Events
		public event SplitterEventHandler SplitterPlaceChanged;
		public event EventHandler SendByEmailEvent;
		public event EventHandler SaveToFileEvent;

		protected internal void OnSplitterChange(object sender, SplitterEventArgs e)
		{
			SplitterPlaceChanged?.Invoke(sender, e);
		}

		public event MouseEventHandler VarListMouseUp;

		protected internal void OnVarListMouseUp(object sender, MouseEventArgs e)
		{
			VarListMouseUp?.Invoke(sender, e);
		}

		public event EventHandler VarListIndexChange;

		protected internal void OnVarListIndexChange(object sender)
		{
			VarListIndexChange?.Invoke(sender, EventArgs.Empty);
		}

		public event EventHandler PageChanged;

		protected internal void OnPageChange(object sender, EventArgs e)
		{
			try
			{
				PageChanged?.Invoke(sender, e);
			}
			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex, "Error occured while calling PageChanged event handler");
			}

			string newText = string.Empty;
		}

		public event Components.DocumentSavedEventHandle DocChanged;

		protected internal void OnDocChanged(object sender, Components.DocumentSavedEventArgs e)
		{
			//если без таймера, то при переносе изображения между документами событие перебивается
			//сообщением из базы по старому документу и новый не выделяется
			void elapsed(object _, ElapsedEventArgs __)
			{
				docChangedTimer.Stop();
				docChangedTimer.Elapsed -= elapsed;
				DocChanged?.Invoke(sender, e);
			}

			if (!docChangedTimer.Enabled)//если не запущен
			{
				docChangedTimer.Elapsed += elapsed;
				docChangedTimer.Start();
			}
		}

		public event Components.DocumentSavedEventHandle FaxInSave;

		protected internal void OnFaxInSave(object sender, Components.DocumentSavedEventArgs e)
		{
			FaxInSave?.Invoke(sender, e);
		}

		public event EventHandler MarkEnd;
		public event EventHandler NeedSave;

		protected internal void OnNeedSave()
		{
			NeedSave?.Invoke(this, EventArgs.Empty);
		}

		public event RenamedEventHandler FileChanged;

		protected internal void OnFileChanged(RenamedEventArgs args)
		{
			FileChanged?.Invoke(this, args);
		}

		protected internal void OnFileChanged(FileSystemEventArgs args)
		{
			var rargs = new RenamedEventArgs(args.ChangeType, args.FullPath, args.Name, args.Name);
			FileChanged?.Invoke(this, rargs);
		}

		// Событие добавления связи
		public event Components.LinkDocEventHandler LinkDoc;

		internal void OnLinkDoc(int docID)
		{
			LinkDoc?.Invoke(this, new Components.LinkDocEventArgs(docID));
		}

		// Событие загрузки данных по документу
		public event EventHandler LoadComplete;

		internal void OnLoadComplete()
		{
			try
			{
				if (IsDBDocument)
					compliteLoading = true;

				LoadComplete?.Invoke(this, new EventArgs());

				if (File.Exists(FileName))
				{
					Console.WriteLine("{0}: OnLoadComplete.SelectTool", DateTime.Now.ToString("HH:mm:ss fff"));
					TestImage();
				}
			}
			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex);
			}
		}

		public event Components.FaxInContactCreatedEventHandle NeedRefreshGrid;

		protected internal void OnNeedRefreshGrid(object sender, Components.NogeIdEventArgs e)
		{
			NeedRefreshGrid?.Invoke(sender, e);
		}

		public event EventHandler ImageSigned;

		internal void OnImageSigned()
		{
			ImageSigned?.Invoke(this, EventArgs.Empty);
		}

		public void OnDocSaved(object sender, Components.DocumentSavedEventArgs e)
		{
			if (e.IsFax)
				OnFaxInSave(sender, e);
			else
				OnDocChanged(sender, e);
		}
		#endregion

		#region Splitter
		private void splitContainerImage_SplitterMoved(object sender, SplitterEventArgs e)
		{
			var initiatedByUserHand = (sender as SplitContainer).ContainsFocus;
			var savedWidth = DocumentEnvironment.Layout.LoadIntOption("ConversationTreeWidth", splitContainerImage.SplitterDistance);
			var currentWidth = splitContainerImage.SplitterDistance;

			//если руками поменяли размер панели с деревом, сохраняем размер
			if (initiatedByUserHand && savedWidth != currentWidth && !splitContainerImage.Panel1Collapsed && !splitContainerImage.Panel2Collapsed)
			{
				DocumentEnvironment.Layout.OptionForced<int>("ConversationTreeWidth").Value = currentWidth;
				DocumentEnvironment.Layout.Option("ConversationTreeWidth").Save();
			}
		}

		private void splitContainerBrowser_SplitterMoved(object sender, SplitterEventArgs e)
		{
			if (!splitContainerBrowser.Panel1Collapsed && !splitContainerBrowser.Panel2Collapsed)
			{
				DocumentEnvironment.Layout.OptionForced<int>("SplitterExportPlace").Value = splitContainerBrowser.SplitterDistance;
			}
		}

		private void SplitContainerDocument_SplitterMoved(object sender, SplitterEventArgs e)
		{
			if (!splitContainerDocument.Panel1Collapsed && !splitContainerDocument.Panel2Collapsed)
			{
				DocumentEnvironment.Layout.OptionForced<int>("SpliterDataPlace").Value = splitContainerDocument.SplitterDistance;
			}
		}

		private void splitContainerWhole_SplitterMoved(object sender, SplitterEventArgs e)
		{
			if (!splitContainerWhole.Panel1Collapsed && !splitContainerWhole.Panel2Collapsed)
			{
				DocumentEnvironment.Layout.OptionForced<int>("SpliterImagePlace").Value = splitContainerWhole.SplitterDistance;
			}

			signDocumentPanel.DoSizeChanged();
		}
		#endregion

		private void signDocumentPanel_edDocSign(object sender, Components.DocumentSavedEventArgs e)
		{
			OnImageSigned();
			OnDocChanged(sender, e);
		}

		private void signDocumentPanel_RemovingDocSign()
		{
			if (DmiImageID is int imgID && imgID > 0)
			{
				TestImage();
			}
		}

		/// <summary>
		/// запускает задачу WaitImageModelHasBeenUpdatedTask контрола, которая ожидает обновления ImageModel редактора
		/// задача выполняется или по обновлению ImageModel или по прошествии maxWaitTimeMs (что раньше)
		/// </summary>
		/// <param name="maxWaitTimeMs">время ожидания в случае не получения результата</param>
		public void StartWaitImageModelHasBeenUpdatedTask(int maxWaitTimeMs = 10000)
		{
			var res = false;

			docControlImageEditor.AfterChangeCurrentImageModel += 
				(o, e) => res = docControlImageEditor.ImageModelCurrent is ImageModel im && !im.HasBeenModified;

			var tsc = new TaskCompletionSource<bool>();
			var waitTask = tsc.Task;

			var timer = new System.Timers.Timer(100);
			var n = 0;

			timer.Elapsed += (o, e) =>
			{
				n++;

				if ((res || n > maxWaitTimeMs / 100) && tsc.TrySetResult(true))
				{
					timer.Stop();
					timer.Dispose();
					WaitImageModelHasBeenUpdatedTask = null;
				}
			};

			timer.Start();

			WaitImageModelHasBeenUpdatedTask = waitTask;
		}

		private bool signDocumentPanel_AddingDocSign(int docID, int imageID)
		{
			var res = false;

			this.SafeThreadInvoke(() =>
			{
				if (DocumentID is int curDocID && DmiImageID is int imgID)
				{
					var id = documentModelItemCurrent is null ? 0 : //не выделен компонент или это не документ из базы
						documentModelItemCurrent.IsImage ? documentModelItemCurrent.ID ://стоим на изображении документа
						documentModelItemCurrent.IsData ? documentModelItemCurrent.ID ://стоим на e-form
						documentModelCurrent.HasData ? 0 ://стоим на 1С, есть e-form
						documentModelCurrent.MainImage is null ? 0 ://стоим на 1С, нет e-form и главного изображения
						documentModelCurrent.MainImage.ID;//стоим на 1С, нет e-form, но есть главное изображение

					if (id == imageID && docControlImageEditor.ImageModelCurrent is ImageModel im && im.HasBeenModified)
					{
						var schd = new SaveChangesDialog(
							false,
							DocumentEnvironment.ActionBefore.None,
							DocumentID,
							null,
							false);

						schd.SaveTask = new Task<bool>(() => docControlImageEditor
							.SaveChangesOfImageModelIfItIsDBDocument(ImageModelCurrent, documentModelItemCurrent, false));
						
						schd.ForceSaving();
						var ok = schd.ShowDialog() == DialogResult.Yes;

						if (ok)
						{
							StartWaitImageModelHasBeenUpdatedTask(300000);
							res = true;
							return;
						}
						else
						{
							res = false;
							return;
						}
					}

					res = curDocID == docID && ((imageID == -3) ? 0 : imageID) == id;
				}

				if (!res)
				{
					Data.Env.WriteToLog(
						$"Не совпадают данные контрола подписей и отображения документа!\n " +
						$"Данные контрола подписей: код документа = {docID}, код изображения = {imageID}\n" +
						$"Данные контрола изображения: код документа = {DocumentID}, код изображения = {DmiImageID}\n");
				}

			});

			return res;
		}

		private void splitContainerDocumentSign_SizeChanged(object sender, EventArgs e)
		{
			SetSignSplitterDistance(false);
		}

		private void signDocumentPanel_MinSizeChanged(int obj)
		{
			SetSignSplitterDistance(true);
		}

		private void splitContainerDocumentSign_MouseDoubleClick(object sender, MouseEventArgs e)
		{
			SetSignSplitterDistance(true);
		}

		private bool showAllWidthSign = true;

		private void SetSignSplitterDistance(bool force)
		{
			if (splitContainerDocumentSign.ClientSize.Width >
				splitContainerDocumentSign.Panel1MinSize + signDocumentPanel.MinWidth)
			//Панель с подписями может поместится вся            
			{
				if (force || !showAllWidthSign)
				{
					splitContainerDocumentSign.Panel2MinSize = signDocumentPanel.MinWidth;
					splitContainerDocumentSign.SplitterDistance =
						splitContainerDocumentSign.ClientSize.Width - signDocumentPanel.MinWidth;

					if (splitContainerDocumentSign.FixedPanel != FixedPanel.Panel2)
						splitContainerDocumentSign.FixedPanel = FixedPanel.Panel2;

					showAllWidthSign = true;
				}
			}
			else //Панель с подписями надо показывать частично
			{
				if (force || showAllWidthSign)
				{
					splitContainerDocumentSign.Panel2MinSize = 0;

					splitContainerDocumentSign.SplitterDistance = splitContainerDocumentSign.Panel1MinSize;

					if (splitContainerDocumentSign.FixedPanel == FixedPanel.Panel2)
						splitContainerDocumentSign.FixedPanel = FixedPanel.None;

					showAllWidthSign = false;
				}
			}
		}

		private void signDocumentPanel_NeedRefresh()
		{
			if (hasData)
				BrowserRefresh(false);
		}

		private void ImageIndexChanged(VariantListItem item, int index)
		{
			if (item == null || !IsDBDocument)
				return;

			bool isSent = DocumentEnvironment.BuhParamDocData.IsSentDocToIc((int)DocumentID, item.ID, item.Type == VariantType.ICConnect ? 0 : 1);

			switch (item.Type)
			{
				case VariantType.ICConnect:
					item.ImageIndex = isSent ? 15 : (int)VariantType.ICConnect;
					break;
				case VariantType.ICMRConnect:
					item.ImageIndex = isSent ? 16 : (int)VariantType.ICMRConnect;
					break;
			}
		}

		public void ChangeImageIC()
		{
			if (
				variantList.SelectedItems is null ||
				variantList.SelectedItems.Count <= 0 ||
				!(variantList.SelectedItems[0] is VariantListItem item) ||
				item.Type != VariantType.ICConnect
			)
				return;

			ImageIndexChangedDelegate wd = ImageIndexChanged;
			BeginInvoke(wd, new object[] { item, 15 });
		}

		#region FileWatcher
		[Browsable(false)]
		public bool WatchOnFile
		{
			get { return isWatchOnFile; }
			set
			{
				if (watcher is null)
					isWatchOnFile = false;
				else
				{
					watcher.Changed -= OnFileChanged;
					watcher.Deleted -= OnFileDeleted;
					watcher.Renamed -= OnFileRenamed;

					if (!File.Exists(FileName) || !value || DocumentEnvironment.GetTmpFileByValue(FileName) != null)
					{
						isWatchOnFile = false;
						watcher.EnableRaisingEvents = false;
					}
					else
					{
						isWatchOnFile = value;
						watcher.Changed += OnFileChanged;
						watcher.Deleted += OnFileDeleted;
						watcher.Renamed += OnFileRenamed;

						watcher.Path = Path.GetDirectoryName(FileName);
						watcher.Filter = Path.GetFileName(FileName);
						watcher.EnableRaisingEvents = value;
					}
				}
			}
		}

		private void OnFileChanged(object source, FileSystemEventArgs e)
		{
			if (File.Exists(FileName))
				fileWatcherMethod();
			else
				OnFileDeleted(source, e);
		}

		private void OnFileDeleted(object source, FileSystemEventArgs e)
		{
			ErrorShower.OnShowError(this, string.Format(DocumentEnvironment.StringResources.GetString("DocControl_FileDeleted"), FileName), DocumentEnvironment.StringResources.GetString("Warning"));
			NeedToRefresh?.Invoke(null, null);
		}

		private void OnFileRenamed(object sender, RenamedEventArgs e)
		{
			NeedToRefresh?.Invoke(e.FullPath, null);
		}

		private void fileWatcherMethod()
		{
			try
			{
				reloadTm.Interval = FileChanged_PAUSE;
				reloadTm.Stop();
				reloadTm.Start();
			}
			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex);
			}
		}

		private void reloadTm_Elapsed(object sender, ElapsedEventArgs e)
		{
			reloadTm.Stop();

			if (Disposing || IsDisposed || !InvokeRequired)
				return;

			try
			{
				Invoke((MethodInvoker)(() =>
					{
						int p = Page;
						bool w = WatchOnFile;

						if (File.Exists(FileName))
						{
							if (!IsDBDocument)
							{
								docControlImageEditor.ReloadImageModelAsync();
							}
						}
						WatchOnFile = w;
					}));
			}
			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex);
			}
		}
		#endregion

		#region PrintBrowser
		public void RefreshEForm(bool force = false)
		{
			if (force)
			{
				if (webTimer != null)
				{
					webTimer.Elapsed -= webTimer_Elapsed;
					webTimer.Stop();
				}
				BrowserRefresh(true);
			}
			else
			{
				if (webTimer == null)
				{
					webTimer = new System.Timers.Timer();
				}
				else
				{
					webTimer.Elapsed -= webTimer_Elapsed;
					webTimer.Stop();
				}
				webTimer.Elapsed += webTimer_Elapsed;
				webTimer.AutoReset = false;
				webTimer.Interval = webTimerInterval;
				webTimer.Start();
			}
		}

		/// <summary>
		/// пересоздаёт штампы текущего изображения
		/// </summary>
		public void RefreshSigns()
		{
			if (InvokeRequired)
			{
				Invoke(RefreshSigns);
				return;
			}

			if (DocumentModelItemCurrent is DocumentModelItem dmi)
			{
				int? id =
						dmi.IsImage ?
					dmi.ID :
						dmi.ParentDocument is DocumentModel dm &&
						!dm.HasData &&
						dm.MainImage is DocumentModelItem mi && mi.ID > 0 ?
					mi.ID :
					null;

				signDocumentPanel.LoadDocInfo(DocumentID, id);
			}

			DocControlImageEditor.ReloadStampsOnCurrentImageModelAfterReloadingImageModelIfItHasBeenChanged();
			this.ImageSigned?.Invoke(this, EventArgs.Empty);
		}

		private void BrowserRefresh(bool force = false)
		{
			if (InvokeRequired)
				BeginInvoke(new BrowserRefreshDelegate(BrowserRefresh), force);
			else if (browser != null)
			{
				Log.Logger.EnterMethod(this, "BrowserRefresh()");
				Uri intUri = browser.InternalUri;
				if (browser.Url != null && browser.Url.AbsoluteUri != "" && browser.Url.AbsoluteUri != "about:blank")
					browser.Stop();
				try
				{
					if (force || !browser.IsBusy)
					{
						if (intUri != null)
							browser.NavigateTo(intUri);
						else if (browser.Url != null && browser.Url.AbsoluteUri != "" && browser.Url.AbsoluteUri != "about:blank")
							browser.Navigate(browser.Url);
					}
					else
						RefreshEForm();
				}
				catch
				{
					RefreshEForm();
				}
				finally
				{
					Log.Logger.LeaveMethod(this, "BrowserRefresh() url = " + ((intUri != null) ? intUri.AbsoluteUri : (browser.Url != null) ? browser.Url.AbsoluteUri : "null"));
				}
			}
		}

		private void browser_DocumentCompleted(object sender, WebBrowserDocumentCompletedEventArgs e)
		{
			Log.Logger.EnterMethod(this, "browser_DocumentCompleted()");
			if (browser.Url == null || string.IsNullOrEmpty(browser.Url.AbsoluteUri) || browser.Url.AbsoluteUri.Equals("about:blank"))
				return;
			try
			{
				if (!compliteLoading)
					OnLoadComplete();
				if (!newEForm)
					return;
				try
				{
					string idName = browser.Url.PathAndQuery;
					int trim = 0;
					if ((trim = idName.ToLower().IndexOf("&id=")) >= 0 || (trim = idName.ToLower().IndexOf("?id=")) >= 0)
					{
						idName = idName.Substring(trim + 4, idName.Length - trim - 4);
						if ((trim = idName.ToLower().IndexOf("&")) >= 0)
							idName = idName.Substring(0, trim);

						int id = Int32.Parse(idName);
						if (DocumentEnvironment.DocDataData.IsDataPresent(id))
						{
							newEForm = false;
							DocumentEnvironment.WorkDocData.AddDocToEmployee(id, DocumentEnvironment.CurEmp.ID);
							var sendRight = DocumentEnvironment.DocData.GetSendRightForDBDocument(id);
							OnDocChanged(this, new Components.DocumentSavedEventArgs(id, sendRight, 0, true, false, false));
						}
					}
				}
				catch (Exception ex)
				{
					Data.Env.WriteToLog(ex);
				}
			}
			finally
			{
				CursorWake();
				Log.Logger.LeaveMethod(this, "browser_DocumentCompleted()");
			}
		}

		private void RestoreBrowser()
		{
			var resources = new ComponentResourceManager(typeof(DocControl));
			printBrowser = new ExtendedBrowserControl();
			SuspendLayout();
			// 
			// printBrowser
			// 
			printBrowser.AccessibleDescription = null;
			printBrowser.AccessibleName = null;
			resources.ApplyResources(printBrowser, "printBrowser");
			printBrowser.EnableInternalReloader = false;
			printBrowser.Name = "printBrowser";
			printBrowser.SelfNavigate = false;
			Controls.Add(printBrowser);
			ResumeLayout(false);
		}
		#endregion

		#region Cursor
		private void CursorSleep()
		{
			if (Cursor != Cursors.WaitCursor)
			{
				Cursor = Cursors.WaitCursor;
			}
		}

		private void CursorWake()
		{
			if (Cursor != Cursors.Default)
			{
				Cursor = Cursors.Default;
			}
		}
		#endregion

		#region File
		private void ClearDoc()
		{
			if (Disposing || IsDisposed)
				return;
			if (reloadTm != null)
				reloadTm.Stop();

			if (InvokeRequired)
			{
				BeginInvoke((MethodInvoker)(ClearDoc));
				return;
			}

			splitContainerBrowser.Panel2Collapsed = true;
			splitContainerDocument.Panel2Collapsed = true;
			splitContainerWhole.Panel1Collapsed = true;
			docControlImageEditor.LoadEmptyAsync();

			using (Log.Logger.DurationMetter("ClearDoc() ForceNavigate"))
			{
				if (!browser.Disposing && browser.Url != null && browser.Url.AbsoluteUri != "about:blank")
				{
					browser.Stop();
					browser.ForceNavigate("about:blank");
				}
			}

			compliteLoading = false;
			try
			{
				WatchOnFile = false;
				documentModelCurrent = null;
				documentModelItemCurrent = null;

				if (docComponent != null)
				{
					docComponent.Dispose();
					docComponent = null;
				}

				docComponent = new Components.DocControlComponent();
			}
			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex);
			}

			addEForm = false;
			canPrintEForm = false;
			hasData = false;
			HasDocLinks = false;
			hasImage = false;
			panelMain.Visible = false;
			ImageDate = DateTime.MinValue;
		}
		#endregion

		#region Fax/FaxNew
		#endregion

		#region Image
		/// <summary>
		/// вызов диалога отправки по Email
		/// </summary>
		public SendDocumentsFromArchiveDialog SendByEmail()
		{
			if (!CanSendOut)
				return null;
			if (!SendRight.HasFlag(SendRight.CanEmail))
				return null;

			var dcs = new DocumentsCollection(DocumentSource.DataBase);
			dcs.AddDBDocument(documentModelCurrent);
			var dialog = new SendDocumentsFromArchiveDialog(SendType.Email, dcs);

			return dialog;
		}

		/// <summary>
		/// вызов диалога выгрузки на диск
		/// </summary>
		public SendDocumentsFromArchiveDialog SaveToFile()
		{
			if (!CanSendOut)
				return null;
			if (!SendRight.HasFlag(SendRight.CanDownload))
				return null;

			var dcs = new DocumentsCollection(DocumentSource.DataBase);
			dcs.AddDBDocument(documentModelCurrent);
			var dialog = new SendDocumentsFromArchiveDialog(SendType.Disk, dcs);

			return dialog;
		}

		/// <summary>
		/// Проверка возможности выполнить виртуальный поворот 
		/// </summary>
		/// <returns></returns>
		public bool CanSaveVirtualRotation()
		{
			var snd = DmiImageID > 0 && DocumentEnvironment.DocSignatureData.IsImageSigned((int)DmiImageID);
			// Если подписано или имеет электронную форму и подпись документа с датой >= даты изображения
			return IsSigned || snd;
		}

		private void image_ImageLoad(object sender, EventArgs e)
		{
			try
			{
				if (!compliteLoading)
					OnLoadComplete();
			}
			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex);
			}
		}
		#endregion

		#region CommonMethods
		/// <summary>
		/// загрузка документа в архиве
		/// </summary>
		/// <param name="documentID">Код документа</param>
		/// <param name="imageID">Опциональный код изображения. Для выбора по умолчанию значание &lt; 0</param>
		/// <param name="pageID">Код страницы. Опциональный параметр</param>
		public void LoadDocument(int documentID, SendRight sendRight, int imageID, int pageID)
		{
			Console.WriteLine("{0}: LoadDocument start", DateTime.Now.ToString("HH:mm:ss fff"));

			if (timer != null)
			{
				timer.Change(System.Threading.Timeout.Infinite, System.Threading.Timeout.Infinite);
				timer.Dispose();
				timer = null;
			}

			hasImage = false;
			transactionControl.SetDocumentIdAndLoadTransactionsTaskRun(documentID);

			if (DocumentID != documentID && documentID >= 0)
			{
				subscribe = Guid.Empty;
				addEForm = false;
				RefreshDoc();
			}

			if (documentID < 0)
			{
				ClearSignDocumentPanel();
			}

			Console.WriteLine("{0}: LoadDocument end", DateTime.Now.ToString("HH:mm:ss fff"));
		}

		public void Save() 
		{
			{
				docComponent.Contr = this;
				docComponent.Save();
			}
		}

		public void SaveNew(AddDBDocDialog.TypeSave typeSave, bool isScanner = false)
		{
			if (ImageModelCurrent is null)
			{
				return;
			}

			this.SafeThreadInvoke(() =>
			{
				if (
					documentModelCurrent is not null &&
					(
						documentModelCurrent.IsDBDocument || 
						(
							documentModelCurrent.IsFile && 
							typeSave != AddDBDocDialog.TypeSave.SaveAll && 
							!(ImageModelCurrent.PagesChosenCount == 1))) && 
					typeSave != AddDBDocDialog.TypeSave.SaveSelected && 
					!ImageModelCurrent.IsSelectedMultiple)
				{
					SavePartDialog spd = null;

					this.ProvideActionWithWaitCursor(() =>
					{
						spd = new SavePartDialog(ImageModelCurrent);
						spd.StartPosition = FormStartPosition.CenterParent;
					});

					if (spd?.ShowDialog() == DialogResult.Cancel)
					{
						return;
					}
				}

				var originalFileName = ImageModelCurrent.FileNameFull;

				var dialog = new AddDBDocDialog(
					DocControlImageEditor.DocImageServer,
					typeSave,
					docComponent.RetrieveScanDate(),
					false,
					docComponent.ID,
					true,
					documentModelCurrent,
					ImageModelCurrent,
					docComponent.IsFax(),
					docComponent.IsScaner(),
					Components.SaveFaxInfo.Empty,
					0);

				dialog.DialogEvent += SaveImageDialog_DialogEvent;

				if (typeSave == AddDBDocDialog.TypeSave.SavePart)
				{
					var documentIDAfterSave = DocumentID;
					var documentName = documentModelCurrent is null ? "" : documentModelCurrent.DocumentName;
					var imageIDAfterSave = DmiImageID;
					var isMain =
						documentModelCurrent is not null &&
						documentModelCurrent.IsDBDocument &&
						documentModelItemCurrent is not null &&
						documentModelItemCurrent.IsMainImage;
					var extension = DocumentEnvironment.DocImageData.GetStandardExtensionName(ImageModelCurrent.ImageFileFormatChosen);

					dialog.DialogEvent += (o, e) =>
					{
						if (
							dialog.DialogResult == DialogResult.OK ||
							dialog.DialogResult == DialogResult.Yes ||
							dialog.DialogResult == DialogResult.Retry ||
							false)
						{
							var imageModelAfterSave = dialog.ImageModelAfterSave;

							var schd = new SaveChangesDialog(
								false,
								DocumentEnvironment.ActionBefore.DelPartAfterSave,
								documentIDAfterSave,
								DocumentEnvironment.Settings.Folders.Add("SaveChanges"),
								true);

							var saveTask = new Task<bool>(() =>
							{
								try
								{
									if (
										imageModelAfterSave is ImageModel im &&
										(im.ImageFileFormatOrigin == ImageFileFormat.Pdf || im.ImageFileFormatOrigin == ImageFileFormat.Tiff) &&
										im.PagesChosenCount > 0 &&
										true)
									{
										//сохранить imageModelAfterSave в архив или на диск
										if (imageIDAfterSave > 0)
										{
											string fileNameOnServerShort = DocumentEnvironment.GenerateTempFileNameOnGUID(extension);
											string fileNameOnServerFull = docComponent.ServerInfo.Path + "\\Temp\\" + fileNameOnServerShort;

											while (File.Exists(fileNameOnServerFull))
											{
												fileNameOnServerShort = DocumentEnvironment.GenerateTempFileNameOnGUID(extension);
												fileNameOnServerFull = docComponent.ServerInfo.Path + "\\Temp\\" + fileNameOnServerShort;
											}

											im.SaveFile(fileNameOnServerFull, false, null, TiffAnnotationView.NotFiltering);

											var fi = new FileInfo(fileNameOnServerFull);

											var retValue = DocumentEnvironment.DocImageData.DocImageInsert(
												docComponent.ServerInfo.ID, fileNameOnServerShort, ref imageIDAfterSave, ref documentIDAfterSave,
												0, "", DateTime.Now, "", "",
												false, fi.CreationTime, 0, isMain, 0, extension, im.PagesChosenCount);

											im.Dispose(true);

											return retValue;
										}
										else
										{
											return im.SaveFile(originalFileName, false, null, TiffAnnotationView.NotFiltering);
										}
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

							var notSaveTask = new Task<bool>(() =>
							{
								imageModelAfterSave.Dispose(true);
								return true;
							});

							var notSaveAndShowCopyTask = new Task<bool>(() =>
							{
								try
								{
									//открыть imageModelAfterSave в новом окне
									var bytes = imageModelAfterSave.GetSavedBytes(false, null, new TiffAnnotationView());
									documentName += $" ({StringResources.SaveChangesDialog_Changed.Trim()})";

									var docInitParams = new DocumentInitParameters(DocumentSource.FileBytes, documentName)
									{
										FileBytes = bytes,
									};

									var dm = new DocumentModel(docInitParams);
									var dse = new DocumentSavedEventArgs(dm, false, false, false);
									DocumentEnvironment.OnNewWindow(this, dse);
									imageModelAfterSave.Dispose(true);

									return true;
								}
								catch (Exception ex)
								{
									Logger.WriteEx(ex);
									return false;
								}
							});

							schd.SaveTask = saveTask;
							schd.NotSaveTask = notSaveTask;
							schd.NotSaveAndShowCopyTask = notSaveAndShowCopyTask;

							var ok = schd.ShowDialog() == DialogResult.Yes;
						}
					};
				}
				else if (typeSave == AddDBDocDialog.TypeSave.SaveAll && isScanner)
				{
					dialog.DialogEvent += (o, e) =>
					{
						if (
							dialog.DialogResult == DialogResult.OK ||
							dialog.DialogResult == DialogResult.Yes ||
							dialog.DialogResult == DialogResult.Retry ||
							false)
						{
							var schd = new SaveChangesDialog(
								false,
								DocumentEnvironment.ActionBefore.LeaveFile,
								0,
								null,
								false);

							schd.SaveTask = new Task<bool>(() => 
							{
								try
								{
									//Thread.Sleep(5000);
									SetDocumentModelAsCurrent(null);
									Slave.DeleteFile(originalFileName);
									return true;
								}
								catch(Exception ex) 
								{
									Logger.WriteEx(ex);
									return false;
								}
							});

							schd.ForceSaving();
							schd.ShowDialog();
						}
					};
				}

				dialog.StartPosition = FormStartPosition.CenterScreen;
				dialog.ShowDialog();
			});
		}

		/// <summary>
		///   Получить изображение выделенной области
		/// </summary>
		/// <returns> </returns>
		public Image GetSelectedRectImage() => docControlImageEditor.CreateImageFromSelection();

		private void SendMessageAfterSave_DialogEvent(object source, DialogEventArgs e)
		{
			Focus();

			if (!(e.Dialog is Dialogs.SendMessageDialog dialog) || dialog.DialogResult == DialogResult.OK)
				return;

			if (dialog.Forced)
				foreach (int docID in dialog.DocIDs)
					DocumentEnvironment.WorkDocData.AddDocToEmployee(docID, DocumentEnvironment.CurEmp.ID);
		}

		public bool SetDisplayScaleAlgorithm(InterpolationMode mode)
		{
			if (DocControlImageEditor is not null)
			{
				DocControlImageEditor.InterpolationMode = mode;
				DocControlImageEditor.RedrawPage();
				return true;
			}

			return false;
		}

		public InterpolationMode GetDisplayScaleAlgorithm() => DocControlImageEditor.InterpolationMode;

		public bool RectDrawn()
		{
			var res = 
				docControlImageEditor is not null && 
				docControlImageEditor.PageModelCurrent is PageModel pm && 
				!pm.RectangleSelectionInner.IsEmpty;

			return res;
		}

		public bool CreateEForm(bool createNew, int ID)
		{
			return CreateEForm(createNew, ID, 0, 0, SelectTypeDialog.Direction.No);
		}

		public bool CreateEForm(bool createNew, int ID, int pDID)
		{
			ClearDoc();
			panelMain.Visible = true;
			newEForm = true;
			CursorSleep();

			splitContainerDocument.Panel2Collapsed = false;

			string url = DocumentEnvironment.DocTypeData.GetField(DocumentEnvironment.DocTypeData.URLField, ID).ToString();
			if (string.IsNullOrEmpty(url))
				throw new Exception("Нет формы ответа");

			url += (url.IndexOf("?") > 0) ? "&" : "?";
			url += "docview=" + (IsMain ? "1" : "2") + "&docid=" + pDID.ToString();
			if (browser.Url == null || browser.Url.AbsoluteUri != url)
			{
				browser.SelfNavigate = true;
				browser.Url = new Uri(url);
			}
			CursorWake();
			return true;
		}

		public bool CreateEForm(
			bool createNew, int ID, int pDID, int fieldID,	SelectTypeDialog.Direction outGoing)
		{
			if (createNew)
			{
				ClearDoc();
				panelMain.Visible = true;
				newEForm = true;
				CursorSleep();

				splitContainerDocument.Panel2Collapsed = false;

				string url = DocumentEnvironment.DocTypeData.GetField(DocumentEnvironment.DocTypeData.URLField, ID).ToString();
				if (string.IsNullOrEmpty(url))
					url = DocumentEnvironment.EFormString + ID + "&";
				else
					url += (url.IndexOf("?") > 0) ? "&" : "?";

				url += "docview=" + (IsMain ? "1" : "2") +
					   ((DocumentEnvironment.PersonID > 0) ? ("&currentperson=" + DocumentEnvironment.PersonID.ToString()) : "") +
					   ((pDID > 0)
							? "&DocID=" + pDID.ToString() + ((fieldID > 0) ? "fieldid=" + fieldID.ToString() : "")
							: "") +
					   (outGoing.Equals(SelectTypeDialog.Direction.Out)
							? "&docDir=out"
							: (outGoing.Equals(SelectTypeDialog.Direction.In) ? "&docDir=in" : ""));

				if (browser.Url == null || browser.Url.AbsoluteUri != url)
				{
					browser.SelfNavigate = true;
					browser.Url = new Uri(url);
				}
				CursorWake();
				return true;
			}

			if (hasData)
			{
				if (!showWebPanel)
				{
					for (int i = 0; i < variantList.Items.Count; i++)
					{
						var item = variantList.Items[i] as VariantListItem;
						if (item != null && item.Type == VariantType.Data)
						{
							item.Selected = true;
							break;
						}
					}
				}
				else
				{
					ShowHTMLDoc();
				}
			}
			else
			{
				string url = "";
				int docTypeID = DocumentEnvironment.DocData.GetDocIntField(DocumentEnvironment.DocData.DocTypeIDField, (int)DocumentID, -1);
				if (docTypeID > -1)
					url = DocumentEnvironment.DocTypeData.GetField(DocumentEnvironment.DocTypeData.URLField, docTypeID).ToString();
				if (string.IsNullOrEmpty(url))
					url = DocumentEnvironment.SettingsURLString;

				url = url.IndexOf("id=") > 0
						  ? url.Replace("id=", $"id={DocumentID}")
						  : (url + ((url.IndexOf("?") > 0) ? "&" : "?") + $"id={DocumentID}");
				DocumentEnvironment.IEOpenOnURL(url);
			}
			return false;
		}

		public string SaveToTmpCopy(string srcFile, string tmpFileName)
		{
			string newFileName = tmpFileName;
			if (File.Exists(srcFile))
			{
				if (string.IsNullOrEmpty(newFileName))
					newFileName = DocumentEnvironment.GenerateFullTempFileName(Path.GetExtension(srcFile).TrimStart('.'));

				try
				{
					File.Copy(srcFile, newFileName, true);
					File.SetAttributes(newFileName, FileAttributes.Normal);
				}
				catch
				{
					return "";
				}
			}

			return newFileName;
		}
		#endregion

		#region Save Style
		public Components.DocControlComponent SetNullComponent()
		{
			if (docComponent.FileName != null)
				docComponent = new Components.DocControlComponent(Container, this);
			return docComponent;
		}

		public Components.DocControlComponent CreateDocumentComponent(int docID, int imgID, ServerInfo server)
		{
			if (!docComponent.IsDocument())
				docComponent = new Components.DocumentComponent(components, this);

			docComponent.ID = docID;
			docComponent.ImageID = imgID;
			docComponent.ServerInfo = server;
			return docComponent;
		}

		public Components.DocControlComponent CreateFaxInComponent(int faxID)
		{
			if (!docComponent.IsFaxIn())
			{
				docComponent = new Components.SaveFaxInComponent(components, this);
				if (DocumentEnvironment.IsConnectedDocs)
					docComponent.ServerInfo = DocumentEnvironment.GetRandomLocalServer();
			}

			docComponent.ID = faxID;

			if (!docControlImageEditor.ImageDisplayed && faxWatcher.Path.Length > 0 && faxWatcher.Filter.Length > 0)
				if (File.Exists(faxWatcher.Path + "\\" + faxWatcher.Filter))
					docControlImageEditor.LoadFileAsync(faxWatcher.Path + "\\" + faxWatcher.Filter);
				else
				{
					faxWatcher.Created += faxWatcher_Created;
					faxWatcher.Renamed += faxWatcher_Renamed;
				}

			return docComponent;
		}

		public Components.DocControlComponent CreateFaxOutComponent(int faxID)
		{
			if (!docComponent.IsFaxOut())
			{
				docComponent = new Components.SaveFaxOutComponent(components, this);
				if (DocumentEnvironment.IsConnectedDocs)
					docComponent.ServerInfo = DocumentEnvironment.GetRandomLocalServer();
			}
			docComponent.ID = faxID;
			return docComponent;
		}

		public Components.DocControlComponent CreateScanerComponent(bool isPdf = false)
		{
			if (!docComponent.IsScaner())
			{
				docComponent = new Components.SaveScanerComponent(components, this);
				if (DocumentEnvironment.IsConnectedDocs)
					docComponent.ServerInfo = DocumentEnvironment.GetRandomLocalServer();
			}
			docComponent.IsPdf = isPdf;
			return docComponent;
		}

		public Components.DocControlComponent CreateFromScanerComponent()
		{
			if (!docComponent.IsScaner())
			{
				docComponent = new Components.SaveFromScanerComponent(components, this) { Contr = this };
				if (DocumentEnvironment.IsConnectedDocs)
					docComponent.ServerInfo = DocumentEnvironment.GetRandomLocalServer();
			}
			return docComponent;
		}

		public Components.DocControlComponent CreateFileComponent(bool isPdf, bool isOutlook)
		{
			if (!(docComponent is Components.SaveToArchiveComponent))
				docComponent = new Components.SaveToArchiveComponent(components, this);
			if (DocumentEnvironment.IsConnectedDocs)
				docComponent.ServerInfo = DocumentEnvironment.GetRandomLocalServer();
			docComponent.IsPdf = isPdf;
			docComponent.IsOutlook = isOutlook;
			return docComponent;
		}

		public static void docComponent_FaxInContactCreated(object sender, Components.NogeIdEventArgs e)
		{
			if (sender is DocControl docControl)
				docControl.OnNeedRefreshGrid(sender, e);
		}
		#endregion

		#region Scan
		/// <summary>
		///   Добавление нового изображения текщему документу со сканер
		/// </summary>
		/// <returns> </returns>
		public void ScanNewCurrentDoc()
		{
			var extension = DocumentEnvironment.DocImageData.GetStandardExtensionName(ImageFileFormat.Tiff);
			string scanFileName = Path.GetTempPath() + DocumentEnvironment.GenerateTempFileNameOnGUID(extension);
		}
		#endregion

		#region Send
		private void SendFromChild(int docID)
		{
			if (childDocIDs.Count > 0)
			{
				Console.WriteLine("{0}: Start link form", DateTime.Now.ToString("HH:mm:ss fff"));
				if (!DocumentEnvironment.DocLinksData.CheckDocLinkExists(docID, childDocIDs[0]))
					DocumentEnvironment.DocLinksData.AddDocLink(docID, childDocIDs[0]);
				Console.WriteLine("{0}: Parent: {1}, Child: {2}", DateTime.Now.ToString("HH:mm:ss fff"), docID, childDocIDs[0]);
				childDocIDs.RemoveAt(0);
				SendFromChild(docID);
			}
			else
			{
				if (sendMail)
				{
					sendMail = false;
					Console.WriteLine("{0}: Send Message", DateTime.Now.ToString("HH:mm:ss fff"));
					var senddialog = new Dialogs.SendMessageDialog(docID, sendString, force);
					senddialog.DialogEvent += SendMessageAfterSave_DialogEvent;
					senddialog.Show();
				}
			}
		}

		private void Send(int docID)
		{
			if (parentDocIDs.Count > 0)
			{
				Console.WriteLine("{0}: Start link form", DateTime.Now.ToString("HH:mm:ss fff"));
				if (!DocumentEnvironment.DocLinksData.CheckDocLinkExists(parentDocIDs[0], docID))
					DocumentEnvironment.DocLinksData.AddDocLink(parentDocIDs[0], docID);
				Console.WriteLine("{0}: Parent: {1}, Child: {2}", DateTime.Now.ToString("HH:mm:ss fff"), parentDocIDs[0], docID);
				parentDocIDs.RemoveAt(0);
				Send(docID);
			}
			else
			{
				SendFromChild(docID);
			}
		}
		#endregion

		#region Print
		public void SelectScanner()
		{
			//imageShowControl.SelectScanner();
		}

		public void PrintDocumentImage()
		{
			var printDialog = new DocPrintDialog(
			   PrintContentMode.Image, 
			   documentModelCurrent, 
			   documentModelItemCurrent, 
			   docControlImageEditor.ImageModelCurrent, 
			   docControlImageEditor.TiffAnnotationViewCurrent);

			if (printDialog.AlwaysShow)
			{
				printDialog.DialogEvent += (o, e) =>
				{
					if (e.Dialog.DialogResult == DialogResult.OK)
					{
						printDialog.Print();
					}
				};

				printDialog.Show();
			}
			else
			{
				printDialog.Print();
			}
		}

		public void PrintEForm()
		{
			try
			{
				var dialog = new DocPrintDialog(PrintContentMode.EForm, documentModelCurrent, documentModelItemCurrent, null);
				dialog.DialogEvent += printDialog_Browser_DialogEvent;
				dialog.Show();
			}
			catch (Exception ex)
			{
				MessageBox.Show(ex.Message, DocumentEnvironment.StringResources.GetString("Error"));
			}
		}

		public bool PrintDocument()
		{
			try
			{
				string reasonString = null;

				if (!DocumentEnvironment.PrintReasonDialog(out reasonString))
				{
					return false;
				}

				var dialog = new DocPrintDialog(PrintContentMode.Document, documentModelCurrent, documentModelItemCurrent, docControlImageEditor.ImageModelCurrent);

				dialog.ReasonString = reasonString;
				dialog.DialogEvent += printDialog_Multi_DialogEvent;
				dialog.Show();

				return true;
			}
			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex);
				ErrorShower.OnShowError(this, ex.Message, DocumentEnvironment.StringResources.GetString("Error"));
				return false;
			}
		}

		public bool PrintDocument(DocumentModel dm, bool printImage, bool mainOnly, bool eForm,
			ref Hashtable eFormSelection, short countCopies)
		{
			if (printImage)
			{
				if (mainOnly)
				{
					var main = dm.MainImage;

					if (main is not null)
					{
						PrintImageAll(main, countCopies);
					}
				}
				else
				{
					foreach (var dmi in dm.ItemsForView.Where(x => x.IsImage))
					{
						PrintImageAll(dmi, countCopies);
					}
				}
			}

			var docID = dm.DocumentID;

			// есть ли данные у документа
			if (eForm && DocumentEnvironment.DocDataData.IsDataPresent(docID))
			{
				int docTypeID = DocumentEnvironment.DocData.GetDocIntField(DocumentEnvironment.DocData.DocTypeIDField, docID, -1);
				
				if (docTypeID > -1)
				{
					if (eFormSelection == null)
					{
						eFormSelection = new Hashtable();
					}

					if (eFormSelection.ContainsKey(docTypeID))
					{
						var list = eFormSelection[docTypeID] as List<PrinterObjectClass>;
						if (list != null)
							using (DataTable dt = DocumentEnvironment.PrintData.GetEFormPrintTypeData(docTypeID, docID))
							{
								bool show = false;
								if (dt.Rows.Count > 0)
								{
									foreach (PrinterObjectClass t in list)
									{
										show = true;
										for (int i = 0; i < dt.Rows.Count; i++)
										{
											if (dt.Rows[i][DocumentEnvironment.PrintData.IDField].Equals(t.TypeID))
											{
												show = false;
												break;
											}
										}
										if (show)
											break;
									}
									if (show)
									{
										var dialog = new Dialogs.PrintEFormSelectDialog(docTypeID, docID);
										
										if (dialog.ShowDialog() == DialogResult.OK)
										{
											list = dialog.PrinterObjectList;
											eFormSelection.Add(docTypeID, list);
										}
									}
								}
								dt.Dispose();
							}
						Action<List<PrinterObjectClass>, int, short> switchPrintEform = StartSwitchPrintEform;

						if (list != null)
						{
							switchPrintEform.BeginInvoke(list, docID, countCopies, FinishSwitchPrintEform, switchPrintEform);
						}
					}
					else
					{
						using (DataTable dt = DocumentEnvironment.PrintData.GetEFormPrintTypeData(docTypeID, docID))
						{
							SettingsPrintForm[] settings = DocumentEnvironment.SettingsPrintForm.GetSettings(docTypeID);
							
							if (settings != null)
							{
								var list = new List<PrinterObjectClass>();

								foreach (DataRow dr in dt.Rows)
								{
									list.AddRange(
										settings
										.Where(x => dr[DocumentEnvironment.PrintData.IDField].Equals(x.PrintID))
										.Select(y => new PrinterObjectClass(
											(int)dr[DocumentEnvironment.PrintData.IDField],
											dr[DocumentEnvironment.PrintData.NameField].ToString(),
											dr[DocumentEnvironment.PrintData.URL].ToString(),
											Convert.ToInt32(dr[DocumentEnvironment.PrintData.PrintIDField]),
											(short)dr[DocumentEnvironment.PrintData.PaperSizeField])));
								}

								using (DataTable dtpt = DocumentEnvironment.PrintData.GetEFormPrintTypeData(docTypeID, docID))
								{
									bool show = false;
									if (dtpt.Rows.Count > 0)
									{
										foreach (PrinterObjectClass t in list)
										{
											show = true;

											for (int i = 0; i < dtpt.Rows.Count; i++)
											{
												if (dtpt.Rows[i][DocumentEnvironment.PrintData.IDField].Equals(t.PrintID))
												{
													show = false;
													break;
												}
											}

											if (show)
											{
												break;
											}
										}
										if (show)
										{
											var dialog = new PrintEFormSelectDialog(docTypeID, docID);
											list = dialog.ShowDialog() == DialogResult.OK ? dialog.PrinterObjectList : new List<PrinterObjectClass>();
										}
									}
									if (list.Count > 0)
									{
										eFormSelection.Add(docTypeID, list);
										try
										{
											Action<List<PrinterObjectClass>, int, short> switchPrintEform =
												StartSwitchPrintEform;

											if (list != null)
												switchPrintEform.BeginInvoke(list, docID, countCopies, FinishSwitchPrintEform,
																			 switchPrintEform);
										}
										catch (Exception ex)
										{
											Data.Env.WriteToLog(ex);
											ErrorShower.OnShowError(this, ex.Message, DocumentEnvironment.StringResources.GetString("Error"));
										}
										return true;
									}
									dtpt.Dispose();
								}
							}
							try
							{
								var dialog = new Dialogs.PrintEFormSelectDialog(docTypeID, docID);
								if (dialog.ShowDialog() == DialogResult.OK)
								{
									List<PrinterObjectClass> list = dialog.PrinterObjectList;
									eFormSelection.Add(docTypeID, list);

									Action<List<PrinterObjectClass>, int, short> switchPrintEform = StartSwitchPrintEform;

									if (list != null)
										switchPrintEform.BeginInvoke(list, docID, countCopies, FinishSwitchPrintEform, switchPrintEform);
								}
							}
							catch (Exception ex)
							{
								Data.Env.WriteToLog(ex);
								ErrorShower.OnShowError(this, ex.Message, DocumentEnvironment.StringResources.GetString("Error"));
							}
							dt.Dispose();
						}
					}
				}
			}
			return true;
		}

		private static void PrintImageAll(DocumentModelItem dmi, short countCopies)
		{
			if (dmi.IsImage)
			{
				if (DocumentEnvironment.DocSignatureData.IsDocSignedDSP(dmi.ParentDocument.DocumentID, dmi.ID))
				{
					return;
				}

				using (var dial = new DocPrintDialog(PrintContentMode.Image, dmi.ParentDocument, dmi, null))
				{
					dial.SetCopiesCount(countCopies);
					dial.Print();
				}
			}
		}
		#endregion

		#region VariantList
		private void VariantListSetup()
		{
			variantList.HeaderStyle = ColumnHeaderStyle.None;
			variantList.HideSelection = false;
			variantList.LargeImageList = this.varImageList;
			variantList.MultiSelect = false;
			variantList.OwnerDraw = true;
			variantList.ShowItemToolTips = true;
			variantList.DrawItem += VariantList_DrawItem;
			variantList.UseCompatibleStateImageBehavior = false;
			variantList.View = View.Tile;
			variantListItemMargin = 6;
			variantListItemBasicChar = 'w';
			variantListItemBasicTextLength = 10;
			variantListItemTextFormat = TextFormatFlags.EndEllipsis;//формат с усечением
			additionalIconsArrangement = AdditionalIconsArrangement.AloneIcon;
		}

		public void ShowDocImageAdditionalIcons(bool show, bool force = false)
		{
			if (show == showAdditionalIcons && !force)
			{
				return;
			}

			showAdditionalIcons = show;

			if (show)
			{
				variantList.OwnerDraw = true;
				variantList.View = View.Tile;
			}
			else
			{
				variantList.OwnerDraw = false;
				variantList.View = View.LargeIcon;
			}
		}

		public void UseDocImageConversations(bool use, bool force = false)
		{
			if (use == useConversations && !force)
			{
				return;
			}

			useConversations = use;

			if (use)
			{
				StartUseConversations();
			}
			else
			{
				StopUseConversations();
			}

			if (!force)
			{
				BuildVariantListItems(documentModelCurrent);
			}
		}

		private void StartUseConversations()
		{
			CreateExchangeSubscribtion();
			splitContainerImage.Panel1Collapsed = false;
			SetupConversationTree();

			if (!(exchangeConnection is null))
			{
				exchangeConnection.OnNotificationEvent += PutExchangeNotificationsIntoQueue;
				SetupExchangeNotificationsQueue();
			}
		}

		private void StopUseConversations()
		{
			DeleteExchangeSubscription();

			exchangeSubscription = null;
			exchangeConnection = null;
			exchangeService = null;
			canReconnectExchangeConnection = false;

			conversationTree.Nodes.Clear();
			lastSelectedNode = null;
			splitContainerImage.Panel1Collapsed = true;
		}

		/// <summary>
		/// если текущее изображение документа изменёно, предлагает его сохранить
		/// </summary>
		/// <returns>false если мы должны остаться на документе (пользователь не принял никакого решения)</returns>
		public bool PromptToSaveCurrentImage()
		{
			if (CannotPromptToSave)
			{
				return true;
			}

			bool ok = true;
			bool saveVirtualRotation = CanSaveVirtualRotation();
			var dmi = documentModelItemCurrent;
			var dm = documentModelCurrent;

			if (
				docControlImageEditor.ImageModelCurrent is ImageModel im &&
				!im.IsDisposing &&
				im.HasBeenModified &&
				(dmi is not null && dmi.IsImage || dm is not null && dm.IsFile))
			{
				var did = dmi is not null ? dmi.ParentDocument.DocumentID : 0;

				var schd = new SaveChangesDialog(
					false,
					DocumentEnvironment.ActionBefore.None,
					did,
					DocumentEnvironment.Settings.Folders.Add("SaveChanges"),
					true);

				var saveTask = new Task<bool>(() => docControlImageEditor
					.SaveChangesOfImageModelIfItIsDBDocument(im, dmi, saveVirtualRotation));

				var notSaveTask = new Task<bool>(() => im.ClearChanges());

				var notSaveAndShowCopyTask = new Task<bool>(() =>
				{
					try
					{
						var bytes = im.GetSavedBytes(false, null, new TiffAnnotationView());
						im.ClearChanges();
						var docName = !string.IsNullOrEmpty(CurDocString) ?
								CurDocString :
								new DocDisplay(DocumentEnvironment.GetDataRowFromDocId(DocumentID))
									.MakeRepresentation(DocDisplay.RepresentationType.Стандартный);

						docName += $" ({StringResources.SaveChangesDialog_Changed.Trim()})";

						var docInitParams = new DocumentInitParameters(DocumentSource.FileBytes, docName)
						{
							FileBytes = bytes,
						};

						var dmSub = new DocumentModel(docInitParams);
						var dse = new DocumentSavedEventArgs(dmSub, false, false, false);
						DocumentEnvironment.OnNewWindow(this, dse);
						
						return true;
					}
					catch (Exception ex)
					{
						Data.Env.WriteToLog(ex);

						return false;
					}
				});

				schd.SaveTask = saveTask;
				schd.NotSaveTask = notSaveTask;
				schd.NotSaveAndShowCopyTask = notSaveAndShowCopyTask;

				ok = schd.ShowDialog() == DialogResult.Yes;
			}

			return ok;
		}

		void ReselectLastSelectedVariantListItem(object o, EventArgs e)
		{
			reselectedLastVariantListItemTimer.Stop();

			if (variantList.InvokeRequired)
			{
				variantList.Invoke(() => lastSelectedVariantListItem.Selected = true);
			}
			else
			{
				lastSelectedVariantListItem.Selected = true;
			}

			selectionJustHasBeenCanceled = false;
		}

		private void variantList_SelectedIndexChanged(object sender, EventArgs e)
		{
			if (variantList.SelectedItems.Count == 0)
			{
				conversationTree?.Nodes.Clear();
				ShowConversationEmptyLabel(false);

				return;
			}

			if (!(variantList.SelectedItems[0] is VariantListItem vliNew))
			{
				ShowDataPanel(false);
				return;
			}

			if (
				vliNew == lastSelectedVariantListItem ||
				vliNew?.DocumentModelItemParent == lastSelectedVariantListItem?.DocumentModelItemParent ||
				vliNew.IsImage && vliNew?.DocumentModelItemParent?.ID == lastSelectedVariantListItem?.DocumentModelItemParent?.ID)
			{
				return;
			}

			if (//так как при клике на новый variantlistitem событие вызывается и на старом и на новом item, ставим флаг selectionJustHasBeenCanceled
				lastSelectedVariantListItem is VariantListItem vliLast &&
				vliLast.DocumentModelItemParent is DocumentModelItem dmiLast &&
				dmiLast.IsImage &&
				docControlImageEditor.DocumentModelItemCurrent is DocumentModelItem dmiEditorCurrent &&
				dmiEditorCurrent != vliNew.DocumentModelItemParent &&
				!selectionJustHasBeenCanceled &&
				!lastSelectedVariantListItem.Selected &&
				!PromptToSaveCurrentImage())
			{
				selectionJustHasBeenCanceled = true;
				reselectedLastVariantListItemTimer.Start();
				return;
			}

			lastSelectedVariantListItem = (VariantListItem)variantList.SelectedItems[0];
			documentModelItemCurrent = vliNew.DocumentModelItemParent;
			documentModelItemCurrent.IsSelected = true;

			ImageDate = vliNew.CreateTime;
			splitContainerBrowser.Panel2Collapsed = true;

			if (
				vliNew.Type != VariantType.Data &&
				vliNew.Type != VariantType.ICConnect &&
				vliNew.Type != VariantType.ICMRConnect &&
				vliNew.Type != VariantType.ScalaConnect
				)
			{
				splitContainerDocument.Panel1Collapsed = !hasImage;
				ShowDataPanel(CanShowSplit());
				bool change = DmiImageID != vliNew.ID;
				compliteLoading = false;
				bool isSigned = DocumentEnvironment.DocSignatureData.IsImageSigned(DmiImageID);
				docControlImageEditor.SetEditPermissionSafeThread(!isSigned);
				docControlImageEditor.LoadImageModelUsingCacheAsync(documentModelCurrent, documentModelItemCurrent);
				docControlImageEditor.FlowLayoutPanelViewTools.Visible = true;

				CreateDocumentComponent((int)DocumentID, (int)DmiImageID, docControlImageEditor.DocImageServer);
				OnVarListIndexChange(sender);
				CursorWake();
			}
			else if (vliNew.Type == VariantType.Data)
			{
				splitContainerDocument.Panel1Collapsed = !CanShowSplit();
				ShowDataPanel(true);
				docControlImageEditor.LoadEmptyAsync();
#if AdvancedLogging
                using (Log.Logger.DurationMetter("DocControl ShowHTMLDoc"))
#endif
				ShowHTMLDoc();
			}
			else
			{
				splitContainerDocument.Panel1Collapsed = hasData;

				if (hasData)
				{
					ShowHTMLDoc();
				}
				else
				{
					splitContainerBrowser.Panel1Collapsed = true;
					splitContainerDocument.Panel2Collapsed = false;
				}

				string url = null;

				switch (vliNew.Type)
				{
					case VariantType.ICConnect:
						url = DocumentEnvironment.IcExportString + DocumentID.ToString() + "&buhid=" + vliNew.ID.ToString();
						break;
					case VariantType.ICMRConnect:
						url = DocumentEnvironment.ICMRExportString + DocumentID.ToString() + "&buhid=" + vliNew.ID.ToString();
						break;
					case VariantType.ScalaConnect:
						url = DocumentEnvironment.ScalaExportString + DocumentID.ToString() + "&buhid=" + vliNew.ID.ToString();
						break;
				}

				CursorSleep();

				int contl = DocumentEnvironment.Layout.LoadIntOption("SplitterExportPlace", splitContainerBrowser.SplitterDistance);
				splitContainerBrowser.Panel2Collapsed = false;
				splitContainerBrowser.SplitterDistance = contl;
				exportBrowser.NavigateTo(new Uri(url));

				CursorWake();
				OnVarListIndexChange(this);
			}

			int? id =
					documentModelItemCurrent is DocumentModelItem dmi &&
					dmi.IsImage ? 
				dmi.ID :
					documentModelItemCurrent is DocumentModelItem dmi2 && 
					dmi2.ParentDocument is DocumentModel dm &&
					!dm.HasData &&
					dm.MainImage is DocumentModelItem mi && mi.ID > 0 ?
				mi.ID :
				null;

			signDocumentPanel.LoadDocInfo((int)DocumentID, id);

			ShowConversations(vliNew);
		}

		private void variantList_MouseUp(object sender, MouseEventArgs e)
		{
			if (e.Button == MouseButtons.Right && variantList.SelectedItems.Count > 0 && variantList.SelectedItems[0] is VariantListItem item)
			{
				switch (item.Type)
				{
					case VariantType.MainImageOriginalPrinted:
					case VariantType.MainImagePrinted:
					case VariantType.ImageOriginalPrinted:
					case VariantType.ImagePrinted:
					case VariantType.MainImageOriginal:
					case VariantType.MainImage:
					case VariantType.ImageOriginal:
					case VariantType.Image:
						{
							var propertiesItem = new MenuItem();
							var setBeforeItem = new MenuItem();
							var setAfterItem = new MenuItem();
							var setMainItem = new MenuItem();
							var newDocItem = new MenuItem();
							var delDocItem = new MenuItem();
							var separatorSendFromArchive = new MenuItem();
							var sendByEmailItem = new MenuItem();
							var saveToFileItem = new MenuItem();
							var separator = new MenuItem();
							var separator2 = new MenuItem();

							switch (item.Type)
							{
								case VariantType.MainImageOriginalPrinted:
								case VariantType.MainImagePrinted:
								case VariantType.ImageOriginalPrinted:
								case VariantType.ImagePrinted:
									propertiesItem.Text = DocumentEnvironment.StringResources.GetString("PrintedImageProperties");
									break;
								default:
									propertiesItem.Text = DocumentEnvironment.StringResources.GetString("ImageProperties");
									break;
							}

							propertiesItem.Click += variantList_propertiesItem_Click;

							setBeforeItem.Text = DocumentEnvironment.StringResources.GetString("SetBefore");
							setBeforeItem.Enabled = !signDocumentPanel.IsSigned;
							setBeforeItem.Click += setBeforeItem_Click;

							setAfterItem.Text = DocumentEnvironment.StringResources.GetString("SetAfter");
							setAfterItem.Enabled = !signDocumentPanel.IsSigned;
							setAfterItem.Click += setAfterItem_Click;

							setMainItem.Text =
								DocumentEnvironment.StringResources.GetString("DocControl_variantList_MouseUp_Message1");
							setMainItem.Click += variantList_SetMainItem_Click;

							switch (item.Type)
							{
								case VariantType.MainImageOriginalPrinted:
								case VariantType.MainImagePrinted:
								case VariantType.ImageOriginalPrinted:
								case VariantType.ImagePrinted:
									delDocItem.Text =
										DocumentEnvironment.StringResources.GetString("DocControl_variantList_MouseUp_Message4");
									break;
								default:
									delDocItem.Text =
										DocumentEnvironment.StringResources.GetString("DocControl_variantList_MouseUp_Message2");
									break;
							}

							bool saveDisk = SendRight.HasFlag(SendRight.CanDownload);

							if (saveDisk)
							{
								saveToFileItem.Text = DocumentEnvironment.StringResources.GetString("DocControl_variantList_MouseUp_Message5");
								saveToFileItem.Click += (_, __) => SaveToFileEvent?.Invoke(this, EventArgs.Empty);
							}

							bool sendEmail = SendRight.HasFlag(SendRight.CanEmail);

							if (sendEmail)
							{
								sendByEmailItem.Text = DocumentEnvironment.StringResources.GetString("DocControl_variantList_MouseUp_SendEmail");
								sendByEmailItem.Click += (_, __) => SendByEmailEvent?.Invoke(this, EventArgs.Empty);
							}

							delDocItem.Click += variantList_DelDocItem_Click;

							newDocItem.Text =
								DocumentEnvironment.StringResources.GetString("DocControl_variantList_MouseUp_Message3");
							newDocItem.Click += variantList_newDocItem_Click;

							separator.Text = "-";
							separator2.Text = "-";
							separatorSendFromArchive.Text = "-";

							var contextMenu = new ContextMenu();

							void processSendImageFromArchiveMenus()
							{
								if (sendEmail || saveDisk)
								{
									contextMenu.MenuItems.Add(separatorSendFromArchive);

									if (sendEmail)
									{
										contextMenu.MenuItems.Add(sendByEmailItem);
									}

									if (saveDisk)
									{
										contextMenu.MenuItems.Add(saveToFileItem);
									}
								}
							}

							var itemsCount = variantList.Items.Count;

							switch (item.Type)
							{
								case VariantType.ImageOriginalPrinted:
								case VariantType.ImagePrinted:
								case VariantType.ImageOriginal:
								case VariantType.Image:

									contextMenu.MenuItems.Add(setMainItem);

									if (itemsCount > 1)
									{
										contextMenu.MenuItems.Add(delDocItem);
									}

									contextMenu.MenuItems.Add(newDocItem);

									processSendImageFromArchiveMenus();

									contextMenu.MenuItems.AddRange(new[]
									{
										separator,
										setBeforeItem,
										setAfterItem,
										separator2,
										propertiesItem
									});

									break;

								case VariantType.MainImageOriginalPrinted:
								case VariantType.MainImagePrinted:

									if (itemsCount > 1)
									{
										contextMenu.MenuItems.Add(delDocItem);
									}

									processSendImageFromArchiveMenus();

									contextMenu.MenuItems.AddRange(new[]
									{
										separator,
										setBeforeItem,
										setAfterItem,
										separator2,
										propertiesItem
									});

									break;

								default:
									contextMenu.MenuItems.AddRange(new[]
									{
										setBeforeItem,
										setAfterItem
									});

									processSendImageFromArchiveMenus();

									contextMenu.MenuItems.AddRange(new[]
									{
										separator,
										propertiesItem
									});
									break;
							}

							contextMenu.Show(variantList, new Point(e.X, e.Y));
						}
						break;

					case VariantType.Data:
						{
							var mi = new MenuItem(
								DocumentEnvironment.StringResources.GetString("DeleteEForm"),
								variantList_DelEForm_Click);

							var contextMenu = new ContextMenu(new[] { mi });
							contextMenu.Show(variantList, new Point(e.X, e.Y));
						}
						break;
				}
			}

			OnVarListMouseUp(sender, e);
		}

		private void setAfterItem_Click(object sender, EventArgs e)
		{
			//imageShowControl.ScanAfter(imageShowControl.Page);
		}

		private void setBeforeItem_Click(object sender, EventArgs e)
		{
			//imageShowControl.ScanBefore(imageShowControl.Page);
		}

		private void variantList_DelDocItem_Click(object sender, EventArgs e)
		{
			var mf = new MessageForm(
				DocumentEnvironment.StringResources.GetString("DocControl_variantList_DelClick_Message1") +
				DocumentEnvironment.StringResources.GetString("DocControl_variantList_DelDocItem_Click_Message1") + " " +
				variantList.SelectedItems[0].Text + System.Environment.NewLine +
				DocumentEnvironment.StringResources.GetString("DocumentD") + " " + CurDocString + " " +
				DocumentEnvironment.StringResources.GetString("DocControl_variantList_DelDocItem_Click_Message2")
				+ System.Environment.NewLine +
				DocumentEnvironment.StringResources.GetString("DocControl_variantList_DelDocItem_Click_Message3")
				+ System.Environment.NewLine + System.Environment.NewLine +
				DocumentEnvironment.StringResources.GetString("DocControl_variantList_DelDocItem_Click_Message4"),
				DocumentEnvironment.StringResources.GetString("Confirmation"), MessageBoxButtons.YesNo,
				MessageBoxDefaultButton.Button2)
			{ Tag = DmiImageID };
			mf.DialogEvent += DelDocItem_DialogEvent;
			mf.Show();
		}

		private void variantList_DelEForm_Click(object sender, EventArgs e)
		{
			if (DocumentEnvironment.DocSignatureData.IsImageSign(DocumentID, null))
			{
				MessageForm.Show(
					DocumentEnvironment.StringResources.GetString("DocControl_variantList_DelEformClick_Error"),
					DocumentEnvironment.StringResources.GetString("DocControl_variantList_DelEformClick_ErrorTitle"));
				return;
			}
			var mf = new MessageForm(
				DocumentEnvironment.StringResources.GetString("DocControl_variantList_DelClick_Message1") +
				((hasImage)
					 ? (DocumentEnvironment.StringResources.GetString("DocControl_variantList_DelEForm_Click_Message1") + " " +
						CurDocString)
					 : (DocumentEnvironment.StringResources.GetString("Document") + " " + CurDocString)) + " " +
				DocumentEnvironment.StringResources.GetString("DocControl_variantList_DelDocItem_Click_Message2") +
				System.Environment.NewLine +
				DocumentEnvironment.StringResources.GetString("DocControl_variantList_DelEForm_Click_Message2") +
				System.Environment.NewLine + System.Environment.NewLine +
				((hasImage)
					 ? DocumentEnvironment.StringResources.GetString("DocControl_variantList_DelEForm_Click_Message3")
					 : DocumentEnvironment.StringResources.GetString("DocControl_variantList_DelEForm_Click_Message4")),
				DocumentEnvironment.StringResources.GetString("Confirmation"), MessageBoxButtons.YesNo,
				MessageBoxDefaultButton.Button2)
			{ Tag = DocumentID };
			mf.DialogEvent += DelEformItem_DialogEvent;
			mf.Show();
		}

		private void variantList_propertiesItem_Click(object sender, EventArgs e)
		{
			DocImageProperties();
		}

		private void variantList_SetMainItem_Click(object sender, EventArgs e)
		{
			if (variantList.SelectedItems.Count > 0)
			{
				var item = (VariantListItem)variantList.SelectedItems[0];

				if (item != null &&
					(item.Type == VariantType.Image || item.Type == VariantType.ImageOriginal ||
					 item.Type == VariantType.ImagePrinted || item.Type == VariantType.ImageOriginalPrinted))
				{
					var origMainImage = DocumentEnvironment.DocData.GetDocIntField(DocumentEnvironment.DocData.MainImageIDField, DocumentID);

					if (DocumentEnvironment.DocData.SetMainImage(DocumentID, item.ID))
						UndoRedoStackSetMainImage(origMainImage, DmiImageID);

					RefreshDoc();
				}
			}
		}

		/// <summary>
		/// Формирование команды Undo SetMainImage
		/// </summary>
		/// <param name="origMainImage"></param>
		/// <param name="newMainImage"></param>
		private void UndoRedoStackSetMainImage(int origMainImage, int newMainImage)
		{
			Func<object[], bool> undoDelegate = UndoRedoCommands.UndoSetMainImage;
			Func<object[], bool> redoDelegate = UndoRedoCommands.RedoSetMainImage;

			var undoText = DocumentEnvironment.StringResources.GetString("PropertiesDocImageDialog_SetMainImage_Undo");
			var redoText = DocumentEnvironment.StringResources.GetString("PropertiesDocImageDialog_SetMainImage_Redo");

			DocumentEnvironment.UndoredoStack.Add("SetMainImage", "SetMainImage", undoText, redoText, null, new object[] { DocumentID, undoDelegate, redoDelegate, origMainImage, newMainImage }, DocumentEnvironment.CurEmp.ID);
		}

		private void variantList_newDocItem_Click(object sender, EventArgs e)
		{
			if (variantList.SelectedItems.Count > 0)
			{
				var item = (VariantListItem)variantList.SelectedItems[0];

				if (item != null && (item.Type == VariantType.Image || item.Type == VariantType.ImageOriginal))
				{
					var im = DocControlImageEditor.ImageModelCurrent.BuildUnsafeCopy(BuildCopySettings.KeepAll);

					var dialog = new AddDBDocDialog(
						DocControlImageEditor.DocImageServer,
						AddDBDocDialog.TypeSave.SaveAll,
						docComponent.RetrieveScanDate(),
						false,
						docComponent.ID,
						false,
						documentModelCurrent,
						im,
						docComponent.IsFax(),
						docComponent.IsScaner(),
						Components.SaveFaxInfo.Empty,
						im.PagesChosenCount);

					dialog.DialogEvent += SaveImageDialog_DialogEvent;
					dialog.Show();
				}
			}
		}

		private void ShowDataPanel(bool show)
		{
			splitContainerDocument.Panel2Collapsed = !show;
		}

		private void SaveImageDialog_DialogEvent(object sender, DialogEventArgs e)
		{
			if (e.Dialog is not AddDBDocDialog dialog)
			{
				return;
			}

			switch (dialog.DialogResult)
			{
				case DialogResult.Yes:
				case DialogResult.Retry:
				case DialogResult.OK:
					{
						bool work = dialog.DialogResult != DialogResult.Yes;

						if (work && dialog.AddToWork)
						{
							Console.WriteLine("{0}: Add to Work", DateTime.Now.ToString("HH:mm:ss fff"));
							DocumentEnvironment.WorkDocData.AddDocToEmployee(dialog.DocID, DocumentEnvironment.CurEmp.ID);
						}

						if (work && dialog.NeedOpenDoc && dialog.DocID > 0)
						{
							var docInitParams = new DocumentInitParameters(DocumentSource.DataBase, "")
							{
								DocumentID = dialog.DocID,
							};

							var dm = new DocumentModel(docInitParams);

							if (dm is not null)
							{
								SendRight sr;

								if (dm.IsDBDocument)
								{
									dm?.Tune();
									sr = DocumentEnvironment.DocData.GetSendRightForDBDocument(dm.DocumentID);
								}
								else
								{
									sr = DocumentEnvironment.DocData.GetSendRightForUnsavedDocument();
								}

								dm.SetSendRight(sr);
							}

							DocumentEnvironment.OnNewWindow(
								this, 
								new Components.DocumentSavedEventArgs(
									dm, dialog.GotoDoc, dialog.CreateEForm, dialog.CreateSlaveEForm));
						}

						RefreshDoc();

						if (work)
						{
							force = !dialog.AddToWork;
							sendMail = dialog.SendMessage && !dialog.CreateSlaveEForm;
							parentDocIDs = dialog.ParentDocIDs;
							childDocIDs = dialog.ChildDocIDs;
							sendString = DocumentEnvironment.StringResources.GetString("ImageSaved");
							Send(dialog.DocID);
						}

						var sendRight = DocumentEnvironment.DocData.GetSendRightForDBDocument(dialog.DocID);
						DocumentSavedEventArgs doc = new DocumentSavedEventArgs(dialog.DocID, sendRight, dialog.ImageID, work && dialog.GotoDoc, work && dialog.CreateEForm, dialog.CreateSlaveEForm);

						Console.WriteLine("{0}: Save event", DateTime.Now.ToString("HH:mm:ss fff"));
						OnDocSaved(this, doc);
						Console.WriteLine("{0}: event", DateTime.Now.ToString("HH:mm:ss fff"));

						//OnDocChanged(this, new Components.DocumentSavedEventArgs(
						//	dialog.DocID, sendRight, dialog.ImageID, work && dialog.GotoDoc,
						//	work && dialog.CreateEForm, dialog.CreateSlaveEForm));
					}
					break;
			}
		}
		#endregion

		#region VariantListItemRender
		private Size GetSizeAndDrawVariantListItem(VariantListItem item, Graphics graphics = null)
		{
			switch (additionalIconsArrangement)
			{
				case AdditionalIconsArrangement.Vertical:
					return GetSizeAndDrawVariantListItem_Vertical(item, graphics);
				case AdditionalIconsArrangement.Horizontal:
					return GetSizeAndDrawVariantListItem_Horizontal(item, graphics);
				default:
					return GetSizeAndDrawVariantListItem_AloneIcon(item, graphics);
			}
		}

		private Size GetSizeAndDrawVariantListItem_Horizontal(VariantListItem item, Graphics graphics = null)
		{
			var images = varImageListAdditional.Images;
			var mainImageSize = item.ImageList.Images[item.ImageIndex].Size;
			var imageSsize = item.HasBeenSent ? images["HasBeenSent.png"].Size : new Size(0, 0);
			var imageDsize = item.HasBeenDownloaded ? images["HasBeenDownloaded.png"].Size : new Size(0, 0);
			var imagePsize = item.HasBeenPrinted ? images["HasBeenPrinted.png"].Size : new Size(0, 0);
			var imageFsize = item.HasBeenFaxed ? images["HasBeenFaxed.png"].Size : new Size(0, 0);
			var imagesWidth = mainImageSize.Width + imageSsize.Width + imageDsize.Width + imagePsize.Width + imageFsize.Width;
			var imagesHeight = mainImageSize.Height;

			if (imageSsize.Height > imagesHeight)
			{
				imagesHeight = imageSsize.Height;
			}
			if (imageDsize.Height > imagesHeight)
			{
				imagesHeight = imageDsize.Height;
			}
			if (imagePsize.Height > imagesHeight)
			{
				imagesHeight = imagePsize.Height;
			}
			if (imageFsize.Height > imagesHeight)
			{
				imagesHeight = imageFsize.Height;
			}

			if (!variantListItemBasicTextBlockHasMesured)//измеряем при первом проходе размер базового прямоугольника для текста
			{
				var sampleText = new string(variantListItemBasicChar, variantListItemBasicTextLength);
				variantListItemBasicTextBlock = TextRenderer.MeasureText(sampleText, item.Font);//прямоугольник, вмещающий заданное число базовых символов
				variantListItemBasicTextBlockHasMesured = true;
			}

			var textBoxWidth = variantListItemBasicTextBlock.Width;
			var textBoxHeight = variantListItemBasicTextBlock.Height;

			//реальный размер прямоугольника, в котором будет распечатан текст
			var textSize = TextRenderer.MeasureText(
				item.Text, item.Font,
				new Size(textBoxWidth, textBoxHeight),
				variantListItemTextFormat);

			var width = textSize.Width > imagesWidth ? textSize.Width : imagesWidth;
			width += variantListItemMargin * 2;
			var height = (int)(imagesHeight + textSize.Height + variantListItemMargin * 2.5f);

			if (!(graphics is null))
			{
				var bounds = item.Bounds;

				var xImages = (int)(bounds.X + bounds.Width * 0.5f - imagesWidth * 0.5f);
				var yImages = bounds.Y + variantListItemMargin;

				var baseImage = item.ImageList.Images[item.ImageIndex];
				graphics.DrawImage(baseImage, xImages, yImages);
				xImages += baseImage.Width;

				if (item.HasBeenSent)
				{
					var image = images["HasBeenSent.png"];
					graphics.DrawImage(image, xImages, yImages);
					xImages += image.Width;
				}
				if (item.HasBeenDownloaded)
				{
					var image = images["HasBeenDownloaded.png"];
					graphics.DrawImage(image, xImages, yImages);
					xImages += image.Width;
				}
				if (item.HasBeenPrinted)
				{
					var image = images["HasBeenPrinted.png"];
					graphics.DrawImage(image, xImages, yImages);
					xImages += image.Width;
				}
				if (item.HasBeenFaxed)
				{
					var image = images["HasBeenFaxed.png"];
					graphics.DrawImage(image, xImages, yImages);
				}

				var xText = (int)(bounds.X + bounds.Width * 0.5f - textSize.Width * 0.5f);
				var yText = (int)(bounds.Y + variantListItemMargin * 1.5f + imagesHeight);

				var textRectangle = new Rectangle(xText, yText, textSize.Width, textSize.Height);
				var backColor = item.BackColor;
				var foreColor = item.ForeColor;

				if (item.Selected)
				{
					backColor = SystemColors.Highlight;
					foreColor = SystemColors.HighlightText;
				}

				graphics.FillRectangle(new SolidBrush(variantList.BackColor), textRectangle);//иначе текст при рендеринге накладывается на прошлые отрисовки
				TextRenderer.DrawText(graphics, item.Text, item.Font, textRectangle, foreColor, backColor, variantListItemTextFormat);
			}

			return new Size(width, height);
		}

		private Size GetSizeAndDrawVariantListItem_Vertical(VariantListItem item, Graphics graphics = null)
		{
			var images = varImageListAdditional.Images;
			var mainImageSize = item.ImageList.Images[item.ImageIndex].Size;
			var imageSsize = item.HasBeenSent ? images["HasBeenSent.png"].Size : new Size(0, 0);
			var imageDsize = item.HasBeenDownloaded ? images["HasBeenDownloaded.png"].Size : new Size(0, 0);
			var imagePsize = item.HasBeenPrinted ? images["HasBeenPrinted.png"].Size : new Size(0, 0);
			var imageFsize = item.HasBeenFaxed ? images["HasBeenFaxed.png"].Size : new Size(0, 0);

			var additionalImagesHeight = imageSsize.Height + imageDsize.Height + imagePsize.Height + imageFsize.Height;
			var additionalImagesWidth = 0;

			if (imageSsize.Width > additionalImagesWidth)
			{
				additionalImagesWidth = imageSsize.Width;
			}
			if (imageDsize.Width > additionalImagesWidth)
			{
				additionalImagesWidth = imageDsize.Width;
			}
			if (imagePsize.Width > additionalImagesWidth)
			{
				additionalImagesWidth = imagePsize.Width;
			}
			if (imageFsize.Width > additionalImagesWidth)
			{
				additionalImagesWidth = imageFsize.Width;
			}

			var imagesWidth = mainImageSize.Width + additionalImagesWidth;
			var imagesHeight = mainImageSize.Height;

			if (additionalImagesHeight > imagesHeight)
			{
				imagesHeight = additionalImagesHeight;
			}

			if (!variantListItemBasicTextBlockHasMesured)//измеряем при первом проходе размер базового прямоугольника для текста
			{
				var sampleText = new string(variantListItemBasicChar, variantListItemBasicTextLength);
				variantListItemBasicTextBlock = TextRenderer.MeasureText(sampleText, item.Font);//прямоугольник, вмещающий заданное число базовых символов
				variantListItemBasicTextBlockHasMesured = true;
			}

			var textBoxWidth = variantListItemBasicTextBlock.Width;
			var textBoxHeight = variantListItemBasicTextBlock.Height;

			//реальный размер прямоугольника, в котором будет распечатан текст
			var textSize = TextRenderer.MeasureText(
				item.Text, item.Font,
				new Size(textBoxWidth, textBoxHeight),
				variantListItemTextFormat);

			var width = textSize.Width > imagesWidth ? textSize.Width : imagesWidth;
			width += variantListItemMargin * 2;
			var height = (int)(imagesHeight + textSize.Height + variantListItemMargin * 2.5f);

			if (!(graphics is null))
			{
				var bounds = item.Bounds;

				var xImages = (int)(bounds.X + bounds.Width * 0.5f - imagesWidth * 0.5f);
				var yImages = (int)(bounds.Y + variantListItemMargin + imagesHeight * 0.5f - mainImageSize.Height * 0.5f);

				var baseImage = item.ImageList.Images[item.ImageIndex];
				graphics.DrawImage(baseImage, xImages, yImages);
				xImages += baseImage.Width;
				yImages = (int)(bounds.Y + variantListItemMargin + imagesHeight * 0.5f - additionalImagesHeight * 0.5f);

				if (item.HasBeenSent)
				{
					var image = images["HasBeenSent.png"];
					graphics.DrawImage(image, xImages, yImages);
					yImages += image.Height;
				}
				if (item.HasBeenDownloaded)
				{
					var image = images["HasBeenDownloaded.png"];
					graphics.DrawImage(image, xImages, yImages);
					yImages += image.Height;
				}
				if (item.HasBeenPrinted)
				{
					var image = images["HasBeenPrinted.png"];
					graphics.DrawImage(image, xImages, yImages);
					yImages += image.Height;
				}
				if (item.HasBeenFaxed)
				{
					var image = images["HasBeenFaxed.png"];
					graphics.DrawImage(image, xImages, yImages);
				}

				var xText = (int)(bounds.X + bounds.Width * 0.5f - textSize.Width * 0.5f);
				var yText = (int)(bounds.Y + variantListItemMargin * 1.5f + imagesHeight);

				var textRectangle = new Rectangle(xText, yText, textSize.Width, textSize.Height);
				var backColor = item.BackColor;
				var foreColor = item.ForeColor;

				if (item.Selected)
				{
					backColor = SystemColors.Highlight;
					foreColor = SystemColors.HighlightText;
				}

				graphics.FillRectangle(new SolidBrush(variantList.BackColor), textRectangle);//иначе текст при рендеринге накладывается на прошлые отрисовки
				TextRenderer.DrawText(graphics, item.Text, item.Font, textRectangle, foreColor, backColor, variantListItemTextFormat);
			}

			return new Size(width, height);
		}

		private Size GetSizeAndDrawVariantListItem_AloneIcon(VariantListItem item, Graphics graphics = null)
		{
			var images = varImageListAdditional.Images;
			var mainImageSize = item.ImageList.Images[item.ImageIndex].Size;
			var additionalImage = images["HasBeenSpreadOut11.png"];

			var imageSsize =
				(item.HasBeenSpreadOut) ?
				additionalImage.Size :
				new Size(0, 0);

			var additionalImagesHeight = imageSsize.Height;
			var additionalImagesWidth = imageSsize.Width;

			var imagesWidth = mainImageSize.Width + additionalImagesWidth;
			var imagesHeight = mainImageSize.Height;

			if (additionalImagesHeight > imagesHeight)
			{
				imagesHeight = additionalImagesHeight;
			}

			if (!variantListItemBasicTextBlockHasMesured)//измеряем при первом проходе размер базового прямоугольника для текста
			{
				var sampleText = new string(variantListItemBasicChar, variantListItemBasicTextLength);
				variantListItemBasicTextBlock = TextRenderer.MeasureText(sampleText, item.Font);//прямоугольник, вмещающий заданное число базовых символов
				variantListItemBasicTextBlockHasMesured = true;
			}

			var textBoxWidth = variantListItemBasicTextBlock.Width;
			var textBoxHeight = variantListItemBasicTextBlock.Height;

			//реальный размер прямоугольника, в котором будет распечатан текст
			var textSize = TextRenderer.MeasureText(
				item.Text, item.Font,
				new Size(textBoxWidth, textBoxHeight),
				variantListItemTextFormat);

			var width = textSize.Width > imagesWidth ? textSize.Width : imagesWidth;
			width += variantListItemMargin * 2;
			var height = (int)(imagesHeight + textSize.Height + variantListItemMargin * 2.5f);

			if (!(graphics is null))
			{
				var bounds = item.Bounds;

				var xImages = (int)(bounds.X + bounds.Width * 0.5f - imagesWidth * 0.5f);
				var yImages = (int)(bounds.Y + variantListItemMargin + imagesHeight * 0.5f - mainImageSize.Height * 0.5f);

				var baseImage = item.ImageList.Images[item.ImageIndex];
				graphics.DrawImage(baseImage, xImages, yImages);
				xImages += baseImage.Width;
				yImages = (int)(bounds.Y + variantListItemMargin + imagesHeight * 0.5f - additionalImagesHeight * 0.5f);

				if (item.HasBeenSpreadOut)
				{
					graphics.DrawImage(additionalImage, xImages, yImages);
					yImages += additionalImage.Height;
				}

				var xText = (int)(bounds.X + bounds.Width * 0.5f - textSize.Width * 0.5f);
				var yText = (int)(bounds.Y + variantListItemMargin * 1.5f + imagesHeight);

				var textRectangle = new Rectangle(xText, yText, textSize.Width, textSize.Height);
				var backColor = item.BackColor;
				var foreColor = item.ForeColor;

				if (item.Selected)
				{
					backColor = SystemColors.Highlight;
					foreColor = SystemColors.HighlightText;
				}

				graphics.FillRectangle(new SolidBrush(variantList.BackColor), textRectangle);//иначе текст при рендеринге накладывается на прошлые отрисовки
				TextRenderer.DrawText(graphics, item.Text, item.Font, textRectangle, foreColor, backColor, variantListItemTextFormat);
			}

			return new Size(width, height);
		}

		private Size GetVariantListTileSize()
		{
			var height = 0;
			var width = 0;

			foreach (var obj in variantList.Items)
			{
				var item = obj as VariantListItem;

				var itemSize = GetSizeAndDrawVariantListItem(item);

				if (itemSize.Width > width)
				{
					width = itemSize.Width;
				}
				if (itemSize.Height > height)
				{
					height = itemSize.Height;
				}
			}

			return new Size(width, height);
		}

		private void VariantList_DrawItem(object sender, DrawListViewItemEventArgs e)
		{
			var itemIndex = e.ItemIndex;
			var lv = sender as ListView;
			var item = lv.Items[itemIndex] as VariantListItem;

			_ = GetSizeAndDrawVariantListItem(item, e.Graphics);
		}

		private void RedrawItemsWithNewUdpRecieverMessage(string type, int testImgId, int testEmployeeId)
		{
			if (variantList.Disposing || variantList.IsDisposed)
			{
				return;
			}

			if (variantList.InvokeRequired)
			{
				variantList.Invoke(() => RedrawItemsWithNewUdpRecieverMessage(type, testImgId, testEmployeeId));
				return;
			}

			foreach (var item in variantList.Items.Cast<VariantListItem>())
			{
				if (item.ID == testImgId)
				{
					switch (type)
					{
						case "d":
						case "D":
							item.SetDownloadOccasions();
							break;

						case "r":
						case "R":
							item.SetPrintOccasions();
							variantList.Refresh();
							break;

						case "e":
						case "E":
							item.SetEmailOccasions();
							var currentEmployee = DocumentEnvironment.CurEmp.ID;
							variantList.Refresh();

							if (useConversations && currentEmployee == testEmployeeId)
							{
								item.SetConversationOccasions(exchangeService, validFolders);
								UpdateConversatedDictionaryWithNewConversatedItem(item);

								if (variantList.SelectedItems.Contains(item))
								{
									ShowConversations(item);
									conversationTree.Nodes[conversationTree.Nodes.Count - 1]?.Expand();//раскрываем последнюю (самую новую) ноду уровня 0
									conversationTree.SelectedNode = conversationTree?.Nodes[conversationTree.Nodes.Count - 1]?.Nodes[0];//выделяем первую ноду уровня 1 в раскрытой
									lastSelectedNode = conversationTree.SelectedNode;
									conversationTree.Focus();
								}
							}
							break;

						default:
							break;
					}
				}
			}
		}
		#endregion

		#region Conversations //пока не используем
		private void ShowConversationEmptyLabel(bool isEmpty)
		{
			if (!useConversations)
			{
				return;
			}

			conversationEmptyLabel.Visible = isEmpty;
		}

		private void SetupConversatedDictionary(IEnumerable<VariantListItem> items)
		{
			if (!useConversations)
			{
				return;
			}

			conversated.Clear();

			foreach (var item in items)
			{
				if (item.HasBeenConversated)
				{
					UpdateConversatedDictionaryWithNewConversatedItem(item);
				}
			}
		}

		private void UpdateConversatedDictionaryWithNewConversatedItem(VariantListItem item)
		{
			if (!useConversations)
			{
				return;
			}

			foreach (var conversationOccasion in item.ConversationOccasions)
			{
				var conversationId = conversationOccasion.ConversationId;

				if (conversated.ContainsKey(conversationId))
				{
					conversated[conversationId].Add(item);
				}
				else
				{
					conversated[conversationId] = new HashSet<VariantListItem>() { item };
				}
			}
		}

		private void SetupConversationTree()
		{
			if (!useConversations)
			{
				return;
			}

			var resources = new ComponentResourceManager(typeof(DocControl));

			#region размеры и фокус
			splitContainerImage.Panel1.SizeChanged += (o, e) =>
			{
				conversationTree.Height = splitContainerImage.Panel1.Height;
				conversationTree.Width = splitContainerImage.Panel1.Width;
			};

			splitContainerDocument.Panel1.SizeChanged += (o, e) =>
			{
				var savedWidth = DocumentEnvironment.Layout.LoadIntOption("ConversationTreeWidth", splitContainerImage.SplitterDistance);

				//пытаемся восстановить размер панели с деревом
				if (splitContainerImage.Width > savedWidth && !splitContainerImage.Panel1Collapsed && !splitContainerImage.Panel2Collapsed)
				{
					splitContainerImage.SplitterDistance = savedWidth;
				}

				conversationTree.Height = splitContainerDocument.Panel1.Height;
			};
			#endregion

			#region context menu
			var conversationTreeNodeContextMenu = new ContextMenu();

			var openInOutlookText = resources.GetString("Open in Outlook");
			var openInOutlookMenuItem = new MenuItem(openInOutlookText);
			openInOutlookMenuItem.Click += (o, e) => OpenLetter(GetSelectedLetter(), LetterOpenType.Outlook);

			var openInBrowserText = resources.GetString("Open in the default Internet browser");
			var openInBrowserMenuItem = new MenuItem(openInBrowserText);
			openInBrowserMenuItem.Click += (o, e) => OpenLetter(GetSelectedLetter(), LetterOpenType.InternetBrowser);

			conversationTreeNodeContextMenu.MenuItems.AddRange(
				new MenuItem[]
				{
					openInOutlookMenuItem,
					openInBrowserMenuItem,
				});
			#endregion

			#region дерево
			conversationTree.ShowNodeToolTips = true;

			conversationTree.NodeMouseClick += (o, e) =>
			{
				var node = e.Node;

				if (e.Button == MouseButtons.Right && node.Level == 1)
				{
					conversationTree.SelectedNode = node;
					lastSelectedNode = node;
					conversationTreeNodeContextMenu.Show(conversationTree, e.Location);
				}
			};

			conversationTree.AfterSelect += (o, e) =>
			{
				var node = e.Node;

				if (node.Level == 0)
				{
					if (lastSelectedNode is null)
					{
						conversationTree.SelectedNode = null;
						lastSelectedNode = null;
					}
					else
					{
						if (lastSelectedNode.Parent.IsExpanded)
						{
							conversationTree.SelectedNode = lastSelectedNode;
						}
						else
						{
							conversationTree.SelectedNode = null;
							lastSelectedNode = null;

							if (showWebPanel)
							{
								ShowWebPanel = false;
								ShowWebPanel = true;
							}
							else
							{
								ShowDataPanel(false);
							}
						}
					}
				}
				else
				{
					if (node != lastSelectedNode)
					{
						OpenLetter(GetSelectedLetter(), LetterOpenType.Webcontrol);
					}

					lastSelectedNode = node;
					conversationTree.Focus();
				}
			};
			#endregion
		}

		private void ShowConversations(VariantListItem variantListItem)
		{
			if (!useConversations)
			{
				return;
			}

			var canShow = variantListItem.HasBeenConversated;
			conversationTree.Nodes.Clear();
			ShowConversationEmptyLabel(!canShow);

			if (canShow)
			{
				int conversationIndex = 0;

				foreach (var conversationOccasion in variantListItem.ConversationOccasions)
				{
					var conversationNode = MakeConversationeNodeFromConversationOccasion(conversationOccasion);
					conversationTree.Nodes.Add(conversationNode);

					foreach (var letter in conversationOccasion.Letters)
					{
						var letterNode = MakeLetterNodeFromLetter(letter);
						conversationTree.Nodes[conversationIndex].Nodes.Add(letterNode);
					}

					conversationIndex++;
				}

				lastSelectedNode = null;
				conversationTree.SelectedNode = null;
			}
		}

		private static TreeNode MakeConversationeNodeFromConversationOccasion(ConversationOccasion conversationOccasion)
		{
			var topic = conversationOccasion.ConversationTopic;

			if (string.IsNullOrEmpty(topic))
			{
				var resources = new ComponentResourceManager(typeof(DocControl));
				topic = resources.GetString("(no subject)");
			}

			var conversationNode = new TreeNode(topic) // Short)
			{
				ToolTipText = topic,
				ImageKey = "Conversation.png",
				SelectedImageKey = "Conversation.png",
				Checked = false,
			};

			return conversationNode;
		}

		private static TreeNode MakeLetterNodeFromLetter(Letter letter)
		{
			var toolTipText = $"{letter.EmailMessage.Subject} - {letter.Folder.DisplayName}";
			var imageKey = "FromAny.png";
			var date = letter.EmailMessage.DateTimeSent;
			var fromName = letter.EmailMessage.From.Name;
			var fromAddress = letter.EmailMessage.From.Address;
			var from = string.IsNullOrEmpty(fromName) ? fromAddress : fromName;
			var to = letter.EmailMessage.DisplayTo;
			var text = $"{date:dd.MM.yy H:m} {from} -> {to}";

			var letterNode = new TreeNode(text)
			{
				ToolTipText = toolTipText,
				ImageKey = imageKey,
				SelectedImageKey = imageKey,
			};

			return letterNode;
		}

		private Letter GetSelectedLetter()
		{
			if (variantList.SelectedItems.Count == 0)
			{
				return null;
			}

			if (!(variantList.SelectedItems[0] is VariantListItem variantListItem))
			{
				return null;
			}

			var node = conversationTree.SelectedNode;

			if (node is null || node.Level != 1)
			{
				return null;
			}

			var letterIndex = node.Index;
			var conversationIndex = node.Parent.Index;
			var letter = variantListItem.ConversationOccasions[conversationIndex].Letters[letterIndex];

			return letter;
		}

		private bool OpenLetter(Letter letter, LetterOpenType letterOpenType)
		{
			if (letter is null)
			{
				return false;
			}

			string owaReadAccessUrl = letter.OwaReadAccessUrl;

			if (string.IsNullOrEmpty(owaReadAccessUrl))
			{
				return false;
			}

			switch (letterOpenType)
			{
				case LetterOpenType.Webcontrol:
					try
					{
						if (browser is null)
						{
							return false;
						}

						ShowDataPanel(true);
						browser.NavigateTo(new Uri(owaReadAccessUrl));
						return true;
					}
					catch
					{
						return false;
					}
				case LetterOpenType.Outlook:
					try
					{
						Process.Start("outlook", owaReadAccessUrl);
						return true;
					}
					catch
					{
						var resources = new ComponentResourceManager(typeof(DocControl));
						MessageBox.Show(GetMessageByLetterOpenType(letterOpenType, resources));
						return false;
					}
				case LetterOpenType.InternetBrowser:
					try
					{
						Process.Start(owaReadAccessUrl);
						return true;
					}
					catch
					{
						var resources = new ComponentResourceManager(typeof(DocControl));
						MessageBox.Show(GetMessageByLetterOpenType(letterOpenType, resources));
						return false;
					}
			}

			return false;
		}

		private string GetMessageByLetterOpenType(LetterOpenType type, ComponentResourceManager resources)
		{
			switch (type)
			{
				case LetterOpenType.Outlook:
					return resources.GetString("no Outlook");
				case LetterOpenType.InternetBrowser:
					return resources.GetString("no any browser");
				default:
					return string.Empty;
			}
		}
		#endregion

		#region Exchange Subscriptions //пока не используем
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

		private static HashSet<string> GetWrongFoldersIds(ExchangeService exchangeService)
		{
			var wrongFolderIds = new HashSet<string>();

			var draftFolder = Folder.Bind(exchangeService, WellKnownFolderName.Drafts);//черновики
			var delitedFolder = Folder.Bind(exchangeService, WellKnownFolderName.DeletedItems);//удалённые
			var junkFolder = Folder.Bind(exchangeService, WellKnownFolderName.JunkEmail);//спам
			var outFolder = Folder.Bind(exchangeService, WellKnownFolderName.Outbox);//исходящие

			if (!(draftFolder is null))
			{
				wrongFolderIds.Add(draftFolder.Id.UniqueId);
			}
			if (!(delitedFolder is null))
			{
				wrongFolderIds.Add(delitedFolder.Id.UniqueId);
			}
			if (!(junkFolder is null))
			{
				wrongFolderIds.Add(junkFolder.Id.UniqueId);
			}
			if (!(outFolder is null))
			{
				wrongFolderIds.Add(outFolder.Id.UniqueId);
			}

			return wrongFolderIds;
		}

		private static HashSet<Folder> GetValidFolders(ExchangeService exchangeService)
		{
			var validFoldersUniqueIds = new HashSet<Folder>();

			if (exchangeService is null)
			{
				return validFoldersUniqueIds;
			}

			var wrongFoldersUniqueIds = GetWrongFoldersIds(exchangeService);
			SetupValidFoldersSet(exchangeService, validFoldersUniqueIds, wrongFoldersUniqueIds);

			return validFoldersUniqueIds;
		}

		private static void SetupValidFoldersSet(ExchangeService exchangeService, HashSet<Folder> validFoldersUniqueIds, HashSet<string> wrongFoldersUniqueIds, Folder startFolder = null)
		{
			var foldersAmount = 10;
			var foldersOffset = 0;
			var canSearchFolders = true;

			while (canSearchFolders)
			{
				var fv = new FolderView(foldersAmount, foldersOffset);

				FindFoldersResults foundFolders;

				if (startFolder is null)
				{
					foundFolders = exchangeService.FindFolders(WellKnownFolderName.MsgFolderRoot, fv);
				}
				else
				{
					foundFolders = exchangeService.FindFolders(startFolder.Id, fv);
				}

				if (foundFolders.Count() < foldersAmount)//чтобы не делать следующую итерацию поиска
				{
					canSearchFolders = false;
				}

				foreach (var folder in foundFolders)
				{
					var fclass = folder.FolderClass;
					var fid = folder.Id;
					var fdn = folder.DisplayName;

					if (
						(fclass == "IPF.Note" || string.IsNullOrEmpty(fclass)) && //папки с письмами
						!wrongFoldersUniqueIds.Contains(fid.UniqueId) && //валидные
						!(fdn == "Ошибки синхронизации")
						)
					{
						validFoldersUniqueIds.Add(folder);
						SetupValidFoldersSet(exchangeService, validFoldersUniqueIds, wrongFoldersUniqueIds, folder);
					}
				}

				foldersOffset += foldersAmount;//чтобы взять следующую порцию
			}
		}

		private static void DeleteExchangeSubscription()
		{
			if (exchangeService is null || exchangeConnection is null)
			{
				return;
			}

			if (exchangeConnection.IsOpen)
			{
				exchangeConnection.Close();
			}

			exchangeConnection.Dispose();
		}

		private static void CreateExchangeSubscribtion()
		{
			DeleteExchangeSubscription();

			exchangeService = GetExchangeService();
			exchangeConnection = new StreamingSubscriptionConnection(exchangeService, 2);
			validFolders = GetValidFolders(exchangeService);

			exchangeSubscription = exchangeService.SubscribeToStreamingNotifications(validFolders.Select(x => x.Id),
				EventType.Created, EventType.Deleted, EventType.Moved, EventType.Modified);

			canReconnectExchangeConnection = true;

			exchangeConnection.OnDisconnect += (o, e) =>
			{
				if (
					canReconnectExchangeConnection &&
					!(exchangeService is null) &&
					!(exchangeConnection is null) &&
					!(exchangeSubscription is null) &&
					!exchangeConnection.IsOpen)
				{
					exchangeConnection.Open();
				}
			};

			exchangeConnection.AddSubscription(exchangeSubscription);
			exchangeConnection.Open();
		}

		public static void RefreshValidFoldersAndExchangeSubscription()
		{
			if (exchangeService is null || exchangeConnection is null || exchangeSubscription is null || validFolders is null)
			{
				CreateExchangeSubscribtion();
				return;
			}

			validFolders = GetValidFolders(exchangeService);
			canReconnectExchangeConnection = false;

			if (exchangeConnection.IsOpen)
			{
				exchangeConnection.Close();
			}

			if (exchangeConnection.CurrentSubscriptions.Contains(exchangeSubscription))
			{
				exchangeConnection.RemoveSubscription(exchangeSubscription);
			}

			exchangeSubscription = exchangeService.SubscribeToStreamingNotifications(validFolders.Select(x => x.Id),
				EventType.Created, EventType.Deleted, EventType.Moved, EventType.Modified);

			exchangeConnection.AddSubscription(exchangeSubscription);
			canReconnectExchangeConnection = true;
			exchangeConnection.Open();
		}

		private void SetupExchangeNotificationsQueue()
		{
			if (!useConversations)
			{
				return;
			}

			exchangeSubscriptionsEventsTimer = new Timer() { Interval = 2000 };
			exchangeSubscriptionsEventsTimer.Start();
			exchangeSubscriptionsEventsTimer.Tick += NotificationQueueProcess;
		}

		private void PutExchangeNotificationsIntoQueue(object o, NotificationEventArgs e)
		{
			if (!useConversations)
			{
				return;
			}

			var events = e.Events //все уведомления почтового сервера
				.Where(x => x is ItemEvent)//которые относятся к письмам
				.Select(x => ((ItemEvent)x).ItemId);

			if (!events.Any())
			{
				return;
			}

			var response = exchangeService.BindToItems(
				events,
				new PropertySet(
					BasePropertySet.IdOnly,
					ItemSchema.ConversationId));

			var exchangeSubscriptionsProcessedItems = new HashSet<string>();

			foreach (var ev in response)
			{
				if (
					!(ev.Item is null) &&
					!(ev.Item.Id is null) &&
					!string.IsNullOrEmpty(ev.Item.Id.UniqueId) &&
					!(ev.Item.ConversationId is null) &&
					!string.IsNullOrEmpty(ev.Item.ConversationId.UniqueId) &&
					conversated.ContainsKey(ev.Item.ConversationId.UniqueId) &&//только интересующие нас conversationIds
					!exchangeSubscriptionsProcessedItems.Contains(ev.Item.Id.UniqueId)//чтобы повторно не обрабатывать события с одинаковыми ItemId
					)
				{
					exchangeSubscriptionsProcessedItems.Add(ev.Item.Id.UniqueId);//чтобы повторно не обрабатывать события с одинаковыми ItemId
					exchangeSubscriptionsEvents.Enqueue(ev.Item.ConversationId.UniqueId);
				}
			}
		}

		private void NotificationQueueProcess(object o, EventArgs e)
		{
			if (!useConversations)
			{
				return;
			}

			var currentConversationIds = new HashSet<string>();//чтобы один conversationId обрабатывать только 1 раз за цикл опроса очереди

			while (exchangeSubscriptionsEvents.TryDequeue(out string convId))
			{
				if (!string.IsNullOrEmpty(convId) && conversated.ContainsKey(convId))
				{
					currentConversationIds.Add(convId);
				}
			}

			foreach (var convId in currentConversationIds)
			{
				var items = conversated[convId];//variantlistitems, связанные с данным conversationId

				foreach (var item in items)
				{
					item.SetConversationOccasions(exchangeService, validFolders);//запрашиваем и устанавливаем заново все бееседы

					if (variantList.SelectedItems.Contains(item))//если выбран данный variantlistitem
					{
						ShowConversations(item);

						if (item.IndexedConversations.ContainsKey(convId))//ищем ноду в дереве, которую нужно раскрыть
						{
							var conversationIndex = item.IndexedConversations[convId];
							conversationTree.Nodes[conversationIndex].Expand();
						}
					}
				}
			}
		}
		#endregion

		#region Sign
		private void UpdateSignDocumentPanel()
		{
			if (InvokeRequired)
			{
				BeginInvoke((MethodInvoker)(UpdateSignDocumentPanel));
				return;
			}
			try
			{
				if (splitContainerDocumentSign.Panel2Collapsed)
				{
					splitContainerDocumentSign.Panel2Collapsed = false;
					signDocumentPanel_MinSizeChanged(signDocumentPanel.MinWidth);
				}
			}
			catch (Exception ex)
			{
				splitContainerDocumentSign.Panel2Collapsed = true;

				Data.Env.WriteToLog(ex);
				ErrorShower.OnShowError(null, ex.Message, "");
			}
		}

		private void ClearSignDocumentPanel()
		{
			if (InvokeRequired)
			{
				BeginInvoke((MethodInvoker)(ClearSignDocumentPanel));
				return;
			}
			splitContainerDocumentSign.Panel2Collapsed = true;
			signDocumentPanel.ClearPanel();
		}
		#endregion

		#region DocImageProperties
		/// <summary>
		/// Значение Value скролинга относительно Max value (100% - 1, 0% - 0)
		/// </summary>
		public double ActualImageVerticalScrollValue => docControlImageEditor.VerticalScrollValuePercent;

		/// <summary>
		/// Эффективная максимальная граница значения скролинга Value (min значение 0)
		/// </summary>
		public double ActualImageVerticalScrollMaxValue => docControlImageEditor.VerticalScrollActualMaximum;

		/// <summary>
		/// Значение Value скролинга относительно Max value (100% - 1, 0% - 0)
		/// </summary>
		public double ActualImageHorisontalScrollValue => docControlImageEditor.HorizontalScrollValuePercent;

		/// <summary>
		/// Эффективная максимальная граница значения скролинга Value (min значение 0)
		/// </summary>
		public double ActualImageHoriszontalScrollMaxValue => docControlImageEditor.HorizontalScrollActualMaximum;

		private void DocImageProperties()
		{
			if (DmiImageID <= 0)
				return;

			var selectedImages = variantList.SelectedItems;

			if (selectedImages is null || selectedImages.Count == 0)
			{
				return;
			}

			var selectedVariantList = (VariantListItem)selectedImages[0];

			var dialog = new PropertiesDialogs.PropertiesDocImageDialog(selectedVariantList);
			dialog.DialogEvent += PropertiesDocImageDialog_DialogEvent;
			dialog.Show();

			if (docControlImageEditor.ImageDisplayed && docControlImageEditor.ImageModelCurrent is ImageModel im && im.GetPageModelCurrent() is PageModel pm)
			{
				dialog.ResolutionX = (int)pm.DpiX;
				dialog.ResolutionY = (int)pm.DpiY;
				dialog.PixelHeight = pm.RectangleCrop.Height;
				dialog.PixelWigth = pm.RectangleCrop.Width;
				dialog.ColorType = $"{pm.PixelFormatOrigin}";
				dialog.FillCurrentPage();
			}
		}

		private void PropertiesDocImageDialog_DialogEvent(object source, DialogEventArgs e)
		{
			Focus();

			if (e.Dialog.DialogResult == DialogResult.OK)
			{
				RefreshDoc();
			}
		}
		#endregion

		#region Delete Part
		public void DeletePart()
		{
			if (true || !ImageDisplayed)//временно заглушка. потом решить, чем заменить
				return;

			string oldFileName = docControlImageEditor.ImageModelCurrent?.FileNameFull;// (pdfViewControl.ImageDisplayed ? pdfViewControl.FileName : imageShowControl.FileName);
			TmpFile tf = DocumentEnvironment.GetTmpFileByKey(FileName);

			if (tf != null)
			{
				string file = (DocumentID > 0 ? DocumentEnvironment.StringResources.GetString("SaveChangesDialog_Doc1") : DocumentEnvironment.StringResources.GetString("SaveChangesDialog_File1")).ToLower();
				MessageBox.Show(string.Format(StringResources.DocControl_CopyExists, file), StringResources.Warning);
				return;
			}

			if (DocumentEnvironment.TmpFilesContains(oldFileName))
			{
				tf = DocumentEnvironment.GetTmpFile(oldFileName);
				//if (tf.CurAct == Environment.ActionBefore.DelPart)
				//{
				//    if (!File.Exists(tf.TmpFullName))
				//        SaveToTmpCopy(oldFileName, tf.TmpFullName, IsPDFMode);
				if (tf != null)
					oldFileName = tf.TmpFullName;
				//}
			}

			Dialogs.SavePartDialog dialog;

			if (ContainSavePartDialog(oldFileName))
			{
				dialog = GetSavePartDialog(oldFileName);

				if (dialog != null && dialog.Delete)
				{
					dialog.BringToFront();
					return;
				}

				if (dialog != null)
					dialog.Close();
			}
		}

		/// <summary>
		/// сохраняет изменения
		/// </summary>
		/// <returns>true если удачная попытка</returns>
		public bool TestImage()//пока заглушка
		{
			return true;///////////////////////
		}

		public void TestImage(DocumentEnvironment.ActionBefore act)
		{
			lock (lockObj)
			{
				TestImage();
			}
		}
		#endregion

		#region Receiver
		/// <summary>
		/// Обработчик сообщений изменения изображения. (вс - вроде как не принимает никаких сообщений)
		/// </summary>
		/// <param name="receivedString"></param>
		private void GotImageChange(object o, MessageReceivedEventArgs<string> e)
		{
			try
			{
				string receivedString = e.Message;
				var match = Regex.Match(receivedString, @"^(?<code>\d+)(\|(?<archiv>\d+)?)?(\|(?<employee>\d+))?\|(?<type>[pisder])$", RegexOptions.IgnoreCase);

				if (!match.Success)
				{
					return;
				}

				string type = string.Empty;

				if (!int.TryParse(match.Groups["code"].Value, out int testImgId))
				{
					return;
				}

				int.TryParse(match.Groups["archiv"].Value, out int testArchivId);
				int.TryParse(match.Groups["employee"].Value, out int testEmployeeId);

				type = match.Groups["type"].Value;

				//обработать поворот в кэше
				//DocControlImageEditor.UpdateImageModelInCache(testImgId);//апдейт изображения в кэше

				// Если совпал идентифиатор сообщения
				// И совпал идентификатор архива ИЛИ сообщение по странице изображения
				if (testImgId == DmiImageID)// && docComponent != null && docComponent.serverInfo != null)
				{
					if (type == "p")
					{
						docControlImageEditor.VirtualRotateCurrentImageModelAsync(testImgId);
					}
					else if (type == "s")
					{
						//docControlImageEditor.ReloadStampsOnCurrentImageModelAfterReloadingImageModelIfItHasBeenChanged();
					}
					else if (type == "i")
					{
						var dm = new DocumentModel(new DocumentInitParameters(DocumentSource.DataBase, null)
						{
							DocumentID = DocumentEnvironment.DocImageData.GetDocID(testImgId)
						});

						var dmi = new DocumentModelItem(dm, testImgId, VariantType.Image)
						{
							CapturedPage = DmiCapturedPage
						};

						docControlImageEditor.UpdateImageModelInCacheAsync(dmi);
						StartWaitImageModelHasBeenUpdatedTask(10000);
					}
				}
				else
				{
					var dm = new DocumentModel(new DocumentInitParameters(DocumentSource.DataBase, null)
					{
						DocumentID = DocumentEnvironment.DocImageData.GetDocID(testImgId)
					});

					var dmi = new DocumentModelItem(dm, testImgId, VariantType.Image)
					{
						CapturedPage = DmiCapturedPage
					};

					docControlImageEditor.UpdateImageModelInCacheAsync(dmi);
					StartWaitImageModelHasBeenUpdatedTask(10000);
				}

				RedrawItemsWithNewUdpRecieverMessage(type, testImgId, testEmployeeId);
			}
			catch (Exception ex) 
			{
				Console.WriteLine($"{DateTime.Now} {ex}");
				Logger.WriteEx(ex);
			}
		}
		#endregion

		#region Reload
		/// <summary>
		/// перестраивает вариант-лист иконок
		/// </summary>
		public void RefreshDoc()
		{
			if (this.InvokeRequired)
			{
				Invoke(RefreshDoc);
				return;
			}

			if (Disposing || IsDisposed || documentModelCurrent is null)
			{
				return;
			}

			try
			{
				lock (lockObj)
				{
					variantList.Items.Clear();

					if (DocumentID > 0)
					{
						panelMain.Visible = true;

						using (Log.Logger.DurationMetter("RefreshDoc() ForceNavigate"))
						{
							if (browser.Url != null && browser.Url.AbsoluteUri != "about:blank")
							{
								browser.ForceNavigate("about:blank");
							}
						}

						subscribe = Guid.NewGuid();

						if (DmiImageID > -2)
						{
							try
							{
								using (Log.Logger.DurationMetter("RefreshDoc() ReloadIcons"))
								{
									BuildVariantListItems(documentModelCurrent);
								}
							}
							catch (Exception ex)
							{
								Data.Env.WriteToLog(ex);
							}
						}

						UpdateSignDocumentPanel();
					}
					else
					{
						splitContainerBrowser.Panel2Collapsed = true;
						splitContainerDocument.Panel2Collapsed = true;
						splitContainerWhole.Panel1Collapsed = true;
						panelMain.Visible = true;

						ClearSignDocumentPanel();
					}
				}
			}
			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex);
			}
		}

		private void SetupVariantListWithVariantListItems(List<VariantListItem> listOfVariantListItems, ListItem selecteditem)
		{
			lock (variantList)
			{
				if (listOfVariantListItems.Count > 0)
				{
					var items = new VariantListItem[listOfVariantListItems.Count];
					listOfVariantListItems.CopyTo(items);
					RecalcIconPlace(items);

					if (!IsDisposed || !Disposing)
						try
						{
							if (selecteditem != null && variantList.Items != null && variantList.Items.Contains(selecteditem))
							{
								selecteditem.Selected = true;
							}
							else if (variantList.Items.Count > 0)
							{
								variantList.Items[0].Selected = true;
							}
						}
						catch (Exception ex)
						{
							Data.Env.WriteToLog(ex);
						}
				}

				variantList.TileSize = GetVariantListTileSize();//измеряем все листайтемы с учётом доп. иконок, устанавливаем размер максимальной
			}
		}

		private void UpdateVariantListOnDocumentModel(DocumentModel dm, List<VariantListItem> listOfVariantListItems)
		{
			var canShowSplit = CanShowSplit();
			var items = dm.ItemsForView.Select(x => new VariantListItem(x, canShowSplit, exchangeService, validFolders)).ToList();
			listOfVariantListItems.AddRange(items);
		}

		private void BuildVariantListItems(DocumentModel dm)
		{
			if (dm is null || !dm.IsDBDocument)
			{
				return;
			}

			var dmiSelected = dm.ItemSelected;

			var listOfVariantListItems = new List<VariantListItem>();

			if (variantList.Items.Count > 0)
			{
				variantList.Items.Clear();
			}

			UpdateVariantListOnDocumentModel(dm, listOfVariantListItems);

			hasData = dm.HasData;
			HasDocLinks = dm.HasDocLinks;
			hasImage = dm.HasImages;

			if (!hasImage)
			{
				docControlImageEditor.LoadEmptyAsync();
			}

			splitContainerWhole.Panel1Collapsed = false;

			VariantListItem selecteditem;

			if (listOfVariantListItems.Any())
			{
				dmiSelected ??= dm.ItemsForView.FirstOrDefault(x => x.IsSelected);

				var selected = listOfVariantListItems.FirstOrDefault(
					x => dmiSelected is not null && 
					x.DocumentModelItemParent is DocumentModelItem dmi && 
					dmi.VariantType == dmiSelected.VariantType && 
					dmi.ID == dmiSelected.ID);
				var main = listOfVariantListItems.FirstOrDefault(x => x.IsMainImage);
				var data = listOfVariantListItems.FirstOrDefault(x => x.IsData);

				selecteditem = selected ?? main ?? data ?? listOfVariantListItems.FirstOrDefault();
				selecteditem.Selected = true;
			}
			else
			{
				selecteditem = null;
				ClearDoc();
			}

			if (showWebPanel && hasData)
			{
				ShowHTMLDoc();
			}

			//собираем айдишники бесед изображений, по которым были беседы и айдишники изображений,
			//по которым бесед не было для настройки обработки пуш-уведомлений почты
			SetupConversatedDictionary(listOfVariantListItems);

			//собираем итоговый variantlist из элементов
			SetupVariantListWithVariantListItems(listOfVariantListItems, selecteditem);
		}

		/// <summary>
		///   пересортировка иконок отображения документа
		/// </summary>
		private void RecalcIconPlace(VariantListItem[] items)
		{
			var printed = new ArrayList();
			int eformindex = -1;
			int _1cindex = -1;

			if (items is null)
			{
				if (variantList.Items.Count < 2)
					return;
				items = new VariantListItem[variantList.Items.Count];
				variantList.Items.CopyTo(items, 0);
				variantList.Items.Clear();
			}
			else
				switch (items.Length)
				{
					case 0:
						return;
					case 1:
						variantList.Items.Add(items[0]);
						return;
				}

			for (int i = 0; i < items.Length; i++)
			{
				if (items[i].Printed)
					printed.Add(i);
				switch (items[i].Type)
				{
					case VariantType.Data:
						eformindex = i;
						break;
					case VariantType.ScalaConnect:
					case VariantType.ICMRConnect:
					case VariantType.ICConnect:
						if (_1cindex == -1)
							_1cindex = i;
						break;
				}
			}

			if (eformindex > -1 && _1cindex > -1)
				if (eformindex > _1cindex)
				{
					VariantListItem ci = items[eformindex];
					for (int k = eformindex; k > _1cindex; k--)
					{
						items[k] = items[k - 1];
						if (printed.Contains(k - 1))
						{
							printed.Remove(k - 1);
							printed.Add(k);
						}
					}
					items[_1cindex] = ci;
					eformindex = _1cindex;
					_1cindex += 1;
				}

			if (_1cindex > -1 || eformindex > -1 && printed.Count > 0)
			{
				int index = eformindex;
				if (index == -1)
					index = _1cindex - 1;
				for (int j = printed.Count - 1; j >= 0; j--)
				{
					if ((int)printed[j] < index)
					{
						MoveUp((int)printed[j], index, items);
						index--;
					}
					else if ((int)printed[j] > _1cindex && _1cindex > -1)
					{
						MoveDown((int)printed[j], _1cindex, items);
						_1cindex++;
					}
				}
			}
			else if (printed.Count < items.Length && printed.Count > 0)
			{
				int index = items.Length - 1;
				for (int j = printed.Count - 1; j >= 0; j--)
				{
					if ((int)printed[j] == index)
						index--;
					else if ((int)printed[j] < index)
					{
						MoveUp((int)printed[j], index, items);
						index--;
					}
				}
			}

			variantList.Items.AddRange(items);
		}

		/// <summary>
		///   передвижение элемента массива вниз
		/// </summary>
		/// <param name="startIndex"> элемент массива, который перемещается </param>
		/// <param name="endIndex"> место куда перемещается </param>
		/// <param name="items"> массив элементов </param>
		private static void MoveDown(int startIndex, int endIndex, VariantListItem[] items)
		{
			VariantListItem ci = items[startIndex];

			for (int k = startIndex; k > endIndex; k--)
			{
				items[k] = items[k - 1];
			}

			items[endIndex] = ci;
		}

		/// <summary>
		///   передвижение элемента массива вверх
		/// </summary>
		/// <param name="startIndex"> элемент массива, который перемещается </param>
		/// <param name="endIndex"> место куда перемещается </param>
		/// <param name="items"> массив элементов </param>
		private static void MoveUp(int startIndex, int endIndex, VariantListItem[] items)
		{
			VariantListItem ci = items[startIndex];
			for (int k = startIndex; k < endIndex; k++)
			{
				items[k] = items[k + 1];
			}
			items[endIndex] = ci;
		}

		public void ReloadTran(bool force)
		{
			if (force)
			{
				if (transTimer != null)
				{
					transTimer.Stop();
					transTimer.Elapsed -= transTimer_Elapsed;
					transTimer = null;
				}
				transactionControl.SetDocumentIdAndLoadTransactionsTaskRun(DocumentID);
			}
			else
			{
				if (transTimer == null)
				{
					transTimer = new System.Timers.Timer();
				}
				else
				{
					transTimer.Stop();
					transTimer.Elapsed -= transTimer_Elapsed;
				}
				transTimer.Elapsed += transTimer_Elapsed;
				transTimer.AutoReset = false;
				transTimer.Interval = transTimerInterval;
				transTimer.Start();
			}
		}
		#endregion

		#region Print
		private AutoResetEvent syncPrintEForm = new AutoResetEvent(true);

		private void printDialog_Browser_DialogEvent(object source, DialogEventArgs e)
		{
			var dialog = e.Dialog as DocPrintDialog;

			if (dialog != null && (dialog.DialogResult == DialogResult.OK && dialog.WebMode))
			{
				Action<List<PrinterObjectClass>, int, short> switchPrintEform = StartSwitchPrintEform;

				if (dialog.PrinterObjectsList != null)
				{
					switchPrintEform.BeginInvoke(dialog.PrinterObjectsList, dialog.DocID, dialog.CopiesCount, FinishSwitchPrintEform, switchPrintEform);
				}
			}
		}

		private void FinishSwitchPrintEform(IAsyncResult ar)
		{
			try
			{
				var res = (Action<List<PrinterObjectClass>, int, short>)ar.AsyncState;
				res.EndInvoke(ar);
			}
			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex);
			}
		}

		private void StartSwitchPrintEform(List<PrinterObjectClass> printerObject, int printID, short copiesCount)
		{
			foreach (PrinterObjectClass po in printerObject)
			{
				GC.Collect();
				Console.WriteLine("{0}: printing form {1}", DateTime.Now.ToString("HH:mm:ss fff"), po.TypeID);
				if (po.PrintType != 1)
					syncPrintEForm.WaitOne(30000, false);
				if (InvokeRequired)
					Invoke(new Data.Action<int, string, int, int, short, short>(SwitchPrintEform),
						   new object[] { po.PrintType, po.URL, printID, po.TypeID, po.PaperSize, copiesCount });
				else
					SwitchPrintEform(po.PrintType, po.URL, printID, po.TypeID, po.PaperSize, copiesCount);
			}
		}

		private void SwitchPrintEform(int printTypeID, string url, int docID, int printID, short paperSize, short copiesCount)
		{
			switch (printTypeID)
			{
				case 0:
					StartPrintEformWithOrientation(printTypeID, url, docID, printID, paperSize, copiesCount);
					break;
				case 2:
				case 3:
					StartPrintEForm(PrintUrl(url, docID, printID, true), printTypeID, paperSize, copiesCount);
					break;
				case 1:
					if (url.StartsWith("http"))
					{
						StartPrintEformWithOrientation(printTypeID, url, docID, printID, paperSize, copiesCount);
					}
					else
					{
						try
						{
							Console.WriteLine("{0}: Report print start", DateTime.Now.ToString("HH:mm:ss fff"));
							DocumentEnvironment.Report.PrintReport(Dialogs.DocPrintDialog.Printer, url, docID, printID,
														   paperSize, copiesCount);
							Console.WriteLine("{0}: Report print end", DateTime.Now.ToString("HH:mm:ss fff"));
						}
						catch (Exception ex)
						{
							if (ex != null)
							{
								Console.WriteLine(ex.Message);
								Data.Env.WriteToLog(ex);
							}
						}
					}
					break;
			}
		}

		private void StartPrintEformWithOrientation(int printTypeID, string url, int docID, int printID, short paperSize, short copiesCount)
		{
			string printurl = PrintUrl(url, docID, printID, false);
			try
			{
				var webClient = new WebClient { Credentials = CredentialCache.DefaultCredentials };
				byte[] ret = webClient.DownloadData(printurl + "&orientation=1");
				string orient = Encoding.Default.GetString(ret);
				printTypeID = orient.Trim().ToLower() == "landscape" ? 3 : 2;
			}
			catch (Exception ex)
			{
				printTypeID = 2;
				Data.Env.WriteToLog(ex, "Нет автоориентации у печатной формы  документа " + docID.ToString());
			}
			StartPrintEForm(PrintUrl(url, docID, printID, true), printTypeID, paperSize, copiesCount);
		}

		internal static string PrintUrl(string url, int docID, int printID, bool full)
		{
			string retVal = url;
			if (full)
				if (retVal.IndexOf("?") > 0)
					retVal = retVal.Replace("?",
											"?docviewprint=" + docID.ToString() + "&docviewtypeid=" + printID.ToString() +
											"&");
				else
					retVal += "?docviewprint=" + docID.ToString() + "&docviewtypeid=" + printID.ToString();

			return retVal.EndsWith("=") ? retVal + docID.ToString() : retVal + "&id=" + docID.ToString();
		}

		private void StartPrintEForm(string url, int printTypeID, short paperSize, short copiesCount)
		{
			Console.WriteLine("{0}: print e-form started", DateTime.Now.ToString("HH:mm:ss fff"));
			if (printBrowser == null)
				RestoreBrowser();
			try
			{
				printBrowser.Tag = new Classes.Tag { TypeID = printTypeID, PaperSize = paperSize, CopiesCount = copiesCount };
				printBrowser.DocumentCompleted += printBrowser_DocumentCompleted;
				printBrowser.SelfNavigate = true;
				printBrowser.Url = new Uri(url);
			}
			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex);
			}
		}

		private void printBrowser_DocumentCompleted(object sender, WebBrowserDocumentCompletedEventArgs e)
		{
			var printbrowser = sender as ExtendedBrowserControl;
			if (printbrowser != null)
			{
				printbrowser.DocumentCompleted -= printBrowser_DocumentCompleted;
				if (printbrowser.Tag is Classes.Tag)
				{
					Classes.Tag tag = (Classes.Tag)printbrowser.Tag;
					Console.WriteLine("{0}: print orintation {1}", DateTime.Now.ToString("HH:mm:ss fff"), tag.TypeID);
					printbrowser.Print(Dialogs.DocPrintDialog.Printer, DocumentEnvironment.ShowHelpString + "printtemplate" + ((tag.TypeID == 3) ? "landscape" : "") +
								  ".html" + ((tag.CopiesCount > 1) ? ("?numcopies=" + tag.CopiesCount.ToString()) : ""));
					
					//Application.DoEvents();
					ConsoleLogger.DoEventsConsoled("DocControll", "printBrowser_DocumentCompleted", ref depth);
					
					try
					{
						if (printbrowser.Version.Major < 7)
						{
							Controls.Remove(printbrowser);
							if (printbrowser == printBrowser)
								printBrowser = null;
							//printbrowser.DocumentCompleted -= printBrowser_DocumentCompleted;
							printbrowser.Dispose();
							printbrowser = null;
						}
					}
					catch (Exception ex)
					{
						Data.Env.WriteToLog(ex);
					}
					Console.WriteLine("{0}: releace event", DateTime.Now.ToString("HH:mm:ss fff"));
					try
					{
						if (syncPrintEForm != null)
							syncPrintEForm.Set();
					}
					catch (Exception ex)
					{
						Data.Env.WriteToLog(ex);
					}
					Console.WriteLine("{0}: set event", DateTime.Now.ToString("HH:mm:ss fff"));
				}
				else
				{
					printbrowser.Print(Dialogs.DocPrintDialog.Printer, DocumentEnvironment.ShowHelpString + "printtemplate.html");
					syncPrintEForm.Set();
					try
					{
						if (printbrowser.Version.Major < 7)
						{
							Controls.Remove(printbrowser);
							if (printbrowser == printBrowser)
								printBrowser = null;
							//printbrowser.DocumentCompleted -= printBrowser_DocumentCompleted;
							printbrowser.Dispose();
							printbrowser = null;
						}
					}
					catch (Exception ex)
					{
						Data.Env.WriteToLog(ex);
					}
				}
			}
		}

		private void printDialog_Multi_DialogEvent(object source, DialogEventArgs e)
		{
			var dialog = e.Dialog as Dialogs.DocPrintDialog;

			if (dialog != null && dialog.DialogResult == DialogResult.OK)
			{
				var ht = new Hashtable();
			
				if (dialog.WebMode)
				{
					if (dialog.PrinterObjectsList != null)
					{
						ht.Add(dialog.DocTypeID, dialog.PrinterObjectsList);
					}
				}
				
				PrintDocument(dialog.DocumentModel, dialog.PrintImage, dialog.PrintOnlyMain, dialog.PrintEForm, ref ht,
							  dialog.CopiesCount);
				ht.Clear();
			}
		}
		#endregion

		#region Save Part Dialog
		public static bool ContainSavePartDialog(string fileName)
		{
			if (savePartTable == null)
				return false;

			bool result = false;
			for (int i = 0; i < savePartTable.Count && !result; i++)
				if (savePartTable[i].Key == fileName)
					result = true;

			return result;
		}

		public static void RemoveSavePartDialog(string fileName)
		{
			if (savePartTable == null)
				return;

			for (int i = savePartTable.Count - 1; i > -1; i--)
				if (savePartTable[i].Key == fileName)
					savePartTable.RemoveAt(i);
		}

		public static Dialogs.SavePartDialog GetSavePartDialog(string fileName)
		{
			if (savePartTable == null)
				return null;

			return (from t in savePartTable where t.Key == fileName select t.Value).FirstOrDefault();
		}
		#endregion

		#region Delete doc item
		private void DelDocItem_DialogEvent(object source, DialogEventArgs e)
		{
			if (e.Dialog.DialogResult != DialogResult.Yes)
				return;

			if (e.Dialog is MessageForm mf)
			{
				int imageId = (int)mf.Tag;
				var extension = DocumentEnvironment.DocImageData.GetStandardExtensionName(ImageFileFormat.Tiff);
				string filename = GetFile(imageId, $".{extension}", out ServerInfo serverInfo);
				var isDeleted = DocumentEnvironment.DocImageData.Delete(imageId);

				if (!string.IsNullOrEmpty(filename))
				{
					string tmpFileName = Path.GetTempFileName();

					File.Copy(filename, tmpFileName, true);

					if (isDeleted)
						UndoRedoStackRemoveImageFromDoc(DocumentID, imageId, serverInfo, tmpFileName, extension);// pdfViewControl.ImageDisplayed ? ImageToSendOld.PDFName : ImageToSendOld.TIFName);
				}
			}

			RefreshDoc();
		}

		private string GetFile(int imageId, string extension, out ServerInfo serverInfo)
		{
			string filename = "";
			serverInfo = null;

			List<int> servers = DocumentEnvironment.DocImageData.GetLocalDocImageServers(imageId, DocumentEnvironment.GetLocalServersString());

			foreach (int t in servers)
			{
				serverInfo = DocumentEnvironment.GetLocalServer(t);
				filename = Path.Combine(serverInfo.Path, DocumentEnvironment.GetFileNameFromID(imageId)) + extension;

				if (File.Exists(filename))
					break;
				filename = "";
			}

			return filename;
		}

		/// <summary>
		/// Формирование команды Undo RemoveImageFromDoc
		/// </summary>
		/// <param name="documentId"></param>
		/// <param name="imageId"></param>
		/// <param name="server"></param>
		/// <param name="tmpFileName"> Копия оригинального файла</param>
		/// <param name="imageType"></param>
		/// <param name="image"></param>
		private void UndoRedoStackRemoveImageFromDoc(int documentId, int imageId, ServerInfo server, string tmpFileName, string imageType)
		{
			Func<object[], bool> delegate1 = AddImageToDoc;
			Func<object[], bool> delegate2 = RemoveImageFromDoc;

			var undoText = DocumentEnvironment.StringResources.GetString("MainForm.REDOAddImageToDoc");
			var redoText = DocumentEnvironment.StringResources.GetString("MainForm.UNDOAddImageToDoc");

			DocumentEnvironment.UndoredoStack.Add("RemoveImageFromDoc", "RemoveImageFromDoc", undoText, redoText, null, new object[] { documentId, delegate1, delegate2, imageId, server, tmpFileName, imageType }, 0);
		}

		/// <summary>
		/// UNDO DocImage Delete
		/// </summary>
		/// <param name="o"></param>
		/// <returns></returns>
		private bool AddImageToDoc(object[] o)
		{
			int documentId = (int)o[0];
			int addImageId = (int)o[3];
			var server = (ServerInfo)o[4];
			string tmpFileNameRedo = (string)o[5];
			string imageType = (string)o[6];

			RefreshDoc();

			return false;
		}

		/// <summary>
		/// REDO DocImage Delete
		/// </summary>
		/// <param name="o"></param>
		/// <returns></returns>
		private bool RemoveImageFromDoc(object[] o)
		{
			int imageId = (int)o[4];
			string tmpFileNameUndo = (string)o[8];

			// Сохранение копии файла
			string tmpFileNameUndoTmp = Path.GetTempFileName();
			File.Copy(tmpFileNameUndo, tmpFileNameUndoTmp, true);

			var isDeleted = DocumentEnvironment.DocImageData.Delete(imageId);

			RefreshDoc();

			return isDeleted;
		}

		private void DelEformItem_DialogEvent(object source, DialogEventArgs e)
		{
			if (e.Dialog.DialogResult != DialogResult.Yes)
				return;
			var mf = e.Dialog as MessageForm;
			if (mf == null || !(mf.Tag is int))
				return;

			var docID = (int)mf.Tag;
			SendRight sendRight;
			int delType = 0;
			var deletedImages = new ArrayList();
			if (hasImage)
				for (int i = 0; i < variantList.Items.Count; i++)
				{
					var item = variantList.Items[i] as VariantListItem;
					if (item == null)
						continue;
					if (item.Printed)
					{
						switch (delType)
						{
							case 0:
								delType = 2;
								break;
							case 1:
								delType = 3;
								break;
						}
						deletedImages.Add(item.ID);
					}
					else
						switch (item.Type)
						{
							case VariantType.MainImageOriginal:
							case VariantType.MainImage:
							case VariantType.ImageOriginal:
							case VariantType.Image:
								switch (delType)
								{
									case 0:
										delType = 1;
										break;
									case 3:
										delType = 3;
										break;
								}
								break;
						}
				}
			if (delType == 2)
			{
				if ((new MessageForm(DocumentEnvironment.StringResources.GetString("DocControl_DelEformItem_DialogEvent_Message1"),
						DocumentEnvironment.StringResources.GetString("Warning"), MessageBoxButtons.YesNo)).ShowDialog() == DialogResult.Yes)
				{
					// 28960 Запрет повторного вызова sp_DeleteDoc
					Data.Repository.IDocumentRepository documentRepository = new Data.Repository.DocumentRepository();
					if (documentRepository.DeleteDoc(-1, docID, true))
					{
						ClearDoc();
						sendRight = DocumentEnvironment.DocData.GetSendRightForDBDocument(DocumentID);
						OnDocChanged(this, new Components.DocumentSavedEventArgs(documentModelCurrent, SendRight, 0));
					}
				}
				return;
			}
			if (delType == 0)
			{
				Data.Repository.IDocumentRepository documentRepository = new Data.Repository.DocumentRepository();
				if (documentRepository.DeleteDoc(-1, docID, true))
				{
					ClearDoc();
					sendRight = DocumentEnvironment.DocData.GetSendRightForDBDocument(DocumentID);
					OnDocChanged(this, new Components.DocumentSavedEventArgs(documentModelCurrent, SendRight, 0));
				}
				return;
			}
			if (DocumentEnvironment.DocDataData.Delete(docID))
			{
				if (hasImage)
					RefreshDoc();
				else
					ClearDoc();

				sendRight = DocumentEnvironment.DocData.GetSendRightForDBDocument(DocumentID);
				OnDocChanged(this, new Components.DocumentSavedEventArgs(documentModelCurrent, SendRight, 0));
			}
		}
		#endregion

		#region Web
		private void WebShow()
		{
			if (DocumentID > 0 && hasImage && (hasData || addEForm))
			{
				ReDrowIcon();

				if (DmiImageID != 0)
					ShowDataPanel(true);
				else
					splitContainerDocument.Panel1Collapsed = true;

				if (showWebPanel)
					ShowHTMLDoc();
				else
					splitContainerDocument.Panel2Collapsed = true;
			}
		}

		private void ShowHTMLDoc()
		{
			Log.Logger.EnterMethod(this, "ShowHTMLDoc()");
			string url = null;
			canPrintEForm = false;
			CursorSleep();

			hasData = DocumentEnvironment.DocDataData.IsDataPresent(DocumentID);
			if (hasData)
				addEForm = false;
			if (!showWebPanel)
				docComponent = new Components.DocControlComponent();

			// код типа документа
			int docTypeID = DocumentEnvironment.DocData.GetDocIntField(DocumentEnvironment.DocData.DocTypeIDField, DocumentID, -1);
			if (docTypeID > -1)
			{
				canPrintEForm = DocumentEnvironment.PrintData.CanPrintEForm(docTypeID);
				url = DocumentEnvironment.DocTypeData.GetField(DocumentEnvironment.DocTypeData.URLField, docTypeID).ToString();
			}
			else
				canPrintEForm = false;

			if (string.IsNullOrEmpty(url))
				url = DocumentEnvironment.SettingsURLString;

			try
			{
				try
				{
					url = url.IndexOf("id=") > 0
							  ? url.Replace("id=",
											"id=" + DocumentID.ToString() + "&docview=" +
											((subscribe != Guid.Empty) ? (subscribe.ToString()) : "1"))
							  : (url + ((url.IndexOf("?") > 0) ? "&" : "?") + "id=" + DocumentID.ToString() + "&docview=" +
								 ((subscribe != Guid.Empty) ? (subscribe.ToString()) : "1"));
				}
				catch
				{
					url = url.IndexOf("id=") > 0
							  ? url.Replace("id=", "id=" + DocumentID.ToString() + "&docview=" + (IsMain ? "1" : "2"))
							  : (url + ((url.IndexOf("?") > 0) ? "&" : "?") + "id=" + DocumentID.ToString() + "&docview=" +
								 (IsMain ? "1" : "2"));
				}

				if (!showWebPanel || !hasImage)
					url += "&NoSign=1";
				ShowDataPanel(true);

				if (browser.Url == null || browser.Url.AbsoluteUri != url)
				{
					browser.NavigateTo(new Uri(url));
				}

				OnVarListIndexChange(this);
			}
			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex);
				ErrorShower.OnShowError(this, ex.Message, "Ошибка отображения");
			}
			finally
			{
				Log.Logger.LeaveMethod(this, "ShowHTMLDoc() url = " + (url == null ? "null" : url));
			}
		}

		private bool CanShowSplit()
		{
			return showWebPanel && hasImage && (hasData || addEForm);
		}

		private void ReDrowIcon()
		{
			CursorSleep();
			VariantListItem eform = null;
			variantList.SuspendLayout();

			for (int i = 0; i < variantList.Items.Count; i++)
			{
				if (variantList.Items[i] is VariantListItem item)
				{
					switch (item.Type)
					{
						case VariantType.Image:
							item.ImageIndex = !CanShowSplit() ? (int)VariantType.Image : 12;
							break;
						case VariantType.ImageOriginal:
							item.ImageIndex = !CanShowSplit() ? (item.IsPDF ? 19 : (int)VariantType.ImageOriginal) : (int)VariantType.Data;
							break;
						case VariantType.MainImage:
							item.ImageIndex = !CanShowSplit() ? (int)VariantType.MainImage : 13;
							break;
						case VariantType.MainImageOriginal:
							item.ImageIndex = !CanShowSplit() ? (item.IsPDF ? 20 : (int)VariantType.MainImageOriginal) : 14;
							break;
						case VariantType.Data:
							eform = item;
							break;
					}
				}
			}

			variantList.ResumeLayout();

			if ((!showWebPanel && (hasData || addEForm)) || !hasImage)
			{
				var item = new VariantListItem(DocumentID, VariantType.Data, DocumentEnvironment.StringResources.GetString("EForm")) { ImageIndex = (int)VariantType.Data };
				variantList.Items.Add(item);
			}
			else if (!(eform is null))
			{
				int index = -1;

				if (eform.Selected)
				{
					index = eform.Index > 0 ? eform.Index - 1 : 0;
				}

				variantList.Items.Remove(eform);

				if (index > -1 && variantList.Items.Count > 0)
				{
					variantList.Items[index].Selected = true;
				}
			}

			//пересоздаём наборы айди бесед и айди изображений, по которым бесед не было
			var variantListItems = variantList.Items.Cast<VariantListItem>();
			SetupConversatedDictionary(variantListItems);

			RecalcIconPlace(null);
			CursorWake();
		}

		private void ReinitBrowser(object sender, EventArgs args)
		{
			var resources = new ComponentResourceManager(typeof(DocControl));
			browser.Dispose();
			browser = null;
			browser = new ExtendedBrowserControl();
			SuspendLayout();
			browser.AllowWebBrowserDrop = false;
			browser.ContextMenuStrip = this.contextMenuStripBrowser;
			resources.ApplyResources(this.browser, "browser");
			browser.EnableInternalReloader = true;
			browser.IsWebBrowserContextMenuEnabled = false;
			browser.Name = "browser";
			browser.SelfNavigate = false;
			browser.DocumentCompleted += browser_DocumentCompleted;
			browser.SelfNavigate = false;
			browser.WBWantsToClose += ReinitBrowser;
			browser.Url = new Uri("about:blank");
			splitContainerBrowser.Panel1.Controls.Clear();
			splitContainerBrowser.Panel1.Controls.Add(this.browser);
			ResumeLayout();
		}
		#endregion
		private void DocControl_Load(object sender, EventArgs e)
		{
			if (!DesignerDetector.IsComponentInDesignMode(this))
			{
				try
				{
					if (splitContainerWhole.Height > 50)
						splitContainerWhole.SplitterDistance = DocumentEnvironment.Layout.LoadIntOption("SpliterImagePlace", splitContainerWhole.SplitterDistance);
					if (!splitContainerDocument.Visible || splitContainerDocument.Height > 50)
						splitContainerDocument.SplitterDistance = DocumentEnvironment.Layout.LoadIntOption("SpliterDataPlace", splitContainerDocument.SplitterDistance);
					if (!splitContainerBrowser.Visible || splitContainerBrowser.Height > 50)
						splitContainerBrowser.SplitterDistance = DocumentEnvironment.Layout.LoadIntOption("SplitterExportPlace", splitContainerBrowser.SplitterDistance);
				}
				catch (Exception ex)
				{
					Data.Env.WriteToLog(ex);
				}
			}
		}

		private void DocControl_KeyUp(object sender, KeyEventArgs e)
		{
			switch (e.KeyData)
			{
				case Keys.Control | Keys.Left:
					if (variantList.Items.Count > 0)
					{
						if (variantList.SelectedIndices.Count > 0)
						{
							if (variantList.SelectedIndices[0] > 0)
								variantList.Items[variantList.SelectedIndices[0] - 1].Selected = true;
						}
						else
							variantList.Items[0].Selected = true;
					}
					break;
				case Keys.Control | Keys.Right:
					if (variantList.Items.Count > 0)
					{
						if (variantList.SelectedIndices.Count > 0)
						{
							if (variantList.SelectedIndices[0] < variantList.Items.Count)
								variantList.Items[variantList.SelectedIndices[0] + 1].Selected = true;

						}
						else
							variantList.Items[0].Selected = true;
					}
					break;
			}
		}

		private void DocControl_HandleDestroyed(object sender, EventArgs e)
		{
			DocumentEnvironment.Settings.Save();
		}

		private void faxWatcher_Created(object sender, FileSystemEventArgs e)
		{
			faxWatcher.Created -= faxWatcher_Created;
			faxWatcher.Renamed -= faxWatcher_Renamed;
		}

		private void faxWatcher_Renamed(object sender, RenamedEventArgs e)
		{
			faxWatcher.Created -= faxWatcher_Created;
			faxWatcher.Renamed -= faxWatcher_Renamed;
		}

		private void webTimer_Elapsed(object sender, ElapsedEventArgs e)
		{
			if (Disposing || IsDisposed)
				return;
			webTimer.Elapsed -= webTimer_Elapsed;
			webTimer.Stop();
			BrowserRefresh();
		}

		private void transTimer_Elapsed(object sender, ElapsedEventArgs e)
		{
			if (Disposing || IsDisposed)
				return;
			var timer1 = sender as System.Timers.Timer;
			if (timer1 != null)
			{
				timer1.Elapsed -= transTimer_Elapsed;
				timer1.Stop();
				if (timer1.Equals(transTimer))
					transTimer = null;
			}
			if (!InvokeRequired)
				transactionControl.SetDocumentIdAndLoadTransactionsTaskRun(DocumentID);
			else
				BeginInvoke(new ElapsedEventHandler(transTimer_Elapsed), new[] { sender, e });
		}

		private delegate void BrowserRefreshDelegate(bool force);

		private void toolStripMenuItemRefresh_Click(object sender, EventArgs e)
		{
			DocumentEnvironment.OnNeedRefresh(this.FindForm(), EventArgs.Empty);
		}

		private void toolStripMenuItemText_Click(object sender, EventArgs e)
		{
		}

		private void toolStripMenuItemProperties_Click(object sender, EventArgs e)
		{
			browser.ShowPropertiesDialog();
		}

		private void contextMenuStripBrowser_Opening(object sender, CancelEventArgs e)
		{
			if (browser.Document != null)
			{
				if (browser.IsCommandEnable(NativeMethods.OLECMDID.OLECMDID_COPY))
				{
					ToolStripMenuItemCut.Visible = true;
					ToolStripMenuItemCut.Enabled = false;
					ToolStripMenuItemCopy.Visible = true;
					ToolStripMenuItemCopy.Enabled = true;
					ToolStripMenuItemPaste.Visible = true;
					ToolStripMenuItemPaste.Enabled = false;
				}
				else
				{
					ToolStripMenuItemCut.Visible = false;
					ToolStripMenuItemCut.Enabled = false;
					ToolStripMenuItemCopy.Visible = false;
					ToolStripMenuItemCopy.Enabled = false;
					ToolStripMenuItemPaste.Visible = false;
					ToolStripMenuItemPaste.Enabled = false;
				}
				ToolStripMenuItemSelectAll.Visible = true;
				ToolStripMenuItemSelectAll.Enabled = true;
			}
			else
			{
				ToolStripMenuItemCut.Visible = false;
				ToolStripMenuItemCut.Enabled = false;
				ToolStripMenuItemCopy.Visible = false;
				ToolStripMenuItemCopy.Enabled = false;
				ToolStripMenuItemPaste.Visible = false;
				ToolStripMenuItemPaste.Enabled = false;
				ToolStripMenuItemSelectAll.Visible = false;
				ToolStripMenuItemSelectAll.Enabled = false;
			}
		}

		private void ToolStripMenuItemCopy_Click(object sender, EventArgs e)
		{
			if (browser.Document != null)
			{
				browser.ExecCopy();
			}
		}

		private void ToolStripMenuItemSelectAll_Click(object sender, EventArgs e)
		{
			if (browser.Document != null)
			{
				browser.Document.ExecCommand("SelectAll", false, null);
			}
		}

		public void RefreshLinks()
		{
			if (!DocumentEnvironment.IsConnectedDocs)
				return;
			HasDocLinks = DocumentEnvironment.DocLinksData.HasLinks(DocumentID);
		}

		public void ShowProperties(bool showfilename)
		{
			var dial = new PropertiesDialogs.PropertiesImageDialog(docControlImageEditor.ImageModelCurrent, !showfilename);
			dial.Owner = FindForm();
			dial.Show();
		}

		public string GetImageType() => ImageModelCurrent is null ? "" : ImageModelCurrent.GetExtension();

		private bool externalSave = false;

		[DefaultValue(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
		public bool ExternalSave
		{
			get { return externalSave; }
			set { externalSave = true; }
		}

		#region dragdrop
		private void PrestartDragDropFromVariantList(Control control, int page = 0)
		{
			if (variantList is ListView listView && listView.SelectedItems.Count == 1 && listView.SelectedItems[0] is VariantListItem item && item.IsImage)
			{
				var documents = new DocumentsCollection(DocumentSource.DataBase);
				var doc = new DocumentModel(new DocumentInitParameters(documentModelCurrent));
				documents.Documents.Add(doc);
				DocumentModelItem dmi;

				if (item.IsMainImage)
				{
					dmi = new DocumentModelItem(doc, DmiImageID, item.Type) { IsSelected = true, IsMainImage = true };
				}
				else
				{
					dmi = new DocumentModelItem(doc, DmiImageID, item.Type) { IsSelected = true, };

					var images = new ListViewItem[listView.Items.Count];
					listView.Items.CopyTo(images, 0);
					
					var notMainImagesSorted = images
						.Where(x => x is VariantListItem vli && vli.IsImage && !vli.IsMainImage)
						.Cast<VariantListItem>()
						.OrderBy(x => x.CreateTime)
						.ToList(); //упорядочиваем по дате создания
					
					var imageIndex = notMainImagesSorted.IndexOf(item) + 1; //индекс в списке, упорядоченном по дате создания, нумерация с 1
					dmi.ImageIndex = imageIndex;
				}

				dmi.CapturedPage = page;
				doc.AddItem(dmi);

				DragDropper.DragDropper.PrestartDragDrop(new DraggedData(control, documents));
			}
		}
		#endregion
	}

	public enum LetterOpenType
	{
		Webcontrol,
		Outlook,
		InternetBrowser,
	}

	public enum AdditionalIconsArrangement
	{
		AloneIcon,
		Vertical,
		Horizontal,
	}
}