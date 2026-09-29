using System;
using System.Collections.Generic;

namespace Kesco.Lib.Win.Document.DragDropper
{
	/// <summary>
	/// Класс-обёртка для ссылки на изображение документа
	/// </summary>
	public class LinkNameAndUrlCollection
	{
		private readonly List<Tuple<string, string>> linkNameAndUrlPairs = new List<Tuple<string, string>>();
		public List<Tuple<string, string>> LinkNameAndUrlPairs => linkNameAndUrlPairs;

		public LinkNameAndUrlCollection()
		{
		}
	}
}
