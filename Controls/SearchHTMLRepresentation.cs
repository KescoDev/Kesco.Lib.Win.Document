using System;
using System.Drawing;
using System.Windows.Forms;

namespace Kesco.Lib.Win.Document.Controls
{
	public delegate void Command_EventHandler(Label label);

	public class SearchHTMLRepresentation : UserControl
	{
		private FlowLayoutPanel mainPanel;
		private readonly Font font = new Font("Verdana", 8);
		public event Command_EventHandler Command;

		public SearchHTMLRepresentation()
		{
			InitializeComponent();
		}

		/// <summary>
		///   Required method for Designer support - do not modify the contents of this method with the code editor.
		/// </summary>
		private void InitializeComponent()
		{
			this.mainPanel = new FlowLayoutPanel();
			this.SuspendLayout();
			// 
			// mainPanel
			// 
			this.mainPanel.AutoScroll = true;
			this.mainPanel.FlowDirection = FlowDirection.TopDown;
			this.mainPanel.BackColor = Color.White;
			this.mainPanel.BorderStyle = BorderStyle.Fixed3D;
			this.mainPanel.Dock = DockStyle.Fill;
			this.mainPanel.Location = new Point(0, 0);
			this.mainPanel.Name = "mainPanel";
			this.mainPanel.Size = new Size(400, 328);
			this.mainPanel.TabIndex = 0;
			// 
			// OptionsSettings
			// 
			this.Controls.Add(this.mainPanel);
			this.DoubleBuffered = true;
			this.Name = "SearchHTMLRepresentation";
			this.Size = new Size(400, 328);
			this.ResumeLayout(false);
		}

		protected override void Dispose(bool disposing)
		{
			base.Dispose(disposing);
		}

		#region old
		//public void AddSettings(string sett)
		//{
		//	mainPanel.Controls.Clear();

		//	if (string.IsNullOrEmpty(sett))
		//	{
		//		return;
		//	}

		//	int x = 0;
		//	int y = 0;

		//	string[] split = sett
		//		.TrimEnd('\n')
		//		.Split(new[] { "\n", "<br>" }, int.MaxValue, StringSplitOptions.RemoveEmptyEntries);

		//	for (int i = 0; i < split.Length; i++)
		//	{
		//		if (i != 0)
		//		{
		//			split[i] = split[i].Trim();
		//		}

		//		string newText = split[i].Replace("<br>", string.Empty);
		//		var basicLabel = new Label { AutoSize = true, Font = new Font("Verdana", 8), Text = newText, Dock = DockStyle.Fill };

		//		mainPanel.Controls.Add(basicLabel);
		//		int startIndex = newText.IndexOf("<A href=");
		//		if (startIndex > 0)
		//		{
		//			basicLabel.Text = newText.Substring(0, startIndex).TrimEnd('[').TrimEnd(' ') + " [";
		//			x += basicLabel.Width;
		//		}
		//		while (startIndex > 0)
		//		{
		//			string id = newText.Substring(startIndex + 8, newText.IndexOf('>', startIndex) - startIndex - 8);
		//			string tmpStr = newText.Substring(startIndex + 8 + id.Length + 1,
		//											  newText.IndexOf("</A>", startIndex) - startIndex - 8 - id.Length - 1);
		//			bool italic = tmpStr.IndexOf("<i>") != -1;
		//			if (italic)
		//			{
		//				int index = 0;
		//				do
		//				{
		//					index = tmpStr.IndexOf("<i>", index);
		//					CreateLinkLabel(
		//						tmpStr.Substring(tmpStr.IndexOf("<i>", index) + 3,
		//										 tmpStr.IndexOf("</i>", index) - index - 3), id, true, ref x, y);
		//					index = tmpStr.IndexOf("</i>", index) + 4;
		//					CreateLinkLabel(tmpStr.Substring(index, ((tmpStr.IndexOf("<i>", index) != -1)
		//																 ? (tmpStr.IndexOf("<i>", index) - index)
		//																 : tmpStr.Length - index)), id, false, ref x,
		//									y);
		//				} while (tmpStr.IndexOf("<i>", index) != -1);
		//			}
		//			else
		//				CreateLinkLabel(tmpStr, id, false, ref x, y);
		//			int tempIndex = startIndex;
		//			startIndex = newText.IndexOf("<A href=", startIndex + 8);
		//			var l2 = new Label
		//			{
		//				AutoSize = true,
		//				Font = new Font("Verdana", 8),
		//				Text =
		//								 newText.Substring(newText.IndexOf("</A>", tempIndex) + 4,
		//												   (startIndex > 0 ? startIndex : newText.Length) - newText.IndexOf("</A>", tempIndex) - 4).
		//								 Trim(),
		//				Location = new Point(x, y)
		//			};
		//			mainPanel.Controls.Add(l2);
		//			x += l2.Width;
		//		}

		//		basicLabel.Location = new Point(0, y);
		//		y += basicLabel.Height;
		//		x = 0;
		//	}
		//}

		//private void CreateLinkLabel(string text, object tag, bool italic, ref int x, int y)
		//{
		//	var lLab = new Label
		//	{
		//		AutoSize = true,
		//		Cursor = Cursors.Hand,
		//		ForeColor = Color.Blue,
		//		Font = !italic ? new Font("Verdana", 8) : new Font("Verdana", 8, FontStyle.Italic),
		//		Text = text,
		//		Tag = tag,
		//		Location = new Point(x, y)
		//	};
		//	lLab.Click += lLab_Click;
		//	mainPanel.Controls.Add(lLab);
		//	x += lLab.Width;
		//}
		#endregion

		public void BuildRepresentation(string searchStringAsHtml)
		{
			mainPanel.Controls.Clear();
			string[] parts = searchStringAsHtml.Split(new[] { "\n", "<br>" }, StringSplitOptions.RemoveEmptyEntries);//разбиваем на строки запросов

			foreach (var part in parts)
			{
				BuildLabels(part.Trim());
			}
		}

		private void BuildLabels(string text)
		{
			var panel = new FlowLayoutPanel() 
			{	
				AutoSize = true,
			};

			mainPanel.Controls.Add(panel);

			var ahref = "<A href=";
			var close = ">";
			var aclose = "</A>";

			var startIndex = 0;//двигаемся по тексту

			while (startIndex >= 0 && startIndex < text.Length)//пока внутри текста
			{
				var ahrefIndex = text.IndexOf(ahref, startIndex);//первый ahref
				
				if (ahrefIndex < 0)//не нашли
				{
					panel.Controls.Add(MakeSimpleLabel(text.Substring(startIndex)));//текст начиная от индекса и до конца -- в лейбл
					return;//заканчиваем поиск
				}

				var startLabelText = text.Substring(startIndex, ahrefIndex - startIndex);
				startLabelText = startLabelText.TrimEnd('[').TrimEnd(' ');
				startLabelText = $"{startLabelText} [";

				if (!string.IsNullOrEmpty(startLabelText))
				{
					panel.Controls.Add(MakeSimpleLabel(startLabelText));//текст от индекса до первого <A href= -- в лейбл
				}

				var endIndex = text.IndexOf(aclose, ahrefIndex);//первый </A>

				if (endIndex < 0)//не нашли </A>
				{
					return;//заканчиваем поиск
				}

				var subText = text.Substring(ahrefIndex + ahref.Length, endIndex - ahrefIndex - ahref.Length);//текст между <A href= и </A>
				var closeIndex = subText.IndexOf(close); //позиция символа > 

				if (closeIndex > 0 && closeIndex < subText.Length - close.Length)// если между <A href= и > непусто и между > и </A> непусто
				{
					var id = subText.Substring(0, closeIndex);//идентификатор для всех ссылочных лейблов
					var content = subText.Substring(closeIndex + close.Length);//текст для построения ссылочных лейблов
					BuildLinkedLabels(content, id, panel);//построение ссылочных лейблов
				}

				startIndex = endIndex + aclose.Length;
			}
		}

		private void BuildLinkedLabels(string content, string id, Panel panel)
		{
			var italic = "<i>";
			var iclose = "</i>";

			if (!content.Contains(italic))//некоторые опшнс не имеют i-тега!
			{
				content = italic + content;
			}

			if (!content.Contains(iclose))//некоторые опшнс не имеют i-тега!
			{
				content = content + iclose;
			}

			var startIndex = 0;//двигаемся по тексту

			while (startIndex >= 0 && startIndex < content.Length)//пока внутри текста
			{
				startIndex = content.IndexOf(italic, startIndex);//первый <i>

				if (startIndex < 0)//не нашли <i>
				{
					return;//заканчиваем поиск
				}

				startIndex += italic.Length;

				var icloseIndex = content.IndexOf(iclose, startIndex);//первый </i>

				if (icloseIndex < 0)//не нашли </i>
				{
					return;//заканчиваем поиск
				}

				var linkLabel1Text = content.Substring(startIndex, icloseIndex - startIndex);
				var linklLabel1 = MakeLinkLabel(linkLabel1Text, id, true);
				panel.Controls.Add(linklLabel1);//лейбл со ссылкой и курсивом
				
				startIndex = content.IndexOf(italic, icloseIndex + iclose.Length);//следующий <i>

				if (startIndex > icloseIndex + iclose.Length)
				{
					var linkLabel2Text = content.Substring(icloseIndex + iclose.Length, startIndex - icloseIndex - iclose.Length);
					var linklLabel2 = MakeLinkLabel(linkLabel2Text, id, false);
					panel.Controls.Add(linklLabel2);//лейбл со ссылкой без курсива
				}
			}
		}

		private Label MakeSimpleLabel(string text)
		{
			var label = new Label
			{
				AutoSize = true,
				Font = font,
				Text = text,
				Dock = DockStyle.Left,
				Margin = new Padding(0),
			};

			return label;
		}

		private Label MakeLinkLabel(string text, object tag, bool isItalic)
		{
			var label = new Label
			{
				AutoSize = true,
				Dock = DockStyle.Left,
				Cursor = Cursors.Hand,
				ForeColor = Color.Blue,
				Font = isItalic ? new Font(font, FontStyle.Italic) : font,
				Text = text,
				Tag = tag,
				Margin = new Padding(0),
			};

			label.Click += label_Click;

			return label;
		}

		public void OnCommand(Label label)
		{
			if (!(Command is null))
			{
				Command(label);
			}
		}

		private void label_Click(object sender, EventArgs e)
		{
			OnCommand(sender as Label);
		}
	}
}