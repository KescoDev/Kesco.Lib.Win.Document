using System.Windows.Forms;

namespace Kesco.Lib.Win.Document.DragDropper
{
	public class DraggedData
	{
		private readonly Control control;
		private readonly IDraggedContent content;

		public Control Control => control;
		public IDraggedContent Content => content;

		public DraggedData(Control control, IDraggedContent content)
		{
			this.control = control;
			this.content = content;
		}
	}
}
