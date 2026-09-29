using System.Security.Permissions;
using System.Windows.Forms;

namespace Kesco.Lib.Win.Document.Controls
{
	public class LinkLabelEx : LinkLabel
	{
		public LinkLabelEx() : base()
		{
			
		}

		protected override CreateParams CreateParams
		{
			get
			{
				new SecurityPermission(SecurityPermissionFlag.UnmanagedCode).Demand();

				CreateParams cp = base.CreateParams;
				cp.ClassStyle &= ~0x0008;
				cp.ClassName = null;

				return cp;
			}
		}

	}
}
