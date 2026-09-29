using Kesco.Lib.Win.Data.Temp.Objects;
using Kesco.Lib.Win.Document.Classes;
using Kesco.Lib.Win.Document.Components;
using Kesco.Lib.Win.DocumentImageEditor;
using Kesco.Lib.Win.DocumentImageEditor.Models;
using Kesco.Lib.Win.DocumentImageEditor.Tools;

using System.Collections.Generic;
using System;
using System.ComponentModel;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using System.Threading.Tasks;
using System.IO;
using System.Collections.Concurrent;
using System.Timers;

namespace Kesco.Lib.Win.Document.Controls
{
	/// <summary>
	/// общий класс редактора для работы с документами в программе Архив Документов
	/// дополнительно к базовому классу содержит методы построения моделей изображения документов, 
	/// хранящихся в архиве, включая постановку штампов и надписей.
	/// также предоставляет возможность кеширования (как ограниченной ёмкости, так и неограниченной). 
	/// </summary>
	public class DocViewImageEditor : DocumentImageEditorControl
	{
		private static readonly ComponentResourceManager resources = new ComponentResourceManager(typeof(DocViewImageEditor));
		protected readonly FlowLayoutPanel flowLayoutPanelNoImageFile = new FlowLayoutPanel();
		protected readonly Label labelNoImageFile = new Label();
		protected readonly Button buttonTryToReloadImageFile = new Button();

		private readonly ConcurrentQueue<Task> taskQueue = [];
		private readonly System.Timers.Timer taskTimer = new System.Timers.Timer(500);
		private bool canExecute = true;

		protected readonly List<RawRotation> rawRotationsInitial = [];
		private readonly CompactDictionaryWithPriority<ImageIdentifier, ImageModel> imageModelsCache;
		protected ServerInfo docImageServer = null;
		protected DocumentModelBase documentModelCurrent = null;
		protected DocumentModelItemBase documentModelItemCurrent = null;

		/// <summary>
		/// используется при асинхронном создании и настройке новой модели изображения для обмена между тасками. 
		/// таски должны при этом вызываться только последовательно 
		/// </summary>
		public event PropertyChangedEventHandler PropertyChanged;
		public event EventHandler ButtonShowThumbnailsClicked;
		public event EventHandler AskToReloadImageFile;

		public DocumentModelBase DocumentModelCurrent => documentModelCurrent;
		public DocumentModelItemBase DocumentModelItemCurrent => documentModelItemCurrent;

		public int PageCount => imageModelCurrent is ImageModel im ? im.PagesChosenCount : 0;
		public bool ImageDisplayed => imageModelCurrent is ImageModel im && !im.ImageFailed;
		public bool HasBeenModified => imageModelCurrent is ImageModel im && im.HasBeenModified;
		public ImageIdentifier ImageIdentifierCurrent => imageModelCurrent is ImageModel im && imageModelsCache.GetKey(im, out ImageIdentifier ii) ? ii : ImageIdentifier.Empty;
		public ServerInfo DocImageServer => docImageServer;

		public DocViewImageEditor(ImageEditorControlSettings settings, ImageCacheSettings cacheSettings, ILogger logger, int cacheSize) : base(settings, cacheSettings, logger)
		{
			imageModelsCache = new CompactDictionaryWithPriority<ImageIdentifier, ImageModel>(cacheSize);
			InitializeComponent();
		}

		private void InitializeComponent()
		{
			taskTimer.Elapsed += ExecuteTasks; 
			taskTimer.Start();

			buttonShowThumbnails.Click += (o, e) =>
				ButtonShowThumbnailsClicked?.Invoke(this, EventArgs.Empty);

			labelNoImageFile.Margin = new Padding(0);
			labelNoImageFile.AutoSize = false;
			labelNoImageFile.TextAlign = ContentAlignment.MiddleLeft;
			labelNoImageFile.Font = new Font(labelNoImageFile.Font.FontFamily, 12);
			labelNoImageFile.Text = resources.GetString("noImage");
			var size = TextRenderer.MeasureText(labelNoImageFile.Text, labelNoImageFile.Font);
			labelNoImageFile.Size = new Size(size.Width + 20, size.Height + 5);

			buttonTryToReloadImageFile.FlatStyle = FlatStyle.Popup;
			buttonTryToReloadImageFile.Text = resources.GetString("load");
			buttonTryToReloadImageFile.Click += TryToReloadImageFile;

			flowLayoutPanelNoImageFile.AutoSize = true;
			flowLayoutPanelNoImageFile.Dock = DockStyle.Fill;
			flowLayoutPanelNoImageFile.Visible = false;
			flowLayoutPanelNoImageFile.FlowDirection = FlowDirection.TopDown;
			flowLayoutPanelNoImageFile.Controls.Add(labelNoImageFile);
			flowLayoutPanelNoImageFile.Controls.Add(buttonTryToReloadImageFile);
			panelSplit.Controls.Add(flowLayoutPanelNoImageFile);

			this.AfterChangeCurrentImageModel += (o, e) => 
				this.SafeThreadInvoke(() => this.Visible = true);//из-за того, что в асинхронной операции загрузки модели Visible переводится в false

			this.Disposed += (o, e) => imageModelsCache.Clear(ActionForExcludedItem);
		}

		#region public methods
		public virtual void OnPropertyChanged(string propertyName) =>
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

		/// <summary>
		/// разбирает очередь асинхронных задач, которые должны быть выполнены последовательно
		/// </summary>
		/// <param name="_"></param>
		/// <param name="__"></param>
		private void ExecuteTasks(object _, ElapsedEventArgs __)
		{
			if (canExecute && taskQueue.TryDequeue(out Task currentTask))
			{
				canExecute = false;
				currentTask.Start();
			}
		}

		/// <summary>
		/// динамически устанавливает возможность или невозможность редактирования
		/// </summary>
		/// <param name="canEdit"></param>
		public void SetEditPermissionSafeThread(bool canEdit)
		{
			if (InvokeRequired)
			{
				Invoke(() => SetEditPermissionSafeThread(canEdit));
				return;
			}

			if (this.canEdit != canEdit)
			{
				var useSaveTools = settings.HasFlag(ImageEditorControlSettings.UseSaveTools);
				var canFlipPage = settings.HasFlag(ImageEditorControlSettings.CanFlipPage);

				this.canEdit = canEdit;
				this.flowLayoutPanelSaveTools.Visible = canEdit && useSaveTools;
				this.buttonFlipX.Visible = canEdit && canFlipPage;
				this.buttonFlipY.Visible = canEdit && canFlipPage;
			}
		}

		/// <summary>
		/// строит модель изображения документа из базы данных
		/// </summary>
		/// <param name="dmi">компонент модели документа</param>
		/// <returns>модель изображения</returns>
		public ImageModel BuildImageModelWithStampsAndSelectPageAsDBImage(DocumentModelItemBase dmi)
		{
			var im = BuildPureImageModelAsDBImage(dmi);
			SetStampsAndTitleOnImageModel(im, dmi);
			SelectImageModelPage(im, dmi is null ? 0 : dmi.CapturedPage);
			OptionalImageModelAction(im, dmi.ParentDocument, dmi, new ImageIdentifier(dmi));

			return im;
		}

		/// <summary>
		/// строит заново модель изображения и регистрирует её в кэше.
		/// </summary>
		/// <param name="dm">модель документа</param>
		/// <param name="dmi">компонент модели документа</param>
		/// <param name="capturedPage">номер выбранной для просмотра страницы (с 0)</param>
		public ImageModel BuildImageModelCompleteAndRegisterInCache(DocumentModelBase dm, DocumentModelItemBase dmi, int capturedPage)
		{
			ImageModel im = null;

			try
			{
				documentModelCurrent = dm;
				documentModelItemCurrent = dmi is null ? dm.ItemSelected : dmi;
				var ii = dm.IsDBDocument && dmi is not null ? new ImageIdentifier(dmi) : new ImageIdentifier(dm);

				im = BuildPureImageModel(dm, dmi);
				RegisterImageModelInCache(im, ii);
				CheckImageModelFileAvailability(im);
				SetStampsAndTitleOnImageModel(im, dmi);
				SelectImageModelPage(im, capturedPage);
				OptionalImageModelAction(im, dm, dmi, ii);
			}
			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex);
				Error.ErrorShower.OnShowError(this, ex.Message, DocumentEnvironment.StringResources.GetString("Error"));
			}

			return im;
		}

		/// <summary>
		/// очищает очередь задач
		/// </summary>
		public void EmptyTaskQueue()
		{
			while (taskQueue.TryDequeue(out var _)) 	{}
		}

		private void ClearView()
		{
			this.SafeThreadInvoke(() =>
			{
				this.splitContainerPage.Visible = false;
				this.listViewThumbnails.Clear();
				this.listViewThumbnails.Refresh();
				this.panelView.Visible = false;
			});
		}

		private void LastProcess()
		{
			var timer = new System.Timers.Timer(500);

			timer.Elapsed += (o, e) =>
			{
				timer.Stop();
				timer.Dispose();
				this.SafeThreadInvoke(() =>
				{
					this.splitContainerPage.Visible = imageModelCurrent is not null;
					this.panelView.Visible = imageModelCurrent is not null;
					canExecute = true;
				});
			};
			
			timer.Start();
		}

		/// <summary>
		/// находит в кэше или строит заново модель изображения и загружает полученную модель в редактор асинхронно.
		/// построенная модель доступна по событию редактора AfterChangeCurrentImageModel
		/// </summary>
		/// <param name="dm">модель документа</param>
		/// <param name="dmi">компонент модели документа</param>
		public void LoadImageModelUsingCacheAsync(DocumentModelBase dm, DocumentModelItemBase dmi)
		{
			try
			{
				EmptyTaskQueue();
				var cp = dmi is null ? 0 : dmi.CapturedPage;
				documentModelCurrent = dm;
				documentModelItemCurrent = dmi is null ? dm.ItemSelected : dmi;
				var ii = dm.IsDBDocument && dmi is not null ? new ImageIdentifier(dmi) : new ImageIdentifier(dm);

				var task = new Task(() =>
				{
					ClearView();

					if (!imageModelsCache.GetItemByKey(ii, out ImageModel im))
					{
						im = BuildImageModelCompleteAndRegisterInCache(dm, dmi, cp);
					}

					LoadImageModelAsync(im);
				});

				taskQueue.Enqueue(new Task(() => BatchProcessing([task], false, LastProcess)));
			}
			catch (Exception ex)
			{
				canExecute = true;
				Data.Env.WriteToLog(ex);
				Error.ErrorShower.OnShowError(this, ex.Message, DocumentEnvironment.StringResources.GetString("Error"));
			}
		}

		/// <summary>
		/// загружает пустую модель изображения
		/// </summary>
		public void LoadEmptyAsync()
		{
			EmptyTaskQueue();
			rawRotationsInitial.Clear();
			documentModelCurrent = null;
			documentModelItemCurrent = null;

			taskQueue.Enqueue(
				new Task(() =>
				BatchProcessing(
					[new Task(() => LoadImageModelAsync(null))],
					false, LastProcess)));
		}

		#region cache
		/// <summary>
		/// находит модель изображения по ключу
		/// </summary>
		/// <param name="ii">значение ключа</param>
		/// <param name="im">найденная в словаре модель изображения (или null)</param>
		/// <returns>true, если модель изображения найдена, иначе false</returns>
		public bool TryGetImageModelFromCache(ImageIdentifier ii, out ImageModel im) =>
			imageModelsCache.GetItemByKey(ii, out im);

		/// <summary>
		/// находит ключ по модели изображения, если он есть
		/// </summary>
		/// <param name="im">модель изображения</param>
		/// <param name="ii">значение ключа</param>
		/// <returns>true, если ключ найден, иначе false</returns>
		public bool TryGetImageModelCacheKey(ImageModel im, out ImageIdentifier ii) =>
			imageModelsCache.GetKey(im, out ii);

		/// <summary>
		/// удаляет модель изображения из кэша по ключу
		/// </summary>
		/// <param name="ii">ключ</param>
		public void RemoveImageModelFromCache(ImageIdentifier ii)
		{
			imageModelsCache.RemoveKey(ii, x => ActionForExcludedItem(ii, x));

			if (ii.Equals(ImageIdentifierCurrent))
			{
				documentModelCurrent = null;
				documentModelItemCurrent = null;
				LoadEmptyAsync();
			}
		}

		/// <summary>
		/// обновляет в кэше все компоненты модели документа
		/// </summary>
		/// <param name="dm">модель документа</param>
		public void UpdateAllImageModelsOfDocumentInCacheAsync(DocumentModel dm)
		{
			foreach (var dmi in dm.ItemsForView)
			{
				UpdateImageModelInCacheAsync(dmi);
			}
		}

		/// <summary>
		/// обновляет в кэше компоненту модели документа
		/// </summary>
		/// <param name="dmi"></param>
		public void UpdateImageModelInCacheAsync(DocumentModelItemBase dmi)
		{
			try
			{
				var cp = dmi is null ? 0 : dmi.CapturedPage;
				var ii = new ImageIdentifier(dmi);
				var dm = dmi.ParentDocument;

				if (TryGetImageModelFromCache(ii, out ImageModel im))
				{
					if (im == imageModelCurrent && documentModelItemCurrent.ID == dmi.ID)
					{
						var fileName = DocumentEnvironment.GetFileNameFromData(dmi.ID, ref docImageServer);

						Task task = null;

						if (
							string.IsNullOrEmpty(fileName) ||
							!(new FileInfo(fileName) is FileInfo fiNew) ||
							!fiNew.Exists)
						{
							task = new Task(() =>
							{
								ClearView();
								LoadImageModelAsync(null);
							});
						}
						else if (
							imageModelCurrent is null ||
							string.IsNullOrEmpty(imageModelCurrent.FileNameFull) ||
							!(imageModelCurrent.FileInfo is FileInfo fiOld) ||
							fiOld.LastWriteTime != fiNew.LastWriteTime)
						{
							task = new Task(() =>
							{
								ClearView();
								im = BuildImageModelCompleteAndRegisterInCache(documentModelItemCurrent.ParentDocument, documentModelItemCurrent, cp);
								LoadImageModelAsync(im);
							});
						}

						if (task is not null)
						{
							taskQueue.Enqueue(new Task(() => BatchProcessing([task], false, LastProcess)));
						}
					}
					else
					{
						RemoveImageModelFromCache(ii);
					}
				}
			}
			catch (Exception ex)
			{
				canExecute = true;
				Data.Env.WriteToLog(ex);
				Error.ErrorShower.OnShowError(this, ex.Message, DocumentEnvironment.StringResources.GetString("Error"));
			}
		}

		/// <summary>
		/// полная очистка кэша
		/// </summary>
		/// <param name="actionForExcluseItem"></param>
		protected void FlushCache(Action<ImageIdentifier, ImageModel> actionForExcluseItem) =>
			imageModelsCache.Clear(actionForExcluseItem is null ? ActionForExcludedItem : actionForExcluseItem);
		#endregion
		#endregion

		#region build new imageModel, tune, register and load
		private ImageModel BuildPureImageModelAsFile(DocumentModelBase dm)
		{
			ImageModel im = null;

			if (
				dm is not null && dm.IsFile)
			{
				im = new ImageModel(
					dm.FileName,
					new DocumentImageEditorLogger(),
					string.IsNullOrEmpty(dm.DocumentName) ? dm.FileName : dm.DocumentName);
			}

			return im;
		}

		private ImageModel BuildPureImageModelAsFileBytes(DocumentModelBase dm)
		{
			ImageModel im = null;

			if (dm is not null && dm.IsFileBytes)
			{
				im = new ImageModel(dm.FileBytes, new DocumentImageEditorLogger(), dm.DocumentName);
			}

			return im;
		}

		private ImageModel BuildPureImageModelAsDBImage(DocumentModelItemBase dmi)
		{
			ImageModel im = null;

			if (
				dmi is not null && dmi.IsImage && dmi.ID > 0 &&
				dmi.ParentDocument is DocumentModelBase dm && dm.IsDBDocument && dm.DocumentID > 0)
			{
				var fileName = DocumentEnvironment.GetFileNameFromData(dmi.ID, ref docImageServer);
				im = DocumentEnvironment.BuildDBDImageModel(fileName, dm.DocumentID, new DocumentImageEditorLogger());
			}

			return im;
		}

		private ImageModel BuildPureImageModel(DocumentModelBase dm, DocumentModelItemBase dmi)
		{
			ImageModel im =
				dm.IsFileBytes ? BuildPureImageModelAsFileBytes(dm) :
				dm.IsFile ? BuildPureImageModelAsFile(dm) :
				dmi is not null && dmi.IsImage ? BuildPureImageModelAsDBImage(dmi) :
				null;

			im?.AdaptTiffAnnotations();

			return im;
		}

		/// <summary>
		/// переопределяемый метод, в котором при регистрации модели изображения в кэше можно реализовать дополнительную функциональность
		/// </summary>
		/// <param name="ii">идентификатор модели изображения (ключ в словаре кеширования моделей изображения)</param>
		/// <param name="im">кэшируемая модель изображения</param>
		protected virtual void ActionForExcludedItem(ImageIdentifier ii, ImageModel im)
		{
			if (im is not null && !im.IsDisposing)
			{
				im.Dispose(true);
			}
		}

		protected void RegisterImageModelInCache(ImageModel im, ImageIdentifier ii)
		{
			if (im is not null && ii.IsImage)
			{
				imageModelsCache.SetItem(ii, im, true, x => ActionForExcludedItem(ii, x));
			}
		}

		private void CheckImageModelFileAvailability(ImageModel im) =>
			this.SafeThreadInvoke(() => flowLayoutPanelNoImageFile.Visible = im is null || im.FileError && im.SourceType != SourceType.BytesSource);

		private void SetStampsAndTitleOnImageModel(ImageModel im, DocumentModelItemBase dmi)
		{
			if (
				im is not null && !im.ImageFailed && !im.IsDisposing && !im.IsSaving &&
				dmi is not null && dmi.IsImage && dmi.ID > 0)
			{
				this.SafeThreadInvoke(
				() => SetStartRotationStampsAndTitlesOnImageModel(im, dmi.ID));
			}
		}

		private void SelectImageModelPage(ImageModel im, int capturedPage)
		{
			if (
				im is not null &&
				!im.ImageFailed &&
				capturedPage > 0 &&
				im.PagesChosen.FirstOrDefault(x => x.PageNumberInitial == capturedPage) is PageModel pm &&
				!pm.IsSelectedSingle)
			{
				pm.IsSelectedSingle = true;//выделяем нужную страницу
			}
		}

		/// <summary>
		/// переопределяемый метод,в котором  при создании новой модели изображения можно реализовать дополнительную функциональность
		/// </summary>
		/// <param name="im">создаваемая модель изображения</param>
		/// <param name="dm">модель документа, по которой создаётся модель изображения</param>
		/// <param name="dmi">компонент модели документа, по которому создаётся модель изображения</param>
		/// <param name="ii">идентификатор модели изображения (ключ в словаре кеширования моделей изображения)</param>
		protected virtual void OptionalImageModelAction(ImageModel im, DocumentModelBase dm, DocumentModelItemBase dmi, ImageIdentifier ii){}
		#endregion

		#region stamps and titles
		private static bool TryGetStampBytes(StampItem stamp, int imageID, out byte[] stampBytes)
		{
			stampBytes = null;

			if (stamp is null)
			{
				return false;
			}

			if (stamp.ImageBytes is byte[] bytes)
			{
				stampBytes = bytes;
			}
			else
			{
				if (stamp.IsDSP)
				{
					stampBytes = (byte[])(new ImageConverter().ConvertTo((Image)DocumentEnvironment.GetDSP(), typeof(byte[])));
				}
				else
				{
					stampBytes = DocumentEnvironment.StampData.GetStampImage(stamp.StampID, imageID);
				}
			}

			return stampBytes is not null && stampBytes.Length > 0;
		}

		private static void SetStampsOnImageModel(ImageModel imageModel, List<StampItem> stamps, List<Tuple<int, int>> angles)
		{
			if (imageModel is not null && !imageModel.ImageFailed)
			{
				var rawStamps = stamps
					.Select(x => new RawStamp(
						x.ImageBytes,
						x.Page - 1,
						x.OriginalXOnRotated,
						x.OriginalYOnRotated,
						x.Rotate,
						angles.FirstOrDefault(t => t.Item1 == x.Page)?.Item2 ?? 0,
						!x.IsDSP));

				imageModel.SetRawStamps(rawStamps, true, false);
			}
		}

		private static void SetAnnuledTitleOnImageModel(ImageModel im, bool isAnnuled)
		{
			var text = isAnnuled ? DocumentEnvironment.StringResources.GetString("AnnulledImage") : null;
			im.SetTitleForAllPages(text, true, TitleHorizontalAlignment.Multiple, TitleVerticalAlignment.DiagonalLTRB);
		}

		protected void SetStartRotationStampsAndTitlesOnImageModel(ImageModel im, int imageID)
		{
			if (imageID > 0)
			{
				var angles = DocumentEnvironment.DocImageData.GetRotateOfSignedImage(imageID) ?? [];
				var stamps = DocumentEnvironment.DocSignatureData.GetStampsWithImages(imageID) ?? [];

				stamps.ForEach(x =>
				{
					if (TryGetStampBytes(x, imageID, out byte[] stampBytes))
					{
						x.ImageBytes = stampBytes;
					}
				});

				var isAnnuled = DocumentEnvironment.DocSignatureData.IsDocSignedAnnuled(imageID);
				SetStartRotation(im, angles);
				SetStampsOnImageModel(im, stamps, angles);
				SetAnnuledTitleOnImageModel(im, isAnnuled);
			}
		}
		#endregion

		#region load image
		private void TryToReloadImageFile(object o, EventArgs e)
		{
			flowLayoutPanelNoImageFile.Visible = false;
			AskToReloadImageFile?.Invoke(this, e);
		}

		protected void SetStartRotation(ImageModel im, List<Tuple<int, int>> angles)
		{
			im.ClearRotations();
			rawRotationsInitial.Clear();
			rawRotationsInitial.AddRange(angles.Select(x => new RawRotation(x.Item1 - 1, x.Item2)));
			im.RotatePages(rawRotationsInitial);
		}
		#endregion
	}
}