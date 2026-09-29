using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Kesco.Lib.Win.Document.DragDropper
{
	/// <summary>
	/// коллекция для DragDropper для перетаскивания штампов
	/// </summary>
	public class StampCollection : IDraggedContent
	{
		public int StampID { get; private set; }
		public Image StampImage { get; private set; }
		public int TypeID { get; private set; }
		public Control Control { get; private set; }
		public bool IsDSP => TypeID == 101;

		public StampCollection(int stampID, int typeID, Image stampImage, Control control)
		{
			StampID = stampID;
			TypeID = typeID;
			StampImage = stampImage;
			Control = control;
		}
	}
}
