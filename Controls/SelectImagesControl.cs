using Kesco.Lib.Win.Data.DALC.Documents;
using Kesco.Lib.Win.Document.Classes;
using Kesco.Lib.Win.Document.Components;
using Kesco.Lib.Win.Document.Dialogs;
using Kesco.Lib.Win.Document.Extentions;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;

using Timer = System.Windows.Forms.Timer;

namespace Kesco.Lib.Win.Document.Controls
{
	/// <summary>
	/// дерево для отображения, выбора к отправке и выбора для редактирования изображений документов. 
	/// изменяет свойства элементов коллекции SynchronizedObservableCollectionOfCollections и реагирует на изменения по уведомлениям от коллекции
	/// </summary>
	public class SelectImagesControl : UserControl
	{
		#region fields
		private static readonly bool useSeparateSelectAndCheck = false;//если хотим, чтобы галка на ноде не приводила к её выделению и загрузке изображения (но тогда "прыгает" выделение)
		private readonly ComponentResourceManager resources = new ComponentResourceManager(typeof(SelectImagesControl));
		private readonly Pen borderPen;
		private readonly int basicMarginSize;
		private readonly Color emptyBackColor;

		private readonly Microsoft.WindowsAPICodePack.Dialogs.CommonOpenFileDialog openFilesDialog =
			new Microsoft.WindowsAPICodePack.Dialogs.CommonOpenFileDialog() { IsFolderPicker = false, EnsureFileExists = true, Multiselect = true };

		private readonly TableLayoutPanel tableLayoutPanelDocsAndImages = new TableLayoutPanel();
		private readonly FlowLayoutPanel flowLayoutPanelHeader = new FlowLayoutPanel();
		private readonly Label headerLabel = new Label();
		private readonly TreeView3Checkers treeViewFiles = new TreeView3Checkers();
		private readonly Button buttonSortTreeFiles = new Button();
		private readonly Label attentionLabel = new Label();
		private readonly ToolTip toolTip = new ToolTip();

		private readonly SynchronizedObservableCollectionOfCollections<DocumentModelToSend> documents;
		private readonly SynchronizedCollection<DocumentModelToSend> rejectedDocuments = [];//документы, которые не прошли проверку
		private readonly SynchronizedCollection<DocumentModelToSend> acceptedDocuments = [];//документы, которые прошли проверку
		private readonly SendFromArchiveDialogImageEditor editor = null;

		private readonly SendType sendType;
		private readonly Timer selectTimer = new Timer() { Interval = 1000 };
		//private readonly Action<int> reportProcess;
		private readonly bool canAddFiles = false;

		private TreeViewEventArgs currentTreeViewEventArgs = null;
		private bool firstUpdate = true;
		private bool canPromptToAddDoc = true;
		private bool canSelectNode = true;//для разделения выделения ноды чеккером для отправки документа и выделения ноды для отображения в редакторе
		#endregion

		/// <summary>
		/// Событие выбора изображения для отправки из Архива
		/// </summary>
		public event NotifyOfSelectedImageEventHandler NotifyOfSelectedImage;

		/// <summary>
		/// Событие открытия документа
		/// </summary>
		public event SelectDocumentEventHandler AskToOpenDocumentInSubForm;

		/// <summary>
		/// ни одна нода не выделена
		/// </summary>
		public bool NoSelectedNodes => treeViewFiles.Nodes.Count == 0 || treeViewFiles.SelectedNode == null;

		/// <summary>
		/// дерево для отображения, выбора к отправке и выбора для редактирования изображений документов. 
		/// изменяет свойства элементов коллекции SynchronizedObservableCollectionOfCollections и реагирует на изменения по уведомлениям от коллекции
		/// </summary>
		/// <param name="documents">главная коллекция документов</param>
		/// <param name="sendType">тип отправки</param>
		/// <param name="editor">контрол редактора</param>
		/// <param name="emptyBackColor">цвет фона панелей</param>
		/// <param name="borderPen">линия для рамок</param>
		/// <param name="basicMarginSize">размер отступов</param>
		public SelectImagesControl(SynchronizedObservableCollectionOfCollections<DocumentModelToSend> documents, SendType sendType, SendFromArchiveDialogImageEditor editor,
			Color emptyBackColor, Pen borderPen = null, int basicMarginSize = -1)
		{
			this.documents = documents;
			this.sendType = sendType;
			this.borderPen = borderPen is null ? new Pen(Brushes.Gray, 1) : borderPen;
			this.basicMarginSize = basicMarginSize;
			this.emptyBackColor = emptyBackColor;
			this.canAddFiles = sendType == SendType.Email;
			this.editor = editor;
			this.selectTimer.Tick += NotifyOfSelectedNode;

			InitializeComponent();
			SetDocumentsNotifyDelegates();
		}

		#region public methods
		/// <summary>
		/// Обновляет дерево отображения документов для отправки на основании применения параметров отправки
		/// </summary>
		/// <param name="imagesToSendSaveParameters">перечисление параметров отправки</param>
		[Obsolete]
		public void UpdateDocumentsWithImagesToSendSaveParameters(IEnumerable<ImageToSendSaveParameters> imagesToSendSaveParameters)
		{
			//HideTree(out Cursor currentCursor);
			//rejectedDocuments.Clear();

			//var addedDocs = new Dictionary<int, ProcessingDoc>();
			//var addedImages = new Dictionary<int, ImageToSendSaveParameters>();
			//var imagesToChange = new ConcurrentBag<ImageToSend>();

			//var task = Task.Factory.StartNew(() =>
			//{
			//	foreach (var itspts in imagesToSendSaveParameters)
			//	{
			//		int docID = DocumentEnvironment.DocImageData.GetDocID(itspts.ImageID);
			//		var sendRight = DocumentEnvironment.DocData.GetSendRightForDBDocument(docID);
			//		var newDoc = new ProcessingDoc(docID, sendRight);//создаём документ со всеми его изображениями

			//		foreach (var its in newDoc.ValidImages)
			//		{
			//			its.HaveToSend = false;
			//		}

			//		if (!CanAdd(sendRight))
			//		{
			//			var problem = sendType.HasFlag(SendType.Disk) ? TroubleType.NoDiskRule : TroubleType.NoEmailRule;
			//			newDoc.Trouble = problem;
			//			rejectedDocuments.Add(newDoc);
			//			continue;
			//		}

			//		if (!addedDocs.ContainsKey(docID))//если ещё не создали
			//		{
			//			addedDocs[docID] = newDoc;
			//		}

			//		if (addedDocs.ContainsKey(docID) && !addedImages.ContainsKey(itspts.ImageID))//только для проверенных документов и чтобы избежать повторной обработки
			//		{
			//			addedImages[itspts.ImageID] = itspts;
			//			var pd = addedDocs[docID];

			//			foreach (var its in pd.ValidImages)
			//			{
			//				if (its.ImageID == itspts.ImageID && its.DocID == docID)//изображение есть в сохранённых
			//				{
			//					its.HaveToSend = true;

			//					if (its.NeedToBeUpdatedWithParameters(itspts))//требует создания нового файла
			//					{
			//						imagesToChange.Add(its);
			//					}
			//				}
			//			}
			//		}
			//	}

			//	foreach (var doc in addedDocs.Values)//формируем documents
			//	{
			//		if (doc.HasValidImages)
			//		{
			//			acceptedDocuments.Add(doc);
			//		}
			//		else
			//		{
			//			doc.Trouble = TroubleType.HasNoValidImages;
			//			rejectedDocuments.Add(doc);
			//		}
			//	}
			//});

			//task.Wait();

			//MakeNewFilesForImagesToSendSafeThread(imagesToChange, reportProcess, 0);
		}

		/// <summary>
		/// Отмечает узел в дереве в соответствии с переданным объектом типа ImageToSend
		/// </summary>
		/// <param name="its"></param>
		public void SetSelectedNodeOnImageToSend(DocumentModelItemToSend its)
		{
			var node = its.NodeTag;
			treeViewFiles.SelectedNode = node;
			treeViewFiles.Focus();
		}

		/// <summary>
		/// Отмечает узел в дереве в соответствии с переданным объектом типа ImageToSend
		/// </summary>
		/// <param name="its"></param>
		public void SetSelectedNodeOnProcessingDoc(DocumentModelToSend pd)
		{
			var node = pd.NodeTag;
			treeViewFiles.SelectedNode = node;
			treeViewFiles.Focus();
		}

		/// <summary>
		/// Вызывает событие открытия документа на текущей выбранной ноде
		/// </summary>
		public void SelectCurrentDocument() => OnNotifyOfSelectedNode(treeViewFiles.SelectedNode);

		/// <summary>
		/// Добавление новых документов посредством перетаскивания
		/// </summary>
		/// <param name="o"></param>
		/// <param name="e">параметры перетаскиваемых документов</param>
		public void AddDroppedDocs(object o, DragEventArgs e)
		{
			var dcs = new DocumentsCollection(DocumentSource.FreeFolder);

			if (e.Data?.GetData(typeof(DocumentsCollection)) is DocumentsCollection dc && !dc.HaveBeenSendRejected)
			{
				dcs = dc;
			}
			else if (canAddFiles && (string[])e.Data.GetData(DataFormats.FileDrop) is string[] files)
			{
				foreach (var fi in files.Select(x => new FileInfo(x)).Where(y => y.Exists))
				{
					dcs.AddDocumentAsFile(fi.Name, fi.FullName, SendRight.CanAll);
				}			
			}

			if (dcs.Documents.Any())
			{
				UpdateDocumentsWithDocumentsCollection(dcs);
			}
		}

		/// <summary>
		/// Добавляет документы из переданной коллекции
		/// </summary>
		/// <param name="dcs"></param>
		public void UpdateDocumentsWithDocumentsCollection(DocumentsCollection dcs)
		{
			HideTree(out Cursor currentCursor);
			rejectedDocuments.Clear();
			acceptedDocuments.Clear();

			var addTask = Task.Factory.StartNew(() =>
			{
				foreach (var doc in dcs.Documents)
				{
					AddDoc(doc);
				}
			});

			Task.Factory.ContinueWhenAll([addTask], (_) =>
			{
				SafeInvoke(treeViewFiles, () =>
				{
					treeViewFiles.Visible = true;
					treeViewFiles.Focus();
				});

				ShowTree(currentCursor);
				ProcessAcceptionAndRejection();
			});
		}

		/// <summary>
		/// безопасно создаёт преобразованные файлы для коллекции <ImageToSend>
		/// </summary>
		/// <param name="imagesToChange">коллекция подлежащих преобразованию изображений</param>
		/// <param name="reportAllProcess">функция индикации результата преобразования</param>
		[Obsolete]
		public void MakeNewFilesForImagesToSendSafeThread(ConcurrentBag<DocumentModelItemToSend> imagesToChange, Action<int> reportAllProcess = null, int startProgress = 0)
		{
			//HideTree(out Cursor currentCursor);

			//var currentExecutionPercent = 100;
			//var n = imagesToChange.Count;
			//var accumPercent = startProgress;

			//void progress(int input)
			//{
			//	currentExecutionPercent = input;

			//	if (!(reportAllProcess is null))
			//	{
			//		reportAllProcess(accumPercent);
			//	}
			//}

			//var bagTakerTimer = new Timer()
			//{
			//	Interval = 100,
			//};

			//bagTakerTimer.Tick += (o, e) =>
			//{
			//	if (currentExecutionPercent != 100)
			//	{
			//		return;
			//	}

			//	if (!imagesToChange.IsEmpty && imagesToChange.TryTake(out DocumentModelItemToSend its))
			//	{
			//		accumPercent += (100 - startProgress) / n;
			//	}
			//	else
			//	{
			//		if (!(reportAllProcess is null))
			//		{
			//			reportAllProcess(100);
			//		}
			//		bagTakerTimer.Stop();
			//		bagTakerTimer.Dispose();

			//		ProcessAcceptionAndRejection();
			//		ShowTree(currentCursor);

			//		if (treeViewFiles.SelectedNode is TreeNode node)
			//		{
			//			if (node.Tag is DocumentModelItemToSend selected)
			//			{
			//				NotifyOfSelectedImage?.Invoke(this, new NotifyOfSelectedImageEventArgs(selected));
			//			}
			//			else if (node.Tag is DocumentModelToSend pd && pd.HasOnlyOneValidImage)
			//			{
			//				NotifyOfSelectedImage?.Invoke(this, new NotifyOfSelectedImageEventArgs(pd.TheOnlyImage));
			//			}
			//			else
			//			{
			//				NotifyOfSelectedImage?.Invoke(this, new NotifyOfSelectedImageEventArgs(null));
			//			}
			//		}
			//	}
			//};

			//bagTakerTimer.Start();
		}

		public void SortTree(object sender, EventArgs e) =>
			SafeInvoke(treeViewFiles, SortTree);
		#endregion

		#region common methods
		private void InitializeComponent()
		{
			this.tableLayoutPanelDocsAndImages.Name = "tableLayoutPanelDocsAndImages";
			this.tableLayoutPanelDocsAndImages.Dock = DockStyle.Fill;
			this.tableLayoutPanelDocsAndImages.Controls.Add(flowLayoutPanelHeader, 0, 0);
			this.tableLayoutPanelDocsAndImages.Controls.Add(attentionLabel, 0, 1);
			this.tableLayoutPanelDocsAndImages.Controls.Add(treeViewFiles, 0, 1);

			this.flowLayoutPanelHeader.AutoSize = true;
			this.flowLayoutPanelHeader.TabIndex = 2;
			this.flowLayoutPanelHeader.Controls.Add(headerLabel);
			this.flowLayoutPanelHeader.Controls.Add(buttonSortTreeFiles);

			this.headerLabel.AutoSize = true;
			this.headerLabel.Text = resources.GetString("List of documents");
			this.headerLabel.TextAlign = ContentAlignment.MiddleLeft;

			this.attentionLabel.Visible = false;
			this.attentionLabel.Dock = DockStyle.Fill;
			this.attentionLabel.Text = resources.GetString("Files are being uploaded, please wait...");
			this.attentionLabel.TextAlign = ContentAlignment.MiddleCenter;

			var buttonHeight = 21;

			this.treeViewFiles.Name = "treeViewFiles";
			this.treeViewFiles.TabIndex = 1;
			this.treeViewFiles.AutoSize = true;
			this.treeViewFiles.Dock = DockStyle.Fill;
			this.treeViewFiles.BorderStyle = BorderStyle.None;
			this.treeViewFiles.Scrollable = true;
			this.treeViewFiles.ShowLines = true;
			this.treeViewFiles.ShowPlusMinus = true;
			this.treeViewFiles.PartialBordering(borderPen);
			this.treeViewFiles.HideSelection = false;
			this.treeViewFiles.ShowNodeToolTips = true;
			this.treeViewFiles.ExpandCollapseOnDoubleClick = false;
			this.treeViewFiles.AllowDrop = true;
			this.treeViewFiles.BeforeSelect += CancelSelectNodeIfItHasBeenCheckedOrCannotProcess;
			this.treeViewFiles.AfterSelect += TryNotifyOfSelectedNode;
			this.treeViewFiles.AfterCheck += SetHaveToSendProperty;
			this.treeViewFiles.NodeMouseClick += PromptToRemoveDocOutOfTreeOrAddLinked;
			this.treeViewFiles.NodeMouseDoubleClick += OpenDocumentInSubForm;
			this.treeViewFiles.MouseUp += PromptToSearchNewDocsAndAddFilesFromComputer;
			this.treeViewFiles.DragOver += CheckDragDropData;
			this.treeViewFiles.DragDrop += AddDroppedDocs;
			this.treeViewFiles.AfterExpand += CollapseDifferentNodes;

			this.buttonSortTreeFiles.Name = "buttonSortTreeFiles";
			this.buttonSortTreeFiles.FlatStyle = FlatStyle.Popup;
			this.buttonSortTreeFiles.Visible = false;
			this.buttonSortTreeFiles.Margin = new Padding();
			this.buttonSortTreeFiles.Image = new Bitmap(new MemoryStream((byte[])resources.GetObject("az")));
			this.buttonSortTreeFiles.ImageAlign = ContentAlignment.MiddleCenter;
			this.buttonSortTreeFiles.Click += SortTree;
			this.toolTip.SetToolTip(buttonSortTreeFiles, resources.GetString("Sort Tree By DocNames"));
			this.buttonSortTreeFiles.Size = new Size(buttonHeight, buttonHeight);

			this.Name = "selectImagesControl";
			this.Controls.Add(this.tableLayoutPanelDocsAndImages);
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

		private void HideTree(out Cursor cursor)
		{
			var currentCursor = Cursors.Default;

			SafeInvoke(treeViewFiles, () => treeViewFiles.Visible = false);
			SafeInvoke(attentionLabel, () => attentionLabel.Visible = true);

			SafeInvoke(this, () =>
			{
				currentCursor = Cursor.Current;
				Cursor.Current = Cursors.WaitCursor;
			});

			cursor = currentCursor;
		}

		private void ShowTree(Cursor cursor)
		{
			SafeInvoke(attentionLabel, () => attentionLabel.Visible = false);
			SafeInvoke(treeViewFiles, () => treeViewFiles.Visible = true);
			SafeInvoke(this, () => Cursor.Current = cursor);
		}

		private void SelectThisNodeOrChild(TreeNode node)
		{
			if (node.Tag is DocumentModelToSend pd && pd.ValidImages.FirstOrDefault(t => t.HaveToSend) is DocumentModelItemToSend its && its.NodeTag is TreeNode childNode)
			{
				treeViewFiles.SelectedNode = childNode;//если нода документа и у него есть выбранное изображение, то выделяем его ноду
			}
			else
			{
				treeViewFiles.SelectedNode = node;
			}
		}

		private void SortTree()
		{
			if (treeViewFiles.Nodes.Count > 0)
			{
				treeViewFiles.Sort();
				canSelectNode = true;
				SelectThisNodeOrChild(treeViewFiles.Nodes[0]);
				firstUpdate = false;
				treeViewFiles.Sorted = false;
				SafeInvoke(buttonSortTreeFiles, () => buttonSortTreeFiles.Visible = false);
			}
		}

		private void SetDocumentsNotifyDelegates()
		{
			this.documents.CollectionChanged += (o, e) =>
			{
				SafeInvoke(treeViewFiles, () => UpdateTreeWithChangedDocCollection(e));
				SafeInvoke(this, () => 
				{
					if (e.Action == NotifyCollectionChangedAction.Add)
					{
						buttonSortTreeFiles.Visible = documents.Count > 1;
					}
				});
			};

			this.documents.CollectionItemCollectionItemPropertyChanged += (o, e) =>
			{
				var property = e.CollectionItemPropertyChangedEventArgs.PropertyChangedEventArgs.PropertyName;
				var isCustomNameProperty = property == $"{DocumentModelItemToSend.PropertyType.CustomFileToSendName}";
				var isUseAutoNameProperty = property == $"{DocumentModelItemToSend.PropertyType.UseAutoFileToSendName}";

				if (isCustomNameProperty || isUseAutoNameProperty)
				{
					return; //не нужно обновлять дерево, если меняется имя файла 
				}

				SafeInvoke(treeViewFiles, () => UpdateTreeWithChangedImageToSendProperty(e));
			};
		}
		#endregion

		#region AddAndRemove
		private void NotifyAboutNotAddedDocs()
		{
			if (rejectedDocuments.Any())
			{
				SafeInvoke(treeViewFiles, () =>
				{
					var treeLocation = treeViewFiles.PointToScreen(treeViewFiles.Location);

					var rd = new RejectedDocumentsNotifyDialog(rejectedDocuments.ToList(), emptyBackColor, borderPen, basicMarginSize, treeLocation)
					{
						TopMost = true
					};
					
					rd.OpenRejectedDocument += (o, e) => AskToOpenDocumentInSubForm(this, e);
					rejectedDocuments.Clear();
				});
			}
		}

		private bool CanAdd(SendRight sr)
		{
			var res = false;

			if (sendType.HasFlag(SendType.Disk))
			{
				res = sr.HasFlag(SendRight.CanDownload);
			}
			else if (sendType.HasFlag(SendType.Email))
			{
				res = sr.HasFlag(SendRight.CanEmail);
			}

			return res;
		}

		private bool AddDoc(DocumentModel dm)
		{
			if (!TheDocIsNew(documents, dm, out DocumentModelToSend existingDoc))
			{
				existingDoc.Trouble = TroubleType.HasAlreadyBeenAdded;
				rejectedDocuments.Add(existingDoc);
			}
			else if (TheDocIsNew(acceptedDocuments, dm, out _) || TheDocIsNew(rejectedDocuments, dm, out _))
			{
				if (!dm.HasBeenTuned)
				{
					var selectedID = dm.ItemSelected is DocumentModelItemBase si ? si.ID : 0;

					dm.Tune();

					if (selectedID > 0 && dm.ItemsForView.FirstOrDefault(x => x.ID == selectedID) is DocumentModelItemBase siNew)
					{
						siNew.IsSelected = true;
					}
				}

				//var doc = new ProcessingDoc(docID, sendRight, imageID);
				var doc = new DocumentModelToSend(dm);

				var problem =
					!CanAdd(doc.SendRight) ?
						sendType.HasFlag(SendType.Disk) ? TroubleType.NoDiskRule : TroubleType.NoEmailRule :
					!doc.HasValidImages ? TroubleType.HasNoValidImages :
					TroubleType.NoTrouble;

				if (problem == TroubleType.NoTrouble)
				{
					acceptedDocuments.Add(doc);

					return true;
				}
				else
				{
					doc.Trouble = problem;
					rejectedDocuments.Add(doc);

					return false;
				}
			}

			return false;
		}

		private void AddAllAcceptedDocs()
		{
			if (acceptedDocuments.Any())
			{
				TreeNode currentSelectedNode = null;
				SafeInvoke(treeViewFiles, () => currentSelectedNode = treeViewFiles.SelectedNode);//Отмечаем текущий выделенный узел
				bool needToChose = true && !firstUpdate;//не делаем для самого первого добавления
				DocumentModelItemToSend chosenImg = null;

				HideTree(out Cursor currentCursor);

				var task = Task.Factory.StartNew(() =>
				{
					foreach (var doc in acceptedDocuments)
					{
						documents.Add(doc);

						if (needToChose && doc.HasValidImages && doc.ValidImages.Where(x => x.HaveToSend).FirstOrDefault() is DocumentModelItemToSend its)//ищем первый добавленный документ, у которого есть подлежащее отправке изображение и запоминаем это изображение
						{
							chosenImg = its;
							needToChose = false;
						}
					}
				});

				var tasks = new List<Task>() { task };

				var fin = Task.Factory.ContinueWhenAny(tasks.ToArray(), (__) =>
				{
					if (chosenImg is DocumentModelItemToSend its1)//если было запомнено изображение для выделения узла, находим его узел и помечаем к выделению
					{
						currentSelectedNode = its1.NodeTag;
					}

					ShowTree(currentCursor);

					SafeInvoke(treeViewFiles, () =>
					{
						if (firstUpdate)//сортируем только при первом добавлении
						{
							SortTree();
						}
						else if (currentSelectedNode is TreeNode node) //если узел на изображении, то раскрываем родительский узел
						{
							if (node.Tag is DocumentModelItemToSend its2)
							{
								its2.ParentDocument.NodeTag.Expand();
							}

							canSelectNode = true;
							treeViewFiles.SelectedNode = currentSelectedNode;
						}

						treeViewFiles.Focus();
					});

					acceptedDocuments.Clear();
					firstUpdate = false;
				});
			}
		}

		private bool TheDocIsNew(IEnumerable<DocumentModelToSend> docCollection, DocumentModel dm, out DocumentModelToSend doc)
		{
			doc = null;

			if (docCollection is null || !docCollection.Any())
			{
				return true;
			}

			if (dm.IsDBDocument)
			{
				doc = docCollection.FirstOrDefault(x => x.DocumentID == dm.DocumentID);
			}
			else
			{
				doc = docCollection.FirstOrDefault(x => x.FileName == dm.FileName);
			}

			return doc is null;
		}

		private void PromptToRemoveDocOutOfTreeOrAddLinked(object o, TreeNodeMouseClickEventArgs e)
		{
			if (e.Button == MouseButtons.Right)
			{
				treeViewFiles.SelectedNode = e.Node;

				if (e.Node.Tag is DocumentModelToSend pd)
				{
					var miRemove = new MenuItem { Text = $"{resources.GetString("Remove from sending")} {pd.DocumentName}" };
					miRemove.Click += (__, ___) => documents.Remove(pd);

					var startDialogPosition = treeViewFiles.PointToScreen(treeViewFiles.Location).Plus(e.Location);
					var miLinkedDocsSearch = new MenuItem { Text = $"{resources.GetString("Look for linked to")} {pd.DocumentName}" };
					miLinkedDocsSearch.Click += (o1, e1) => SearchLinkedDocuments(pd.DocumentID, startDialogPosition);

					var miCopyDocName = new MenuItem { Text = resources.GetString("Copy The Document Name") };
					miCopyDocName.Click += (__, ___) =>
					{
						Clipboard.Clear();
						Clipboard.SetText(pd.DocumentName);
					};

					var cm = new ContextMenu(new MenuItem[] { miRemove, miLinkedDocsSearch, miCopyDocName });
					cm.Show(treeViewFiles, new Point(e.X, e.Y + treeViewFiles.ItemHeight));
				}

				canPromptToAddDoc = false;
			}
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

					UpdateDocumentsWithDocumentsCollection(dcs);
				}
			}
		}

		private void PromptToSearchNewDocsAndAddFilesFromComputer(object _, MouseEventArgs e)
		{
			if (canPromptToAddDoc && e.Button == MouseButtons.Right)
			{
				var miSearch = new MenuItem { Text = resources.GetString("Add documents") };
				miSearch.Click += SelectSearchOptions;

				var cm = new ContextMenu(new MenuItem[] { miSearch });

				if (canAddFiles)
				{
					var miAddFiles = new MenuItem { Text = resources.GetString("Add files") };
					miAddFiles.Click += AddFilesFromComputer;
					cm.MenuItems.Add(miAddFiles);
				}

				cm.Show(treeViewFiles, new Point(e.X, e.Y + treeViewFiles.ItemHeight));
			}

			canPromptToAddDoc = true;
		}

		private void CheckDragDropData(object _, DragEventArgs e)
		{
			if (
				e.Data?.GetData(typeof(DocumentsCollection)) is DocumentsCollection dcs &&//есть документы для добавления
				dcs.Documents.Any()//данные непустые
				||
				canAddFiles && (string[])e.Data.GetData(DataFormats.FileDrop) is string[] files &&
				files.Select(x => new FileInfo(x).Exists).Any()//в данных есть пути к существующим файлам
				)
			{
				e.Effect = DragDropEffects.Move;
			}
			else
			{
				e.Effect = DragDropEffects.None;
			}
		}

		private void ProcessAcceptionAndRejection()
		{
			if (acceptedDocuments.Any())
			{
				AddAllAcceptedDocs();
			}

			if (rejectedDocuments.Any())
			{
				NotifyAboutNotAddedDocs();
			}
		}
		#endregion

		#region Search Docs
		private void SearchLinkedDocuments(int docId, Point startDialogPosition)
		{
			var sendRight = DocumentEnvironment.DocData.GetSendRightForDBDocument(docId);
			var ldatsd = new LinkedDocumentsSelectDialog(
				docId, sendRight, emptyBackColor, borderPen, basicMarginSize, startDialogPosition) 	{ TopMost = true };
			
			ldatsd.OpenLinkedDocument += AskToOpenDocumentInSubForm;
			ldatsd.SelectLinkedDocuments += (o, e) => UpdateDocumentsWithDocumentsCollection(e.DCS);
			this.OpenFormAsPseudoModalDialog(ldatsd);
		}

		public void SelectSearchOptions(object _, EventArgs __)
		{
			var doc = new XmlDocument();
			XmlElement elOptions = doc.CreateElement("Options");
			XmlElement elOption = doc.CreateElement("Option");
			elOption.SetAttribute("name", "Image.NoSign.НеДСП");
			elOption.SetAttribute("fixed", "true");
			elOptions.AppendChild(elOption);

			Search.SearchOptionsDialog searchOptionsDialog = new Search.SearchOptionsDialog(
				elOptions.OuterXml.Clone() as string,
				Search.SearchOptionsDialog.EnabledFeatures.Clear | Search.SearchOptionsDialog.EnabledFeatures.Search);

			searchOptionsDialog.DialogEvent += StartDocumentsSearch;
			this.OpenFormAsPseudoModalDialog(searchOptionsDialog);
		}

		private void StartDocumentsSearch(object source, DialogEventArgs e)
		{
			if (e.Dialog.DialogResult == DialogResult.OK && source is Search.SearchOptionsDialog dialog)
			{
				string xml = dialog.GetXML();

				if (!string.IsNullOrWhiteSpace(xml))
				{
					var selectDocUniversalDialog = new Select.SelectDocUniversalDialog(
						DocumentEnvironment.DocData.GetFoundDocsIDQuery(Data.DALC.Documents.Search.SearchOptionsHandler.GetSQL(xml), true),
						0, dialog.GetXML(), true, true);

					selectDocUniversalDialog.ResultEvent += SelectFoundDocuments;
					this.OpenFormAsPseudoModalDialog(selectDocUniversalDialog);
				}
			}
		}

		private void SelectFoundDocuments(object o, DialogResultEvent e)
		{
			switch (e.Result)
			{
				case DialogResult.OK:
					if (e.Params.Length == 1 && e.Params[0] is DocumentsCollection dcs)
					{
						UpdateDocumentsWithDocumentsCollection(dcs);
					}
					break;
				case DialogResult.Retry:
					if (e.Params.Length == 3 && e.Params[0] is int && e.Params[2] is string)
					{
						var searchDialog = new Search.SearchOptionsDialog(
							e.Params[2].ToString(),
							Search.SearchOptionsDialog.EnabledFeatures.Clear | Search.SearchOptionsDialog.EnabledFeatures.Search);

						searchDialog.DialogEvent += StartDocumentsSearch;
						this.OpenFormAsPseudoModalDialog(searchDialog);
					}
					break;
			}
		}
		#endregion

		#region Tree
		private void OpenDocumentInSubForm(object _, TreeNodeMouseClickEventArgs e) => OpenDocumentInSubForm(e.Node);

		private void OpenDocumentInSubForm(TreeNode node)
		{
			if (node.Tag is DocumentModelItemToSend its && its.DocumentID > 0 && its.ID > 0)
			{
				AskToOpenDocumentInSubForm?.Invoke(this, new SelectDocumentEventArgs(its.DocumentID, its.SendRight, its.ID));
			}
			else if (node.Tag is DocumentModelToSend pd && pd.HasOnlyOneValidImage && pd.TheOnlyImage is DocumentModelItemToSend its1)
			{
				AskToOpenDocumentInSubForm?.Invoke(this, new SelectDocumentEventArgs(its1.DocumentID, its1.SendRight, its1.ID));
			}
		}

		private void CollapseDifferentNodes(object _, TreeViewEventArgs e)
		{
			if (e.Action == TreeViewAction.Expand)
			{
				var currentNode = e.Node;

				if (currentNode.Level == 0)
				{
					foreach (TreeNode node in treeViewFiles.Nodes)
					{
						if (node != currentNode)
						{
							node.Collapse();
						}
					}
				}
			}
		}

		private void SetHaveToSendProperty(object _, TreeViewEventArgs e)
		{
			canSelectNode = !useSeparateSelectAndCheck;//чтобы разделить выбор ноды чеккером для отправки изображения и выбор ноды для отображения в редакторе  
			var node = e.Node;
			var check = GetNodeChecked(node);

			if (node.Tag is DocumentModelItemToSend its && its.HaveToSend != check)
			{
				its.HaveToSend = check;
			}
			else if (node.Tag is DocumentModelToSend pd && pd.HasOnlyOneValidImage && pd.TheOnlyImage is DocumentModelItemToSend its1)
			{
				its1.HaveToSend = check;
			}
			else if (node.Tag is DocumentModelToSend pd1 && !pd1.HasOnlyOneValidImage)
			{
				node.Text = BuildDocNodeText(pd1);
				node.ToolTipText = node.Text;
			}
		}

		private void NotifyOfSelectedNode(object _, EventArgs e)
		{
			selectTimer.Stop();
			canSelectNode = true;

			if (!(currentTreeViewEventArgs is null))
			{
				OnNotifyOfSelectedNode(null, currentTreeViewEventArgs);
				treeViewFiles.Focus();
			}
		}

		private void CancelSelectNodeIfItHasBeenCheckedOrCannotProcess(object o, TreeViewCancelEventArgs e)
		{
			if (!canSelectNode)
			{
				e.Cancel = true;
				canSelectNode = true;
			}
		}

		private void TryNotifyOfSelectedNode(object o, TreeViewEventArgs e)
		{
			OnNotifyOfSelectedNode(null, null);
			currentTreeViewEventArgs = e;
			selectTimer.Stop();
			selectTimer.Start();
		}

		private void OnNotifyOfSelectedNode(object _, TreeViewEventArgs e)
		{
			var currentCursor = Cursor;
			Cursor = Cursors.WaitCursor;
			OnNotifyOfSelectedNode(e?.Node);
			Cursor = currentCursor;
		}

		private void OnNotifyOfSelectedNode(TreeNode node)
		{
			if (!(node is null))
			{
				if (node.Tag is DocumentModelItemToSend its)
				{
					NotifyOfSelectedImage?.Invoke(this, new NotifyOfSelectedImageEventArgs(its));
				}
				else if (node.Tag is DocumentModelToSend pd && pd.HasOnlyOneValidImage && pd.TheOnlyImage is DocumentModelItemToSend its1)
				{
					NotifyOfSelectedImage?.Invoke(this, new NotifyOfSelectedImageEventArgs(its1));
				}
				else
				{
					NotifyOfSelectedImage?.Invoke(this, new NotifyOfSelectedImageEventArgs(null));
				}
			}
		}

		private void CancelSelectDocNode(object _, TreeViewCancelEventArgs e)
		{
			if (e.Node.Level == 0)
			{
				e.Cancel = true;
			}
		}

		private string GetPagesInfo(string chosenPagesAsString) => 
			string.IsNullOrEmpty(chosenPagesAsString) ? "; " : $"; {resources.GetString("Pages:")}{chosenPagesAsString}; ";

		private string BuildImageNodeText(DocumentModelItemToSend its)
		{
			var res = string.Empty;

			if (!(its is null))
			{
				var im = editor.GetImageModelFromCacheOrBuildIt(its, false);
				var extension = im is null ? its.GetOriginalExtension().ToUpper() : im.GetExtension().ToUpper();
				var mi = DocumentEnvironment.StringResources.GetString("MainImage");
				var name = its.IsNotFromDB ? string.Empty : $"{its.CreationTime:d} ";
				var pages = GetPagesInfo(its.ChosenPagesAsString);
				var size = its.GetFileSizeAsString();
				var type = its.IsMainImage ? $" {mi}" : string.Empty;

				res = $"{name}{extension}{pages}{size}{type}";
			}

			return res;
		}

		private void SetImageNodeChecked(TreeNode node, bool check)
		{
			if (node.Tag is DocumentModelItemToSend)
			{
				treeViewFiles.SetCheckedState(node, check ? TreeView3Checkers.CheckState.Checked : TreeView3Checkers.CheckState.Unchecked);
			}
		}

		private bool GetNodeChecked(TreeNode node) => treeViewFiles.GetCheckedState(node) == TreeView3Checkers.CheckState.Checked;

		private void UpdateImageNodeWithTag(TreeNode imageNode)//обновляет параметры ноды по тагу
		{
			if (!(treeViewFiles is null) && !treeViewFiles.IsDisposed && !(imageNode is null) && imageNode.Tag is DocumentModelItemToSend its)
			{
				imageNode.Text = BuildImageNodeText(its);
				imageNode.ToolTipText = imageNode.Text;
				SetImageNodeChecked(imageNode, its.HaveToSend);
			}
		}

		private string BuildDocNodeText(DocumentModelToSend pd)
		{
			string info = string.Empty;

			if (pd is null)
			{
				return info;
			}

			if (pd.HasOnlyOneValidImage)
			{
				var its = pd.TheOnlyImage;
				var im = editor.GetImageModelFromCacheOrBuildIt(its, false);
				var extension = im is null ? its.GetOriginalExtension().ToUpper() : im.GetExtension().ToUpper();
				var pages = GetPagesInfo(its.ChosenPagesAsString);
				var size = its.GetFileSizeAsString();

				info = $"{extension}{pages}{size}";
			}
			else
			{
				var haveToSendCount = pd.ValidImages.Where(x => x.HaveToSend).Count();
				info = $"({haveToSendCount}/{pd.ValidImages.Count()})";
			}

			return $"{pd.DocumentName} {info}";
		}

		private void UpdateDocNodeWithTag(TreeNode docNode)//обновляет ноду документа по тагу
		{
			if (!(treeViewFiles is null) && !treeViewFiles.IsDisposed && !(docNode is null) && docNode.Tag is DocumentModelToSend pd)
			{
				docNode.Text = BuildDocNodeText(pd);
				docNode.ToolTipText = docNode.Text;

				if (pd.HasOnlyOneValidImage)//не идём по нодам изображений, если изображение единственное
				{
					var newCheckState =
						pd.TheOnlyImage.HaveToSend ?
						TreeView3Checkers.CheckState.Checked :
						TreeView3Checkers.CheckState.Unchecked;

					var oldCheckState = treeViewFiles.GetCheckedState(docNode);

					if (oldCheckState != newCheckState)
					{
						treeViewFiles.SetCheckedState(docNode, newCheckState);
					}

					return;
				}

				HashSet<TreeNode> docNodesInitial = new HashSet<TreeNode>();//ноды изображений, которые уже есть в ноде документа

				foreach (var node in docNode.Nodes)
				{
					if (node is TreeNode tn)
					{
						docNodesInitial.Add(tn);
					}
				}

				TreeNode imageNode;

				foreach (var its in pd.ValidImages)
				{
					if (its.NodeTag is TreeNode node)//у изображения уже есть нода
					{
						imageNode = node;

						if (docNodesInitial.Contains(node))//и она уже субнода ноды документа
						{
							docNodesInitial.Remove(node);
						}
						else//невероятное событие, когда нода уже есть, но она не прикреплена к ноде документа
						{
							docNode.Nodes.Add(imageNode);
						}
					}
					else//нода ещё не была создана, то есть, документ новый
					{
						imageNode = new TreeNode { Tag = its };
						its.NodeTag = imageNode;
						docNode.Nodes.Add(imageNode);
					}

					SafeInvoke(treeViewFiles, () => UpdateImageNodeWithTag(imageNode));
				}

				foreach (var node in docNodesInitial)//"лишние" субноды ноды документа. по идее их не может быть
				{
					docNode.Nodes.Remove(node);
				}
			}
		}

		private void UpdateTreeWithChangedImageToSendProperty(NotifyCollectionItemCollectionItemPropertyChangedEventArgs e)//обновляет дерево по уведомлению об изменившемся свойстве
		{
			var doc = e.CollectionItem;
			var image = e.CollectionItemPropertyChangedEventArgs.CollectionItem;

			if (!(treeViewFiles is null) && !treeViewFiles.IsDisposed && doc is DocumentModelToSend pd && image is DocumentModelItemToSend its)
			{
				if (pd.HasOnlyOneValidImage)
				{
					if (pd.NodeTag is TreeNode node)
					{
						SafeInvoke(treeViewFiles, () => UpdateDocNodeWithTag(node));
					}
				}
				else
				{
					if (its.NodeTag is TreeNode node)
					{
						SafeInvoke(treeViewFiles, () => UpdateImageNodeWithTag(node));
					}
				}
			}
		}

		private void UpdateTreeWithChangedDocCollection(NotifyCollectionChangedEventArgs e)
		{
			if (treeViewFiles is null || treeViewFiles.IsDisposed)
			{
				return;
			}

			var action = e.Action;

			if (action == NotifyCollectionChangedAction.Add)
			{
				var pds = e.NewItems.Cast<DocumentModelToSend>().ToList();
				AddNodesOnProcessingDocsCollection(pds);
			}
			else if (action == NotifyCollectionChangedAction.Remove)
			{
				var pds = e.OldItems.Cast<DocumentModelToSend>().ToList();

				foreach (var pd in pds)
				{
					var node = pd.NodeTag;
					treeViewFiles.Nodes.Remove(node);
				}
			}
			else
			{
				treeViewFiles.Nodes.Clear();
				AddNodesOnProcessingDocsCollection(documents);
			}
		}

		private void AddNodesOnProcessingDocsCollection(IEnumerable<DocumentModelToSend> pds)
		{
			if (treeViewFiles is null || treeViewFiles.IsDisposed)
			{
				return;
			}

			foreach (var pd in pds)
			{
				var docNode = new TreeNode
				{
					Tag = pd,
					Text = BuildDocNodeText(pd),
					ToolTipText = pd.DocumentName,
				};
				treeViewFiles.Nodes.Add(docNode);
				pd.NodeTag = docNode;

				if (pd.HasOnlyOneValidImage)//не создаём ноды изображений, если изображение единственное
				{
					pd.TheOnlyImage.HaveToSend = true;
					pd.TheOnlyImage.NodeTag = docNode;

					SafeInvoke(treeViewFiles, () => UpdateDocNodeWithTag(docNode));
					break;
				}

				foreach (var its in pd.ValidImages)
				{
					var imageNode = new TreeNode { Tag = its };
					docNode.Nodes.Add(imageNode);
					its.NodeTag = imageNode;

					SafeInvoke(treeViewFiles, () => UpdateImageNodeWithTag(imageNode));
				}
			}
		}
		#endregion
	}

	/// <summary>
	/// Класс отображения файлов (документов без кода) для Архива
	/// </summary>
	public class FileRepresentation
	{
		private readonly string documentName;
		private readonly string fileName;

		public FileRepresentation(string documentName, string fileName)
		{
			this.documentName = RemoveExtension(documentName);
			this.fileName = fileName;
		}

		public string FileName => fileName;
		public string DocumentName => documentName;

		private string RemoveExtension(string fileName)
		{
			var fi = new FileInfo(fileName);
			var name = fi.Name;
			var ext = fi.Extension;
			
			return name.Substring(0, name.Length - ext.Length);
		}
	}
}