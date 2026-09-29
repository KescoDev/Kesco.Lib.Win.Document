using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace Kesco.Lib.Win.Document.Dialogs
{
	public partial class InputDialog : Form
	{
		public InputDialog()
		{
			InitializeComponent();
		}

		public string LabelText
		{
			get { return labelText.Text; }
			set { labelText.Text = value; }
		}

		public string ReasonText
		{
			get { return textBoxReason.Text; }
			set { textBoxReason.Text = value; }
		}

		public string ButtonText
		{
			get { return buttonOK.Text; }
			set { buttonOK.Text = value; }
		}
	}
}
