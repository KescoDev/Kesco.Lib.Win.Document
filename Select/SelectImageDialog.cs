using System;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

using Kesco.Lib.Win.Document.Components;
using Kesco.Lib.Win.Document.Controls;
using Kesco.Lib.Win.Document.Items.VarListItem;
using Kesco.Lib.Win.DocumentImageEditor;
using Kesco.Lib.Win.DocumentImageEditor.Models;
using Kesco.Lib.Win.Options;

namespace Kesco.Lib.Win.Document.Select
{
	public partial class SelectImageDialog : FreeDialog
	{
		private bool isLoad;
		private Folder subLayout;
		private readonly DocControlImageEditor editor = new DocControlImageEditor(
			ImageEditorControlSettings.CanScale | ImageEditorControlSettings.UseViewTools, 0);
		private readonly DocumentModel documentModelToUpdate;
		private readonly ImageModel imageModelInserting;
		private DocumentModelItem documentModelItemCurrent = null;
		private int pageInsertBefore = -1;

		private readonly IContainer components = new Container();
		private readonly ComponentResourceManager resources = new ComponentResourceManager(typeof(SelectImageDialog));
		private readonly ListView listViewImages = new ListView();
		private readonly RadioButton radioButtonBefore= new RadioButton();
		private readonly RadioButton radioButtonBetween = new RadioButton();
		private readonly RadioButton radioButtonAfter = new RadioButton();
		private readonly NumericUpDown numericUpDown1 = new NumericUpDown();
		private readonly NumericUpDown numericUpDown2 = new NumericUpDown();
		private readonly Label labelAnd = new Label();
		private readonly Button buttonOk = new Button();
		private readonly Button buttonCancel = new Button();
		private ImageList varImageList;

		public int DocumentID => documentModelToUpdate.DocumentID;
		public int ImageID => documentModelItemCurrent is null ? 0 : documentModelItemCurrent.ID;
		public int Page => pageInsertBefore;

		public SelectImageDialog(DocumentModel documentModelToUpdate, ImageModel imageModelInserting)
		{
			if (
				documentModelToUpdate is null ||
				!documentModelToUpdate.IsDBDocument ||
				!documentModelToUpdate.HasImages ||
				imageModelInserting is null || 
				!imageModelInserting.PagesChosen.Any())
			{
				return;
			}

			this.documentModelToUpdate = documentModelToUpdate;
			this.imageModelInserting = imageModelInserting;

			InitializeComponent();
			RefreshUI(null, null);
		}

		private void InitializeComponent()
		{
			varImageList = new ImageList(this.components);

			this.SuspendLayout();
			// 
			// listViewImages
			// 
			this.listViewImages.Name = "listViewImages";
			this.listViewImages.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
			this.listViewImages.LabelWrap = false;
			this.listViewImages.Location = new Point(13, 13);
			this.listViewImages.Size = new Size(174, 569);
			this.listViewImages.TabIndex = 2;
			this.listViewImages.HideSelection = false;
			this.listViewImages.LargeImageList = this.varImageList;
			this.listViewImages.MultiSelect = false;
			this.listViewImages.SmallImageList = this.varImageList;
			this.listViewImages.StateImageList = this.varImageList;
			this.listViewImages.UseCompatibleStateImageBehavior = false;
			this.listViewImages.SelectedIndexChanged += ListViewImages_SelectedIndexChanged;
			// 
			// varImageList
			// 
			this.varImageList.ImageStream = (ImageListStreamer)resources.GetObject("varImageList.ImageStream");
			this.varImageList.TransparentColor = Color.Transparent;
			this.varImageList.Images.SetKeyName(0, "");
			this.varImageList.Images.SetKeyName(1, "");
			this.varImageList.Images.SetKeyName(2, "");
			this.varImageList.Images.SetKeyName(3, "");
			this.varImageList.Images.SetKeyName(4, "DocPrint.gif");
			this.varImageList.Images.SetKeyName(5, "DocMainPrint.gif");
			this.varImageList.Images.SetKeyName(6, "DocOrigPrint.gif");
			this.varImageList.Images.SetKeyName(7, "DocMainOrigPrint.gif");
			this.varImageList.Images.SetKeyName(8, "");
			this.varImageList.Images.SetKeyName(9, "");
			this.varImageList.Images.SetKeyName(10, "");
			this.varImageList.Images.SetKeyName(11, "");
			this.varImageList.Images.SetKeyName(12, "");
			this.varImageList.Images.SetKeyName(13, "");
			this.varImageList.Images.SetKeyName(14, "");
			this.varImageList.Images.SetKeyName(15, "");
			this.varImageList.Images.SetKeyName(16, "");
			this.varImageList.Images.SetKeyName(17, "DocPDF.gif");
			this.varImageList.Images.SetKeyName(18, "DocMainPDF.gif");
			this.varImageList.Images.SetKeyName(19, "DocPDFOrig.gif");
			this.varImageList.Images.SetKeyName(20, "DocMainPDFOrig.gif");
			// 
			// radioButtonBefore
			// 
			resources.ApplyResources(this.radioButtonBefore, "radioButtonBefore");
			this.radioButtonBefore.Name = "radioButtonBefore";
			this.radioButtonBefore.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
			this.radioButtonBefore.AutoSize = true;
			this.radioButtonBefore.FlatStyle = FlatStyle.System;
			this.radioButtonBefore.ImeMode = ImeMode.NoControl;
			this.radioButtonBefore.Location = new Point(194, 468);
			this.radioButtonBefore.Size = new Size(158, 18);
			this.radioButtonBefore.TabIndex = 3;
			this.radioButtonBefore.UseVisualStyleBackColor = true;
			this.radioButtonBefore.CheckedChanged += RadioButtonBefore_CheckedChanged;
			// 
			// radioButtonBetween
			// 
			resources.ApplyResources(this.radioButtonBetween, "radioButtonBetween");
			this.radioButtonBetween.Name = "radioButtonBetween";
			this.radioButtonBetween.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
			this.radioButtonBetween.AutoSize = true;
			this.radioButtonBetween.FlatStyle = FlatStyle.System;
			this.radioButtonBetween.ImeMode = ImeMode.NoControl;
			this.radioButtonBetween.Location = new Point(194, 492);
			this.radioButtonBetween.Size = new Size(129, 18);
			this.radioButtonBetween.TabIndex = 4;
			this.radioButtonBetween.UseVisualStyleBackColor = true;
			this.radioButtonBetween.CheckedChanged += RadioButtonBetween_CheckedChanged;
			// 
			// radioButtonAfter
			// 
			resources.ApplyResources(this.radioButtonAfter, "radioButtonAfter");
			this.radioButtonAfter.Checked = true;
			this.radioButtonAfter.Name = "radioButtonAfter";
			this.radioButtonAfter.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
			this.radioButtonAfter.AutoSize = true;
			this.radioButtonAfter.FlatStyle = FlatStyle.System;
			this.radioButtonAfter.ImeMode = ImeMode.NoControl;
			this.radioButtonAfter.Location = new Point(194, 515);
			this.radioButtonAfter.Size = new Size(172, 18);
			this.radioButtonAfter.TabIndex = 5;
			this.radioButtonAfter.TabStop = true;
			this.radioButtonAfter.UseVisualStyleBackColor = true;
			this.radioButtonAfter.CheckedChanged += RadioButtonAfter_CheckedChanged;
			// 
			// numericUpDown1
			// 
			this.numericUpDown1.Name = "numericUpDown1";
			this.numericUpDown1.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
			this.numericUpDown1.Location = new Point(320, 493);
			this.numericUpDown1.Size = new Size(42, 20);
			this.numericUpDown1.TabIndex = 6;
			this.numericUpDown1.ValueChanged += NumericUpDown_ValueChanged;
			// 
			// numericUpDown2
			// 
			this.numericUpDown2.Name = "numericUpDown2";
			this.numericUpDown2.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
			this.numericUpDown2.Location = new Point(388, 493);
			this.numericUpDown2.Size = new Size(42, 20);
			this.numericUpDown2.TabIndex = 7;
			this.numericUpDown2.ValueChanged += NumericUpDown_ValueChanged;
			// 
			// label1
			// 
			resources.ApplyResources(this.labelAnd, "labelAnd");
			this.labelAnd.Name = "labelAnd";
			this.labelAnd.AutoSize = true;
			this.labelAnd.ImeMode = ImeMode.NoControl;
			this.labelAnd.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
			this.labelAnd.Location = new Point(362, 495);
			this.labelAnd.Size = new Size(13, 13);
			this.labelAnd.TabIndex = 8;
			// 
			// buttonOk
			// 
			resources.ApplyResources(this.buttonOk, "buttonOk");
			this.buttonOk.Name = "buttonOk";
			this.buttonOk.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
			this.buttonOk.FlatStyle = FlatStyle.System;
			this.buttonOk.ImeMode = ImeMode.NoControl;
			this.buttonOk.Location = new Point(510, 558);
			this.buttonOk.Size = new Size(75, 23);
			this.buttonOk.TabIndex = 9;
			this.buttonOk.UseVisualStyleBackColor = true;
			this.buttonOk.Click += ButtonOk_Click;
			// 
			// buttonCancel
			// 
			resources.ApplyResources(this.buttonCancel, "buttonCancel");
			this.buttonCancel.DialogResult = DialogResult.Cancel;
			this.buttonCancel.Name = "buttonCancel";
			this.buttonCancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
			this.buttonCancel.FlatStyle = FlatStyle.System;
			this.buttonCancel.ImeMode = ImeMode.NoControl;
			this.buttonCancel.Location = new Point(buttonOk.Right + 10, 558);
			this.buttonCancel.Size = new Size(75, 23);
			this.buttonCancel.TabIndex = 10;
			this.buttonCancel.UseVisualStyleBackColor = true;
			this.buttonCancel.Click += ButtonCancel_Click;
			//
			// editor
			//
			editor.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
			editor.Location = new System.Drawing.Point(193, 13);
			editor.TabIndex = 11;
			editor.Size = new System.Drawing.Size(480, 450);
			this.editor.AfterChangeCurrentPageModel += RefreshUI;
			// 
			// SelectImageDialog
			// 
			this.AcceptButton = this.buttonOk;
			resources.ApplyResources(this, "$this");
			this.ClientSize = new Size(685, 590);
			this.MinimumSize = new Size(420, 400);
			this.AutoScaleMode = AutoScaleMode.Font;
			this.CancelButton = this.buttonCancel;
			this.Controls.Add(this.editor);
			this.Controls.Add(this.buttonCancel);
			this.Controls.Add(this.buttonOk);
			this.Controls.Add(this.labelAnd);
			this.Controls.Add(this.numericUpDown2);
			this.Controls.Add(this.numericUpDown1);
			this.Controls.Add(this.radioButtonAfter);
			this.Controls.Add(this.radioButtonBetween);
			this.Controls.Add(this.radioButtonBefore);
			this.Controls.Add(this.listViewImages);
			this.Name = "SelectImageDialog";
			this.ShowIcon = false;
			this.ShowInTaskbar = false;
			this.Closed += SelectImageDialog_Closed;
			this.Load += SelectImageDialog_Load;
			this.ResumeLayout(false);
			this.PerformLayout();
		}

		/// <summary>
		/// Clean up any resources being used.
		/// </summary>
		/// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
		protected override void Dispose(bool disposing)
		{
			if (disposing && (components != null))
			{
				components.Dispose();
			}
			base.Dispose(disposing);
		}

		private void SelectImageDialog_Load(object sender, EventArgs e)
		{
			isLoad = true;
			subLayout = DocumentEnvironment.Layout.Folders.Add(Name);
			int size = subLayout.LoadIntOption("Width", Width);
			Width = (size > MinimumSize.Width) ? size : MinimumSize.Width;
			size = subLayout.LoadIntOption("Height", Height);
			Height = (size > MinimumSize.Height) ? size : MinimumSize.Height;

			SetupListViewImages();
		}

		private void SetupListViewImages()
		{
			if (listViewImages.Items.Count > 0)
			{
				listViewImages.Clear();
			}

			if (!isLoad)
			{
				return;
			}

			listViewImages.Items
				.AddRange(documentModelToUpdate.ItemsForView
				.Where(x => x.IsImage)
				.Select(x => new VariantListItem(x, false))
				.ToArray());

			listViewImages.Items[0].Selected = true;
		}

		private void ListViewImages_SelectedIndexChanged(object sender, EventArgs e)
		{
			if (listViewImages.SelectedItems.Count > 0)
			{
				if (listViewImages.SelectedItems[0] is VariantListItem item)
				{
					documentModelItemCurrent = documentModelToUpdate.ItemsForView
						.FirstOrDefault(x => x.ID == item.ID);

					if (documentModelItemCurrent is not null)
					{
						editor.LoadImageModelUsingCacheAsync(documentModelItemCurrent?.ParentDocument, documentModelItemCurrent);
					}
				}
			}
			else
			{
				editor.LoadEmptyAsync();
			}
		}

		private void SelectImageDialog_Closed(object sender, EventArgs e)
		{
			if (subLayout is not null && WindowState == FormWindowState.Normal)
			{
				subLayout.Option("Width").Value = Width;
				subLayout.Option("Height").Value = Height;
				subLayout.Save();

				var task = new System.Threading.Tasks.Task(() => UpdateSelectedImage(this.DialogResult));
				var aw = task.GetAwaiter();
				task.Start();
				aw.GetResult();
			}
		}

		private void UpdateSelectedImage(DialogResult dialogResult)
		{
			try
			{
				if (dialogResult == DialogResult.OK && imageModelInserting is not null && editor.ImageModelCurrent is ImageModel imageModelCurrent)
				{
					imageModelCurrent.AddExtraImageModelManually(imageModelInserting, pageInsertBefore);

					DateTime creationTime = DateTime.Now;

					if (imageModelCurrent.ImageFileFormatChosen != ImageFileFormat.Pdf)//только pdf или tif
					{
						imageModelCurrent.ImageFileFormatChosen = imageModelCurrent.ImageFileFormatChosen = ImageFileFormat.Tiff;
					}

					var extension = DocumentEnvironment.DocImageData.GetStandardExtensionName(imageModelCurrent.ImageFileFormatChosen);

					//сохраняем модель
					var newFileName = DocumentEnvironment.GenerateFullTempFileName(extension);
					imageModelCurrent.SaveFile(newFileName, false, null, new TiffAnnotationView());

					if (documentModelItemCurrent is not null && DocumentID > 0 && imageModelCurrent is not null && DocumentEnvironment.MoveFile(newFileName, ref creationTime, out string fName, out ServerInfo server))
					{
						int imgID = documentModelItemCurrent.ID;
						int docId = DocumentID;
						var isMainImage = documentModelItemCurrent.IsMainImage;
						var pageCount = imageModelCurrent.PagesChosenCount;

						//отправляем в бд
						var res = DocumentEnvironment.DocImageData.DocImageInsert(
							server.ID, fName, ref imgID, ref docId,
							0, "", DateTime.MinValue, "", "", false,
							creationTime, 0, isMainImage, extension, pageCount);

						//удаляем выбранные страницы из файла-источника
						if (res)// возможно, стоит добавить опцию удалять или не удалять выбранные страницы
						{
							DocumentEnvironment.ExtractChosenPagesAndSaveOrDelete(imageModelInserting);
						} 
					}
				}
			}
			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex);
			}
		}

		#region UI
		private void RefreshUI(object o, ChangePageModelEventArgs e)
		{
			if (this.InvokeRequired)
			{
				Invoke(() => RefreshUI(o, e));
				return;
			}

			var firstLoad = e is null;
			var pm = e?.PageModel;
			var im = pm?.ImageModelParent;

			var imageDisplayed = pm is not null;
			var hasManyImages = im is not null && im.PagesChosen.Count() > 1;

			radioButtonAfter.Enabled = !firstLoad && imageDisplayed;
			radioButtonBefore.Enabled = !firstLoad && imageDisplayed;

			radioButtonBetween.Enabled = !firstLoad && imageDisplayed && hasManyImages;
			numericUpDown1.Enabled = !firstLoad && imageDisplayed && hasManyImages;
			numericUpDown2.Enabled = !firstLoad && imageDisplayed && hasManyImages;
			labelAnd.Enabled = !firstLoad && imageDisplayed && hasManyImages;

			if (!imageDisplayed)
			{
				return;
			}

			if (hasManyImages)
			{
				var ps = im.PagesChosen.OrderBy(x => x.PageNumberCurrent).ToList();

				numericUpDown1.Maximum = ps.Count - 1;
				numericUpDown2.Maximum = ps.Count;
				numericUpDown1.Minimum = 1;
				numericUpDown2.Minimum = 2;

				if (radioButtonBefore.Checked)
				{
					radioButtonBefore.Checked = false;
				}

				pageInsertBefore = ps.IndexOf(pm) + 1;

				if (pageInsertBefore == ps.Count)//последняя
				{
					if (radioButtonBetween.Checked)
					{
						radioButtonBetween.Checked = false;
					}

					if (!radioButtonAfter.Checked)
					{
						radioButtonAfter.Checked = true;
					}

					pageInsertBefore = -1;
				}
				else
				{
					if (!radioButtonBetween.Checked)
					{
						radioButtonBetween.Checked = true;
					}

					if (radioButtonAfter.Checked)
					{
						radioButtonAfter.Checked = false;
					}

					if (numericUpDown1.Value != pageInsertBefore)
					{
						numericUpDown1.Value = pageInsertBefore;
					}

					if (numericUpDown2.Value != pageInsertBefore + 1)
					{
						numericUpDown2.Value = pageInsertBefore + 1;
					}
				}
			}
			else
			{
				radioButtonBefore.Checked = false;
				radioButtonAfter.Checked = true;

				numericUpDown1.Minimum = 0;
				numericUpDown2.Minimum = 0;
				numericUpDown1.Value = 0;
				numericUpDown2.Value = 0;
				numericUpDown1.Maximum = 0;
				numericUpDown2.Maximum = 0;

				pageInsertBefore = -1;
			}
		}

		private void SetSelectedPageModel()
		{
			if (editor.ImageModelCurrent is ImageModel im && pageInsertBefore > 0)
			{
				//копия списка выбранных страниц, упорядоченная по PageNumberCurrent с пропусками удалённых номеров;
				var ps = im.PagesChosen.OrderBy(x => x.PageNumberCurrent).ToList();

				if (pageInsertBefore <= ps.Count)
				{
					ps[pageInsertBefore - 1].IsSelectedSingle = true;
				}
			}
		}

		private void NumericUpDown_ValueChanged(object sender, EventArgs e)
		{
			if ((sender is NumericUpDown nud) && nud.Maximum != 0)
			{
				radioButtonBetween.Checked = true;
				pageInsertBefore = (int)(nud == numericUpDown1 ? nud.Value : nud == numericUpDown2 ? nud.Value - 1 : 0);

				SetSelectedPageModel();
			}
		}

		private void RadioButtonBefore_CheckedChanged(object sender, EventArgs e)
		{
			if (radioButtonBefore.Checked)
			{
				pageInsertBefore = 0;
			}
		}

		private void RadioButtonAfter_CheckedChanged(object sender, EventArgs e)
		{
			if (radioButtonAfter.Checked)
			{
				pageInsertBefore = -1;
			}
		}

		private void RadioButtonBetween_CheckedChanged(object sender, EventArgs e)
		{
			if (radioButtonBetween.Checked)
			{
				pageInsertBefore = (int)numericUpDown1.Value;
			}
		}

		private void ButtonOk_Click(object sender, EventArgs e)
		{
			buttonOk.Enabled = false;
			End(DialogResult.OK);
		}

		private void ButtonCancel_Click(object sender, EventArgs e) => Close();
		#endregion
	}
}