using Kesco.Lib.Win.Document.Dialogs;

using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;

namespace Kesco.Lib.Win.Document.Components
{
	/// <summary>
	/// класс для создания и парсинга маркировки отправляемых из архива файлов 
	/// нужно для того, чтобы файлы можно было открыть в архиве как сохранённые документы
	/// структура маркировки "00714D50-{logId:X4}#{logPostfix}-{imageID:X4}-{empId.ID:X4}" 
	/// где logPosfix пустой или "D" для сохранённых файлов, а "E" для отправленных по Email
	/// </summary>
	public class ImageToSendLogParameters
	{
		private static readonly string mainPrefix = "00714D50";
		private static readonly char partsSeparator = '-';
		private static readonly string downloadLogPostfix = "D";
		private static readonly string emailLogPostfix = "E";
		private static readonly char sendTypeSeparator = '#';

		public int ImageId { get; private set; }

		public int LogId { get; private set; }

		public int EmpId { get; private set; }

		public SendType SendType { get; private set; }

		private ImageToSendLogParameters(int imageId, int logId, int empId, SendType sendType)//конструктор приватный!
		{
			ImageId = imageId;
			LogId = logId;
			EmpId = empId;
			SendType = sendType;
		}

		#region public methods
		/// <summary>
		/// возвращает параметры логирования выгрузки из файла, если они были помечены метками выгрузки из архива
		/// если не были помечены, возвращает null
		/// </summary>
		/// <param name="fileInfo">файл инфо файла</param>
		/// <returns></returns>
		public static ImageToSendLogParameters FetchMarkAndGetImageToSendLogParameters(FileInfo fileInfo)
		{
			try
			{
				var fileBites = File.ReadAllBytes(fileInfo.FullName);
				var rawMarks = DocumentImageEditor.Tools.ReadWriteDrawExtensions.GetRawMarks(fileBites);

				foreach (var rawMark in rawMarks)
				{
					if (ParseMark(rawMark) is ImageToSendLogParameters itslp)
					{
						return itslp;
					}
				}
			}
			catch (Exception) { }

			return null;
		}
		#endregion

		public static string BuildMark(DocumentModelItemToSend its)
		{
			var logId = its.LogId;
			var sendType = its.SendType;

			if (its is null || its.ID < 1 || logId < 1 || sendType == SendType.None || DocumentEnvironment.CurEmp is null || DocumentEnvironment.CurEmp.ID < 1)
			{
				return null;
			}

			var logPostfix = 
				sendType == SendType.Disk ? "#D" : 
				sendType == SendType.Email ? "#E" : 
				string.Empty;

			string retVal = 
				$"{mainPrefix}{partsSeparator}{logId:X4}{logPostfix}{partsSeparator}{its.ID:X4}{partsSeparator}{DocumentEnvironment.CurEmp.ID:X4}";

			return retVal;
		}

		private static ImageToSendLogParameters ParseMark(string mark)
		{
			if (string.IsNullOrEmpty(mark))
			{
				return null;
			}

			var words = mark.Split(partsSeparator);

			if (words.Length != 4)
			{
				return null;
			}

			var prefixPart = words[0];
			var logPart = words[1];
			var imageIdPart = words[2];
			var empIdPart = words[3];

			if (prefixPart != mainPrefix)
			{
				return null;
			}

			string logIdPart;
			string logTypePart;

			if (logPart.Contains(sendTypeSeparator))
			{
				var logWords = logPart.Split(sendTypeSeparator);

				if (logWords.Length != 2)
				{
					return null;
				}

				logIdPart = logWords[0];
				logTypePart = logWords[1];
			}
			else
			{
				logIdPart = logPart;
				logTypePart = downloadLogPostfix;//когда маркировались только сохранённые на диск файлы и не было постфикса для типа отправки
			}

			if (!int.TryParse(logIdPart, System.Globalization.NumberStyles.HexNumber, null, out int logId) || logId < 1)
			{
				return null;
			}

			SendType sendType =
				logTypePart == downloadLogPostfix ? SendType.Disk :
				logTypePart == emailLogPostfix ? SendType.Email :
				SendType.None;

			if (sendType == SendType.None)
			{
				return null;
			}

			if (!int.TryParse(imageIdPart, System.Globalization.NumberStyles.HexNumber, null, out int imageId) || imageId < 1)
			{
				return null;
			}

			if (!int.TryParse(empIdPart, System.Globalization.NumberStyles.HexNumber, null, out int empId) || empId < 1)
			{
				return null;
			}

			return new ImageToSendLogParameters(imageId, logId, empId, sendType);
		}
	}
}
