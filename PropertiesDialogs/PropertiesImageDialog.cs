using Kesco.Lib.Win.DocumentImageEditor.Models;

using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Kesco.Lib.Win.Document.PropertiesDialogs
{
	/// <summary>
	/// Диалог свойств файла изображени
	/// </summary>
	public partial class PropertiesImageDialog : FreeDialog
	{
		private readonly string fullFileName;
		private readonly string name;
		private readonly string password;
		private readonly int page = -1;
		private readonly bool filled;
		private readonly bool scan = false;
		private ScanInfo info;
		private readonly FileInfo fi;
		private readonly ImageModel imageModel = null;
		private readonly PageModel pageModel = null;

		/// <summary>
		/// Диалог свойств файла изображения со сканера
		/// </summary>
		/// <param name="fullFileName"> полный путь до файла </param>
		/// <param name="page"> Номер открытой страницы </param>
		public PropertiesImageDialog(ImageModel im, bool scan)
		{
			InitializeComponent();
			InitializeText();

			this.scan = scan;
			this.imageModel = im;

			if (im is not null)
			{
				this.pageModel = im.GetPageModelCurrent();
				this.page = im.FileError ? -1 : pageModel is PageModel pm ? pm.PageNumberCurrent : -1;
				this.fullFileName = im.FileNameFull;
				this.name = im.DocumentNameOrigin;
				this.fi = im.FileInfo;

				if (!string.IsNullOrEmpty(im.FileNameFull))
				{
					if (DocumentEnvironment.TmpFilesContains(im.FileNameFull))
					{
						this.fullFileName = DocumentEnvironment.GetTmpFileKey(im.FileNameFull);
					}

					if (string.IsNullOrEmpty(this.fullFileName))
					{
						this.fullFileName = im.FileNameFull;
					}
				}
			}
		}

		/// <summary>
		/// Иницализация текста на lebel
		/// </summary>
		private void InitializeText()
		{
			this.labelFF.Text = DocumentEnvironment.StringResources.GetString("Properties_PropertiesDocImageDialog_ImageType_Title");
			labelFS.Text = DocumentEnvironment.StringResources.GetString("FileSize") + ": ";
			labelPC.Text = DocumentEnvironment.StringResources.GetString("Pages") + ": ";
		}

		private void PropertiesImageDialog_Load(object sender, EventArgs e)
		{
			if (imageModel is null || imageModel.FileError)
			{
				Close();
			}

			labelName.Text = string.IsNullOrEmpty(name) ? fi.Name : name;
			labelSize.Text = fi.Length.ToString("n0") + " " + DocumentEnvironment.StringResources.GetString("Byte");

			if (!scan)
			{

				tableLayoutPanel1.RowStyles[1].Height = 0;
				tableLayoutPanel1.RowStyles[1].SizeType = SizeType.Absolute;
				tableLayoutPanel1.RowStyles[2].SizeType = SizeType.Absolute;
				tableLayoutPanel1.RowStyles[2].Height = 0;
				tableLayoutPanel1.RowStyles[3].SizeType = SizeType.Absolute;
				tableLayoutPanel1.RowStyles[3].Height = 0;
				descr.Visible = false;

				buttonCancel.Visible = false;
			}
			else
			{
				this.Text = DocumentEnvironment.StringResources.GetString("PropertiesScanImage");
				tableLayoutPanel1.RowStyles[0].SizeType = SizeType.Absolute;
				tableLayoutPanel1.RowStyles[0].Height = 0;
				buttonCancel.Visible = true;
				info = TextProcessor.ParseScanInfo(fi);

				if (info != null)
				{
					labelScanDate.Text += info.Date.ToString();
					descr.Text = info.Descr;
				}
				else
				{
					DateTime date = fi.CreationTime;
					labelScanDate.Text += date.ToString();
					info = new ScanInfo(date, "");
				}
			}

			if (page >= 0)
			{
				labelPage.Text = $"{page + 1}";
			}

			if (filled)
			{
				this.Height = (int)(tableLayoutPanel1.GetPreferredSize(this.ClientSize).Height) + this.tableLayoutPanel1.Top + this.ClientSize.Height - this.tableLayoutPanel1.Bottom + 16;
				return;
			}

			labelFormat.Text = imageModel.ImageFileFormatOrigin switch
			{
				ImageFileFormat.Pdf => "Adobe Acrobat Document(PDF)",
				ImageFileFormat.Tiff => "Microsoft Office Document Imaging File(TIF)",
				_ => nameof(imageModel.ImageFileFormatOrigin)
			};

			labelPageCount.Text = $"{imageModel.PagesAllCount}";

			if (pageModel is PageModel pm)
			{
				var widthCm = (pm.DpiX > 0 ? pm.WidthPXLOrigin / pm.DpiX : 0) * 2.54;
				var heightCm = (pm.DpiY > 0 ? pm.HeightPXLOrigin / pm.DpiY : 0) * 2.54;
				labelPageSize.Text = $"{heightCm:N2}cm x {widthCm:N2}cm";
				labelPageFormat.Text = $"{pm.PixelFormatOrigin}";
				labelResolution.Text = $"{pm.DpiY:N0}x{pm.DpiX:N0}";
			}

			this.Height = (int)(tableLayoutPanel1.GetPreferredSize(this.ClientSize).Height) + this.tableLayoutPanel1.Top + this.ClientSize.Height - this.tableLayoutPanel1.Bottom + 16;
		}

		private void buttonOK_Click(object sender, EventArgs e)
		{
			if(scan && fi != null)
			{
				if(descr.Text.IndexOfAny("\\/:*?\"><|".ToCharArray()) > -1)
				{
					MessageBox.Show(
						DocumentEnvironment.StringResources.GetString("Properties.PropertiesImageDialog.buttonOK_Click.Message1") +
						":" + System.Environment.NewLine + "\\ / : * ? \" > < |",
						DocumentEnvironment.StringResources.GetString("Error"));
					return;
				}

				info.Descr = descr.Text;
				string newName = Path.Combine(fi.DirectoryName,	TextProcessor.FormScanFileName(fi, info));
				if(!fi.FullName.Equals(newName, StringComparison.CurrentCultureIgnoreCase))
					try
					{
						//var ret = Win32.User32.rename(fi.FullName, newName);
						fi.MoveTo(newName);
					}
					catch(IOException)
					{
					} // Возможны сетевые задержки при репликации

				End(DialogResult.OK);
			}
			Close();
		}

		private void buttonCancel_Click(object sender, EventArgs e)
		{
			End(DialogResult.Cancel);
		}
	}
}