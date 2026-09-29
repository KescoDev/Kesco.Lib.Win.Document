using System.Collections.Generic;

namespace Kesco.Lib.Win.Document.DragDropper
{
	/// <summary>
	/// Класс-обёртка для значения индекса перетаскиваемого лейбла файла отправки
	/// </summary>
	public class LabelIndexCollection : IDraggedContent
	{
		private readonly List<int> indexes = new List<int>();
		public List<int> Indexes => indexes;

		public LabelIndexCollection()
		{
		}
	}
}
