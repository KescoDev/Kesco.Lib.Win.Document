using Kesco.Lib.Win.Document.Controls;

using MSDN.Html.Editor;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Kesco.Lib.Win.Document.Dialogs
{
	public static class SendDocumentsFromArchiveDialogExtensions
	{
		/// <summary>
		/// Отображение всех контролов контрола с указанием уровня, типа родителя, имени родителя, типа и имени. для отладки
		/// </summary>
		/// <param name="control">контрол</param>
		/// <param name="index">не передавать ничего</param>
		/// <returns>список контролов</returns>
		public static List<string> GetControlsList(this Control control, string index = "0")
		{
			var descr = new List<string>();

			var parent = control.Parent;
			var parType = parent is null ? "null" : parent.GetType().Name;
			var parName = parent is null ? "null" : parent.Name;

			descr.Add($"index: {index}, parent type: {parType}, parent name: {parName}, type: {control.GetType().Name}, name: {control.Name}");

			if (control.Controls.Count > 0)
			{
				var i = 0;
				var newindex = $"{index}_{i}";

				foreach (var obj in control.Controls)
				{
					if (obj is Control cntrl)
					{
						descr.AddRange(GetControlsList(cntrl, newindex));
						i++;
						newindex = $"{index}_{i}";
					}
				}
			}

			return descr;
		}

		/// <summary>
		/// Возвращает все контролы контрола (по выбранному типу. если тип=null, то контролы всех типов) первого уровня. для отладки
		/// </summary>
		/// <param name="control">контрол</param>
		/// <param name="type">тип чайлда</param>
		/// <returns>контролы-чайлды</returns>
		public static IEnumerable<object> GetControls(this Control control, Type type = null)
		{
			foreach (var child in control.Controls)
			{
				if (!(type is null) && control.GetType() != type)
				{
					continue;
				}

				yield return child;
			}
		}

		/// <summary>
		/// Отображение всех контролов контрола рекурсивно. Для отладки
		/// </summary>
		/// <param name="control"></param>
		/// <returns></returns>
		public static List<object> GetControlsRecursive(this Control control)
		{
			var descr = new List<object> {control};

			if (control.Controls.Count > 0)
			{
				foreach (var obj in control.Controls)
				{
					if (obj is Control cntrl)
					{
						descr.AddRange(GetControlsRecursive(cntrl));
					}
				}
			}

			return descr;
		}

		/// <summary>
		/// Исправляет кривые границы отображения панели инструментов для HtmlEditorControl
		/// </summary>
		/// <param name="editor"></param>
		public static void SmoothToolStripPanelEdge(this HtmlEditorControl editor)
		{
			if (editor is null)
			{
				return;
			}

			//чтобы ровная граница заголовка была
			if (
				!(editor.Controls is null) &&
				editor.Controls.Count > 0 &&
				editor.Controls[0] is ToolStripContainer tsc &&
				tsc.TopToolStripPanel is ToolStripPanel ttsp &&
				tsc.ContentPanel is ToolStripContentPanel tscp &&
				ttsp.Controls.Count > 0 &&
				ttsp.Controls[0] is ToolStrip ts
			)
			{
				ttsp.BackColor = Color.White;
				ts.AutoSize = false;

				ttsp.SizeChanged += (o, e) =>
				{
					ts.Width = ttsp.Width;//растягиваем тулстрип
				};
			}
		}

		/// <summary>
		/// Настраивает перетаскивание для HtmlEditorControl
		/// </summary>
		/// <param name="editor"></param>
		public static void SetupHTMLEditorDragDrop(this HtmlEditorControl editor, CreateEmailControl cmc)
		{
			if (editor is null || cmc is null)
			{
				return;
			}

			string[] dragData = null;

			if (
				editor.Controls.Count > 0 &&
				editor.Controls[0] is ToolStripContainer tsc &&
				tsc.Controls[0] is Control ctrl0 &&
				ctrl0.Controls[0] is WebBrowser wb &&
				wb.Document is HtmlDocument doc
			)
			{
				cmc.AllowDrop = true;
				cmc.DragEnter += (o, e) =>
				{
					if ((string[])e.Data.GetData(DataFormats.FileDrop) is string[] files)
					{
						dragData = files;
					}
				};

				cmc.AddDocumentsByDropping += (o, e) => dragData = null;

				doc.MouseOver += (o, e) => 
				{
					if (dragData is string[] data)
					{
						foreach (var fullFilename in data)
						{
							var filename = new FileInfo(fullFilename)?.Name;
							editor.InnerHtml = $"<p>{filename}</p>" + editor.InnerHtml;
						}
					}

					dragData = null;
				};
			}
		}

		/// <summary>
		/// Рисует заданную рамку вокруг контрола, добавленного в TableLayoutPanel 
		/// Применять после установки маргинов контрола и после добавления контрола в TableLayoutPanel
		/// </summary>
		/// <param name="control">контрол</param>
		/// <param name="borderPen">Pen рамки</param>
		public static void PartialBordering(this Control control, Pen borderPen)
		{
			if (control is null || !(control.Parent is TableLayoutPanel tableLayoutPanel) || borderPen is null || borderPen.Width == 0)
			{
				return;
			}

			control.Margin = new Padding(
					control.Margin.Left + (int)(borderPen.Width * 1.5),
					control.Margin.Top + (int)(borderPen.Width * 1.5),
					control.Margin.Right + (int)(borderPen.Width * 1.5),
					control.Margin.Bottom + (int)(borderPen.Width * 1.5));

			tableLayoutPanel.CellPaint += (sender, e) =>
			{
				var paintedControl = tableLayoutPanel.GetControlFromPosition(e.Column, e.Row);

				if (paintedControl == control)
				{
					var rec = control.Bounds;
					rec.Width += (int)borderPen.Width;
					rec.Height += (int)borderPen.Width;
					rec.X -= (int)(borderPen.Width == 1 ? 1 : borderPen.Width / 2);
					rec.Y -= (int)(borderPen.Width == 1 ? 1 : borderPen.Width / 2);
					e.Graphics.DrawRectangle(borderPen, rec);
				}
			};
		}

		/// <summary>
		/// Устанавливает макс и мин размеры бокса в строках плюс упрощает формат вводимого текста
		/// </summary>
		/// <param name="richTextBox">бокс</param>
		/// <param name="maxLines">Максимальное количество строк в боксе</param>
		public static void SimplifyTextFormatAndFitLines(this RichTextBox richTextBox, int basicMarginSize)
		{
			var resizeTimer = new Timer() { Interval = 400 };

			richTextBox.Margin = new Padding(basicMarginSize, basicMarginSize, 0, basicMarginSize);
			richTextBox.BorderStyle = BorderStyle.None;

			if (richTextBox is null)
			{
				return;
			}

			richTextBox.RichTextBoxAutoresize();
			richTextBox.MinimumSize = new Size(0, richTextBox.Size.Height);

			richTextBox.TextChanged += (o, e) => 
			{ 
				resizeTimer.Stop();
				resizeTimer.Start();
			};

			resizeTimer.Tick += (o, e) => 
			{
				resizeTimer.Stop();

				if (richTextBox is null)
				{
					resizeTimer.Dispose();
				}
				else
				{
					richTextBox.RichTextBoxAutoresize();
				}
			};
		}

		/// <summary>
		/// подгоняет размеры richtextboxa под текст с учётом заданного разрешённого количества строк
		/// </summary>
		/// <param name="richTextBox"></param>
		/// <param name="maxLines">максимальное количество строк</param>
		public static void RichTextBoxAutoresize(this Control control)
		{
			if (!(control is RichTextBox richTextBox))
			{
				return;
			}

			var text = string.IsNullOrEmpty(richTextBox.Text) ? " " : richTextBox.Text;
			var size = TextRenderer.MeasureText(text, richTextBox.Font);
			var height = size.Height;
			var width = size.Width;

			width = richTextBox.Size.Width > width ? richTextBox.Size.Width : width;
			richTextBox.Size = new Size(width, height);
		}

		/// <summary>
		/// Устанавливает размер под заданное число цифр в NumericUpDown
		/// </summary>
		/// <param name="numericUpDown">контрол</param>
		/// <param name="numberOfDigits">количество цифр</param>
		public static void SetPrefferedSize(this NumericUpDown numericUpDown, int numberOfDigits)
		{
			var maxNumber = (decimal)Math.Pow(10, numberOfDigits + 1);

			var sampleNumericUpDown = new NumericUpDown()
			{
				Maximum = maxNumber,
				Value = maxNumber - 1,
				Font = numericUpDown.Font,
			};

			numericUpDown.Size = sampleNumericUpDown.PreferredSize;
		}

		/// <summary>
		/// Настраивает выделение всего текста по тройному щелчку мыши
		/// </summary>
		/// <param name="box"></param>
		public static void SetupTripleClickSelection(this TextBox box)
		{
			box.TextChanged += (o, e) =>
			{
				box.Tag = 0;
			};

			box.MouseClick += (o, e) =>
			{
				if (e.Button == MouseButtons.Left && box.Tag is int clicks && clicks == 2)
				{
					box.SelectionStart = 0;
					box.SelectionLength = box.Text.Length;
					box.Tag = 0;
				}
			};

			box.MouseDoubleClick += (o, e) =>
			{
				if (e.Button == MouseButtons.Left)
				{
					box.Tag = 2;
				}
			};
		}

		public static Point Plus(this Point p1, Point p2) => new Point(p1.X + p2.X, p1.Y + p2.Y);
		public static Point Minus(this Point p1, Point p2) => new Point(p1.X - p2.X, p1.Y - p2.Y);
	}
}
