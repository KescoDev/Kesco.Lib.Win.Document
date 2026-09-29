using Kesco.Lib.Win.Document.Items.VarListItem;
using System;

namespace Kesco.Lib.Win.Document.Components
{
	public class DocumentModelItem(DocumentModel parentDocument, int id, VariantType variantType) : 
		DocumentModelItem<DocumentModel>(parentDocument, id, variantType)
	{
		public string Text { get; set; }
		public bool NeedToDelete { get; set; }//используется при обновлении модели,
						      //чтобы отследить айтемы, которые нужно удалить
		public DateTime CreateTime { get; set; }
		public DateTime EditedTime { get; set; }
		public int PrintIndex { get; set; }
		public string ImageType { get; set; }
		public int PagesAmount { get; set; }
		public int ImageFileSize { get; set; }
		public int ArchiveID { get; set; }
		public int ImageIndex { get; set; } = 0;
	}
}