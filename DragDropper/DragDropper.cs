using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

using Kesco.Lib.Win.Document.Classes;
using Kesco.Lib.Win.Document.Components;

namespace Kesco.Lib.Win.Document.DragDropper
{
	public static class DragDropper
	{
		#region fields
		private const string ApplicationName = "DocView";//для формирования временной папки
		private static readonly string _tempPathForDragDrop;//директория временной папки
		private const DocDisplay.RepresentationType DocNameType = DocDisplay.RepresentationType.Стандартный; //формат названия перетаскиваемых файлов
		private static readonly int _timerDelay = 600;
		private static readonly Timer _timer;
		private static DraggedData _draggedData;
		#endregion

		#region constructor
		static DragDropper()
		{
			_tempPathForDragDrop = GetTempPathForDragDrop();
			ClearTempFolder();

			_timer = new Timer { Interval = _timerDelay };
			_timer.Tick += (s, e) => ProcessDragDrop();
		}
		#endregion

		#region public properties
		public static bool IsDragdropping => _timer.Enabled;
		public static MouseButtons MouseToDrag => MouseButtons.Left;
		public static int TimerDelay => _timerDelay;
		#endregion

		#region public methods
		public static void PrestartDragDrop(DraggedData data)//мышь проверяем на отправителе
		{
			_draggedData = data;
			_timer.Stop();
			_timer.Start();
		}

		public static void CancelDragDrop(object sender, MouseEventArgs e)
		{
			if (e.Button != MouseToDrag)
			{
				return;
			}

			_draggedData = null;
			_timer.Stop();
		}
		#endregion

		#region common methods
		private static void ProcessDragDrop()
		{
			if (_timer.Enabled)
			{
				_timer.Stop();

				ClearTempFolder();

				if (_draggedData is DraggedData dd) 
				{
					DragDropFromDraggedData(dd);
				} 
			}
		}

		private static string GetTempPathForDragDrop()
		{
			var applicationDataLocalPath = System.Environment.GetEnvironmentVariable("temp");//user/AppData/Local/Temp
			var pathComponents = new string[] { applicationDataLocalPath, ApplicationName };
			var tempPathForDragDrop = Path.Combine(pathComponents);//user/AppData/Local/Temp/DocView

			return tempPathForDragDrop;
		}

		private static void ClearTempFolder()
		{
			if (!Directory.Exists(_tempPathForDragDrop))
			{
				Directory.CreateDirectory(_tempPathForDragDrop);
				return;
			}

			try //если какой-то процесс занял файл в темп-папке, всё блокируется 
			{
				var pathInfo = new DirectoryInfo(_tempPathForDragDrop);
				var files = pathInfo.GetFiles();

				foreach (var file in files)
				{
					file.Delete();
				}
			}
			catch (Exception ex) 
			{
				//Lib.Win.Data.Env.WriteToLog(ex);
			}
		}

		private static string MakeDocumentShortName(int docId)
		{
			string shortDocumentName = string.Empty;

			try
			{
				shortDocumentName = new DocDisplay(DocumentEnvironment.GetDataRowFromDocId(docId))
					.MakeRepresentation(DocNameType);
			}
			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex);
			}

			return shortDocumentName;
		}

		private static string MakeLinkName(string documentShortName, int? imageIndex)
		{
			var documentLongName = DocumentEnvironment.MakeImageLinkName(documentShortName, imageIndex);
			documentLongName = DocumentEnvironment.RepairDocumentLinkNameForFileSystem(documentLongName);

			return documentLongName;
		}


		private static void PutDocumentIntoCollections(
			DragDropCollections dragDropCollections, 
			int docId, int? imageId = null, int? imageIndex = null, int? page = null)
		{
			var documentShortName = MakeDocumentShortName(docId);
			var linkName = MakeLinkName(documentShortName, imageIndex);
			var url = LinkAndProtocolHolder.MakeUrl(docId, imageId, page);
			var linkContent = LinkAndProtocolHolder.MakeLinkContent(documentShortName, url);
			var extension = LinkAndProtocolHolder.MakeExtension();
			dragDropCollections.LinkNameAndUrlCollection.LinkNameAndUrlPairs.Add(new Tuple<string, string>(linkName, url));
			dragDropCollections.MakeFile(_tempPathForDragDrop, $"{linkName}{extension}", linkContent);
		}
		#endregion

		private static void DragDropFromDraggedData(DraggedData dd)
		{
			var content = dd.Content;
			var control = dd.Control;
			var dataObjects = new DataObject();

			if (content is LabelIndexCollection lic && lic.Indexes.Any())
			{
				dataObjects.SetData(typeof(LabelIndexCollection), lic);
				control.DoDragDrop(dataObjects, DragDropEffects.All);
			}
			else if (content is StampCollection sc)
			{
				dataObjects.SetData(typeof(StampCollection), sc);
				control.DoDragDrop(dataObjects, DragDropEffects.All);
			}
			else if (content is DocumentsCollection dcs && dcs.Documents.Any())
			{
				dataObjects.SetData(typeof(DocumentsCollection), dcs);
				var dragDropCollection = new DragDropCollections();

				if (dcs.DocumentSource == DocumentSource.DataBase)
				{
					foreach (var doc in dcs.Documents)
					{
						var imageIndex = 0;

						if (doc.ItemsForView.Any())
						{
							foreach (var dmi in doc.ItemsForView)
							{
								int? currentImageIndex = null;

								if (!dmi.IsMainImage)
								{
									imageIndex++;
									currentImageIndex = imageIndex;
								}

								PutDocumentIntoCollections(dragDropCollection, (int)doc.DocumentID, dmi.ID, currentImageIndex, dmi.CapturedPage);
							}
						}
						else
						{
							PutDocumentIntoCollections(dragDropCollection, (int)doc.DocumentID);
						}
					}

					dragDropCollection.SortLinks();
					var fileCollection = dragDropCollection.FileCollection;
					var linksAsHTML = DocumentEnvironment.MakeAllLinksAsOneHtml(dragDropCollection.LinkNameAndUrlCollection.LinkNameAndUrlPairs);
					var linksAsText = dragDropCollection.MakeAllLinksAsOneText();

					dataObjects.SetFileDropList(fileCollection);
					dataObjects.SetText(linksAsHTML, TextDataFormat.Html);
					dataObjects.SetText(linksAsText);
				}

				control.DoDragDrop(dataObjects, DragDropEffects.All);
			}
		}
	}
}