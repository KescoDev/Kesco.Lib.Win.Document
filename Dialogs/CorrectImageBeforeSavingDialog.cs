using Kesco.Lib.Win.Document.Controls;
using Kesco.Lib.Win.Document.Properties;
using Kesco.Lib.Win.DocumentImageEditor.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using static Kesco.Lib.Win.Document.Dialogs.AddDBDocDialog;

namespace Kesco.Lib.Win.Document.Dialogs
{
	/// <summary>
	/// класс редактирования цветности изображения перед сохранением
	/// </summary>
	public class CorrectImageBeforeSavingDialog : FreeDialog
	{
		private static readonly ComponentResourceManager resources = new ComponentResourceManager(typeof(CorrectImageBeforeSavingDialog));
		private readonly static string textInfo = resources.GetString("textInfo");
		private readonly static string textToBW = resources.GetString("textToBW");
		private readonly static string textToGray = resources.GetString("textToGray");
		private readonly static string textChoose = resources.GetString("textChoose");
		private readonly static string textAsIs = resources.GetString("textAsIs");
		private readonly static string textShow = resources.GetString("textShow");
		private readonly static string textSave = resources.GetString("textSave");
		private readonly static string textBack = resources.GetString("textBack");
		private readonly static string textDialogName = resources.GetString("textDialogName");

		private readonly ImageModel imageModelSource;
		private readonly TypeSave typeSave;
		private ImageModel imageModelBW = null;
		private ImageModel imageModelGrayed = null;
		private ImageModel imageModelToEdit = null;
		private ImageModel imageModelResult = null;

		private readonly DocImageCorrectionBeforSavingEditor editor = new DocImageCorrectionBeforSavingEditor();

		private readonly TableLayoutPanel tableLayoutPanelEditor = new TableLayoutPanel();
		private readonly TableLayoutPanel tableLayoutPanelSelect = new TableLayoutPanel();
		private readonly Label labelInfo = new Label();
		private readonly TableLayoutPanel tableLayoutPanelChoiceButtons = new TableLayoutPanel();

		private readonly Button buttonToBWSave = new Button();
		private readonly Button buttonToGraySave = new Button();
		private readonly Button buttonAsIsSave = new Button();

		private readonly Button buttonToBWShow = new Button();
		private readonly Button buttonToGrayShow = new Button();
		private readonly Button buttonAsIsShow = new Button();
		private readonly Button buttonChooseShow = new Button();

		private readonly FlowLayoutPanel flowLayoutPanelFinishButtons = new FlowLayoutPanel();
		private readonly Button buttonSave = new Button();
		private readonly Button buttonBack = new Button();

		private readonly ToolTip toolTip = new ToolTip() { AutoPopDelay = 3000, ReshowDelay = 100, };

		private bool hasBeenStartedEditing = false;
		private bool hasBeenBW = false;
		private bool hasBeenGrayed = false;
		private bool previewMode = false;

		public ImageModel ImageModelResult => imageModelResult;

		public CorrectImageBeforeSavingDialog(ImageModel imageModel, TypeSave typeSave)
		{
			this.typeSave = typeSave;
			imageModelResult = imageModel;

			if (HasColorPages(imageModel))
			{
				imageModelSource = imageModel;
				InitializeComponent();
			}
			else
			{
				this.Load += (o, e) => End(DialogResult.OK);
			}
		}

		private void InitializeComponent()
		{
			labelInfo.Text = textInfo;
			labelInfo.TextAlign = ContentAlignment.MiddleLeft;
			labelInfo.AutoSize = true;
			labelInfo.Margin = new Padding(10);
			labelInfo.Dock = DockStyle.Fill;

			var buttonSize = GetTextMaxSize([textToBW, textToGray, textAsIs, textChoose]);

			SetupSaveButton(buttonToBWSave, textToBW, buttonSize, GetImageModelBW);
			SetupShowButton(buttonToBWShow, textShow, GetImageModelBW);

			SetupSaveButton(buttonToGraySave, textToGray, buttonSize, GetImageModelGray);
			SetupShowButton(buttonToGrayShow, textShow, GetImageModelGray);

			SetupSaveButton(buttonAsIsSave, textAsIs, buttonSize, () => imageModelSource);
			SetupShowButton(buttonAsIsShow, textShow, () => imageModelSource);

			buttonChooseShow.Text = textChoose;
			buttonChooseShow.TextAlign = ContentAlignment.MiddleLeft;
			buttonChooseShow.Width = buttonSize.Width + 20;
			buttonChooseShow.Click += (o, e) => LoadResult(GetImageModelToEdit(), true);

			tableLayoutPanelChoiceButtons.AutoSize = true;
			tableLayoutPanelChoiceButtons.AutoSizeMode = AutoSizeMode.GrowAndShrink;
			tableLayoutPanelChoiceButtons.Controls.Add(buttonToBWSave, 0, 0);
			tableLayoutPanelChoiceButtons.Controls.Add(buttonToBWShow, 1, 0);
			tableLayoutPanelChoiceButtons.Controls.Add(buttonToGraySave, 0, 1);
			tableLayoutPanelChoiceButtons.Controls.Add(buttonToGrayShow, 1, 1);
			tableLayoutPanelChoiceButtons.Controls.Add(buttonChooseShow, 0, 2);
			tableLayoutPanelChoiceButtons.Controls.Add(buttonAsIsSave, 0, 3);
			tableLayoutPanelChoiceButtons.Controls.Add(buttonAsIsShow, 1, 3);

			tableLayoutPanelSelect.AutoSize = true;
			tableLayoutPanelSelect.AutoSizeMode = AutoSizeMode.GrowAndShrink;
			tableLayoutPanelSelect.RowStyles.Add(new RowStyle(SizeType.AutoSize));
			tableLayoutPanelSelect.Controls.Add(labelInfo, 0, 0);
			tableLayoutPanelSelect.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
			tableLayoutPanelSelect.Controls.Add(tableLayoutPanelChoiceButtons, 0, 1);

			editor.Dock = DockStyle.Fill;

			buttonBack.Text = textBack;
			buttonBack.FlatStyle = FlatStyle.Popup;
			buttonBack.Click += (o, e) => CloseEditor();

			buttonSave.Text = textSave;
			buttonSave.FlatStyle = FlatStyle.Popup;
			buttonSave.Click += (o, e) =>
			{
				previewMode = false;
				End(DialogResult.OK);
			};

			flowLayoutPanelFinishButtons.Dock = DockStyle.Fill;
			flowLayoutPanelFinishButtons.AutoSize = true;
			flowLayoutPanelFinishButtons.AutoSizeMode = AutoSizeMode.GrowAndShrink;
			flowLayoutPanelFinishButtons.FlowDirection = FlowDirection.RightToLeft;
			flowLayoutPanelFinishButtons.Controls.AddRange([ buttonBack, buttonSave ]);

			tableLayoutPanelEditor.Visible = false;
			tableLayoutPanelEditor.Dock = DockStyle.Fill;
			tableLayoutPanelEditor.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
			tableLayoutPanelEditor.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
			tableLayoutPanelEditor.Controls.Add(editor, 0, 0);
			tableLayoutPanelEditor.RowStyles.Add(new RowStyle(SizeType.AutoSize));
			tableLayoutPanelEditor.Controls.Add(flowLayoutPanelFinishButtons, 0, 1);

			this.Controls.Add(tableLayoutPanelSelect);
			this.Controls.Add(tableLayoutPanelEditor);
			this.AutoSize = true;
			this.AutoSizeMode = AutoSizeMode.GrowAndShrink;
			this.AutoScaleMode = AutoScaleMode.Font;
			this.Text = textDialogName;
			this.ShowIcon = false;
			this.MinimizeBox = false;
			this.MaximizeBox = false;
			this.DoubleBuffered = true;
			this.StartPosition = FormStartPosition.CenterParent;
			this.FormClosing += (o, e) => 
			{
				if (previewMode)
				{
					e.Cancel = true;
					CloseEditor();
				}
			};
		}

		private bool HasColorPages(ImageModel im) => typeSave switch
		{
			TypeSave.SaveAll =>
				im.PagesChosen.Any(x => !x.IsBWColorOrigin && x.ColorizeTypeChosen == ColorizeType.Colorize),
			TypeSave.SaveSelected =>
				im.GetPageModelCurrent() is PageModel pm && !pm.IsBWColorOrigin && pm.ColorizeTypeChosen == ColorizeType.Colorize,
			TypeSave.SavePart =>
				im.PagesSelectedMultiple.Any(x => !x.IsBWColorOrigin && x.ColorizeTypeChosen == ColorizeType.Colorize),
			_ => false,
		};

		private void Colorize(ImageModel im, ColorizeType colorizeType)
		{
			im.ApplyChanges(
				new DocumentImageEditor.States.ApplyChangesState()
				{
					HasManyPages = true,
					CanApplyColorizeTypeToPages = true,
					ColorizeTypeChosen = colorizeType
				},
				true);
		}

		private ImageModel GetImageModelBW()
		{
			var cursor = this.Cursor;
			this.Cursor = Cursors.WaitCursor;

			if (!hasBeenBW)
			{
				imageModelBW = imageModelSource.BuildUnsafeCopy(BuildCopySettings.KeepAll);
				Colorize(imageModelBW, ColorizeType.BW);
				hasBeenBW = true;
			}

			this.Cursor = cursor;

			return imageModelBW;
		}

		private ImageModel GetImageModelGray()
		{
			var cursor = this.Cursor;
			this.Cursor = Cursors.WaitCursor;

			if (!hasBeenGrayed)
			{
				imageModelGrayed = imageModelSource.BuildUnsafeCopy(BuildCopySettings.KeepAll);
				Colorize(imageModelGrayed, ColorizeType.Gray);
				hasBeenGrayed = true;
			}

			this.Cursor = cursor;

			return imageModelGrayed;
		}

		private ImageModel GetImageModelToEdit()
		{
			var cursor = this.Cursor;
			this.Cursor = Cursors.WaitCursor;

			if (!hasBeenStartedEditing)
			{
				imageModelToEdit = imageModelSource.BuildUnsafeCopy(BuildCopySettings.KeepAll);
				hasBeenStartedEditing = true;
			}

			this.Cursor = cursor;

			return imageModelToEdit;
		}

		private void GetResult(ImageModel im)
		{
			imageModelResult = im;
			End(DialogResult.OK);
		}

		private void LoadResult(ImageModel im, bool canEdit)
		{
			tableLayoutPanelSelect.Visible = false;
			imageModelResult = im;
			editor.SetEditPermissionSafeThread(canEdit);
			editor.LoadImageModelAsync(imageModelResult);
			previewMode = true;
			this.AutoSize = false;
			this.Width = 800;
			this.Height = 600;
			this.MaximizeBox = true;
			tableLayoutPanelEditor.Visible = true;
		}

		private void CloseEditor()
		{
			previewMode = false;
			tableLayoutPanelEditor.Visible = false;
			this.AutoSize = true;
			this.MaximizeBox = false;
			tableLayoutPanelSelect.Visible = true;
		}

		private Size GetTextMaxSize(IEnumerable<string> texts)
		{
			var w = 0;
			var h = 0;

			foreach (string text in texts)
			{
				if (!string.IsNullOrEmpty(text))
				{
					var size = TextRenderer.MeasureText(text, this.Font);

					if (size.Width > w)
					{
						w = size.Width;
					}

					if (size.Height > h)
					{
						h = size.Height;
					}
				}
			}

			return new Size(w, h);
		}

		private void SetupSaveButton(Button button, string text, Size buttonSize, Func<ImageModel> getImageModel)
		{
			button.Text = text;
			button.TextAlign = ContentAlignment.MiddleLeft;
			button.Width = buttonSize.Width + 20;
			button.Click += (o, e) => GetResult(getImageModel());
		}

		private void SetupShowButton(Button button, string text, Func<ImageModel> getImageModel)
		{
			toolTip.SetToolTip(button, text);

			button.Image = Resources.Zoom;
			button.FlatStyle = FlatStyle.Flat;
			button.FlatAppearance.BorderColor = SystemColors.Control;
			button.FlatAppearance.BorderSize = 0;
			button.Width = button.Height;
			button.Click += (o, e) => LoadResult(getImageModel(), false);
			button.MouseEnter += (o, e) => this.Focus();
		}
	}
}