using Kesco.Lib.Win.Data.DALC.Documents;
using Kesco.Lib.Win.Document.Components;
using Kesco.Lib.Win.Document.DragDropper;
using Kesco.Lib.Win.Error;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace Kesco.Lib.Win.Document.Dialogs
{
	class LinkedDocumentsTreeViewControl : UserControl
	{
		#region fields
		private readonly ComponentResourceManager resources = new ComponentResourceManager(typeof(LinkedDocumentsTreeViewControl));

		private readonly int docID;
		private readonly SendRight sendRight;
		private readonly byte mode = 1;
		private readonly int oldLinkCount = 15;
		private readonly byte sort;
		private readonly Color emptyBackColor;
		private readonly Pen borderPen;
		private readonly int basicMarginSize;
		private readonly HashSet<int> checkedDocIds = new HashSet<int>();

		private readonly TableLayoutPanel mainPanel = new TableLayoutPanel();
		private readonly TreeView treeLinks = new TreeView();
		private readonly Label emptyTreeLabel = new Label();

		private DateTime docData;
		private DataSet MainLinkSet;
		private DataSet ChildLinkSet;
		private bool hasChild;
		#endregion

		#region public properties
		public bool IsEmpty => treeLinks.Nodes.Count == 0;
		public bool IsChecked => checkedDocIds.Any();
		public HashSet<int> SelectedDocIDs => checkedDocIds;
		#endregion

		/// <summary>
		/// Событие изменения набора отмеченных в дереве документов
		/// </summary>
		public event EventHandler  IsCheckedChanged;

		/// <summary>
		/// Событие для открытия выбранного в дереве документа
		/// </summary>
		public event SelectDocumentEventHandler  OpenLinkedDocument;

		public LinkedDocumentsTreeViewControl(int docID, SendRight sendRight, Color emptyBackColor, Pen borderPen, int basicMarginSize)
		{
			this.docID = docID;
			this.sendRight = sendRight;
			this.emptyBackColor = emptyBackColor;
			this.borderPen = borderPen;
			this.basicMarginSize = basicMarginSize;
			this.sort = (byte)DocumentEnvironment.Settings.LoadIntOption("LinkSort", 2);

			InitializeComponents();
			FillDate();

			this.treeLinks.Visible = !IsEmpty;
			this.emptyTreeLabel.Visible = IsEmpty;
		}

		/// <summary>
		/// Снять все отметки в чекбоксах
		/// </summary>
		/// <param name="node">узел дерева</param>
		public void UnckeckAll(TreeNode node = null)
		{
			if (node is null)
			{
				foreach (TreeNode child in treeLinks.Nodes)
				{
					UnckeckAll(child);
				}
			}
			else
			{
				node.Checked = false;

				foreach (TreeNode chnode in node.Nodes)
				{
					UnckeckAll(chnode);
				}
			}

			treeLinks.CollapseAll();
		}

		#region Private methods
		private void InitializeComponents()
		{
			this.mainPanel.AutoSize = true;
			this.mainPanel.Dock = DockStyle.Fill;

			this.emptyTreeLabel.Text = resources.GetString("There are no linked documents");
			this.emptyTreeLabel.Dock = DockStyle.Fill;
			this.emptyTreeLabel.BorderStyle = BorderStyle.None;
			this.emptyTreeLabel.BackColor = emptyBackColor;
			this.emptyTreeLabel.Margin = new Padding(basicMarginSize);

			this.treeLinks.Dock = DockStyle.Fill;
			this.treeLinks.BorderStyle = BorderStyle.None;
			this.treeLinks.Margin = new Padding(basicMarginSize);
			this.treeLinks.BackColor = emptyBackColor;
			this.treeLinks.BeforeExpand += FillDocumentNodes;
			this.treeLinks.AfterCheck += CheckThisNode;
			this.treeLinks.NodeMouseDoubleClick += OpenDocument;
			this.treeLinks.CheckBoxes = true;

			this.mainPanel.Controls.Add(emptyTreeLabel, 0, 0);
			this.mainPanel.Controls.Add(treeLinks, 0, 1);
			this.treeLinks.PartialBordering(borderPen);
			this.emptyTreeLabel.PartialBordering(borderPen);
			this.Controls.Add(mainPanel);

			this.treeLinks.MouseDown += DragDropDocuments;
			this.treeLinks.MouseUp += (o, e) => DragDropper.DragDropper.CancelDragDrop(this, e);
		}

		private void OpenDocument(object _, TreeNodeMouseClickEventArgs e)
		{
			var node = e.Node;

			if (node.Tag is DataRow dr && dr["КодДокумента"] is int docId)
			{
				OpenLinkedDocument?.Invoke(this, new SelectDocumentEventArgs(docId, sendRight));
			}
		}

		private void DragDropDocuments(object _, MouseEventArgs e)
		{
			if (e.Button != DragDropper.DragDropper.MouseToDrag)
			{
				return;
			}

			var dc = new DocumentsCollection(DocumentSource.DataBase);

			foreach (var docID in SelectedDocIDs)
			{
				dc.AddDBDocument(null, null, docID);
			}

			DragDropper.DragDropper.PrestartDragDrop(new DraggedData(this, dc));
		}

		private void FillDate()
		{
			if (docID > 0 && DocumentEnvironment.IsConnectedDocs)
			{
				object obj = DocumentEnvironment.DocData.GetField(DocumentEnvironment.DocData.DateField, docID);

				if (obj != null && obj != DBNull.Value)
				{
					docData = (DateTime)obj;
				}
				else
				{
					docData = DateTime.MinValue;
				}

				MainLinkSet = DocumentEnvironment.DocLinksData.GetMainLinksData(docID);
				ChildLinkSet = DocumentEnvironment.DocLinksData.GetChildLinksData(docID);
				
				hasChild = 
					ChildLinkSet != null && 
					ChildLinkSet.Tables != null && 
					ChildLinkSet.Tables.Count > 0 &&
					(ChildLinkSet.Tables[0].Rows.Count > 0 || ChildLinkSet.Tables[1].Rows.Count > 0);
				
				CreateNode();
			}
		}

		private void CreateNode()
		{
			if (Disposing)
			{
				return;
			}

			treeLinks.BeginUpdate();

			try
			{
				TreeNode rMtn = CreateMainNode();

				if (rMtn != null)
				{
					rMtn.Expand();
					rMtn.Collapse();
					rMtn.Expand();

					if (InvokeRequired)
					{
						BeginInvoke(
							new Action<TreeNodeCollection, TreeNode>(AddNode),
							new object[] { treeLinks.Nodes, rMtn });
					}
					else
					{
						treeLinks.Nodes.Add(rMtn);
					}

					rMtn.Expand();
				}

				TreeNode rStn = CreateChildNode();

				if (rStn != null)
				{
					if (mode == 1)
					{
						rStn.Nodes.Cast<TreeNode>().OrderBy(x => x.Text);
					}

					rStn.Expand();
					rStn.Collapse();

					if (InvokeRequired)
					{
						BeginInvoke(
							new Action<TreeNodeCollection, TreeNode>(AddNode),
							new object[] { treeLinks.Nodes, rStn });
					}
					else
					{
						treeLinks.Nodes.Add(rStn);
					}
				}
			}
			catch (NullReferenceException)
			{
			}
			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex);
				ErrorShower.OnShowError(this, ex.Message, "");
			}
			finally
			{
				if (treeLinks.Nodes.Count > 0)
				{
					if (InvokeRequired)
					{
						BeginInvoke(
							new Action<TreeNodeCollection, TreeNode>(ExpandNode),
							new object[] { treeLinks.Nodes, null });
					}
					else
					{
						ExpandNode(treeLinks.Nodes, null);
					}
				}

				treeLinks.EndUpdate();
			}
		}

		private TreeNode CreateMainNode()
		{
			if (Disposing || IsDisposed)
			{
				return null;
			}

			TreeNode rMtn = null;
			
			try
			{
				if (MainLinkSet != null && MainLinkSet.Tables.Count > 0)
				{
					int count = 0;
					DataTable dt = MainLinkSet.Tables[0];

					if (dt.Rows.Count > 0)
					{
						rMtn = new TreeNode(DocumentEnvironment.StringResources.GetString("MainDocuments"))
						{
							ImageIndex = 0,
							ForeColor = Color.Violet,
							SelectedImageIndex = 0
						};

						for (int i = 0; i < dt.Rows.Count; ++i)
						{
							if (Disposing)
							{
								return null;
							}

							var sTN = new TreeNode(dt.Rows[i]["Поле"].ToString())
							{
								ImageIndex = 1,
								ForeColor = Color.Violet,
								SelectedImageIndex = 1,
								Tag = (int)dt.Rows[i]["КодПоляДокумента"]
							};

							sTN.Nodes.Insert(0, new TreeNode("Почетный пустой нод"));
							rMtn.Nodes.Add(sTN);
						}

						count = rMtn.Nodes.Count;
					}

					DataRow[] dR = MainLinkSet.Tables.Count > 1 ? MainLinkSet.Tables[1].Select() : null;

					if (dR != null && dR.Length > 0)
					{
						if (rMtn == null)
						{
							rMtn = new TreeNode(DocumentEnvironment.StringResources.GetString("MainDocuments"))
							{
								ImageIndex = 0,
								ForeColor = Color.Violet,
								SelectedImageIndex = 0
							};
						}

						if (dR.Length < oldLinkCount)
						{
							CreateTree(rMtn, dR, true, Color.Violet, count, true, !hasChild);
						}
						else
						{
							var drs = dR
								.Select(
									x => new KeyValuePair<int, string>(
									(int)x[DocumentEnvironment.DocTypeData.IDField],
									x[DocumentEnvironment.DocTypeData.NameField].ToString()))
								.Distinct()
								.OrderBy(x => x.Value);

							foreach (KeyValuePair<int, string> p in drs)
							{
								if (Disposing || IsDisposed)
								{
									return null;
								}

								var sTN = new TreeNode(p.Value)
								{
									ImageIndex = 1,
									ForeColor = Color.Violet,
									SelectedImageIndex = 1,
									Tag = p
								};

								sTN.Nodes.Insert(0, new TreeNode("Почетный пустой нод") { Tag = 0 });
								rMtn.Nodes.Add(sTN);
							}

							if (!hasChild)
							{
								Cursor = Cursors.Default;
								treeLinks.Visible = true;
							}
						}
					}
					else if (!hasChild)
					{
						Cursor = Cursors.Default;
						treeLinks.Visible = true;
					}
				}
			}

			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex);
			}
			return rMtn;
		}

		private TreeNode CreateChildNode()
		{
			if (Disposing || IsDisposed)
			{
				return null;
			}

			TreeNode rStn = null;

			try
			{
				if (ChildLinkSet != null)
				{
					int count = 0;

					if (ChildLinkSet.Tables.Count > 0 && ChildLinkSet.Tables[0].Rows.Count > 0)
					{
						rStn = new TreeNode(DocumentEnvironment.StringResources.GetString("SubsequentDocuments"))
						{
							ImageIndex = 0,
							ForeColor = Color.RoyalBlue,
							SelectedImageIndex = 0
						};

						for (int i = 0; i < ChildLinkSet.Tables[0].Rows.Count; ++i)
						{
							if (Disposing)
							{
								return null;
							}

							var sTN = new TreeNode(ChildLinkSet.Tables[0].Rows[i]["Поле"].ToString())
							{
								ImageIndex = 1,
								ForeColor = Color.RoyalBlue,
								SelectedImageIndex = 1,
								Tag = 0 - (int)ChildLinkSet.Tables[0].Rows[i]["КодПоляДокумента"]
							};

							sTN.Nodes.Insert(0, new TreeNode("Почетный пустой нод"));
							rStn.Nodes.Add(sTN);
						}

						count = rStn.Nodes.Count;
					}

					if (ChildLinkSet.Tables.Count > 1 && ChildLinkSet.Tables[1].Rows.Count > 0)
					{
						if (rStn is null)
						{
							rStn = new TreeNode(DocumentEnvironment.StringResources.GetString("SubsequentDocuments"))
							{
								ImageIndex = 0,
								ForeColor = Color.RoyalBlue,
								SelectedImageIndex = 0
							};
						}
						if (ChildLinkSet.Tables[1].Rows.Count < oldLinkCount)
						{
							CreateTree(
								rStn, 
								ChildLinkSet.Tables[1].Rows.Cast<DataRow>().ToArray(), 
								false,
								Color.RoyalBlue,
								count, 
								true, 
								hasChild);
						}
						else
						{
							var drs = ChildLinkSet.Tables[1].Rows
								.Cast<DataRow>()
								.Select<DataRow, KeyValuePair<int, string>>(
								x => new KeyValuePair<int, string>(
									-(int)x[DocumentEnvironment.DocTypeData.IDField],
									x[DocumentEnvironment.DocTypeData.NameField].ToString()))
								.Distinct()
								.OrderBy(x => x.Value);

							foreach (KeyValuePair<int, string> p in drs)
							{
								if (Disposing || IsDisposed)
								{
									return null;
								}

								var sTN = new TreeNode(p.Value)
								{
									ImageIndex = 1,
									ForeColor = Color.RoyalBlue,
									SelectedImageIndex = 1,
									Tag = p
								};

								sTN.Nodes.Insert(0, new TreeNode("Почетный пустой нод") { Tag = 0 });
								rStn.Nodes.Add(sTN);
							}

							Cursor = Cursors.Default;
							treeLinks.Visible = true;
						}
					}
					else
					{
						Cursor = Cursors.Default;
						treeLinks.Visible = true;
					}
				}
			}
			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex);
			}

			return rStn;
		}

		private void CreateTree(TreeNode rtn, DataRow[] dr, bool slave, Color color, int count, bool force, bool restore)
		{
			if (dr.Length <= 0 || Disposing || IsDisposed)
			{
				return;
			}

			try
			{
				var nodes = new TreeNode[100];
				int j = 0;

				foreach (DataRow t in dr)
				{
					TreeNode tn = CreateTreeNode(t, slave, color);

					if (tn != null)
					{
						tn.Tag = t;

						if (!Disposing)
						{
							if (j < 100)
							{
								nodes[j] = tn;
								++j;
							}
							else
							{
								j = 1;
								AddNodes(rtn.Nodes, nodes, force);
								nodes = new TreeNode[100];
								nodes[0] = tn;
							}
						}
					}
				}

				if (j != 0)
				{
					var endNodes = new TreeNode[j];

					for (int i = 0; i < j; ++i)
					{
						endNodes[i] = nodes[i];
					}

					AddNodes(rtn.Nodes, endNodes, force);
				}
				else if (nodes[0] != null)
				{
					rtn.Nodes.Add(nodes[0]);

					if (force)
					{
						nodes[0].Parent.Expand();
					}
				}

				if (restore)
				{
					Cursor = Cursors.Default;
					treeLinks.Visible = true;
				}
			}
			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex);
			}
		}

		private TreeNode CreateTreeNode(DataRow dr, bool slave, Color color)
		{
			if (Disposing || IsDisposed)
			{
				return null;
			}

			TreeNode tn = null;

			try
			{
				string nodeText = new DocDisplay(dr)
					.MakeRepresentation(DocDisplay.RepresentationType.Стандартный);

				tn = new TreeNode(nodeText);

				if (
					docData != DateTime.MinValue && !dr.IsNull(DocumentEnvironment.DocData.DateField) &&
					((slave && docData < (DateTime)dr[DocumentEnvironment.DocData.DateField]) ||
					(!slave && docData > (DateTime)dr[DocumentEnvironment.DocData.DateField])))
				{
					tn.ImageIndex = 4;
					tn.SelectedImageIndex = 4;
				}

				tn.ForeColor = color;
			}
			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex);
			}

			return tn;
		}

		private void ExpandNode(TreeNodeCollection coll, TreeNode node)
		{
			if (Disposing || IsDisposed)
			{
				return;
			}

			try
			{
				for (int i = 0; i < coll.Count; ++i)
				{
					coll[i].Expand();
				}
			}
			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex);
			}
		}

		private void AddNode(TreeNodeCollection coll, TreeNode node)
		{
			if (Disposing || IsDisposed)
			{
				return;
			}

			try
			{
				Thread.CurrentThread.CurrentUICulture = DocumentEnvironment.CurCultureInfo;
				coll.Add(node);
			}
			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex);
			}
		}

		private void AddNodes(TreeNodeCollection coll, TreeNode[] nodes, bool force)
		{
			if (Disposing || IsDisposed)
			{
				return;
			}

			try
			{
				Thread.CurrentThread.CurrentUICulture = DocumentEnvironment.CurCultureInfo;
				coll.AddRange(nodes);

				if (force)
				{
					nodes[0].Parent.Expand();
				}
			}
			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex);
			}
		}

		private void FillDocumentNodes(object sender, TreeViewCancelEventArgs e)
		{
			if (e.Action == TreeViewAction.Expand)
			{
				TreeNode tr = e.Node;

				if (tr.Tag is int)
				{
					if (!tr.IsExpanded)
					{
						treeLinks.BeginUpdate();
						var fieldID = (int)tr.Tag;
						tr.Tag = null;

						if (fieldID > 0)
						{
							DataTable dotherTable = DocumentEnvironment.DocLinksData.GetMainLinksData(docID, fieldID).Tables[0];
							DataRow[] dr = dotherTable.Select();
							CreateTree(tr, dr, true, Color.Violet, 0, true, false);
						}
						else
						{
							DataTable dotherTable =
							    DocumentEnvironment.DocLinksData.GetChildLinksData(docID, -fieldID).Tables[0];
							DataRow[] dr = dotherTable.Select();
							CreateTree(tr, dr, false, Color.RoyalBlue, 0, true, false);
						}

						tr.Nodes.RemoveAt(0);
						treeLinks.EndUpdate();
					}
				}
				else if (tr.Tag is KeyValuePair<int, string> && !tr.IsExpanded && tr.Nodes[0].Tag is int)
				{
					treeLinks.BeginUpdate();
					int typeID = ((KeyValuePair<int, string>)tr.Tag).Key;
					tr.Tag = null;

					if (typeID > 0)
					{
						var val = MainLinkSet.Tables[1].Rows
							.Cast<DataRow>()
							.Where(x => typeID.Equals(x[DocumentEnvironment.DocTypeData.IDField]));

						DataRow[] dr = null;

						if (sort == 0)
						{
							dr = val.ToArray();
						}
						else if (sort == 1)
						{
							dr = val.OrderBy(x =>
								(x[DocumentEnvironment.DocData.DateField] is DateTime) ?
								(DateTime)x[DocumentEnvironment.DocData.DateField] :
								DateTime.MinValue).ToArray();
						}
						else
						{
							dr = val.OrderByDescending(x =>
								(x[DocumentEnvironment.DocData.DateField] is DateTime) ?
								(DateTime)x[DocumentEnvironment.DocData.DateField] :
								DateTime.MinValue).ToArray();
						}

						CreateTree(tr, dr, true, Color.Violet, 0, true, false);
					}
					else
					{
						var val = ChildLinkSet.Tables[1].Rows
							.Cast<DataRow>()
							.Where(x => (-typeID).Equals(x[DocumentEnvironment.DocTypeData.IDField]));

						DataRow[] dr = null;

						if (sort == 0)
						{
							dr = val.ToArray();
						}
						else if (sort == 1)
						{
							dr = val.OrderBy(x =>
								(x[DocumentEnvironment.DocData.DateField] is DateTime) ?
								(DateTime)x[DocumentEnvironment.DocData.DateField] :
								DateTime.MinValue).ToArray();
						}
						else
						{
							dr = val.OrderByDescending(x =>
								(x[DocumentEnvironment.DocData.DateField] is DateTime) ?
								(DateTime)x[DocumentEnvironment.DocData.DateField] :
								DateTime.MinValue).ToArray();
						}

						CreateTree(tr, dr, false, Color.RoyalBlue, 0, true, false);
					}

					tr.Nodes.RemoveAt(0);
					treeLinks.EndUpdate();
				}
			}
		}

		private void CheckNodesUp(TreeNode node)
		{
			var parent = node.Parent;
			
			if (!(parent is null))
			{
				var parentHasToBeChecked = true;

				foreach (TreeNode ch in parent.Nodes)
				{
					if (!ch.Checked)
					{
						parentHasToBeChecked = false;
						break;
					}
				}

				if (parent.Checked != parentHasToBeChecked)
				{
					parent.Checked = parentHasToBeChecked;
					CheckNodesUp(parent);
				}
			}
		}

		private void CheckNodesDown(TreeNode node)
		{
			node.ExpandAll();

			foreach (TreeNode ch in node.Nodes)
			{
				ch.Checked = node.Checked;
				CheckNodesDown(ch);
			}
		}

		private void CheckThisNode(object _, TreeViewEventArgs e)
		{
			var node = e.Node;

			if (node.Tag is DataRow dr && dr[DocumentEnvironment.DocData.IDField] is int docId)
			{
				var previosIsChecked = IsChecked;

				if (node.Checked)
				{
					checkedDocIds.Add(docId);
				}
				else if (checkedDocIds.Contains(docId))
				{
					checkedDocIds.Remove(docId);
				}

				if (IsChecked != previosIsChecked)
				{
					IsCheckedChanged?.Invoke(this, EventArgs.Empty);
				}
			}

			if (e.Action == TreeViewAction.ByMouse || e.Action == TreeViewAction.ByKeyboard)
			{
				CheckNodesDown(node);
				CheckNodesUp(node);
			}
		}
		#endregion
	}

	/// <summary>
	/// параметры выбранного документа
	/// </summary>
	public class SelectDocumentEventArgs : EventArgs
	{
		private readonly int docID;
		private readonly SendRight sendRight;
		private readonly int imageID;

		public int DocID => docID;
		public SendRight SendRight => sendRight;
		public int ImageID => imageID;

		public SelectDocumentEventArgs(int docId, SendRight sendRight, int imageId = -1)
		{
			this.docID = docId;
			this.sendRight = SendRight;
			this.imageID = imageId;
		}
	}

	/// <summary>
	/// Делегат для выбора документа (изображения документа)
	/// </summary>
	/// <param name="sender">сендер</param>
	/// <param name="args">параметры выбранного документа</param>
	public delegate void SelectDocumentEventHandler(object sender, SelectDocumentEventArgs args);
}