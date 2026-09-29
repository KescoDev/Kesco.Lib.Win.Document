using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

using Kesco.Lib.Log;
using Kesco.Lib.Win.Document.Classes;

namespace Kesco.Lib.Win.Document.Dialogs
{
	/// <summary>
	///   Диалог создания связи между двумя документами.
	/// </summary>
	public class LinkTypeDialog : FreeDialog
	{
		private SynchronizedCollection<Keys> keyLocker;

		private Label label1;
		private Button buttonBase;
		private Button buttonLink;
		private TextBox labelOne;
		private TextBox labelTwo;
		private Button buttonCancel;
		private ErrorProvider errorProvider;
		private ToolTip toolTip;
		private Label labelLink;
		private Label labelBase;
		private IContainer components;

		/// <summary>
		///   Диалог создания связи между двумя документами.
		/// </summary>
		/// <param name="firstID"> код документа отображаемого сверху </param>
		/// <param name="secondID"> код документа отображаемого снизу </param>
		public LinkTypeDialog(int firstID, int secondID)
		{
			InitializeComponent();

			keyLocker = new SynchronizedCollection<Keys>();

			this.OneID = firstID;
			this.TwoID = secondID;

			if (firstID == secondID)
			{
				Logger.WriteEx(new LogicalException(
					"Ошибочное создание связи\nСовпадают коды документов",
					"Код документа: " + firstID.ToString(),
					Assembly.GetExecutingAssembly().GetName()));

				Close();
				return;
			}

			Console.WriteLine("{0}: Loading properteis first linked: {1}", DateTime.Now.ToString("HH:mm:ss fff"), firstID);

			var firstRepresentation = new DocDisplay(DocumentEnvironment.GetDataRowFromDocId(firstID))
				.MakeRepresentation(DocDisplay.RepresentationType.ПолныйСкодомИописанием);

			labelOne.Text = firstRepresentation;

			Console.WriteLine("{0}: Loading properteis second linked: {1}", DateTime.Now.ToString("HH:mm:ss fff"), secondID);

			var secondRepresentation = new DocDisplay(DocumentEnvironment.GetDataRowFromDocId(secondID))
				.MakeRepresentation(DocDisplay.RepresentationType.ПолныйСкодомИописанием);

			labelTwo.Text = secondRepresentation;

			bool needCheck = false;
			DateTime firstDate = DateTime.MinValue;
			DateTime secondDate = DateTime.MinValue;

			object date = DocumentEnvironment.DocData.GetField(DocumentEnvironment.DocData.DateField, this.OneID);

			if (date != DBNull.Value)
			{
				firstDate = (DateTime)date;
				needCheck = true;
			}

			if (needCheck)
			{
				date = DocumentEnvironment.DocData.GetField(DocumentEnvironment.DocData.DateField, this.TwoID);

				if (date != DBNull.Value)
				{
					secondDate = (DateTime)date;
				}
				else
				{
					needCheck = false;
				}
			}

			if (needCheck)
			{
				if (firstDate < secondDate)
				{
					SetToolTip(labelLink, buttonLink);
				}
				else if (firstDate > secondDate)
				{
					SetToolTip(labelBase, buttonBase);
				}
			}
		}

		/// <summary>
		///   Диалог создания связи между двумя документами. Используется для связования с еще не созданным документом.
		/// </summary>
		/// <param name="docString"> строка докумета для связи </param>
		/// <param name="docID"> Код документа для связи </param>
		/// <param name="docData"> дата создаваемого документа для блокировки ошибочной по времени связи </param>
		public LinkTypeDialog(string docString, int docID, DateTime docData)
		{
			InitializeComponent();

			keyLocker = new SynchronizedCollection<Keys>();

			TwoID = docID;

			labelOne.Text = docString;

			var secondRepresentation = new DocDisplay(DocumentEnvironment.GetDataRowFromDocId(TwoID))
				.MakeRepresentation(DocDisplay.RepresentationType.Стандартный);

			labelTwo.Text = secondRepresentation;

			if (docData.Equals(DateTime.MinValue))
			{
				return;
			}

			object date = DocumentEnvironment.DocData.GetField(DocumentEnvironment.DocData.DateField, TwoID);
			
			if (date != DBNull.Value)
			{
				var secondDate = (DateTime)date;

				if (docData < secondDate)
				{
					SetToolTip(labelLink, buttonLink);
				}
				else if (docData > secondDate)
				{
					SetToolTip(labelBase, buttonBase);
				}
			}
		}

		private void SetToolTip(Label label, Button button)
		{
			label.Text = button.Text;
			label.ForeColor = SystemColors.GrayText;
			label.BringToFront();
			button.Enabled = false;
			errorProvider.SetError(button, DocumentEnvironment.StringResources.GetString("Dialogs_LinkTypeDialog_ToolTip"));
			toolTip.SetToolTip(label, DocumentEnvironment.StringResources.GetString("Dialogs_LinkTypeDialog_ToolTip"));
			toolTip.SetToolTip(button, DocumentEnvironment.StringResources.GetString("Dialogs_LinkTypeDialog_ToolTip"));
			toolTip.Active = true;
		}

		#region Accessors

		public bool Basic
		{
			get; private set;
		}

		public int OneID
		{
			get; private set;
		}

		public string DocumentOneText
		{
			get
			{
				return labelOne.Text;
			}
		}

		public int TwoID
		{
			get; private set;
		}

		public string DocumentTwoText
		{
			get
			{
				return labelTwo.Text;
			}
		}

		#endregion

		/// <summary>
		///   Clean up any resources being used.
		/// </summary>
		protected override void Dispose(bool disposing)
		{
			if (disposing)
			{
				if (components != null)
				{
					components.Dispose();
				}
			}
			base.Dispose(disposing);
		}

		#region Windows Form Designer generated code
		/// <summary>
		///   Required method for Designer support - do not modify the contents of this method with the code editor.
		/// </summary>
		private void InitializeComponent()
		{
			this.AutoSize = true;
			this.AutoSizeMode = AutoSizeMode.GrowOnly;
			this.MinimumSize = ClientSize;
			this.components = new Container();
			var resources = new ComponentResourceManager(typeof(LinkTypeDialog));
			this.label1 = new Label();
			this.buttonBase = new Button();
			this.buttonLink = new Button();
			this.labelOne = MakeDocumentNameTextBox("labelOne");
			this.labelTwo = MakeDocumentNameTextBox("labelTwo");
			this.buttonCancel = new Button();
			this.errorProvider = new ErrorProvider(this.components);
			this.labelLink = new Label();
			this.labelBase = new Label();
			this.toolTip = new ToolTip(this.components);
			((ISupportInitialize)(this.errorProvider)).BeginInit();
			this.SuspendLayout();
			// 
			// label1
			// 
			resources.ApplyResources(this.label1, "label1");
			this.label1.FlatStyle = FlatStyle.System;
			this.label1.Name = "label1";
			// 
			// buttonBase
			// 
			resources.ApplyResources(this.buttonBase, "buttonBase");
			this.buttonBase.Name = "buttonBase";
			this.buttonBase.Click += new System.EventHandler(this.buttonBase_Click);
			// 
			// buttonLink
			// 
			resources.ApplyResources(this.buttonLink, "buttonLink");
			this.buttonLink.Name = "buttonLink";
			this.buttonLink.Click += new System.EventHandler(this.buttonLink_Click);
			// 
			// labelOne
			// 
			resources.ApplyResources(this.labelOne, "labelOne");
			this.labelOne.TextChanged += (o, e) => UpdateTextBoxHeightOnTextChange(o);
			// 
			// labelTwo
			// 
			resources.ApplyResources(this.labelTwo, "labelTwo");
			this.labelTwo.TextChanged += (o, e) => UpdateTextBoxHeightOnTextChange(o);
			// 
			// buttonCancel
			// 
			this.buttonCancel.DialogResult = DialogResult.Cancel;
			resources.ApplyResources(this.buttonCancel, "buttonCancel");
			this.buttonCancel.Name = "buttonCancel";
			this.buttonCancel.Click += new System.EventHandler(this.buttonCancel_Click);
			// 
			// errorProvider
			// 
			this.errorProvider.ContainerControl = this;
			resources.ApplyResources(this.errorProvider, "errorProvider");
			// 
			// labelLink
			// 
			this.labelLink.FlatStyle = FlatStyle.System;
			resources.ApplyResources(this.labelLink, "labelLink");
			this.labelLink.Name = "labelLink";
			// 
			// labelBase
			// 
			this.labelBase.FlatStyle = FlatStyle.System;
			resources.ApplyResources(this.labelBase, "labelBase");
			this.labelBase.Name = "labelBase";
			// 
			// toolTip
			// 
			this.toolTip.AutomaticDelay = 50;
			this.toolTip.AutoPopDelay = 0;
			this.toolTip.InitialDelay = 50;
			this.toolTip.ReshowDelay = 50;
			this.toolTip.ShowAlways = true;
			// 
			// LinkTypeDialog
			// 
			resources.ApplyResources(this, "$this");
			this.CancelButton = this.buttonCancel;
			this.Controls.Add(this.buttonCancel);
			this.Controls.Add(this.buttonBase);
			this.Controls.Add(this.label1);
			this.Controls.Add(this.buttonLink);
			this.Controls.Add(this.labelOne);
			this.Controls.Add(this.labelTwo);
			this.Controls.Add(this.labelLink);
			this.Controls.Add(this.labelBase);
			this.DoubleBuffered = true;
			this.FormBorderStyle = FormBorderStyle.FixedDialog;
			this.MaximizeBox = false;
			this.MinimizeBox = false;
			this.Name = "LinkTypeDialog";

			((ISupportInitialize)(this.errorProvider)).EndInit();
			this.ResumeLayout(false);
		}
		#endregion

		private void buttonBase_Click(object sender, EventArgs e)
		{
			Basic = true;
			End(DialogResult.OK);
		}

		private void buttonLink_Click(object sender, EventArgs e)
		{
			Basic = false;
			End(DialogResult.OK);
		}

		private void buttonCancel_Click(object sender, EventArgs e)
		{
			End(DialogResult.Cancel);
		}

		private TextBox MakeDocumentNameTextBox(string controlName)
		{
			var textBox = new TextBox()
			{
				Name = controlName,
				ReadOnly = true,
				Multiline = true,
				BorderStyle = BorderStyle.None
			};

			return textBox;
		}

		private void UpdateTextBoxHeightOnTextChange(object sender)
		{
			if (sender is TextBox)
			{
				var textBox = sender as TextBox;
				var text = textBox.Text;

				if (!string.IsNullOrEmpty(text))
				{
					var y0 = textBox.GetPositionFromCharIndex(0).Y; //положение по вертикали первого символа текста
					var lines = textBox.GetLineFromCharIndex(text.Length - 1);//индекс строки последнего символа текста

					if (lines > 0)//если строк больше 1
					{
						var y1 = textBox.GetPositionFromCharIndex(text.Length - 1).Y;//положение по вертикали последнего символа текста
						var h = (int)((y1 - y0) / (double)lines);//расчётная высота одной строки
						textBox.Height = 2 * h; //устанавливаем высоту текстбокса ровно 2 строки

						if (lines > 1)//если текст занимает больше 2х строк, устанавливаем скрол-бар
						{
							textBox.ScrollBars = ScrollBars.Vertical;
						}
					}
				}
			}
		}
	}
}