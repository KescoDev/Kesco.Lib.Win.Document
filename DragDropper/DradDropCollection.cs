using Kesco.Lib.Win.Document.Components;

using System;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Text;

namespace Kesco.Lib.Win.Document.DragDropper
{
	public class DragDropCollections
	{
		public DocumentsCollection DocumentsCollection { get; set; }
		public StringCollection FileCollection { get; private set; } = new StringCollection();
		public LinkNameAndUrlCollection LinkNameAndUrlCollection { get; private set; } = new LinkNameAndUrlCollection();
		public LabelIndexCollection LabelIndexCollection { get; private set; } = new LabelIndexCollection();

		public void SortLinks(Comparison<Tuple<string, string>> comparison = null)
		{
			if (comparison is null)
			{
				comparison = (x, y) => string.Compare(x.Item1, y.Item1);
			}

			LinkNameAndUrlCollection.LinkNameAndUrlPairs?.Sort(comparison);
		}

		public string MakeAllLinksAsOneText()
		{
			return LinkNameAndUrlCollection?.LinkNameAndUrlPairs?
				.Select(x => x.Item2)
				.Aggregate(
					new StringBuilder(),
					(a, b) => a.AppendLine(b))
				.ToString();
		}

		public void MakeFile(string tempPathForDragDrop, string fileName, string fileContent)
		{
			var pathToInitialSave = Path.Combine(tempPathForDragDrop, fileName);

			using (StreamWriter sw = new StreamWriter(pathToInitialSave))
{
				sw.Write(fileContent);
			}

			FileCollection.Add(pathToInitialSave);
		}
	}
}
