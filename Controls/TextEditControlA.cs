using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace Kesco.Lib.Win.Document.Controls
{
	public partial class TextEditControlA : UserControl
	{
		public TextEditControlA()
		{
			InitializeComponent();
		}

		private bool isMail;

		public bool IsMail
		{
			get { return isMail; }
			set
			{
				isMail = value;
				htmlEditorControl1.ToolbarVisible = isMail;
			}
		
		}

		[DefaultValue(""), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
		public string HTMLString
		{
			get { return htmlEditorControl1.DocumentHtml; }
		}

		[DefaultValue(""), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
		public string InnerHTML
		{
			get { return htmlEditorControl1.InnerHtml; }
			set { htmlEditorControl1.InnerHtml = value; }
		}
	}
}
