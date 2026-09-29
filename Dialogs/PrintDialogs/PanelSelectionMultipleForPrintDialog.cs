using Kesco.Lib.Win.DocumentImageEditor.Models;
using Kesco.Lib.Win.DocumentImageEditor.Tools;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Kesco.Lib.Win.Document.Dialogs.PrintDialogs
{
	public class PanelSelectionMultipleForPrintDialog : PanelSelectionMultiple
	{
		private readonly Timer selectMultipleTimer = new Timer() { Interval = 2000, };

		public PanelSelectionMultipleForPrintDialog() : base() 
		{
			this.selectMultipleTimer.Tick += SelectMultiplePagesSafeThread;
		}

		protected override void FilterTextBoxPagesSelectedMultipleInput(object _, KeyPressEventArgs e)
		{
			if (!canReactOnTextChanged)
			{
				return;
			}

			var s = e.KeyChar;
			e.Handled = !(char.IsDigit(s) || s == SelectMultipleHandler.Div1 || s == SelectMultipleHandler.Div2);

			selectMultipleTimer.Stop();
			selectMultipleTimer.Start();
		}

		public override void SelectMultiplePagesSafeThread(object _ = null, EventArgs __ = null)
		{
			selectMultipleTimer.Stop();

			this.SafeThreadInvoke(() =>
			{
				if (
					ImageModelCurrent is not null &&
					ImageModelCurrent.GetSortedPages().ToList() is List<PageModel> pagesSorted && pagesSorted.Any())
				{
					if (SelectMultipleHandler.TryParsePagesSelectedMultipleText(
						textBoxPagesSelectedMultiple.Text, pagesSorted.Count, out List<int> parsed) && parsed.Any())
					{
						PageModel lastPage = ImageModelCurrent.GetPageModelCurrent();

						for (var i = 0; i < pagesSorted.Count; i++)
						{
							var page = pagesSorted[i];
							page.IsSelectedMultiple = parsed.Contains(i);
							lastPage = page.IsSelectedMultiple ? page : lastPage;
						}

						if (lastPage is not null)//последняя отмеченная страница
						{
							lastPage.IsSelectedSingle = true;
						}
					}

					//проверка, нужно ли менять текст.
					//иногда текст м.б. новым, но ни одного события об изменении коллекции выделенных страниц не вызывается.
					//например, ранее уже были выбраны все страницы (1-8), а мы выбрали больший диапазон, чем всего страниц (напр., 1-20).
					var selectedNew = ImageModelCurrent.PagesSelectedMultiple
						.Where(x => pagesSorted.Contains(x))
						.Select(y => pagesSorted.IndexOf(y))
						.OrderBy(z => z).ToList();
					var newText = SelectMultipleHandler.GetPagesSelectedMultipleAsText(selectedNew);

					//тогда надо переписать значение текстбокса
					if (textBoxPagesSelectedMultiple.Text != newText)
					{
						textBoxPagesSelectedMultiple.Text = newText;
						textBoxPagesSelectedMultiple.Select(textBoxPagesSelectedMultiple.Text.Length, 0);
					}
				}
			});
		}
	}
}