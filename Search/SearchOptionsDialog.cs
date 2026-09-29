using System;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Security.Principal;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Xml;
using Kesco.Lib.Win.Data.DALC.Documents.Search;
using Kesco.Lib.Win.Data.DALC.Documents.Search.Image.NotSpreadOut;
using Kesco.Lib.Win.Data.DALC.Documents.Search.Image.SpreadOut;
using Kesco.Lib.Win.Document.Controls;
using Kesco.Lib.Win.Document.Extentions;
using Kesco.Lib.Win.Document.Search.Dialogs;

namespace Kesco.Lib.Win.Document.Search
{
	public class SearchOptionsDialog : FreeDialog
	{
		[Flags]
		public enum EnabledFeatures
		{
			None = 0,
			Save = 1,
			SaveAs = 2,
			Search = 4,
			Clear = 8,
			SearchInFound = 16,
			AddToFound = 32,
			ShowCheckBoxes = SearchInFound | AddToFound,
			All = Save | SaveAs | Search | Clear | ShowCheckBoxes
		}

		private ItemCheckEventHandler lv_ItemCheckEventHandler;
		private Options.Root r;
		protected XmlDocument xml;
		protected int id;
		private string _text;
		private EnabledFeatures features;

		private Button bShowOptionsList;
		private ColumnHeader columnHeader1;
		private ListView lv;
		private TabControl tab;
		private Button bSave;
		private Panel clearButtonPanel;
		private Button bCancel;
		private Panel searchCheckBoxesPanel;
		private CheckBox cbInFound;
		private CheckBox cbToFound;
		private Splitter splitter1;
		private Button bClear;
		private ContextMenu contextMenu1;
		private MenuItem mnuXML;
		private MenuItem mnuSQL;
		private MenuItem mnuRefreshCount;
		private Panel searchButtonsPanel;
		private MenuItem mnuDsSchema;
		private Button bSaveAs;
		private Button bSearch;
		private SearchHTMLRepresentation searchHTMLRepresentation;

		private bool checkSpreadOptionsResult;
		public bool CheckSpreadOptionsResult => checkSpreadOptionsResult;

		/// <summary>
		///   Required designer variable.
		/// </summary>
		private Container components;

		private SearchOptionsDialog(string xml, int id, EnabledFeatures features)
		{
			this.xml = new XmlDocument();
			this.id = id;

			if(id > 0)
				LoadXML(id);
			else if(xml != null)
				LoadXML(xml);
			else
				InitXML();

			this.features = features;

			InitializeComponent();
		}

		#region PUBLIC CONSTRUCTORS

		public SearchOptionsDialog(EnabledFeatures features)
			: this(null, 0, features)
		{
		}

		public SearchOptionsDialog(int id, EnabledFeatures features)
			: this(null, id, features)
		{
		}

		public SearchOptionsDialog(int id)
			: this(null, id, 
				  EnabledFeatures.Clear | EnabledFeatures.Save | EnabledFeatures.SaveAs)
		{
		}

		public SearchOptionsDialog(string xml, EnabledFeatures features)
			: this(xml, 0, features)
		{
		}

		public SearchOptionsDialog(string xml)
			: this(xml, 0, 
				  EnabledFeatures.Clear | EnabledFeatures.SaveAs | EnabledFeatures.Search)
		{
		}

		public SearchOptionsDialog()
			: this(null, 0, 
				  EnabledFeatures.Clear | EnabledFeatures.SaveAs | EnabledFeatures.Search | EnabledFeatures.ShowCheckBoxes)
		{
		}

		public SearchOptionsDialog(bool showCheckBoxes)
			: this(null, 0,
					(showCheckBoxes ? EnabledFeatures.ShowCheckBoxes : EnabledFeatures.None) | 
					EnabledFeatures.Clear | EnabledFeatures.SaveAs | EnabledFeatures.Search)
		{
		}

		#endregion

		/// <summary>
		///   Clean up any resources being used.
		/// </summary>
		protected override void Dispose(bool disposing)
		{
			if(disposing)
			{
				if(components != null)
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
			var resources =
				new System.ComponentModel.ComponentResourceManager(typeof(SearchOptionsDialog));
			this.bShowOptionsList = new System.Windows.Forms.Button();
			this.lv = new System.Windows.Forms.ListView();
			this.columnHeader1 = new System.Windows.Forms.ColumnHeader();
			this.tab = new System.Windows.Forms.TabControl();
			this.bSearch = new System.Windows.Forms.Button();
			this.bSave = new System.Windows.Forms.Button();
			this.clearButtonPanel = new System.Windows.Forms.Panel();
			this.searchButtonsPanel = new System.Windows.Forms.Panel();
			this.bSaveAs = new System.Windows.Forms.Button();
			this.bCancel = new System.Windows.Forms.Button();
			this.bClear = new System.Windows.Forms.Button();
			this.searchCheckBoxesPanel = new System.Windows.Forms.Panel();
			this.cbToFound = new System.Windows.Forms.CheckBox();
			this.cbInFound = new System.Windows.Forms.CheckBox();
			this.splitter1 = new System.Windows.Forms.Splitter();
			this.contextMenu1 = new System.Windows.Forms.ContextMenu();
			this.mnuXML = new System.Windows.Forms.MenuItem();
			this.mnuSQL = new System.Windows.Forms.MenuItem();
			this.mnuRefreshCount = new System.Windows.Forms.MenuItem();
			this.mnuDsSchema = new System.Windows.Forms.MenuItem();
			this.searchHTMLRepresentation = new SearchHTMLRepresentation();
			this.clearButtonPanel.SuspendLayout();
			this.searchButtonsPanel.SuspendLayout();
			this.searchCheckBoxesPanel.SuspendLayout();
			this.SuspendLayout();
			// 
			// bShowOptionsList
			// 
			resources.ApplyResources(this.bShowOptionsList, "bShowOptionsList");
			this.bShowOptionsList.Name = "bShowOptionsList";
			// 
			// lv
			// 
			this.lv.CheckBoxes = true;
			this.lv.Columns.AddRange(new System.Windows.Forms.ColumnHeader[]
                                         {
                                             this.columnHeader1
                                         });
			resources.ApplyResources(this.lv, "lv");
			this.lv.FullRowSelect = true;
			this.lv.HeaderStyle = System.Windows.Forms.ColumnHeaderStyle.None;
			this.lv.Name = "lv";
			this.lv.UseCompatibleStateImageBehavior = false;
			this.lv.View = System.Windows.Forms.View.Details;
			// 
			// columnHeader1
			// 
			resources.ApplyResources(this.columnHeader1, "columnHeader1");
			// 
			// tab
			// 
			resources.ApplyResources(this.tab, "tab");
			this.tab.Multiline = true;
			this.tab.Name = "tab";
			this.tab.SelectedIndex = 0;
			// 
			// bSearch
			// 
			this.bSearch.DialogResult = System.Windows.Forms.DialogResult.OK;
			resources.ApplyResources(this.bSearch, "bSearch");
			this.bSearch.Name = "bSearch";
			this.bSearch.Click += new System.EventHandler(this.bSearch_Click);
			// 
			// bSave
			// 
			resources.ApplyResources(this.bSave, "bSave");
			this.bSave.Name = "bSave";
			this.bSave.Click += new System.EventHandler(this.bSave_Click);
			// 
			// clearButtonPanel
			// 
			this.clearButtonPanel.Controls.Add(this.searchButtonsPanel);
			this.clearButtonPanel.Controls.Add(this.bClear);
			resources.ApplyResources(this.clearButtonPanel, "clearButtonPanel");
			this.clearButtonPanel.Name = "clearButtonPanel";
			// 
			// searchButtonsPanel
			// 
			this.searchButtonsPanel.Controls.Add(this.bSaveAs);
			this.searchButtonsPanel.Controls.Add(this.bSave);
			this.searchButtonsPanel.Controls.Add(this.bSearch);
			this.searchButtonsPanel.Controls.Add(this.bCancel);
			resources.ApplyResources(this.searchButtonsPanel, "searchButtonsPanel");
			this.searchButtonsPanel.Name = "searchButtonsPanel";
			// 
			// bSaveAs
			// 
			resources.ApplyResources(this.bSaveAs, "bSaveAs");
			this.bSaveAs.Name = "bSaveAs";
			this.bSaveAs.Click += new System.EventHandler(this.bSaveAs_Click);
			// 
			// bCancel
			// 
			this.bCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
			resources.ApplyResources(this.bCancel, "bCancel");
			this.bCancel.Name = "bCancel";
			this.bCancel.Click += new System.EventHandler(this.bCancel_Click);
			// 
			// bClear
			// 
			resources.ApplyResources(this.bClear, "bClear");
			this.bClear.Name = "bClear";
			this.bClear.Click += new System.EventHandler(this.bClear_Click);
			// 
			// searchCheckBoxesPanel
			// 
			this.searchCheckBoxesPanel.Controls.Add(this.cbToFound);
			this.searchCheckBoxesPanel.Controls.Add(this.cbInFound);
			resources.ApplyResources(this.searchCheckBoxesPanel, "searchCheckBoxesPanel");
			this.searchCheckBoxesPanel.Name = "searchCheckBoxesPanel";
			// 
			// cbToFound
			// 
			resources.ApplyResources(this.cbToFound, "cbToFound");
			this.cbToFound.Name = "cbToFound";
			this.cbToFound.CheckedChanged += new System.EventHandler(this.cbToFound_CheckedChanged);
			// 
			// cbInFound
			// 
			resources.ApplyResources(this.cbInFound, "cbInFound");
			this.cbInFound.Name = "cbInFound";
			this.cbInFound.CheckedChanged += new System.EventHandler(this.cbInFound_CheckedChanged);
			// 
			// splitter1
			// 
			resources.ApplyResources(this.splitter1, "splitter1");
			this.splitter1.Name = "splitter1";
			this.splitter1.TabStop = false;
			// 
			// contextMenu1
			// 
			this.contextMenu1.MenuItems.AddRange(new System.Windows.Forms.MenuItem[]
                        {
                                this.mnuXML,
                                this.mnuSQL,
                                this.mnuRefreshCount,
                                this.mnuDsSchema
                        });
			// 
			// mnuXML
			// 
			this.mnuXML.Index = 0;
			resources.ApplyResources(this.mnuXML, "mnuXML");
			this.mnuXML.Click += new System.EventHandler(this.mnuXML_Click);
			// 
			// mnuSQL
			// 
			this.mnuSQL.Index = 1;
			resources.ApplyResources(this.mnuSQL, "mnuSQL");
			this.mnuSQL.Click += new System.EventHandler(this.mnuSQL_Click);
			// 
			// mnuRefreshCount
			// 
			this.mnuRefreshCount.Index = 2;
			resources.ApplyResources(this.mnuRefreshCount, "mnuRefreshCount");
			this.mnuRefreshCount.Click += new System.EventHandler(this.mnuRefreshCount_Click);
			// 
			// mnuDsSchema
			// 
			this.mnuDsSchema.Index = 3;
			resources.ApplyResources(this.mnuDsSchema, "mnuDsSchema");
			this.mnuDsSchema.Click += new System.EventHandler(this.mnuDsSchema_Click);
			// 
			// searchHTMLRepresentation
			// 
			resources.ApplyResources(this.searchHTMLRepresentation, "searchHTMLRepresentation");
			this.searchHTMLRepresentation.Name = "searchHTMLRepresentation";
			// 
			// OptionsDialog
			// 
			this.AcceptButton = this.bSearch;
			resources.ApplyResources(this, "$this");
			this.CancelButton = this.bCancel;
			this.Controls.Add(this.searchHTMLRepresentation);
			this.Controls.Add(this.splitter1);
			this.Controls.Add(this.lv);
			this.Controls.Add(this.tab);
			this.Controls.Add(this.searchCheckBoxesPanel);
			this.Controls.Add(this.clearButtonPanel);
			this.KeyPreview = true;
			this.MaximizeBox = false;
			this.MinimizeBox = false;
			this.Name = "OptionsDialog";
			this.Load += new System.EventHandler(this.OptionsDialog_Load);
			this.Closed += new System.EventHandler(this.OptionsDialog_Closed);
			this.KeyDown += new System.Windows.Forms.KeyEventHandler(this.OptionsDialog_KeyDown);
			this.SizeChanged += TabHeightResize;

			this.clearButtonPanel.ResumeLayout(false);
			this.searchButtonsPanel.ResumeLayout(false);
			this.searchCheckBoxesPanel.ResumeLayout(false);
			this.ResumeLayout(false);
		}

		#endregion

		private void MyInitializeComponent(EnabledFeatures features)
		{
			Text = id > 0 ? _text : DocumentEnvironment.StringResources.GetString("DocumentSearch");

			cbInFound.Visible = ((features & EnabledFeatures.SearchInFound) > 0);
			cbToFound.Visible = ((features & EnabledFeatures.AddToFound) > 0);
			cbInFound.Left = 8;
			cbToFound.Left = 8 +
							 (cbToFound.Visible ? cbToFound.Width + 8 : 0);
			searchCheckBoxesPanel.Size = new Size(520, cbInFound.Visible || cbToFound.Visible ? 24 : 0);

			bClear.Visible = ((features & EnabledFeatures.Clear) > 0);
			bSaveAs.Visible = ((features & EnabledFeatures.SaveAs) > 0);

			bSave.Visible = ((features & EnabledFeatures.Save) > 0);
			bSave.Visible = (bSave.Visible && id > 0 && !bSaveAs.Visible);
			bSaveAs.Text = (id == 0)
							   ? DocumentEnvironment.StringResources.GetString("SaveInquiry")
							   : DocumentEnvironment.StringResources.GetString("SaveAs") + " ...";

			bSearch.Visible = ((features & EnabledFeatures.Search) > 0);

			bSearch.Left = 8;
			bCancel.Left = 8 +
						   (bSearch.Visible ? bSearch.Width + 8 : 0);

			bSave.Left = 8 +
						 (bSearch.Visible ? bSearch.Width + 8 : 0) +
						 (bCancel.Visible ? bCancel.Width + 8 : 0);
			AcceptButton = (bSearch.Visible) ? bSearch : bSave;
			bSaveAs.Left = 8 +
						   (bSearch.Visible ? bSearch.Width + 8 : 0) +
						   (bCancel.Visible ? bCancel.Width + 8 : 0) +
						   (bSave.Visible ? bSave.Width + 8 : 0);
			searchButtonsPanel.Width = 8 +
						   (bSearch.Visible ? bSearch.Width + 8 : 0) +
						   (bCancel.Visible ? bCancel.Width + 8 : 0) +
						   (bSave.Visible ? bSave.Width + 8 : 0) +
						   (bSaveAs.Visible ? bSaveAs.Width + 8 : 0);
			lv_ItemCheckEventHandler = lv_ItemCheck;
			lv.ItemCheck += lv_ItemCheckEventHandler;
		}

		private void OptionsDialog_Load(object sender, EventArgs e)
		{
			MyInitializeComponent(features);
			UserSettingsLoad();
			tab_init();

			searchHTMLRepresentation.Command += searchHTMLRepresentation_Command;

			string title = xml.DocumentElement.GetAttribute("title");
			if(title.Length > 0)
				Text = title;

			tab.Height = tab.ClientSize.Height - tab.DisplayRectangle.Height;
			columnHeader1.Width = lv.ClientSize.Width;

			try
			{
				WindowsIdentity wi = WindowsIdentity.GetCurrent();
				var p = new WindowsPrincipal(wi);
				if(p.IsInRole("EURO\\Programists") || p.IsInRole("TEST\\Programists"))
					clearButtonPanel.ContextMenu = contextMenu1;
			}
			catch
			{
			}

			clearButtonPanel.Height = 40;
			all_refresh();
		}

		#region TAB

		private void TabHeightResize(object sender, EventArgs e)
		{
			tab.Height = tab.ClientSize.Height - tab.DisplayRectangle.Height;
		}

		private void tab_init()
		{
			var IDs = new int[Data.DALC.Documents.Search.SearchOptionsHandler.maxGroupCount];
			var names = new string[Data.DALC.Documents.Search.SearchOptionsHandler.maxGroupCount];
			var visible = new bool[Data.DALC.Documents.Search.SearchOptionsHandler.maxGroupCount];
			int n = Data.DALC.Documents.Search.SearchOptionsHandler.GetGroups(ref IDs, ref names);
			for(int i = 0; i < n; i++)
			{
				tab.TabPages.Add(new TabPage { Text = names[i], Tag = IDs[i] });
			}
			tab.SelectedIndexChanged += tab_SelectedIndexChanged;

			lv_refresh();
		}

		private void tab_Refresh()
		{
			if(tab == null)
				return;
			string s = xml.DocumentElement.GetAttribute("groupIndex");
			int groupIndex = (Regex.IsMatch(s, "^\\d+$") ? int.Parse(s) : 0);
			for(int i = 0; i < tab.TabPages.Count; i++)
				if((int)tab.TabPages[i].Tag == groupIndex)
					tab.SelectedIndex = i;
		}

		private void tab_SelectedIndexChanged(object sender, EventArgs e)
		{
			xml.DocumentElement.SetAttribute("groupIndex", tab.TabPages[tab.SelectedIndex].Tag.ToString());
			lv_refresh();
		}

		#endregion

		#region BROWSER

		private void searchHTMLRepresentation_Command(Label lLab)
		{
			string url = lLab.Tag.ToString();
			Match m = Regex.Match(url, "#([^#;]+)(;|$)(([^#]+)$)?");
			if(!m.Success)
				return;

			var elOption =
				(XmlElement)xml.SelectSingleNode("Options/Option[@name=\"" + m.Groups[1].Value + "\"]");
			if(Regex.IsMatch(elOption.GetAttribute("fixed"), "^true$", RegexOptions.IgnoreCase))
				return;
			if(!string.IsNullOrEmpty(m.Groups[3].Value))
				EditNode(elOption);
			else
				EditNode(elOption);
		}

		private void html_refresh()
		{
			var html = Data.DALC.Documents.Search.SearchOptionsHandler.GetHTML(xml);

			searchHTMLRepresentation.BuildRepresentation(html);

			bClear.Enabled =
				cbToFound.Enabled =
				cbInFound.Enabled =
				bSearch.Enabled =
				bSaveAs.Enabled =
				bSave.Enabled =
				(xml.SelectNodes("Options/Option").Count > 0);

			bSave.Enabled = bSave.Enabled && (id > 0);

			bSearch.Focus();
		}

		#endregion

		#region LV

		private void lv_refresh()
		{
			if(lv is null)
				return;

			OptionAttribute[] metas = new OptionAttribute[Data.DALC.Documents.Search.SearchOptionsHandler.maxOptionsInGroupCount];
			int n = Data.DALC.Documents.Search.SearchOptionsHandler.GetOptionsInGroup((int)tab.TabPages[tab.SelectedIndex].Tag, ref metas);
			lv.ItemCheck -= lv_ItemCheckEventHandler;
			bool reload = !tab.TabPages[tab.SelectedIndex].Tag.Equals(lv.Tag);

			if(reload)
			{
				lv.Items.Clear();
				lv.Tag = tab.TabPages[tab.SelectedIndex].Tag;
			}

			for(int i = 0; i < n; i++)
			{
				XmlElement elOption = (XmlElement)xml.SelectSingleNode("Options/Option[@name=\"" + metas[i].Name + "\"]");
				bool check = (elOption != null);
				ListViewItem li;

				if (reload)
				{
					li = new ListViewItem { Text = metas[i].Description, Tag = metas[i].Name, Checked = check };
				}
				else
				{
					li = lv.Items[i];

					if (metas[i].Name.Equals(li.Tag))
					{
						li.Checked = check;
					}
				}

				if (elOption != null && elOption.GetAttribute("open") == "true")
				{
					EditNode(elOption);
				}

				if (reload)
				{
					lv.Items.Add(li);
				}
			}

			lv.ItemCheck += lv_ItemCheckEventHandler;
		}

		private void lv_ItemCheck(object sender, ItemCheckEventArgs e)
		{
			ListViewItem li = lv.Items[e.Index];

			var elOptions = xml.SelectSingleNode("Options") as XmlElement;

			if(elOptions is null)
				return;

			var elOption = xml.SelectSingleNode("Options/Option[@name=\"" + li.Tag + "\"]") as XmlElement;

			if(!(elOption is null) && elOption.GetAttribute("fixed") == "true")
			{
				e.NewValue = CheckState.Checked;
				return;
			}

			if(!(elOption is null) && e.NewValue == CheckState.Unchecked)
			{
				elOptions.RemoveChild(elOption);
				SearchOption option = SearchOption.CreateOption(elOption);
				var suboptions = option.GetSubOptionNames();

				if(suboptions != null && suboptions.Count > 0)
				{
					foreach(string str in suboptions)
					{
						elOption = (XmlElement)xml.SelectSingleNode("Options/Option[@name='" + str + "']");

						if(!(elOption is null))
							elOptions.RemoveChild(elOption);
					}
				}
				var sepOptions = option.GetExtOptions();

				if(!(sepOptions is null) && sepOptions.Count > 0)
				{
					foreach(string str in sepOptions)
					{
						elOption = (XmlElement)xml.SelectSingleNode("Options/Option[@name='" + str + "']");

						if(!(elOption is null))
							elOption.SetAttribute("Separate", false.ToString());
					}
				}

				html_refresh();
				
				return;
			}

			if(elOption == null && e.NewValue == CheckState.Checked)
			{
				elOption = xml.CreateElement("Option");
				elOption.SetAttribute("name", (string)li.Tag);
				SearchOption option = SearchOption.CreateOption(elOption);
				for(int i = 0; option.NegativeOption != null && i < option.NegativeOption.Length; i++)
				{
					XmlElement testOption = (XmlElement)xml.SelectSingleNode("Options/Option[@name=\"" + option.NegativeOption[i] + "\"]");
					if(testOption != null)
					{
						SearchOption confOption = SearchOption.CreateOption(testOption);
						MessageBox.Show(DocumentEnvironment.StringResources.GetString("ConflictItem") + SearchOption.GetMeta(confOption.GetType()).Description);
						e.NewValue = CheckState.Unchecked;
						return;
					}
				}

				elOptions.AppendChild(elOption);
				var suboptions = option.GetSubOptionNames();
				if(suboptions != null && suboptions.Count > 0)
				{
					foreach(string str in suboptions)
					{
						XmlElement subxml = (XmlElement)xml.SelectSingleNode("Options/Option[@name='" + str + "']");
						if(subxml == null)
						{
							subxml = xml.CreateElement("Option");
							subxml.SetAttribute("name", str);
							elOptions.AppendChild(subxml);
						}
					}
				}
				suboptions = option.GetExtOptions();
				if(suboptions != null && suboptions.Count > 0)
				{
					foreach(string str in suboptions)
					{
						var subOption = (XmlElement)xml.SelectSingleNode("Options/Option[@name='" + str + "']");
						if(subOption != null)
							subOption.SetAttribute("Separate", true.ToString());
					}
				}
				var sepOptions = option.GetSepOptions();
				if(sepOptions!=null)
				{
					for(int i = 0; i< sepOptions.Count; i++)
					{
						var subOption = xml.CreateElement("Option");
						subOption.SetAttribute("name", SearchOption.GetMeta(sepOptions[i]).Name);
						option = SearchOption.CreateOption(elOption);
						for(int j = 0; option.NegativeOption != null && j < option.NegativeOption.Length; j++)
						{
							XmlElement tOption = (XmlElement)xml.SelectSingleNode("Options/Option[@name=\"" + option.NegativeOption[j] + "\"]");
							if(tOption != null)
							{
								SearchOption confOption = SearchOption.CreateOption(tOption);
								MessageBox.Show(DocumentEnvironment.StringResources.GetString("ConflictItem") + SearchOption.GetMeta(confOption.GetType()).Description);
								e.NewValue = CheckState.Unchecked;
								return;
							}
						}
						XmlElement ttOption = (XmlElement)xml.SelectSingleNode("Options/Option[@name=\"" + SearchOption.GetMeta(sepOptions[i]).Name + "\"]");
						if(ttOption == null)
							elOptions.AppendChild(subOption);
					}
					elOption.SetAttribute("Separate", true.ToString());
					lv_refresh();
				}
				html_refresh();
				EditNode(elOption, true);
			}
		}

		#endregion

		private void all_refresh()
		{
			tab_Refresh();
			lv_refresh();
			html_refresh();
		}

		#region XML

		private void InitXML()
		{
			xml.AppendChild(xml.CreateElement("Options"));
		}

		private void LoadXML(int id)
		{
			var xml = (string)DocumentEnvironment.QueryData.GetRow(id)[DocumentEnvironment.QueryData.XMLField];
			var newXml = RepairOldSearchOptions.Repair(xml);
			LoadXML(newXml);

			_text = ((string)DocumentEnvironment.QueryData.GetRow(id)[DocumentEnvironment.QueryData.NameField]);
		}

		private void LoadXML(string str)
		{
			xml.LoadXml(str);
			if(xml.DocumentElement == null ||
				xml.DocumentElement.NodeType != XmlNodeType.Element ||
				!xml.DocumentElement.Name.Equals("Options"))
				throw new Exception(DocumentEnvironment.StringResources.GetString("Search_OptionsDialog_LoadXML_Error1"));

			var el = xml.SelectSingleNode("Options/Option[@name=\"находится в Работе\"]") as XmlElement;
			if(el != null)
			{
				var elOptions = xml.SelectSingleNode("Options") as XmlElement;
				if(elOptions != null)
				{
					XmlElement elOption = xml.CreateElement("Option");
					elOption.SetAttribute("name", "ВРаботе");
					if(el.HasAttribute("open"))
						elOption.SetAttribute("open", el.GetAttribute("open"));
					elOption.SetAttribute("value", DocumentEnvironment.CurEmp.ID.ToString());
					elOptions.AppendChild(elOption);
					elOptions.RemoveChild(el);
				}
			}
			XmlNodeList list = xml.SelectNodes("Options/Option[@name='EForm.NoSing']");
			if(list != null && xml.DocumentElement != null)
				foreach(XmlElement elOption in list)
					xml.DocumentElement.RemoveChild(elOption);
		}

		private bool SaveXML(string name)
		{
			int p = DocumentEnvironment.QueryData.GetIDByName(name, DocumentEnvironment.CurEmp.ID);
			if(p != id)
			{
				if(
					MessageBox.Show(DocumentEnvironment.StringResources.GetString("Search_OptionsDialog_SaveXML_Message1") +
						System.Environment.NewLine + DocumentEnvironment.StringResources.GetString("Overwrite"),
						DocumentEnvironment.StringResources.GetString("SavingInquiry"), MessageBoxButtons.YesNoCancel,
						MessageBoxIcon.Warning) == DialogResult.Yes)
				{
					DocumentEnvironment.QueryData.Delete(p);
				}
				else
				{
					SaveDialogOld(name);
					return false;
				}
			}
			return DocumentEnvironment.QueryData.Save(name, xml.OuterXml, DocumentEnvironment.CurEmp.ID, ref id);
		}

		private static bool IsAnySpreadOutOption(SearchOption option)
		{
			var res =
				IsNotSpreadOutOptions(option) ||
				option is SpreadOut ||
				option is SpreadOutWho ||
				option is SpreadOutWhen ||
				option is SpreadOutWhere ||
				option is SpreadOutHow ||
				false;

			return res;
		}

		private static bool IsNotSpreadOutOptions(SearchOption option)
		{
			return 
				option is NotSpreadOut || 
				option is NotSpreadOutHow || 
				option is NotSpreadOutWhen || 
				option is NotSpreadOutWhere || 
				option is NotSpreadOutWho ||
				false;
		}

		private bool ValidateXML()
		{
			XmlNodeList list = xml.SelectNodes("Options/Option");

			if (list != null && xml.DocumentElement != null)
			{
				checkSpreadOptionsResult = false;
				var isAloneNotSpreadOutOptions = true;

				foreach (XmlElement elOption in list)
				{
					SearchOption option = SearchOption.CreateOption(elOption);

					try
					{
						if (isAloneNotSpreadOutOptions && !IsNotSpreadOutOptions(option))
						{
							isAloneNotSpreadOutOptions = false;
						}

						if (!checkSpreadOptionsResult && IsAnySpreadOutOption(option))
						{
							checkSpreadOptionsResult = true;
						}

						option.GetSQL(true);
					}
					catch (Exception ex)
					{
						var messageText1 =
							ex.Message +
							System.Environment.NewLine +
							DocumentEnvironment.StringResources.GetString("Search_OptionsDialog_ValidateXML_Error1");

						var messageCaption1 = DocumentEnvironment.StringResources.GetString("Warning");

						if (
							MessageBox.Show(messageText1, messageCaption1, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning)
							==
							DialogResult.Yes
							)
						{
							xml.DocumentElement.RemoveChild(elOption);
						}
						else
							return false;
					}
				}

				if (isAloneNotSpreadOutOptions)
				{
					var caption = DocumentEnvironment.StringResources.GetString("Search_OptionsDialog_AloneNotSpreadOut_Caption");
					var text = DocumentEnvironment.StringResources.GetString("Search_OptionsDialog_AloneNotSpreadOut_Message");
					var messageResult = MessageBox.Show(text, caption, MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
					
					if (messageResult == DialogResult.No)
					{
						return false;
					}
				}
			}

			all_refresh();

			var xmlNodeList = xml.SelectNodes("Options/Option");

			if (xmlNodeList != null && xmlNodeList.Count > 0)
			{
				return true;
			}

			var messageText2 = 
				DocumentEnvironment.StringResources.GetString("Search_OptionsDialog_ValidateXML_Error2") +
				System.Environment.NewLine +
				DocumentEnvironment.StringResources.GetString("Search_OptionsDialog_ValidateXML_Error3");

			var messageCaption2 = DocumentEnvironment.StringResources.GetString("Warning");

			if (
				MessageBox.Show(messageText2, messageCaption2, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning)
				!=
				DialogResult.Yes
				)
			{
				End(DialogResult.Cancel);
			}

			return false;
		}

		#endregion

		private void OptionsDialog_Closed(object sender, EventArgs e)
		{
			UserSettingsSave();
		}

		public string GetXML()
		{
			return xml.OuterXml;
		}

		public bool GetInFound()
		{
			return cbInFound.Checked;
		}

		public bool GetToFound()
		{
			return cbToFound.Checked;
		}

		public int GetID()
		{
			return id;
		}

		#region UserInterfaceSettings

		private void UserSettingsLoad()
		{
			try
			{
				r = new Options.Root("DocView\\Layout\\Search");
				Width = r.LoadIntOption("Width", Width);
				Height = r.LoadIntOption("Height", Height);
				int left = r.LoadIntOption("Left", Left);
				int top = r.LoadIntOption("Top", Top);
				Screen sr = Screen.AllScreens.FirstOrDefault(x => x.Bounds.Contains(left, top));
				if(sr != null)
				{
					Top = top;
					Left = left;
				}

				lv.Height = r.LoadIntOption("SplitterY", lv.Height);
			}
			catch(Exception ex)
			{
				Data.Env.WriteToLog(ex);
			}
		}

		private void UserSettingsSave()
		{
			if(r == null)
				return;
			try
			{
				r.Option("Width").Value = Width;
				r.Option("Height").Value = Height;
				r.Option("Left").Value = Left;
				r.Option("Top").Value = Top;
				r.Option("SplitterY").Value = lv.Height;
				r.Save();
			}
			catch(Exception ex)
			{
				Data.Env.WriteToLog(ex);
			}
		}

		#endregion

		private void mnuXML_Click(object sender, EventArgs e)
		{
			MessageBox.Show(xml.OuterXml);
		}

		private void mnuSQL_Click(object sender, EventArgs e)
		{
			try
			{
				MessageBox.Show(Data.DALC.Documents.Search.SearchOptionsHandler.GetSQL(xml.OuterXml));
			}
			catch(Exception ex)
			{
				Error.ErrorShower.OnShowError(this, ex.Message, DocumentEnvironment.StringResources.GetString("Error"));
			}
		}

		private void mnuRefreshCount_Click(object sender, EventArgs e)
		{
			MessageBox.Show(Data.DALC.Documents.Search.SearchOptionsHandler.GetHTML(xml.OuterXml));
		}

		private void mnuDsSchema_Click(object sender, EventArgs e)
		{
			MessageBox.Show(Data.DALC.Documents.Search.SearchOptionsHandler.GetText(xml.OuterXml));
		}

		#region EDIT NODE

		public void EditNode(XmlElement elOption)
		{
			EditNode(elOption, false);
		}

		/// <summary>
		///   редактирования элемента списка
		/// </summary>
		/// <param name="elOption"> опция для редактировния </param>
		/// <param name="check"> </param>
		public void EditNode(XmlElement elOption, bool check)
		{
			EditNode(elOption, null, check);
		}

		public void EditNode(XmlElement elOption, string value, bool check)
		{
			elOption.SetAttribute("open", "false");
			
			switch(elOption.GetAttribute("name"))
			{
				case "Message.Incoming.Date":
				case "Message.Outgoing.Date":
				case "Message.FromTo.Date":
				case "Дата":
				case "Image.ДатаАрхивирования":
				case "Image.ДатаИзменения":
				case "Image.ИзмененоХранилище":
				case "Image.Sing.ДатаАннулирования":
				case "Image.Sing.ДатаПодписания":
				case "Image.SpreadOutWhen":
				case "Image.NotSpreadOutWhen":
				case "EForm.Sing.ДатаВыполнения":
				case "EForm.Sing.ДатаПодписания":
				case "EForm.ДатаОплаты":
				case "Transaction.ДатаФиноперации":
					EditNodeWithForm(elOption, typeof(DateIntervalSearchForm), check);
					break;

				case "Message.Incoming.By":
				case "Message.Outgoing.By":
				case "Document.ChangedBy":
				case "Выполнен":
				case "Image.ChangedBy":
				case "Image.Сохранил":
				case "Image.ИзменилХранилище":
				case "Image.NoSing.НеПодписан":
				case "Image.Sing.Аннулировано":
				case "Image.Sing.УстановленДСП":
				case "Image.Sing.Подписан":
				case "Image.SpreadOutWho":
				case "Image.NotSpreadOutWho":
				case "EForm.ChangedBy":
				case "EForm.NoSing.НеПодписан":
				case "EForm.LinkedToByCurator":
				case "EForm.Sing.Выполнен":
				case "EForm.Sing.Подписан":
					EditNodeWithForm(elOption, typeof(EmployeeListSearchForm), check);
					break;

				case "Message.FromTo.Employees":
					EditNodeWithForm(elOption, typeof(TwoEmployeesListsSearchForm), check);
					break;

				case "СуммаДокумента":
				case "Image.РазмерИзображения":
				case "Image.КоличествоСтраниц":
					EditNodeWithForm(elOption, typeof(NumericIntervalSearchForm), check);
					break;

				case "Описание":
					EditNodeWithForm(elOption, typeof(TextListSearchForm), check);
					break;

				case "СвязанСДокументом":
					EditNodeWithForm(elOption, typeof(LinkedDokumentSearchForm), check);
					break;

				case "ПечатнаяФорма":
				case "ОтсутствуетПечатнаяФорма":
					EditNodeWithForm(elOption, typeof(ТипПечатнойФормыSearchForm), check);
					break;

				case "Название":
				case "Message.Incoming.Text":
				case "Message.Outgoing.Text":
				case "Image.NotSpreadOutWhere":
				case "Image.SpreadOutWhere":
					EditNodeWithForm(elOption, typeof(TextSearchForm), check);
					break;

				case "СтрокаПоиска":
					EditNodeWithForm(elOption, typeof(Text0SearchForm), check);
					break;

				case "КодДокумента":
					EditNodeWithForm(elOption, typeof(КодДокументаSearchForm), check);
					break;

				case "ЛицаКонтрагенты":
					EditNodeWithForm(elOption, typeof(PersonListNewSearchForm), check);
					break;

				case "Номер":
					EditNodeWithForm(elOption, typeof(НомерSearchForm), check);
					break;

				case "ТипДокумента":
				case "ТипОснования":
				case "НетТипаОснования":
				case "ТипВытекающего":
				case "НетТипаВытекающего":
					EditNodeWithForm(elOption, typeof(ТипДокументаSearchForm), check);
					break;

				case "Image.Хранилище":
				case "Image.НеВХранилище":
					EditNodeWithForm(elOption, typeof(ХранилищеSearchForm), check);
					break;

				case "Transaction.ТипФиноперации":
					EditNodeWithForm(elOption, typeof(ТипыФиноперацийSearchForm), check);
					break;

				case "ВРаботе":
				case "Message.Incoming.Chief":
				case "Message.Incoming.Employee":
				case "EForm.NoSing.НеПодписанМной":
				case "EForm.Sing.ПодписанМной":
				case "Image.NoSing.НеПодписанМной":
				case "Image.Sing.ПодписанМной":
				case "EForm.ChangedByMe":
				case "EForm.LinkedToByCuratorMe":
				case "Message.UnReadByMe":
					elOption.SetAttribute("value", DocumentEnvironment.CurEmp.ID.ToString());
					break;

				case "1C.НеПроведен":
				case "1C.Проведен":
					EditNodeWithForm(elOption, typeof(БухгалтерииSearchForm), check);
					break;

				case "Image.ТипФайлаИзображения":
					EditNodeWithForm(elOption, typeof(ТипФайлаИзображенияSearchForm), check);
					break;

				case "Image.NotSpreadOutHow":
				case "Image.SpreadOutHow":
					EditNodeWithForm(elOption, typeof(SpreadOutHowSearchForm), check);
					break;

				case "Image.Изображение":
				case "Image.ИзображениеОтсутствует":
				case "Image.Получено":
				case "EForm.NoSing.НеВыполнен":
				case "ЭлФорма":
				case "ЭлФормаОтсутствует":
					break;
			}
		}

		private void EditNodeWithForm(XmlElement elOption, Type type, bool check)
		{
			SearchOption option = SearchOption.CreateOption(elOption);
			if(!check || option.OpenWindow())
			{
				var frm = (BaseSearchForm)Activator.CreateInstance(type);
				frm.elOption = elOption;
				frm.option = option;
				frm.Text = frm.option.Meta.Description;
				frm.DialogEvent += EditNodeWithFormComplete;
				this.OpenFormAsPseudoModalDialog(frm);
			}
		}

		private void EditNodeWithFormComplete(object source, DialogEventArgs e)
		{
			Enabled = true;
			Focus();
			var frm = (BaseSearchForm)e.Dialog;
			if(frm.DialogResult == DialogResult.OK)
				all_refresh();
		}

		#endregion

		#region BUTTONS

		// CLEAR	
		private void bClear_Click(object sender, EventArgs e)
		{
			XmlNodeList list = xml.SelectNodes("Options/Option");
			if(list != null && xml.DocumentElement != null)
				foreach(XmlElement elOption in list.Cast<XmlElement>().Where(elOption => !Regex.IsMatch(elOption.GetAttribute("fixed"), "^true$", RegexOptions.IgnoreCase)))
				{
					xml.DocumentElement.RemoveChild(elOption);
				}
			all_refresh();
		}

		// SAVE AS	
		private void bSaveAs_Click(object sender, EventArgs e)
		{
			if(!ValidateXML())
				return;

			SaveDialog();
		}

		private void bSave_Click(object sender, EventArgs e)
		{
			if(id == 0)
				return;
			if(!ValidateXML())
				return;

			SaveDialog();
		}

		private void SaveDialog()
		{
			if(id == 0)
				SaveDialogOld();
			else
			{
				string newName = Data.DALC.Documents.Search.SearchOptionsHandler.GetShortText(xml);
				if(newName.Equals(_text))
					SaveDialogOld();
				else
					SaveDialogNew(newName);
			}
		}

		private void SaveDialogOld(string queryName)
		{
			var dlg =
				new EnterStringDialog(DocumentEnvironment.StringResources.GetString("Search_FrmSave_FrmSave_Load_Title1"),
									  DocumentEnvironment.StringResources.GetString("Search_OptionsDialog_SaveDialogOld_Message1") + ":",
									  queryName, false);
			dlg.DialogEvent += SaveDialogOldResult;
			this.OpenFormAsPseudoModalDialog(dlg);
		}

		private void SaveDialogOld() =>
			SaveDialogOld(SearchOptionsHandler.GetShortText(xml));

		private void SaveDialogNew(string newName)
		{
			var dlg = new Document.Dialogs.EnterQueryNameDialog(_text, newName);
			dlg.DialogEvent += SaveDialogNewResult;
			this.OpenFormAsPseudoModalDialog(dlg);
		}

		private void SaveDialogOldResult(object source, DialogEventArgs e)
		{
			Enabled = true;
			Focus();
			var dlg = (EnterStringDialog)e.Dialog;
			if(dlg.DialogResult != DialogResult.OK)
				return;

			SaveInsert(dlg.Input);
		}

		private void SaveDialogNewResult(object source, DialogEventArgs e)
		{
			Enabled = true;
			Focus();
			var dlg = (Document.Dialogs.EnterQueryNameDialog)e.Dialog;
			if(dlg.DialogResult != DialogResult.OK)
				return;

			if(dlg.QueryName.Equals(_text))
				SaveUpdate(dlg.QueryName);
			else
				SaveInsert(dlg.QueryName);
		}

		private void SaveInsert(string queryName)
		{
			int oldID = id;
			id = 0;
			if(SaveXML(queryName))
				End(DialogResult.Yes);
			else
				id = oldID; //if failed
		}

		private void SaveUpdate(string queryName)
		{
			if(SaveXML(queryName))
				End(DialogResult.Yes);
		}

		// SEARCH
		private void bSearch_Click(object sender, EventArgs e)
		{
			if(!ValidateXML())
				return;
			End(DialogResult.OK);
		}

		// CANCEL		
		private void bCancel_Click(object sender, EventArgs e)
		{
			End(DialogResult.Cancel);
		}

		#endregion

		private void OptionsDialog_KeyDown(object sender, KeyEventArgs e)
		{
			switch(e.KeyData)
			{
				case Keys.F3:
				case Keys.OemPeriod:
					var elOptions = (XmlElement)xml.SelectSingleNode("Options");
					var elOption = (XmlElement)xml.SelectSingleNode("Options/Option[@name=\"КодДокумента\"]");
					if(elOption == null && elOptions != null)
					{
						elOption = xml.CreateElement("Option");
						elOption.SetAttribute("name", "КодДокумента");
						elOptions.AppendChild(elOption);
						html_refresh();
					}
					EditNode(elOption);

					break;
			}
		}

		private void cbToFound_CheckedChanged(object sender, EventArgs e)
		{
			if(cbToFound.Checked)
				cbInFound.Checked = false;
		}

		private void cbInFound_CheckedChanged(object sender, EventArgs e)
		{
			if(cbInFound.Checked)
				cbToFound.Checked = false;
		}
	}
}