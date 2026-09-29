using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Kesco.Lib.Win.Document.Classes
{
	/// <summary>
	/// дерево с 3 состояниями чеккера. вместо Checked использовть GetCheckedState и SetCheckedState
	/// </summary>
	public class TreeView3Checkers : TreeView
	{
		private System.ComponentModel.IContainer components = new System.ComponentModel.Container();
		private System.Resources.ResourceManager resources = new System.Resources.ResourceManager(typeof(TreeView3Checkers));

		public new bool CheckBoxes => true;
		public bool ExpandCollapseOnDoubleClick { get; set; } = true;

		public TreeView3Checkers()
		{
			InitializeComponent();
			ImageIndex = (int)CheckState.Unchecked;
			SelectedImageIndex = (int)CheckState.Unchecked;
			base.CheckBoxes = false;
		}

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

		private void InitializeComponent()
		{
			ImageList = new ImageList(this.components)
			{
				ImageSize = new Size(16, 16),
				ImageStream = (ImageListStreamer)resources.GetObject("m_TriStateImages.ImageStream"),
				TransparentColor = Color.Transparent
			};
		}

		#region public methods
		/// ------------------------------------------------------------------------------------
		/// <summary>
		/// Gets the checked state of a node
		/// </summary>
		/// <param name="node">Node</param>
		/// <returns>The checked state</returns>
		/// ------------------------------------------------------------------------------------
		public CheckState GetCheckedState(TreeNode node)
		{
			if (node.ImageIndex < 0)
			{
				return CheckState.Unchecked;
			}
			else
			{
				return (CheckState)node.ImageIndex;
			}
		}

		public void SetCheckedState(TreeNode node, CheckState state)
		{
			if (!InternalSetChecked(node, state))
			{
				return;
			}

			CheckNode(node, state);
			ChangeParent(node.Parent);
		}
		#endregion

		#region Overrides
		protected override void OnClick(EventArgs e)
		{
			base.OnClick(e);

			TV_HITTESTINFO hitTestInfo = new TV_HITTESTINFO();
			hitTestInfo.pt = PointToClient(Control.MousePosition);

			SendMessage(Handle, TreeViewMessages.TVM_HITTEST, 0, ref hitTestInfo);

			if ((hitTestInfo.flags & TVHit.OnItemIcon) == TVHit.OnItemIcon)
			{
				TreeNode node = GetNodeAt(hitTestInfo.pt);

				if (node != null)
				{
					ChangeNodeState(node);
				}
			}
		}

		protected override void OnKeyDown(KeyEventArgs e)
		{
			base.OnKeyDown(e);

			if (e.KeyCode == Keys.Space)
			{
				ChangeNodeState(SelectedNode);
			}
		}

		protected override void DefWndProc(ref Message m)//подавление раскрытия/свёртывания дочерних узлов по двойному щелчку
		{
			if (!ExpandCollapseOnDoubleClick && m.Msg == 515)
			{ /* WM_LBUTTONDBLCLK */
			}
			else
				base.DefWndProc(ref m);
		}
		#endregion

		protected void ChangeNodeState(TreeNode node)
		{
			BeginUpdate();
			CheckState newState;

			if (node.ImageIndex == (int)CheckState.Unchecked || node.ImageIndex < 0)
			{
				newState = CheckState.Checked;
			}
			else
			{
				newState = CheckState.Unchecked;
			}

			CheckNode(node, newState);
			ChangeParent(node.Parent);
			EndUpdate();
		}

		private void CheckNode(TreeNode node, CheckState state)
		{
			InternalSetChecked(node, state);

			foreach (TreeNode child in node.Nodes)
			{
				CheckNode(child, state);
			}
		}

		private void ChangeParent(TreeNode node)
		{
			if (node is null)
			{
				return;
			}

			CheckState state = GetCheckedState(node.FirstNode);

			foreach (TreeNode child in node.Nodes)
			{
				state &= GetCheckedState(child);
			}

			if (InternalSetChecked(node, state))
			{
				ChangeParent(node.Parent);
			}
		}

		/// ------------------------------------------------------------------------------------
		/// <summary>
		/// Sets the checked state of a node, but doesn't deal with children or parents
		/// </summary>
		/// <param name="node">Node</param>
		/// <param name="state">The new checked state</param>
		/// <returns><c>true</c> if checked state was set to the requested state, otherwise
		/// <c>false</c>.</returns>
		/// ------------------------------------------------------------------------------------
		private bool InternalSetChecked(TreeNode node, CheckState state)
		{
			TreeViewCancelEventArgs args = new TreeViewCancelEventArgs(node, false, TreeViewAction.Unknown);

			OnBeforeCheck(args);

			if (args.Cancel)
			{
				return false;
			}

			node.ImageIndex = (int)state;
			node.SelectedImageIndex = (int)state;

			OnAfterCheck(new TreeViewEventArgs(node, TreeViewAction.Unknown));

			return true;
		}

		#region Redefined Win-API structs and methods
		/// <summary></summary>
		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		public struct TV_HITTESTINFO
		{
			/// <summary>Client coordinates of the point to test.</summary>
			public Point pt;
			/// <summary>Variable that receives information about the results of a hit test.</summary>
			public TVHit flags;
			/// <summary>Handle to the item that occupies the point.</summary>
			public IntPtr hItem;
		}

		/// <summary></summary>
		[DllImport("user32.dll", CharSet = CharSet.Auto)]
		public static extern int SendMessage(IntPtr hWnd, TreeViewMessages msg, int wParam, ref TV_HITTESTINFO lParam);
		#endregion

		#region enums
		/// <summary>
		/// The check state
		/// </summary>
		/// <remarks>The states corresponds to image index</remarks>
		public enum CheckState
		{
			/// <summary>greyed out</summary>
			GreyChecked = 0,
			/// <summary>Unchecked</summary>
			Unchecked = 1,
			/// <summary>Checked</summary>
			Checked = 2,
		}

		/// <summary>Hit tests for tree view</summary>
		[Flags]
		public enum TVHit
		{
			/// <summary>In the client area, but below the last item.</summary>
			NoWhere = 0x0001,
			/// <summary>On the bitmap associated with an item.</summary>
			OnItemIcon = 0x0002,
			/// <summary>On the label (string) associated with an item.</summary>
			OnItemLabel = 0x0004,
			/// <summary>In the indentation associated with an item.</summary>
			OnItemIndent = 0x0008,
			/// <summary>On the button associated with an item.</summary>
			OnItemButton = 0x0010,
			/// <summary>In the area to the right of an item. </summary>
			OnItemRight = 0x0020,
			/// <summary>On the state icon for a tree-view item that is in a user-defined state.</summary>
			OnItemStateIcon = 0x0040,
			/// <summary>On the bitmap or label associated with an item. </summary>
			OnItem = (OnItemIcon | OnItemLabel | OnItemStateIcon),
			/// <summary>Above the client area. </summary>
			Above = 0x0100,
			/// <summary>Below the client area.</summary>
			Below = 0x0200,
			/// <summary>To the right of the client area.</summary>
			ToRight = 0x0400,
			/// <summary>To the left of the client area.</summary>
			ToLeft = 0x0800
		}

		public enum TreeViewMessages
		{
			TV_FIRST = 0x1100,
			TVM_HITTEST = TV_FIRST + 17,
		}
		#endregion
	}
}
