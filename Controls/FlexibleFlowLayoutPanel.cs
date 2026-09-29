using System.Drawing;
using System;
using System.Windows.Forms;
using Kesco.Lib.Win.Document.Dialogs;
using Kesco.Lib.Win.Document.Blocks;

namespace Kesco.Lib.Win.Document.Controls
{
	/// <summary>
	/// класс для гибкой панели, ширина которой задаётся извне, а высота определяется содержимым
	/// </summary>
	public class FlexibleFlowLayoutPanel : UserControl
	{
		private readonly int basicMarginSize;
		private readonly int minFlowLayoutPanelHeight;
		private readonly int maxLinesCount;

		private readonly FlowLayoutPanel innerFlowLayoutPanel = new FlowLayoutPanel();
		private readonly Panel outerScrollablePanel = new Panel();
		private readonly Control mainControl;

		public int BasicMarginSize => basicMarginSize;
		public int MinFlowLayoutPanelHeight => minFlowLayoutPanelHeight;
		public int MaxLinesCount => MaxLinesCount;

		public FlowLayoutPanel InnerFlowLayoutPanel => innerFlowLayoutPanel;
		public Panel OuterScrollablePanel => outerScrollablePanel;

		/// <summary>
		/// класс для гибкой панели, ширина которой задаётся извне, а высота определяется содержимым
		/// </summary>
		/// <param name="minFlowLayoutPanelHeight">минимальная высота панели</param>
		/// <param name="basicMarginSize">базовая величина отступа</param>
		/// <param name="maxLinesCount">максимальное количество строк, после которого включается скроллинг</param>
		public FlexibleFlowLayoutPanel(int minFlowLayoutPanelHeight, int basicMarginSize, int maxLinesCount, Control mainControl = null)
		{
			this.basicMarginSize = basicMarginSize;
			this.minFlowLayoutPanelHeight = minFlowLayoutPanelHeight;
			this.maxLinesCount = maxLinesCount;
			this.Dock = DockStyle.Fill;
			this.mainControl = mainControl;

			SetupPanels();

			if (!(mainControl is null))
			{
				innerFlowLayoutPanel.Controls.Add(mainControl);
				innerFlowLayoutPanel.Click += (o, e) => mainControl.Focus();
			}
		}

		public void ScrollToMainControl()
		{
			if (outerScrollablePanel.VerticalScroll.Visible && !(mainControl is null))//скролим к объекту
			{
				outerScrollablePanel.AutoScrollPosition = innerFlowLayoutPanel.PointToClient(mainControl.PointToScreen(new Point(mainControl.Width, mainControl.Height)));
			}
		}

		public void SetupPanels()
		{
			var minHeight = minFlowLayoutPanelHeight;
			var maxHeight = (minFlowLayoutPanelHeight + basicMarginSize * 2) * maxLinesCount;

			innerFlowLayoutPanel.Margin = new Padding(0);
			innerFlowLayoutPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
			innerFlowLayoutPanel.AutoSize = true;
			innerFlowLayoutPanel.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;

			outerScrollablePanel.Margin = new Padding(0);
			outerScrollablePanel.Controls.Add(innerFlowLayoutPanel);
			this.Controls.Add(outerScrollablePanel);

			innerFlowLayoutPanel.SizeChanged += resizer;
			this.SizeChanged += resizer;
			resizer(null, null);

			void checkHeight(Control control)
			{
				var controlHeight = control.Height;

				foreach (Control ctl in control.Controls)
				{
					if (ctl.Bottom > controlHeight)
					{
						controlHeight = ctl.Bottom;
					}
				}

				control.Height = controlHeight;
			}

			void resizer(object o, EventArgs e)
			{
				checkHeight(innerFlowLayoutPanel);

				if (innerFlowLayoutPanel.Height < minHeight)
				{
					innerFlowLayoutPanel.Height = minHeight;
				}

				outerScrollablePanel.Width = this.ClientSize.Width;
				innerFlowLayoutPanel.Width = outerScrollablePanel.ClientSize.Width;

				if (!(mainControl is null))
				{
					if (mainControl.Right >= outerScrollablePanel.ClientSize.Width)
					{
						mainControl.Width = outerScrollablePanel.ClientSize.Width - mainControl.Left;
					}
					else if (mainControl is PersonSearchBlock psb)
					{
						psb.TextBoxPerson.RichTextBoxAutoresize();
					}
					else
					{
						mainControl.Width = outerScrollablePanel.ClientSize.Width - mainControl.Left;
					}
				}

				if (innerFlowLayoutPanel.Height > maxHeight)
				{
					outerScrollablePanel.VerticalScroll.Visible = true;
					outerScrollablePanel.Height = maxHeight;
					this.ClientSize = new Size(this.ClientSize.Width, maxHeight);
				}
				else
				{
					outerScrollablePanel.VerticalScroll.Visible = false;
					outerScrollablePanel.Height = innerFlowLayoutPanel.Height;
					this.ClientSize = new Size(this.ClientSize.Width, outerScrollablePanel.Height);
				}

				ScrollToMainControl();
			}
		}
	}
}
