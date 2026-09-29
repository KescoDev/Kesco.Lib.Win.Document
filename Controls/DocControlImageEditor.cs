using Kesco.Lib.Win.Data.Temp.Objects;
using Kesco.Lib.Win.Document.Classes;
using Kesco.Lib.Win.Document.Components;
using Kesco.Lib.Win.Document.Dialogs;
using Kesco.Lib.Win.Document.DragDropper;
using Kesco.Lib.Win.DocumentImageEditor;
using Kesco.Lib.Win.DocumentImageEditor.Models;
using Kesco.Lib.Win.DocumentImageEditor.Tools;
using Kesco.Lib.Win.DocumentImageEditor.Undo;

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

using static Kesco.Lib.Win.DocumentImageEditor.DocumentImageEditorControl;

namespace Kesco.Lib.Win.Document.Controls
{
	/// <summary>
	/// редактор Архива Документов с методами подписки на сообщения от базы данных,
	/// методами сохранения документов в архиве и методами постановки и регистрации штампов и заметок
	/// </summary>
	public class DocControlImageEditor : DocViewImageEditor
	{
		private readonly Dictionary<ImageIdentifier, Receive.Receive> dataBaseImageReceivers = [];

		private StampModel settingStamp;
		private StampCollection settingStampCollection;
		private bool isSettingStamp = false;
		private ReadyToSetTiffAnnotation readyToSetTiffAnnotation = new ReadyToSetTiffAnnotation();

		public event MessageReceivedEventHandler<string> MessageReceivedEvent;

		public int SplitterPlace
		{
			get => splitContainerPage.SplitterDistance;
			set => splitContainerPage.SplitterDistance = value;
		}

		public new bool IsButtonShowThumbnailsOn
		{
			get => base.IsButtonShowThumbnailsOn;
			set => base.IsButtonShowThumbnailsOn = value;
		}

		public bool RestrictSetTiffAnnotations
		{
			get => restrictSetTiffAnnotations; 
			set => restrictSetTiffAnnotations = value;
		}

		public Button ButtonUndo => buttonUndo;
		public Button ButtonRedo => buttonRedo;
		public FlowLayoutPanel FlowLayoutPanelViewTools => flowLayoutPanelViewTools;
		public ListViewWithScrollEvent ListViewThumbnails => listViewThumbnails;
		public ComboBox ComboBoxDrawSizeType => comboboxDrawSizeType;
		public bool IsSettingStamp => isSettingStamp;
		public Dictionary<Keys, ActionType> ActionByKeys => actionByKeys;

		public double HorizontalScrollValuePercent => hScrollBar.Maximum == 0 ? 1 : hScrollBar.Value * 100 / (double)hScrollBar.Maximum;
		public double HorizontalScrollActualMaximum => hScrollBar.Maximum - hScrollBar.LargeChange;
		public double VerticalScrollValuePercent => vScrollBar.Maximum == 0 ? 1 : vScrollBar.Value * 100 / (double)vScrollBar.Maximum;
		public double VerticalScrollActualMaximum => vScrollBar.Maximum - vScrollBar.LargeChange;

		public DocControlImageEditor(ImageEditorControlSettings settings, int cacheSize) : 
			base(settings, ImageCacheSettings.ExternalCache, new DocumentImageEditorLogger(), cacheSize)
		{
			TiffAnnotationOiGroupCurrentUser = DocumentEnvironment.CurEmp.ShortName;
			RegisterHotKey(Keys.Delete, ActionType.None);
			InitializeComponent();
		}

		private void InitializeComponent()
		{
			panelView.AllowDrop = true;
			panelView.DragOver += MakeAndMoveSettingStampOnDrag;
			panelView.DragDrop += SetSettingStampOnDrop;
			panelView.MouseMove += (o, e) => MoveStampOnMouseMove(e.Location);
			panelView.MouseDown += (o, e) => SetSettingStampOnMouseDown(e.Location);
			panelView.MouseUp += FinishSetTiffAnnotationOnFragment;
		}

		protected override void ActionForExcludedItem(ImageIdentifier ii, ImageModel im)
		{
			base.ActionForExcludedItem(ii, im);
			CloseDataBaseReceiver(ii);
		}

		protected override void OptionalImageModelAction(ImageModel im, DocumentModelBase dm, DocumentModelItemBase dmi, ImageIdentifier ii)
		{
			bool isSigned = dmi is not null && dmi.ID > 0 && DocumentEnvironment.DocSignatureData.IsImageSigned(dmi.ID);
			SetEditPermissionSafeThread(!isSigned);

			if (ii.IsDBImage)
			{
				OpenDataBaseImageReceiverAsync(ii);
			}
		}

		#region public methods
		/// <summary>
		/// сохраняет изменения
		/// </summary>
		/// <param name="im">модель изображения</param>
		/// <param name="dmi">элемент модели документа</param>
		/// <param name="saveVirtualRotation">если true, сохраняем виртуальный поворот</param>
		/// <returns>true -- успех, false -- сбой</returns>
		public bool SaveChangesOfImageModelIfItIsDBDocument(ImageModel im, DocumentModelItemBase dmi, bool saveVirtualRotation)
		{
			if (im is null || im.FileError && im.SourceType != SourceType.BytesSource)
			{
				this.logger.Log(
					new Exception("im is null || im.FileError && im.SourceType != SourceType.BytesSource"), 
					"im is null || im.FileError && im.SourceType != SourceType.BytesSource", 
					im);

				return false;
			}
			else
			{
				try
				{
					if (im.HasBeenModified)
					{
						OnPropertyChanged(nameof(DocControlImageEditorEvent.StartSaving));

						if (TryGetImageModelCacheKey(im, out ImageIdentifier ii))
						{
							if (ii.IsDBImage && dmi is not null)
							{
								if (!new ImageIdentifier(dmi).Equals(ii)) //передали dmi, который не соответствует im
								{
									this.logger.Log(new Exception("document model item doesn't match image model"), "document model item doesn't match image model", im);
									
									return false;
								}

								if (saveVirtualRotation)
								{
									try
									{
										var pages = im.GetSortedPages().ToList();
										var rotationDictionary = rawRotationsInitial.ToDictionary(x => x.PageNumber, x => x.ImageAngle);

										for (var p = 0; p < pages.Count; p++)
										{
											var angle = ((int)pages[p].RotateType) * 90;

											if (
												rotationDictionary.ContainsKey(p) && rotationDictionary[p] != angle ||
												!rotationDictionary.ContainsKey(p) && angle != 0)
											{
												DocumentEnvironment.DocImageData.ApplyRotateToSignedImage(ii.ImageID, p + 1, angle);
											}
										}

										return true;
									}
									catch (Exception ex)
									{
										this.logger.Log(ex, "cannot save virtual rotations", im);
										
										return false;
									}
								}
								else
								{
									return SaveDBDocumentImage(im, dmi);
								}
							}
							else if (ii.IsFile)
							{
								im.SaveFile(im.FileNameFull, false, null, TiffAnnotationView.NotFiltering);
							}
						}
						else
						{
							this.logger.Log(new Exception($"dmi: {dmi}, ii: {ii}, im: {im}, no image model to save"), $"dmi: {dmi}, ii: {ii}, im: {im}, no image model to save", im);
							return false;
						}
					}
				}
				catch(Exception ex)
				{
					this.logger.Log(ex, "cannot save image model", im);
				}

				return true;
			}
		}

		/// <summary>
		/// асинхронно применяет виртуальный поворот к изображению документа из базы данных
		/// </summary>
		/// <param name="imageID">код изображения документа</param>
		public void VirtualRotateCurrentImageModelAsync(int imageID)
		{
			try
			{
				if (
					imageID > 0 &&
					imageID == ImageIdentifierCurrent.ImageID &&
					imageModelCurrent is ImageModel im &&
					pageModelCurrent is PageModel pm &&
					!im.IsDisposing && !im.ImageFailed && !im.IsReseting && !im.IsSaving)
				{
					OnPropertyChanged(nameof(DocControlImageEditorEvent.StartSaving));

					var clearChanges = new Task(() =>
					{
						this.SafeThreadInvoke(() =>
						{
							ClearImageModelChanges();
							SetupButtonsUndoRedoSafeThread();
						});
					});

					var rotate = new Task(() =>
					{
						var angles = DocumentEnvironment.DocImageData.GetRotateOfSignedImage(imageID) ?? new List<Tuple<int, int>>();

						this.SafeThreadInvoke(() =>
						{
							im.ClearRotations();
							SetStartRotation(im, angles);
						});
					});

					var paint = new Task(() =>
					{
						this.SafeThreadInvoke(() =>
						{
							CenteringPageIfFitToWidthOrFitToWindowSafeThread();
							PaintPageModelSafeThread();
						});
					});

					var finish = new Task(() =>
					{
						OnPropertyChanged(nameof(DocControlImageEditorEvent.FinishSaving));
					});

					BatchProcessing([clearChanges, rotate, paint, finish], false);
				}
			}
			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex);
				Error.ErrorShower.OnShowError(this, ex.Message, DocumentEnvironment.StringResources.GetString("Error"));
			}
		}

		/// <summary>
		/// полностью очищает кэш
		/// </summary>
		public void FlushCache() => base.FlushCache(this.ActionForExcludedItem);

		/// <summary>
		/// если текущая модель была изменена, перезагружает модель, после чего пересоздаёт её штампы
		/// </summary>
		public void ReloadStampsOnCurrentImageModelAfterReloadingImageModelIfItHasBeenChanged()
		{
			if (
				imageModelCurrent is not null &&
				documentModelCurrent is DocumentModel dm &&
				documentModelItemCurrent is DocumentModelItem dmi &&
				dm.DocumentID is int documentID &&
				dmi.ID is int imageID)
			{
				if (imageModelCurrent.HasBeenModified || imageModelCurrent.IsReseting)//если были изменения или модель в процессе перезагрузки
				{
					FileOperationFinished += UpdateStampsAfterReloadingImageModel;//дожидаемся перезагрузки модели и тогда апдейтим штампы

					if (!imageModelCurrent.IsReseting)
					{
						ReloadImageModelAsync();//перезагружаем модель
					}
				}
				else//сразу апдейтим штампы
				{
					UpdateStumpsOnCurrentDocumentModelInCacheAndOnCurrentImageModel();
				}

				void UpdateStampsAfterReloadingImageModel(object o, FileOperationEventArgs e)
				{
					if (e.Success && e.FileName == imageModelCurrent?.FileNameFull)
					{
						FileOperationFinished -= UpdateStampsAfterReloadingImageModel;//чтобы повторно не перегружать
						UpdateStumpsOnCurrentDocumentModelInCacheAndOnCurrentImageModel();//апдейтим штампы
					}
				}
			}
		}

		/// <summary>
		/// сохраняет штамп в поле для постановке его по клику на выбранном месте страницы
		/// </summary>
		/// <param name="sc">коллекция штампов</param>
		/// <returns>true если успешно</returns>
		public bool PromptToSetStamp(StampCollection sc)
		{
			if (
				sc is not null &&
				sc.StampImage is Bitmap im &&
				pageModelCurrent is PageModel pm)
			{
				settingStampCollection = sc;
				isSettingStamp = true;
				var bytesBitmap = (byte[])new ImageConverter().ConvertTo(im, typeof(byte[]));
				pm.SetStamp(bytesBitmap, SetStampType.OnLocation, new Point(), 0, !sc.IsDSP);
				settingStamp = pm.Stamps.Last();
				settingStamp.IsSelected = true;
				pm.Stamps.Remove(settingStamp);

				return true;
			}
			else
			{
				isSettingStamp = false;
				settingStampCollection = null;
				settingStamp = null;

				return false;
			}
		}

		/// <summary>
		/// сбрасывает постановку штампа
		/// </summary>
		public void StopSettingStamp()
		{
			isSettingStamp = false;

			if (settingStamp is not null)
			{
				settingStamp = null;
				PaintPageModelSafeThread();
			}
		}

		/// <summary>
		/// устанавливает заметку в выделенном фрагменте
		/// </summary>
		/// <param name="annotationType">тип заметки</param>
		public void SetTiffAnnotationOnFragment(EditorAnnotationType annotationType)
		{
			if (PageModelCurrent is PageModel pm)
			{
				if (!TrySetTiffAnnotationOnFragment(pm, annotationType))
				{
					IsButtonSelectFragmentOn = true;
					readyToSetTiffAnnotation.On(annotationType);
				}
			}
		}

		/// <summary>
		/// создаёт Image из выделенного фрагмента
		/// </summary>
		/// <returns></returns>
		public Image CreateImageFromSelection()
		{
			Image res = null;

			if (pageModelCurrent is PageModel pm && pm.RectangleSelectionInner.Width > 0 && pm.RectangleSelectionInner.Height > 0)
			{
				pageModelCurrent.ReadPageForAction(null);

				using var crop = new Bitmap(pm.RectangleSelectionInner.Width, pm.RectangleSelectionInner.Height);//битмап размера кропа
				crop.SetResolution((float)pm.DpiX, (float)pm.DpiY);
				
				using (Graphics g = Graphics.FromImage(crop))
				{
					g.SmoothingMode = SmoothingMode.HighQuality;
					g.InterpolationMode = InterpolationMode;
					g.DrawImage(pm.BitmapForView, new Rectangle(0, 0, crop.Width, crop.Height), pm.RectangleSelectionInner, GraphicsUnit.Pixel);
				}

				res = (Image)crop.Clone();
			}

			return res;
		}

		/// <summary>
		/// выделение предыдущей страницы
		/// </summary>
		public void PageBack() => base.PageBack();

		/// <summary>
		/// выделение следующей страницы
		/// </summary>
		public void PageForward() => base.PageForward(); 

		/// <summary>
		/// поворот текущей страницы против часовой стрелки
		/// </summary>
		public void RotateL() => base.RotateL();

		/// <summary>
		/// поворот текущей страницы по часовой стрелке
		/// </summary>
		public void RotateR() => base.RotateR();

		/// <summary>
		/// увеличение масштаба
		/// </summary>
		public void ZoomIn() => base.ZoomIn();

		/// <summary>
		/// уменьшение масштаба
		/// </summary>
		public void ZoomOut() => base.ZoomOut();

		/// <summary>
		/// масштабирование по выделению
		/// </summary>
		public void FitToSelection () => base.FitToSelection();

		/// <summary>
		/// состояние режима выделения фрагмента
		/// </summary>
		public new bool IsButtonSelectFragmentOn
		{
			get => base.IsButtonSelectFragmentOn;
			set => base.IsButtonSelectFragmentOn = value;
		}

		/// <summary>
		/// меняет местами текущую страницу с соседней
		/// </summary>
		/// <param name="up">если true, то по направлению уменьшения номера</param>
		public void ShiftCurrentPage(bool up)
		{
			if (PageModelCurrent is PageModel pm)
			{
				var nextPm = pm.ImageModelParent.GetNextPageModel(pm, up);

				if (!(nextPm is null) && pm != nextPm)
				{
					pm.SwapWithNextPageModel(nextPm);
					RegisterUndoObject(new UndoPageShift(pm, nextPm));
					pm.ImageModelParent.ChosenPagesChanged?.Invoke(this, null);
				}
			}
		}

		/// <summary>
		/// удаляет текущие выделенные старницы (множественное выделение или если его нет -- текущая выбранная страница).
		/// необходимо для удаления перенесённых в другой документ страниц
		/// </summary>
		public void DeleteCurrentSelectedPages()
		{
			if (ImageModelCurrent is ImageModel im)
			{
				List<PageModel> pagesToDelete = [];
				if (im.IsSelectedMultiple)
				{
					pagesToDelete = [.. im.PagesSelectedMultiple];
				}
				else if (im.GetPageModelCurrent() is PageModel pm)
				{
					pagesToDelete = [pm];
				}

				DeleteSelectedPages(pagesToDelete);
			}
		}
		#endregion

		#region save image
		private bool SaveDBDocumentImage(ImageModel im, DocumentModelItemBase dmi)
		{
			if (dmi.IsImage && !im.ImageFailed)
			{
				try
				{
					DateTime creationTime = DateTime.Now;

					if (im.ImageFileFormatChosen != ImageFileFormat.Pdf)//только pdf или tiff
					{
						im.ImageFileFormatChosen = im.ImageFileFormatChosen = ImageFileFormat.Tiff;
					}

					var extension = DocumentEnvironment.DocImageData.GetStandardExtensionName(im.ImageFileFormatChosen);

					//открепляем штампы
					foreach (var pm in im.PagesChosen)
					{
						pm.StampSaveTypeChosen = ExtraObjectsSaveType.Keep;
					}

					//сохраняем модель
					var newFileName = DocumentEnvironment.GenerateFullTempFileName(extension);
					im.SaveFile(newFileName, false, null, new TiffAnnotationView());

					if (DocumentEnvironment.MoveFile(
						newFileName,
						ref creationTime,
						out string fName,
						out ServerInfo server))
					{
						int imgID = dmi.ID;
						int docId = dmi.ParentDocument.DocumentID;
						var res = DocumentEnvironment.DocImageData.DocImageInsert(
							server.ID,
							fName,
							ref imgID,
							ref docId,
							0,
							"",
							DateTime.MinValue,
							"",
							"",
							false,
							creationTime,
							0,
							dmi.IsMainImage,
							extension,
							im.PagesChosenCount);

						return res;
					}
				}
				catch (Exception ex)
				{
					logger.Log(ex, "cannot save image model", im);
				}

				return false;
			}
			else
			{
				logger.Log(new Exception("document model is not image or imageModel.ImageFailed"), "cannot save image model", im);
				return false;
			}
		}
		#endregion

		#region data base receiver
		private void OpenDataBaseImageReceiverAsync(ImageIdentifier ii)
		{
			new Task(() =>
			{
				try
				{
					Receive.Receive r = null;

					if (!dataBaseImageReceivers.ContainsKey(ii))
					{
						r = new Receive.Receive(
							DocumentEnvironment.ConnectionStringDocument,
							DocumentEnvironment.SubscribeTable,
							15, ii.ImageID, this.DocImageServer?.ID ?? 0, 3);

						r.Received += MessageReceived;
						dataBaseImageReceivers[ii] = r;
					}

					r = dataBaseImageReceivers[ii];

					if (!r.Started)
					{
						r.Start();
					}
				}
				catch (Exception ex)
				{
					Data.Env.WriteToLog(ex, "Не удалось установить подписку на изменения");
				}
			}).Start();
		}

		private void CloseDataBaseReceiver(ImageIdentifier ii)
		{
			if (dataBaseImageReceivers.ContainsKey(ii) && dataBaseImageReceivers[ii] is Receive.Receive r)
			{
				dataBaseImageReceivers.Remove(ii);
				r.Received -= MessageReceived;
				r.Exit();
				r.Dispose();
			}
		}

		private bool MessageReceived(string receivedString, int parameter)
		{
			try
			{
				Match m = Regex.Match(receivedString, @"^(?<code>\d*)(\|(?<msg>.*))?$");

				if (m.Success)
				{
					int messCode = int.Parse(m.Groups["code"].Value);
					string msg = m.Groups["msg"].Value;

					if (
						messCode == 15 &&
						Regex.Match(receivedString, @"^(?<code>\d+)(\|(?<archiv>\d+)?)?(\|(?<employee>\d+))?\|(?<type>[pisder])$", RegexOptions.IgnoreCase) is Match match &&
						match.Success &&
						int.TryParse(match.Groups["code"].Value, out int testImgId))
					{
						Console.WriteLine("{0}: Received : {1}", DateTime.Now.ToString("HH:mm:ss fff"), receivedString);
						MessageReceivedEvent?.Invoke(this, new MessageReceivedEventArgs<string>(msg));
					}
				}
			}
			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex, "message: " + receivedString + ", parameter: " + parameter.ToString());
			}

			return true;
		}
		#endregion

		#region tiff annotations
		private bool TrySetTiffAnnotationOnFragment(PageModel pm, EditorAnnotationType annotationType)
		{
			if (pm.GetOuterSelectionRectangle(
				pm.GetDrawSizeForPage(panelView.Size, DrawSizeTypeScaleDisplayChosen.Type, scale),
				shift) is Rectangle r &&
				!(r.Height == 0 || r.Width == 0))
			{
				SetTiffAnnotation(pm, panelView.PointToScreen(new Point(r.Right, r.Bottom)), annotationType);
				return true;
			}

			return false;
		}

		private void FinishSetTiffAnnotationOnFragment(object _, EventArgs __)
		{
			if (
				readyToSetTiffAnnotation.Ready &&
				pageModelCurrent is PageModel pm &&
				readyToSetTiffAnnotation.AnnotationType is EditorAnnotationType at)
			{
				TrySetTiffAnnotationOnFragment(pm, at);
				readyToSetTiffAnnotation.Off();
			}
		}
		#endregion

		#region stamps
		private void SetStamsOnImageModelAndUpdateUIAsync(ImageModel im, DocumentModelItemBase dmi)
		{
			if (im is not null && !im.ImageFailed && !im.IsDisposing && !im.IsSaving && dmi is not null && dmi.IsImage && dmi.ID > 0)
			{
				var getSigned = new Task(() =>
				{
					bool isSigned = DocumentEnvironment.DocSignatureData.IsImageSigned(dmi.ID);
					SetEditPermissionSafeThread(!isSigned);
				});

				var setStamps = new Task(
					() => this.SafeThreadInvoke(
						() => SetStartRotationStampsAndTitlesOnImageModel(im, dmi.ID)));

				var paint = new Task(
						() => PaintPageModelSafeThread());

				BatchProcessing([getSigned, setStamps, paint], false);
			}
		}

		private void UpdateStumpsOnCurrentDocumentModelInCacheAndOnCurrentImageModel()
		{
			if (
				imageModelCurrent is ImageModel im &&
				documentModelCurrent is DocumentModel dm &&
				documentModelItemCurrent is DocumentModelItem dmi &&
				dm.DocumentID is int documentID &&
				dmi.ID is int imageID)
			{

				var imageIDs = dm.ItemsForView.Where(x => x.IsImage).Select(y => y.ID);

				foreach (var id in imageIDs)
				{
					if (id == imageID)//выбранное изображение
					{
						SetStamsOnImageModelAndUpdateUIAsync(im, dmi);
					}
					else
					{
						var ii = new ImageIdentifier(documentID, id);
						RemoveImageModelFromCache(ii);
					}
				}
			}
		}

		private void MakeAndMoveSettingStampOnDrag(object o, DragEventArgs e)
		{
			if (
				e.Data?.GetData(typeof(StampCollection)) is StampCollection sc &&//есть документы для добавления
				sc.StampImage is Bitmap im &&
				pageModelCurrent is PageModel pm
				)
			{
				e.Effect = DragDropEffects.Move;

				var panelPoint = panelView.PointToClient(new Point(e.X, e.Y));

				if (settingStampCollection is null || settingStampCollection.StampID != sc.StampID)
				{
					PromptToSetStamp(sc);
				}

				if (settingStamp is not null && !pm.Stamps.Contains(settingStamp))
				{
					MoveStampOnMouseMove(panelPoint);
				}

				if (sc.Control is Form form)
				{
					form.Close();
				}
			}
			else
			{
				e.Effect = DragDropEffects.None;
			}
		}

		private bool RegiserStampInDB(StampCollection sc, ImageIdentifier ii, PageModel pm, out int? recordId)
		{
			var sr = settingStamp.RectangleStamp;
			var crop = pm.RectangleCrop;

			var x = sr.X - crop.Left;
			var y = sr.Y - crop.Top;
			var h = crop.Height;
			var w = crop.Width;

			//вычисляем точку, которая является LT штампа на ПОВЁРНУТОМ изображении страницы
			if (pm.RotateType == RotateType.ToRight90)
			{
				x = h - sr.Y + crop.Top - sr.Height;
				y = sr.X - crop.Left;
			}
			else if (pm.RotateType == RotateType.UpDown)
			{
				x = w - sr.X + crop.Left - sr.Width;
				y = h - sr.Y + crop.Top - sr.Height;
			}
			else if (pm.RotateType == RotateType.ToLeft90)
			{
				x = sr.Y - crop.Top;
				y = w - sr.X + crop.Left - sr.Width;
			}

			var res =
				sc.IsDSP ?
				DocumentEnvironment.DocSignatureData.AddStampDSP(
					ii.DocumentID,
					ii.ImageID,
					DocumentEnvironment.CurEmp.ID,
					pm.PageNumberSorted + 1,
					x, y, //й
					100, 0, out recordId) :
				DocumentEnvironment.DocSignatureData.AddStamp(
					ii.DocumentID,
					ii.ImageID,
					DocumentEnvironment.CurEmp.ID,
					sc.StampID,
					pm.PageNumberSorted + 1,
					x, y, //й
					100, 0, out recordId);

			return res;
		}

		private void RegisterAndPutSettingStampOnImageAsync()
		{
			isSettingStamp = false;
			var saveVirtualRotation = 
				ImageIdentifierCurrent.ImageID > 0 && 
				DocumentEnvironment.DocSignatureData.IsImageSigned(ImageIdentifierCurrent.ImageID);

			if (
				settingStampCollection is StampCollection ssc &&
				documentModelCurrent is DocumentModel dm &&
				documentModelItemCurrent is DocumentModelItem dmi &&
				new ImageIdentifier(dmi) is ImageIdentifier ii &&
				ii.IsDBImage &&
				pageModelCurrent is PageModel pm &&
				settingStamp is not null &&
				settingStamp.RectangleStamp.IntersectsWith(pm.RectangleCrop))
			{
				pm.Stamps.Add(settingStamp);
				PaintPageModelSafeThread();

				var res = true;
				int? recordId = null;
				StampItem si = null;

				var saveTask = new Task(() =>
				{
					if (imageModelCurrent.HasBeenModified)
					{
						var schd = new SaveChangesDialog(
							false,
							DocumentEnvironment.ActionBefore.None,
							documentModelCurrent.DocumentID,
							null,
							false);

						this.SafeThreadInvoke(() => 
						{
							schd.SaveTask = new Task<bool>(() =>
								SaveChangesOfImageModelIfItIsDBDocument(ImageModelCurrent, documentModelItemCurrent, false));
							schd.ForceSaving();
							res = schd.ShowDialog() == DialogResult.Yes;
						});
					}
				});
				var registerStampTask = new Task(() =>
				{
					if (res)
					{
						res = RegiserStampInDB(ssc, ii, pm, out recordId);
					}
				});
				var finalTask = new Task(() => 
				{
					if(!res)
					{
						if (pm.Stamps.Contains(settingStamp))
						{
							pm.Stamps.Remove(settingStamp);
						}
					}

					OnSetStamp(pm, settingStamp.RectangleStamp.Location, settingStamp.SetStampType);
					settingStampCollection = null;
					settingStamp = null;
				});

				BatchProcessing([saveTask, registerStampTask, finalTask], false);
			}
		}

		private void SetSettingStampOnDrop(object o, DragEventArgs e)
		{
			if (
				e.Data?.GetData(typeof(StampCollection)) is StampCollection sc &&
				settingStampCollection is StampCollection ssc &&
				sc.StampID == ssc.StampID &&
				sc.TypeID == ssc.TypeID)
			{
				RegisterAndPutSettingStampOnImageAsync(); 
			}
		}

		private void SetSettingStampOnMouseDown(Point location)
		{
			if (isSettingStamp && settingStampCollection is StampCollection ssc)
			{
				RegisterAndPutSettingStampOnImageAsync();
			}
		}

		private void MoveStampOnMouseMove(Point location)
		{
			if (
				isSettingStamp &&
				settingStamp is not null &&
				pageModelCurrent is PageModel pm)
			{
				var pagePoint = GetPointOnPageModel(pm, location);

				var x = pagePoint.X;
				var y = pagePoint.Y;
				var h = settingStamp.RectangleStamp.Size.Height;
				var w = settingStamp.RectangleStamp.Size.Width;

				//коррекция, чтобы всегда хватать мышкой штамп за левый верхний угол
				if (pm.RotateType == RotateType.ToRight90)
				{
					y -= h;
				}
				else if (pm.RotateType == RotateType.UpDown)
				{
					x -= w;
					y -= h;
				}
				else if (pm.RotateType == RotateType.ToLeft90)
				{
					x -= w;
				}

				var crop = pm.RectangleCrop;
				x = x < crop.Left ? crop.Left : x > crop.Right - 1 ? crop.Right - 1 : x;
				y = y < crop.Top ? crop.Top : y > crop.Bottom - 1 ? crop.Bottom - 1 : y;
 
				settingStamp.RectangleStamp = new Rectangle(new Point(x, y), settingStamp.RectangleStamp.Size);
				pm.Stamps.Add(settingStamp);
				PaintPageModelSafeThread();
				pm.Stamps.Remove(settingStamp);
			}
		}
		#endregion
	}

	public enum DocControlImageEditorEvent
	{
		StartSaving,
		FinishSaving,
		FragmentSelectionChanged,
	}

	internal class ReadyToSetTiffAnnotation
	{
		private bool ready = false;
		private EditorAnnotationType? annotationType = null;

		public bool Ready => ready;
		public EditorAnnotationType? AnnotationType => annotationType;

		public void On(EditorAnnotationType annotationType)
		{
			ready = true;
			this.annotationType = annotationType;
		}

		public void Off() => ready = false;
	}
}