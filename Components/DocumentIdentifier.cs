namespace Kesco.Lib.Win.Document.Components
{
	/// <summary>
	/// структура для идентифицирования DocumentModel в Архиве Документов (кеширование и т.п.).
	/// две структуры идентичны (и в смысле hashcode), если все поля равны
	/// </summary>
	public readonly struct DocumentIdentifier
	{
		private readonly int documentID = 0;
		private readonly string fileName = null;

		public readonly int DocumentID => documentID;
		public readonly string FileName => fileName;
		public readonly bool IsDBDocument => documentID > 0;
		public readonly bool IsFile => !string.IsNullOrEmpty(fileName) && !IsDBDocument;

		/// <summary>
		/// идентификатор документов в Архиве Документов
		/// </summary>
		/// <param name="dm"></param>
		public DocumentIdentifier(DocumentModel dm)
		{
			if (dm.IsDBDocument)
			{
				this.documentID = dm.DocumentID;
			}
			else if (dm.IsFile)
			{
				this.fileName = dm.FileName;//!важно
			}
		}
	}
}
