using Kesco.Lib.Win.Data.Documents;
using Kesco.Lib.Win.Document.Dialogs;
using System.Collections.Generic;
using System.Data;

namespace Kesco.Lib.Win.Document.Components
{
	/// <summary>
	/// класс для сохранения и загрузки параметров изображений для отправки из Архива
	/// </summary>
	public class ImageToSendSaveParameters
	{
		#region static fields
		private static readonly string separator = " | ";
		private static readonly string imageIdInd = "i=";
		private static readonly string pageTypeInd = "pt=";
		private static readonly string pageInd = "p=";
		private static readonly string formatTypeInd = "ft=";
		private static readonly string colorTypeInd = "ct=";
		private static readonly string notesTypeInd = "nt=";
		private static readonly string burnStampsInd = "bs=";
		private static readonly string fileNameInd = "fn=";
		#endregion

		#region fields
		private readonly string docName;
		private readonly int imageID;
		private readonly DocumentModelItemToSend.PagesTypeEnum pagesType;
		private readonly string pagesAsString;
		private readonly DocumentImageEditor.Models.ImageFileFormat formatType;
		private readonly DocumentImageEditor.Models.ColorizeType colorType;
		private readonly DocumentImageEditor.Models.ExtraObjectsSaveType notesType;
		private readonly DocumentImageEditor.Models.ExtraObjectsSaveType burnStamps;
		private readonly string fileName;
		#endregion

		#region public properties
		public string DocName => docName;
		public int ImageID => imageID;
		public DocumentModelItemToSend.PagesTypeEnum PagesType => pagesType;
		public string PagesAsString => pagesAsString;
		public DocumentImageEditor.Models.ImageFileFormat FormatType => formatType;
		public DocumentImageEditor.Models.ColorizeType ColorType => colorType;
		public DocumentImageEditor.Models.ExtraObjectsSaveType NotesType => notesType;
		public DocumentImageEditor.Models.ExtraObjectsSaveType BurnStamps => burnStamps;

		public string FileName => fileName;
		#endregion

		public ImageToSendSaveParameters(int imageID, DocumentModelItemToSend.PagesTypeEnum pagesType, string pages,
			DocumentImageEditor.Models.ImageFileFormat formatType, DocumentImageEditor.Models.ColorizeType colorType, 
			DocumentImageEditor.Models.ExtraObjectsSaveType notesType, DocumentImageEditor.Models.ExtraObjectsSaveType burnStamps, string fileName)
		{
			this.imageID = imageID;
			this.pagesType = pagesType;
			this.pagesAsString = pages?? string.Empty;
			this.formatType = formatType;
			this.colorType = colorType;
			this.notesType = notesType;
			this.burnStamps = burnStamps;
			this.fileName = fileName;
		}

		public ImageToSendSaveParameters(DocumentModelItemToSend its)
		{
			var name = new System.IO.FileInfo(its.OriginFileName).Name;

			this.docName = string.IsNullOrEmpty(name) ? its.DocumentName : name;
			this.imageID = its.ID;
			this.pagesType = its.ChosenPagesType;
			this.pagesAsString = its.ChosenPagesAsString?? string.Empty;
			//this.formatType = its.ImageModel.ImageFileFormatChosen;
			//this.colorType = its.ChosenColorType;
			//this.notesType = its.ChosenNotesType;
			//this.burnStamps = its.ChosenBurnStamps;
			this.fileName = its.CustomFileToSendName;
		}

		/// <summary>
		/// Получение списка параметров изображений для отправки из Архива, привязанного к папке -- ПОКА НЕ ИСПОЛЬЗОВАТЬ!!!
		/// </summary>
		/// <param name="data">DALC для сохранённых параметров</param>
		/// <param name="folderID">id папки</param>
		/// <param name="empID">id сотрудника</param>
		/// <param name="sendType">тип отправки</param>
		/// <returns></returns>
		public static List<ImageToSendSaveParameters> GetImagesToSendSaveParametersFromFolder(DocImageToSendDALC data, int folderID, int empID, SendType sendType)
		{
			var res = new List<ImageToSendSaveParameters>();
			var rows = data.GetDocImagesToSend(folderID, empID, (int)sendType).Rows;

			foreach (DataRow row in rows)
			{
				var imageId = (int)row[DocImageToSendDALC.ImageIDField];
				var pageType = (DocumentModelItemToSend.PagesTypeEnum)(byte)row[DocImageToSendDALC.PagesTypeField];
				var pages = $"{row[DocImageToSendDALC.PagesField]}"?? string.Empty;
				var formatType = (DocumentImageEditor.Models.ImageFileFormat)(byte)row[DocImageToSendDALC.FormatTypeField];
				var colorType = (DocumentImageEditor.Models.ColorizeType)(byte)row[DocImageToSendDALC.ColorTypeField];
				var notesType = (DocumentImageEditor.Models.ExtraObjectsSaveType)row[DocImageToSendDALC.NotesField];
				var burnStamps = (DocumentImageEditor.Models.ExtraObjectsSaveType)row[DocImageToSendDALC.StampsField];
				var fileName = $"{row[DocImageToSendDALC.FileNameField]}";

				res.Add(new ImageToSendSaveParameters(imageId, pageType, pages, formatType, colorType, notesType, burnStamps, fileName));
			}

			return res;
		}

		public override string ToString()
		{
			return
				$"{imageIdInd}{imageID}{separator}" +
				$"{pageTypeInd}{pagesType}{separator}" +
				$"{pageInd}{pagesAsString}{separator}" +
				$"{formatTypeInd}{formatType}{separator}" +
				$"{colorTypeInd}{colorType}{separator}" +
				$"{notesTypeInd}{notesType}{separator}" +
				$"{burnStampsInd}{burnStamps}{separator}" +
				$"{fileNameInd}{fileName}";
		}
	}
}