namespace Kesco.Lib.Win.Document.Components
{
	/// <summary>
	/// структура для идентифицирования ImageModel в Архиве Документов (кеширование и т.п.).
	/// две структуры идентичны (и в смысле hashcode), если все поля равны
	/// </summary>
	public readonly struct ImageIdentifier
	{
		private readonly int imageID = 0;
		private readonly int documentID = 0;
		private readonly string fileName = null;

		public readonly int ImageID => imageID;
		public readonly int DocumentID => documentID;
		public readonly string FileName => fileName;
		public readonly bool IsDBImage => documentID > 0 && imageID > 0;
		public readonly bool IsFile => !string.IsNullOrEmpty(fileName) && !IsDBImage;
		public readonly bool IsImage => IsDBImage || IsFile;

		/// <summary>
		/// идентификатор для произвольной модели документа
		/// </summary>
		/// <param name="dm"></param>
		public ImageIdentifier(DocumentModelBase dm)
		{
			if (dm is not null)
			{
				if (dm.IsDBDocument && dm.HasItems)
				{
					if (dm.ItemSelected is DocumentModelItemBase ims && ims.ID > 0)
					{
						this.imageID = ims.ID;
						this.documentID = dm.DocumentID;
					}
				}
				else
				{
					this.fileName = dm.FileName;//важно! идентифицируется именно по изначальному имени файла
				}
			}
		}

		/// <summary>
		/// идентификатор для компоненты модели документа
		/// </summary>
		/// <param name="dm"></param>
		public ImageIdentifier(DocumentModelItemBase dmi)
		{
			if (dmi is not null && dmi.IsImage && dmi.ParentDocument is DocumentModelBase dm)
			{
				this.imageID = dmi.ID;
				this.documentID = dm.DocumentID;
			}
		}

		/// <summary>
		/// идентификатор для документа из базы данных
		/// </summary>
		/// <param name="imageID">код изображения документа</param>
		/// <param name="documentID">код документа</param>
		public ImageIdentifier(int documentID, int imageID)
		{
			if (documentID > 0 && imageID > 0)
			{
				this.imageID = imageID;
				this.documentID = documentID;
			}
		}

		/// <summary>
		/// идентификатор для файла из файловой системы
		/// </summary>
		/// <param name="fileName">имя файла</param>
		public ImageIdentifier(string fileName) =>
			this.fileName = fileName;

		public static ImageIdentifier Empty => new ImageIdentifier();
	}
}