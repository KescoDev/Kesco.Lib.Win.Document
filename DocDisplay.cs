using System;
using System.Data;

namespace Kesco.Lib.Win.Document
{
	/// <summary>
	/// Удобочитаемое название документа. Старое название класса DBDocString, методы Format, ShortFormat
	/// </summary>
	public class DocDisplay
	{
		public enum RepresentationType
		{
			Стандартный = 1,
			СтандартныйСописанием = 2,
			СтандартныйСкодом = 3,
			СтандартныйСкодомИописанием = 4,
			Полный = 5,
			ПолныйСописанием = 6,
			ПолныйСкодом = 7,
			ПолныйСкодомИописанием = 8
		}

		public object DocIdObject { get; set; }
		public object DocNameObject { get; set; }
		public object DocTypeObject { get; set; }
		public object DocNumberObject { get; set; }
		public object DocDateObject { get; set; }
		public object DocDescriptionObject { get; set; }

		public DocDisplay()
		{
		}

		public DocDisplay(DataRow row)
		{
			if (row != null && DocumentEnvironment.DocData != null)
			{
				DocIdObject = row[DocumentEnvironment.DocData.IDField];
				DocNameObject = row[DocumentEnvironment.DocData.NameField];
				DocTypeObject = row[DocumentEnvironment.DocData.DocTypeField];
				DocNumberObject = row[DocumentEnvironment.DocData.NumberField];
				DocDateObject = row[DocumentEnvironment.DocData.DateField];
				DocDescriptionObject = row[DocumentEnvironment.DocData.DescriptionField];
			}
		}

		/// <summary>
		/// Создаёт представление названия документа
		/// </summary>
		/// <param name="representationType">Тип представления названия документа</param>
		public string MakeRepresentation(RepresentationType representationType)
		{
			string result = string.Empty;
			bool useID = false;
			bool useDiscription = false;
			bool full = false;

			switch (representationType)
			{
				case RepresentationType.СтандартныйСописанием:
					useDiscription = true;
					break;
				case RepresentationType.СтандартныйСкодом:
					useID = true;
					break;
				case RepresentationType.СтандартныйСкодомИописанием:
					useID = true;
					useDiscription = true;
					break;
				case RepresentationType.Полный:
					full = true;
					break;
				case RepresentationType.ПолныйСописанием:
					full = true;
					useDiscription = true;
					break;
				case RepresentationType.ПолныйСкодом:
					full = true;
					useID = true;
					break;
				case RepresentationType.ПолныйСкодомИописанием:
					full = true;
					useID = true;
					useDiscription = true;
					break;
				default:
					break;
			}

			// код документа
			if (useID && !(DocIdObject is null) && DocIdObject is int)
			{
				result = $"[{(int)DocIdObject}]";
			}

			// название и тип документа
			{
				var docName = this.DocNameObject as string;
				var docType = DocTypeObject as string;

				if (!string.IsNullOrEmpty(docName))//если есть название документа, всегда используется название документа
				{
					if (!string.IsNullOrEmpty(result))
					{
						result = TextProcessor.StuffSpace(result);
					}

					result = $"{result}{docName}";

					//в версии "полный", если название есть и не совпадает с типом, то используется название + тип (через /)
					if (full && !string.IsNullOrEmpty(docType) && !(docName == docType))
					{
						result = $"{result} / {docType}";
					}
				}
				else if (!string.IsNullOrEmpty(docType))//если нет названия документа, всегда используется тип
				{
					if (!string.IsNullOrEmpty(result))
					{
						result = TextProcessor.StuffSpace(result);
					}

					result = $"{result}{docType}";
				}
			}

			// номер
			if (!string.IsNullOrEmpty(DocNumberObject as string))
			{
				if (!string.IsNullOrEmpty(result))
				{
					result = TextProcessor.StuffSpace(result);
				}

				result = $"{result}{DocumentEnvironment.StringResources.GetString("Num")}{DocNumberObject as string}";
			}

			// дата
			if (!(DocDateObject is null) && !DocDateObject.Equals(DBNull.Value) && DocDateObject is DateTime)
			{
				if (!string.IsNullOrEmpty(result))
				{
					result = TextProcessor.StuffSpace(result);
				}

				result = $"{result}{DocumentEnvironment.StringResources.GetString("Of")} {(DateTime)DocDateObject:dd.MM.yyyy}";
			}

			// описание
			if (useDiscription && !string.IsNullOrEmpty(DocDescriptionObject as string))
			{
				if (!string.IsNullOrEmpty(result))
				{
					result = TextProcessor.StuffSpace(result);
				}

				result = $"{result}({DocDescriptionObject as string})";
			}

			return result;
		}
	}
}