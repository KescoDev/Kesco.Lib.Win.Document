using Kesco.Lib.Win.Data.DALC.Documents;
using Kesco.Lib.Win.Document.Classes;
using Kesco.Lib.Win.Document.Components;
using Kesco.Lib.Win.Document.Dialogs;
using Kesco.Lib.Win.Document.DragDropper;

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Kesco.Lib.Win.Document.Controls
{
	/// <summary>
	/// контрол для управления лейблами файлов, подлежащих отправке
	/// </summary>
	class AttachmentsCollectionControl : FlexibleFlowLayoutPanel
	{
		private readonly ComponentResourceManager resources = new ComponentResourceManager(typeof(AttachmentsCollectionControl));
		private readonly SynchronizedObservableCollectionOfCollections<DocumentModelToSend> documents;//коллекция для обмена данными

		private readonly Microsoft.WindowsAPICodePack.Dialogs.CommonOpenFileDialog openFilesDialog =
			new Microsoft.WindowsAPICodePack.Dialogs.CommonOpenFileDialog() { IsFolderPicker = false, EnsureFileExists = true, Multiselect = true };

		private readonly Pen borderPen;
		private readonly Color emptyBackColor;
		private readonly Timer selectionCancelTimer;
		private readonly bool canAddFiles = false;
		private readonly SendFromArchiveDialogImageEditor editor = null;

		private bool autoSort = true;
		private bool selectionIsCancelled;

		/// <summary>
		/// Отсортированные отправляемые изображения
		/// </summary>
		public List<DocumentModelItemToSend> SortedImagesToSend => GetSortedImagesToSend().ToList();

		/// <summary>
		/// Событие оповещения о выборе подлежащего к отправке изображения
		/// </summary>
		public event NotifyOfSelectedImageEventHandler SelectImageToSend;

		/// <summary>
		/// Событие оповещения о перетаскивании документов в панель ссылок на файлы
		/// </summary>
		public event DragEventHandler AddDocumentsByDropping;

		/// <summary>
		/// контрол для управления лейблами файлов, подлежащих отправке
		/// </summary>
		/// <param name="documents">главная коллекция документов</param>
 		/// <param name="sendType">тип отправки</param>
		/// <param name="emptyBackColor">цвет фона панелей</param>
		/// <param name="minFlowLayoutPanelHeight">базовая высота панелей</param>
		/// <param name="borderPen">линия для рамок</param>
		/// <param name="basicMarginSize">размер отступов</param>
		public AttachmentsCollectionControl(
			SynchronizedObservableCollectionOfCollections<DocumentModelToSend> documents, SendType sendType, 
			SendFromArchiveDialogImageEditor editor,
			Color emptyBackColor, int minFlowLayoutPanelHeight, Pen borderPen, int basicMarginSize, int maxLinesCount) 
			: base(minFlowLayoutPanelHeight, basicMarginSize, maxLinesCount)
		{
			this.documents = documents;
			this.emptyBackColor = emptyBackColor;
			this.borderPen = borderPen;
			this.canAddFiles = sendType == SendType.Email;
			this.editor = editor;

			this.selectionCancelTimer = new Timer() { Interval = DragDropper.DragDropper.TimerDelay / 2 };
			this.selectionCancelTimer.Tick += CancelSelect;

			InitializeComponent();
			SetDocumentsNotifyDelegates();
		}

		#region Common methods
		private void InitializeComponent()
		{
			this.Name = "attachmentsCollectionControl";
			this.AllowDrop = true;
			this.DragOver += CheckForDragDrop;
			this.DragDrop += AddDocuments;
			this.DragDrop += MoveLabel;
			this.InnerFlowLayoutPanel.MouseClick += AddFreeFiles;

			this.InnerFlowLayoutPanel.Name = "flowLayoutPanelfilesToSend";
			this.InnerFlowLayoutPanel.BackColor = Color.Transparent;
		}

		private void SafeInvoke(Control control, Action action)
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

		private void SetDocumentsNotifyDelegates()
		{
			this.documents.CollectionChanged += AddRemoveDocuments; 
			this.documents.CollectionItemCollectionItemPropertyChanged += ResetLabelOnChangeProperty;
		}

		private void AddRemoveDocuments(object _, NotifyCollectionChangedEventArgs e)
		{
			if (e.Action == NotifyCollectionChangedAction.Add)
			{
				var items = e.NewItems;

				if (items is null)
				{
					return;
				}

				foreach (var item in items)
				{
					if (item is DocumentModelToSend pd)
					{
						foreach (var its in pd.ValidImages)
						{
							var label = its.LabelTag ?? MakeLabelOnImageToSend(its);

							if (its.HaveToSend) //если нужно добавить
							{
								InsertLabel(label);
							}
							else
							{
								RemoveLabel(label);
							}
						}
					}
				}
			}
			else if (e.Action == NotifyCollectionChangedAction.Remove)
			{
				var items = e.OldItems;

				if (items is null)
				{
					return;
				}

				foreach (var item in items)
				{
					if (item is DocumentModelToSend pd)
					{
						foreach (var its in pd.ValidImages)
						{
							var label = its.LabelTag;

							if (!(label is null))
							{
								RemoveLabel(label);
							}
						}
					}
				}
			}
		}

		private IEnumerable<DocumentModelItemToSend> GetSortedImagesToSend()
		{
			var enumerator = InnerFlowLayoutPanel.Controls.GetEnumerator();

			while (enumerator.MoveNext() && enumerator.Current is Label label && label.Tag is DocumentModelItemToSend its)
			{
				yield return its;
			}
		}

		private void ResetLabelOnChangeProperty(object _, NotifyCollectionItemCollectionItemPropertyChangedEventArgs e)
		{
			var item = e.CollectionItemPropertyChangedEventArgs.CollectionItem;

			if (!(item is DocumentModelItemToSend its))
			{
				return;
			}

			if (its.LabelTag is Label label)//уже есть лейбл, даже если он был ранее удалён из панели
			{
				var propertyName = e.CollectionItemPropertyChangedEventArgs.PropertyChangedEventArgs.PropertyName;
				
				var isCanBeSentProperty = propertyName == $"{DocumentModelItemToSend.PropertyType.HaveToSend}";

				if (isCanBeSentProperty) 
				{
					if (its.HaveToSend)
					{
						InsertLabel(label);
					}
					else 
					{
						RemoveLabel(label);
					}
				}
				else 
				{
					var isNameProperty = propertyName == $"{DocumentModelItemToSend.PropertyType.CustomFileToSendName}";
					var isUseAutoNameProperty = propertyName == $"{DocumentModelItemToSend.PropertyType.UseAutoFileToSendName}";
					var isSizeProperty = propertyName == $"{DocumentModelItemToSend.PropertyType.EditedFileSize}";
					var isJustNotified = propertyName == $"{DocumentModelItemToSend.PropertyType.JustToNotify}";

					if (isNameProperty || isUseAutoNameProperty || isSizeProperty || isJustNotified)
					{
						SafeInvoke(label, () =>
						{
							var oldText = label.Text;
							var im = editor.GetImageModelFromCacheOrBuildIt(its, false);
							var extension = im is null ? its.GetOriginalExtension().ToUpper() : im.GetExtension().ToUpper();
							label.Text = $"{its.BuildFileToSendName()}.{extension}({its.GetFileSizeAsString()}); ";
							label.Width = label.PreferredWidth;

							if (its.HaveToSend && autoSort && (isNameProperty || isUseAutoNameProperty))
							{
								RemoveLabel(label);
								InsertLabel(label);
							}
						});
					}
				}
			}
			else //лейбла ещё не создавали
			{
				var newLabel = MakeLabelOnImageToSend(its);

				if (its.HaveToSend) //если нужно добавить
				{
					InsertLabel(newLabel);
				}
			}
		}

		private void RemoveLabel(Label label)
		{
			SafeInvoke(InnerFlowLayoutPanel, () =>
			{
				var controls = InnerFlowLayoutPanel.Controls;

				if (controls.Contains(label))
				{
					controls.Remove(label);
				}
			});
		}

		private void InsertLabel(Label label)
		{
			SafeInvoke(InnerFlowLayoutPanel, () =>
			{
				var controls = InnerFlowLayoutPanel.Controls;

				if (controls.Contains(label))
				{
					return;
				}

				if (autoSort)
				{
					var changeIndex = controls.Count;

					foreach (var control in controls)
					{
						if (control is Label currentLabel && string.Compare(currentLabel.Text, label.Text) > 0)
						{
							changeIndex = controls.GetChildIndex(currentLabel);
							break;
						}
					}

					controls.Add(label);
					controls.SetChildIndex(label, changeIndex);
				}
				else
				{
					InnerFlowLayoutPanel.Controls.Add(label);
				}
			});
		}

		private void ColorizedOnMouseEnter(object o, EventArgs _)
		{
			if (o is Label control)
			{
				Cursor = Cursors.Hand;
				control.BackColor = SystemColors.GradientInactiveCaption;
			}
		}

		private void UncolorizedOnMouseLeave(object o, EventArgs _)
		{
			if (o is Label control)
			{
				Cursor = Cursors.Default;
				control.BackColor = SystemColors.Control;
			}
		}
		#endregion

		#region DragNdrop
		private void CheckForDragDrop(object _, DragEventArgs e)
		{
			if (
				(e.Data?.GetData(typeof(LabelIndexCollection)) is LabelIndexCollection ic &&//есть label для перемещения
				ic.Indexes.Count == 1 && ic.Indexes[0] >= 0) //данные непустые
				|| 
				e.Data?.GetData(typeof(DocumentsCollection)) is DocumentsCollection dcs &&//есть документы для добавления
				dcs.Documents.Any()//данные непустые
				||
				canAddFiles && (string[])e.Data.GetData(DataFormats.FileDrop) is string[] files &&
				files.Select(x => new FileInfo(x).Exists).Any()//в данных есть пути к существующим файлам
				)
			{
				e.Effect = DragDropEffects.Move;

				if (OuterScrollablePanel.VerticalScroll.Visible)
				{
					OuterScrollablePanel.AutoScrollPosition = OuterScrollablePanel.PointToClient(new Point(e.X, e.Y));
				}
			}
			else
			{
				e.Effect = DragDropEffects.None;
			}
		}

		private void MoveLabel(object o, DragEventArgs e)
		{
			if (
				e.Data?.GetData(typeof(LabelIndexCollection)) is LabelIndexCollection ic &&
				ic.Indexes.Count == 1 && ic.Indexes[0] >= 0 &&
				ic.Indexes[0] < InnerFlowLayoutPanel.Controls.Count 
				)
			{
				var sourceIndex = ic.Indexes[0];
				var source = InnerFlowLayoutPanel.Controls[sourceIndex];
				var dropPoint = InnerFlowLayoutPanel.PointToClient(new Point(e.X, e.Y));
				int targetIndex = GetControlIndexNextToPoint(InnerFlowLayoutPanel, dropPoint);

				if (source is Label && targetIndex != sourceIndex)
				{
					InnerFlowLayoutPanel.Controls.SetChildIndex(source, targetIndex);
					autoSort = false;

					if (OuterScrollablePanel.VerticalScroll.Visible)//скролим к объекту
					{
						OuterScrollablePanel.AutoScrollPosition = OuterScrollablePanel.PointToClient(new Point(e.X, e.Y));
					}
				}
			}
		}

		private int GetControlIndexNextToPoint(Panel panel, Point point)//поиск номера контрола в панели, перед которым точка
		{
			foreach (Control child in panel.Controls)
			{
				if (
					point.Y < child.Top - child.Margin.Top ||
					point.Y <= child.Bottom + child.Margin.Bottom && point.X <= child.Right + child.Margin.Right)
				{
					return panel.Controls.GetChildIndex(child);
				}
			}

			return panel.Controls.Count - 1;
		}

		private void AddDocuments(object o, DragEventArgs e)
		{
			if (
				e.Data?.GetData(typeof(DocumentsCollection)) is DocumentsCollection ||
				canAddFiles && (string[])e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Any()
				)
			{
				AddDocumentsByDropping?.Invoke(this, e);
			}
		}

		/// <summary>
		/// открытие файлов из папок на компьютере
		/// </summary>
		/// <param name="_"></param>
		/// <param name="__"></param>
		private void OpenFreeFiles(object _, EventArgs __)
		{
			if (canAddFiles && openFilesDialog.ShowDialog() == Microsoft.WindowsAPICodePack.Dialogs.CommonFileDialogResult.Ok)
			{
				var fis = openFilesDialog.FileNames.Select(x => new FileInfo(x)).Where(y => y.Exists);
				if (fis.Any())
				{
					var dcs = new DocumentsCollection(DocumentSource.FreeFolder);

					foreach (var fi in fis)
					{
						dcs.AddDocumentAsFile(fi.Name, fi.FullName, SendRight.CanEmail);
					}

					var dataObjects = new DataObject();
					dataObjects.SetData(typeof(DocumentsCollection), dcs);
					AddDocumentsByDropping?.Invoke(this, new DragEventArgs(dataObjects, 0, 0, 0, DragDropEffects.All, DragDropEffects.All));
				}
			}
		}

		/// <summary>
		/// добавление файлов из папок на компьютере
		/// </summary>
		/// <param name="o"></param>
		/// <param name="e"></param>
		private void AddFreeFiles(object o, MouseEventArgs e)
		{
			if (canAddFiles && e.Button == MouseButtons.Right)
			{
				var mi = new MenuItem(resources.GetString("Add files"));
				mi.Click += OpenFreeFiles;
				var cm = new ContextMenu(new MenuItem[] { mi});
				cm.Show(o as FlowLayoutPanel, e.Location);
			}
		}

		#endregion

		#region AttachmentLabels
		private Label MakeLabelOnImageToSend(DocumentModelItemToSend its)
		{
			var im = editor.GetImageModelFromCacheOrBuildIt(its, false);
			var extension = im is null ? its.GetOriginalExtension().ToUpper() : im.GetExtension().ToUpper();

			var label = new Label()
			{
				Tag = its,
				Text = $"{its.BuildFileToSendName()}.{extension}({its.GetFileSizeAsString()});",
				TextAlign = ContentAlignment.MiddleLeft,
				ForeColor = SystemColors.ControlText,
				Height = MinFlowLayoutPanelHeight,
				Margin = new Padding(BasicMarginSize),
				AllowDrop = true,
			};

			label.Width = label.PreferredWidth;
			its.LabelTag = label;

			label.MouseDown += PrestartDragDrop;
			label.DragOver += CheckForDragDrop;
			label.DragDrop += MoveLabel;
			label.DragDrop += AddDocuments;

			label.MouseUp += CancelDragDropAndSelectImageToSend;
			label.MouseUp += OpenMenu;
			label.MouseHover += ColorizedOnMouseEnter;
			label.MouseLeave += UncolorizedOnMouseLeave;

			return label;
		}

		private void PrestartDragDrop(object sender, MouseEventArgs e)
		{
			if (e.Button != DragDropper.DragDropper.MouseToDrag)
			{
				return;
			}

			selectionIsCancelled = false;
			selectionCancelTimer.Stop();
			selectionCancelTimer.Start();

			if (sender is Label label && InnerFlowLayoutPanel.Controls.Contains(label))
			{
				var selectedLabelIndex = InnerFlowLayoutPanel.Controls.IndexOf(label);
				var lic = new LabelIndexCollection();
				lic.Indexes.Add(selectedLabelIndex);
				var draggedData = new DraggedData(this, lic);
				DragDropper.DragDropper.PrestartDragDrop(draggedData);
			}
		}

		private void CancelSelect(object sender, EventArgs e)
		{
			selectionCancelTimer.Stop();
			selectionIsCancelled = true;
		}

		private void OnSelectImageToSend(DocumentModelItemToSend its) =>
			SelectImageToSend?.Invoke(this, new NotifyOfSelectedImageEventArgs(its));

		private void CancelDragDropAndSelectImageToSend(object sender, MouseEventArgs e)
		{
			if (sender is Label lab && lab.Tag is DocumentModelItemToSend its)
			{
				if (e.Button == DragDropper.DragDropper.MouseToDrag)
				{
					selectionCancelTimer.Stop();
					DragDropper.DragDropper.CancelDragDrop(this, e);

					if (!selectionIsCancelled)
					{
						OnSelectImageToSend(its);
					}

					selectionIsCancelled = false;
				}
			}
		}

		private void OpenMenu(object sender, MouseEventArgs e)
		{
			if (sender is Label lab && lab.Tag is DocumentModelItemToSend its)
			{
				if (e.Button != DragDropper.DragDropper.MouseToDrag && e.Button == MouseButtons.Right)
				{
					var menuItemRemoveFileFromSending = new MenuItem()
					{
						Text = resources.GetString("Remove the file from sending")
					};

					menuItemRemoveFileFromSending.Click += (_, __) => its.HaveToSend = false;

					var menuItemCopyFullFileName = new MenuItem()
					{
						Text = resources.GetString("Copy full file name"),
						Tag = its,
					};

					menuItemCopyFullFileName.Click += (_, __) =>
					{
						var im = editor.GetImageModelFromCacheOrBuildIt(its, false);
						var extension = im is null ? its.GetOriginalExtension().ToUpper() : im.GetExtension().ToUpper();
						var fullName = $"{its.BuildFileToSendName()}.{extension}";
						Clipboard.Clear();
						Clipboard.SetText(fullName);
					};

					var cm = new ContextMenu(new MenuItem[] { menuItemRemoveFileFromSending, menuItemCopyFullFileName });
					cm.Show(lab, new Point(0, lab.Height));
				}
			}
		}
		#endregion
	}
}
