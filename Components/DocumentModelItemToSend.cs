using System;
using System.ComponentModel;
using System.IO;
using System.Windows.Forms;
using Kesco.Lib.Win.Document.Dialogs;
using Kesco.Lib.Win.Data.DALC.Documents;

namespace Kesco.Lib.Win.Document.Components
{
	/// <summary>
	/// модель представления изображения для формы отправки.
	/// особенности. объект этого типа строится не только для изображений документов из базы данных, но и для файлов (любого типа)
	/// </summary>
	public class DocumentModelItemToSend : DocumentModelItem<DocumentModelToSend>
	{
		public enum PropertyType
		{
			JustToNotify,
			HaveToSend,
			EditedFileSize,
			UseAutoFileToSendName,
			CustomFileToSendName
		}

		public enum PagesTypeEnum
		{
			All = 0,
			Span = 1,
			List = 2,
		}

		#region readonly fields
		private readonly int imageIndex = 0;
		private readonly DateTime creationTime;
		private readonly string originFileName;
		private readonly bool error = true;
		#endregion

		//поля, об изменении свойств которых оповещается
		#region notyfied fields
		private bool haveToSend;//меняется при выборе к отправке
		private long editedFileSize;//меняется при любом преобразовании файла
		private bool useAutoFileToSendName = true;
		private string customFileToSendName;//меняется при изменении названия
		#endregion

		#region public properties
		public int DocumentID => ParentDocument is null ? -1 : ParentDocument.DocumentID;
		public string DocumentName => ParentDocument is null ? string.Empty : ParentDocument.DocumentName;
		public SendRight SendRight => ParentDocument is null ? SendRight.CanNone : ParentDocument.SendRight;
		public int ImageIndex => imageIndex;
		public DateTime CreationTime => creationTime;
		public string OriginFileName => originFileName;
		public bool Error => error;
		public bool IsNotFromDB => ParentDocument is null || !ParentDocument.IsDBDocument;
		#endregion

		//свойства, об изменении которых оповещается
		#region public notyfied properties
		/// <summary>
		/// изменяется произвольно
		/// </summary>
		public bool JustToNotify
		{
			get => false;
			set
			{
				OnPropertyChanged(new PropertyChangedEventArgs($"{PropertyType.JustToNotify}"));
			}
		}

		/// <summary>
		/// изменяется при выборе к отправке
		/// </summary>
		public bool HaveToSend
		{
			get => haveToSend;
			set
			{
				if (haveToSend != value)
				{
					haveToSend = value;
					OnPropertyChanged(new PropertyChangedEventArgs($"{PropertyType.HaveToSend}"));
				}
			}
		}

		/// <summary>
		/// меняется при любом перезаписывании файла
		/// </summary>
		public long EditedFileSize 
		{
			get => editedFileSize;
			set
			{
				editedFileSize = value;//не проверяем на неравенство, чтобы уведомлялось при изменении файла и в случае, когда размер файла остался прежним
				OnPropertyChanged(new PropertyChangedEventArgs($"{PropertyType.EditedFileSize}"));
			}
		}

		/// <summary>
		/// меняется при изменении названия
		/// </summary>
		public bool UseAutoFileToSendName
		{
			get => useAutoFileToSendName;
			set
			{
				if (useAutoFileToSendName != value)
				{
					useAutoFileToSendName = value;
					OnPropertyChanged(new PropertyChangedEventArgs($"{PropertyType.UseAutoFileToSendName}"));
				}
			}
		}

		/// <summary>
		/// меняется при изменении названия
		/// </summary>
		public string CustomFileToSendName
		{
			get => customFileToSendName;
			set
			{
				if (customFileToSendName != value)
				{
					customFileToSendName = value;
					OnPropertyChanged(new PropertyChangedEventArgs($"{PropertyType.CustomFileToSendName}"));
				}
			}
		}
		#endregion

		#region public accessors
		public int FaxID { get; set; }
		public bool HasBeenPrinted { get; set; }

		#region chosen
		public PagesTypeEnum ChosenPagesType { get; set; }
		public string ChosenPagesAsString { get; set; } = string.Empty;
		#endregion

		#region technical
		public int LogId { get; set; }
		public SendType SendType { get; set; } = SendType.None;
		public string EditedFileName { get; set; }
		public TreeNode NodeTag { get; set; }
		public Label LabelTag { get; set; }
		#endregion
		#endregion

		public DocumentModelItemToSend(DocumentModelToSend parentProcessingDoc, DocumentModelItem dmi) : base(parentProcessingDoc, dmi.ID, dmi.VariantType)
		{
			ServerInfo server = null;

			this.IsMainImage = dmi.IsMainImage;
			this.imageIndex = dmi.ImageIndex;
			this.creationTime = dmi.CreateTime;
			this.editedFileSize = dmi.ImageFileSize;
			this.originFileName = DocumentEnvironment.GetFileNameFromData(dmi.ID, ref server);
			this.error = !CheckFileAccess(originFileName);

			haveToSend = dmi.IsSelected && !error;
		}

		public DocumentModelItemToSend(DocumentModelToSend parentDocument) : base(parentDocument, 0, Items.VarListItem.VariantType.MainImage)
		{
			this.originFileName = parentDocument.FileName;
			this.error = !CheckFileAccess(originFileName);
			var fi = new FileInfo(originFileName);
			this.editedFileSize = error ? 0 : fi.Length;

			haveToSend = !error;
		}

		#region Public methods
		/// <summary>
		/// применение сохранённых ранее параметров сохранения изображения в файл -- К УДАЛЕНИЮ ИЛИ ИЗМЕНЕНИЮ
		/// </summary>
		/// <param name="itspts">объект сохранённых параметров</param>
		/// <returns></returns>
		public bool NeedToBeUpdatedWithParameters(ImageToSendSaveParameters itspts) => false;

		/// <summary>
		/// расширение файла заглавными
		/// </summary>
		/// <returns></returns>
		public string GetOriginalExtension() => string.IsNullOrEmpty(originFileName) ? "" : new FileInfo(originFileName).Extension.Trim('.');

		/// <summary>
		/// строит имя файла для отправки. если заполнено CustomSendFileName, берёт его, иначе использует имя документа и индекс
		/// </summary>
		/// <returns></returns>
		public string BuildFileToSendName()
		{
			if (UseAutoFileToSendName || string.IsNullOrEmpty(CustomFileToSendName))
			{
				var docname_ = DocumentEnvironment.RepairDocumentLinkNameForFileSystem(DocumentName);
				var indexstring = IsMainImage || imageIndex < 1 ? string.Empty : $"_{imageIndex}";
				return $"{docname_}{indexstring}";
			}

			return CustomFileToSendName;
		}

		/// <summary>
		/// строковое представление размера файла для отображения
		/// </summary>
		/// <returns></returns>
		public string GetFileSizeAsString() => GetFileSizeAsString(this.EditedFileSize);

		/// <summary>
		/// общий статический метод преобразования размера файла в строку
		/// </summary>
		/// <param name="size"></param>
		/// <returns></returns>
		public static string GetFileSizeAsString(long size)
		{
			var res =
				size > 820000 ?
				$"{size / 1048576f:N0} MB" :
				size > 1024 ?
				$"{size / 1024f:N0} KB" :
				$"{size} B";

			return res;
		}

		/// <summary>
		/// Вызывает событие изменения свойства определённого типа
		/// </summary>
		/// <param name="type">тип свойства</param>
		public void RaiseProperyEvent(PropertyType type) => 
			OnPropertyChanged(new PropertyChangedEventArgs($"{type}"));
		#endregion

		#region Private methods
		private bool CheckFileAccess(string fileName)
		{
			try
			{
				using FileStream fs = new FileStream(fileName, FileMode.OpenOrCreate, FileAccess.Read, FileShare.None);
				fs.ReadByte();
				return true;
			}
			catch (Exception) { }

			return false;
		}
		#endregion
	}

	/// <summary>
	/// аргумент передачи объекта ImageToSend в качестве параметра оповещения о выборе объекта
	/// </summary>
	public class NotifyOfSelectedImageEventArgs(DocumentModelItemToSend imageToSend)
	{
		public DocumentModelItemToSend ImageToSend { get; private set; } = imageToSend;
	}

	/// <summary>
	/// делегат оповещения о выборе объекта ImageToSend
	/// </summary>
	/// <param name="sender"></param>
	/// <param name="e"></param>
	public delegate void NotifyOfSelectedImageEventHandler(object sender, NotifyOfSelectedImageEventArgs e);
}