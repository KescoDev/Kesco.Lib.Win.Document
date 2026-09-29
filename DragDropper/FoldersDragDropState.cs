using Kesco.Lib.Win.Data.Temp.Objects;
using Kesco.Lib.Win.Document.Components;

namespace Kesco.Lib.Win.Document.DragDropper
{
	public class FoldersDragDropState
	{
		public bool CanDrop { get; set; } = false;
		public DocumentsCollection DocumentsCollection { get; set; } = null;
		public Employee Employee { get; set; } = null;
	}
}