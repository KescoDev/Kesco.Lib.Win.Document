using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Windows.Forms;

using Kesco.Lib.Win.Document.Objects;

namespace Kesco.Lib.Win.Document.Components
{
	/// <summary>
	/// Базовый класс для сохранения в архив.
	/// </summary>
	public class SaveToArchiveComponent : DocControlComponent
	{
		private bool sendMail;
		private bool force;
		private SynchronizedCollection<int> parentDocIDs;
		private SynchronizedCollection<int> childDocIDs;
		private string sendString;
		protected SaveFaxInfo saveFaxInfo;

		public SaveToArchiveComponent()
		{
		}

		public SaveToArchiveComponent(IContainer container, Controls.DocControl control) : base(container, control)
		{
		}

		public SaveToArchiveComponent(IContainer container) : base(container)
		{
		}

		private void CallAbbDBDocDialog(string oldFileName, TmpFile tf)
		{
			Form findForm = docControl.FindForm();

			if (findForm.InvokeRequired)
			{
				findForm.Invoke(() => CallAbbDBDocDialog(oldFileName, tf));
				return;
			}

			Dialogs.AddDBDocDialog dialog = new Dialogs.AddDBDocDialog(
				serverInfo, Dialogs.AddDBDocDialog.TypeSave.SaveAll,
				RetrieveScanDate(), IsFax(), ID,
				true, docControl.DocumentModelCurrent, docControl.ImageModelCurrent,//GetStringToSave(), 
				IsFax(), IsScaner(),
				saveFaxInfo, docControl.PageCount);

			DocumentEnvironment.DocToSave.TryUpdate(oldFileName, dialog, null);

			if (tf == null || tf.CurAct == DocumentEnvironment.ActionBefore.Save)
			{
				if (tf == null)
					tf = DocumentEnvironment.GetTmpFile(oldFileName);
				if (tf != null)
					tf.LinkCnt++;
			}

			dialog.DialogEvent += dialog_DialogEvent;
			dialog.Show();
		}

		public override void Save()
		{
			if (docControl == null || !docControl.ImageDisplayed || ServerInfo == null)
			{
				return;
			}

			string oldFileName;
			TmpFile tf = null;

			// Добавил сохранения изменений изображения из факса.
			if (IsFax() && docControl.Modified)
			{
				oldFileName = Path.Combine(Path.GetTempPath(), Path.GetTempFileName());

				return;
			}
			else
			{
				tf = DocumentEnvironment.GetTmpFileByKey(docControl.FileName);
				oldFileName = docControl.FileName;

				if (tf != null && tf.CurAct == DocumentEnvironment.ActionBefore.Save)
				{
					if (!File.Exists(tf.TmpFullName))
					{
						docControl.SaveToTmpCopy(docControl.FileName, tf.TmpFullName);
					}

					oldFileName = tf.TmpFullName;
				}
			}

			if (DocumentEnvironment.DocToSave.ContainsKey(oldFileName))
			{
				var dialog = DocumentEnvironment.DocToSave[oldFileName];

				if (dialog != null)
				{
					dialog.BringToFront();
					dialog.Activate();
				}
			}
			else
			{
				if (File.Exists(oldFileName))
				{
					DocumentEnvironment.DocToSave.TryAdd(oldFileName, null);
					CallAbbDBDocDialog(oldFileName, tf);
				}
			}
		}

		public override ServerInfo ServerInfo
		{
			get
			{
				return serverInfo;
			}
			set
			{
				serverInfo = value;
			}
		}

		public override DateTime RetrieveScanDate()
		{
			string realFileName = docControl.FileName;

			if (File.Exists(realFileName))
				return File.GetCreationTimeUtc(realFileName);

			throw new Exception("RetrieveScanDate() Error");
		}

		private void dialog_DialogEvent(object source, DialogEventArgs e)
		{
			Dialogs.AddDBDocDialog dialog = e.Dialog as Dialogs.AddDBDocDialog;
			if (dialog == null)
				return;
			Form form;
			Document.Objects.TmpFile tf = null;
			if (!string.IsNullOrEmpty(dialog.OldFileName))
			{
				DocumentEnvironment.DocToSave.TryRemove(dialog.OldFileName, out form);

				tf = DocumentEnvironment.GetTmpFileByValue(dialog.OldFileName);
			}
			switch (dialog.DialogResult)
			{
				case DialogResult.Yes:
				case DialogResult.Retry:
				case DialogResult.OK:
					{
						int docID = dialog.DocID;
						int imageID = dialog.ImageID;

						Console.WriteLine("{0}: DocID: {1} ImageID: {2}", DateTime.Now.ToString("HH:mm:ss fff"), docID, imageID);
						if (docID > 0 && imageID > 0)
						{
							bool work = dialog.DialogResult != DialogResult.Yes;
							if (work && dialog.AddToWork)
							{
								Console.WriteLine("{0}: Add to Work", DateTime.Now.ToString("HH:mm:ss fff"));
								DocumentEnvironment.WorkDocData.AddDocToEmployee(docID, DocumentEnvironment.CurEmp.ID);
}
							var sendRight = DocumentEnvironment.DocData.GetSendRightForDBDocument(docID);

							var docInitParams = new DocumentInitParameters(DocumentSource.DataBase, null)
							{
								SendRight = sendRight,
								DocumentID = docID,
							};

							var returnedDocumentModel = new DocumentModel(docInitParams);

							DocumentSavedEventArgs doc = new DocumentSavedEventArgs(returnedDocumentModel, work && dialog.GotoDoc, work && dialog.CreateEForm, dialog.CreateSlaveEForm);

							if (work)
							{
								force = !dialog.AddToWork;
								sendMail = dialog.SendMessage && !dialog.CreateSlaveEForm;
								parentDocIDs = dialog.ParentDocIDs;
								childDocIDs = dialog.ChildDocIDs;
								sendString = GetStringToSave();
								if (dialog.NeedOpenDoc)
									DocumentEnvironment.OnNewWindow(this, doc);
								Send(dialog.DocID);
							}
							Console.WriteLine("{0}: Save event", DateTime.Now.ToString("HH:mm:ss fff"));
							OnDocumentSaved(doc);
							Console.WriteLine("{0}: event", DateTime.Now.ToString("HH:mm:ss fff"));
						}
					}
					if (tf != null && tf.Window != null)
					{
						tf.AscBeforeClose = false;
						tf.Window.Close();
					}
					break;
			}

			if (tf != null)
			{
				tf.CurAct = DocumentEnvironment.ActionBefore.None;
				tf.LinkCnt--;
			}
		}

		private void SendMessageAfterSave_DialogEvent(object source, DialogEventArgs e)
		{
			if (e.Dialog.DialogResult == DialogResult.OK)
				return;
			var dialog = e.Dialog as Dialogs.SendMessageDialog;
			if (dialog != null && dialog.Forced)
				foreach (int docID in dialog.DocIDs)
					DocumentEnvironment.WorkDocData.AddDocToEmployee(docID, DocumentEnvironment.CurEmp.ID);
		}

		private void SendFromChild(int docID)
		{
			if (childDocIDs.Count > 0)
			{
				Console.WriteLine("{0}: Start link form", DateTime.Now.ToString("HH:mm:ss fff"));
				if (!DocumentEnvironment.DocLinksData.CheckDocLinkExists(docID, childDocIDs[0]))
					DocumentEnvironment.DocLinksData.AddDocLink(docID, childDocIDs[0]);
				Console.WriteLine("{0}: Parent: {1}, Child: {2}", DateTime.Now.ToString("HH:mm:ss fff"), docID, childDocIDs[0]);
				childDocIDs.RemoveAt(0);
				SendFromChild(docID);
			}
			else
			{
				if (sendMail)
				{
					Console.WriteLine("{0}: Send Message", DateTime.Now.ToString("HH:mm:ss fff"));
					var senddialog = new Dialogs.SendMessageDialog(docID, sendString, force);
					senddialog.DialogEvent += SendMessageAfterSave_DialogEvent;
					senddialog.Show();
				}
			}
		}

		private void Send(int docID)
		{
			if (parentDocIDs.Count > 0)
			{
				Console.WriteLine("{0}: Start link form", DateTime.Now.ToString("HH:mm:ss fff"));
				if (!DocumentEnvironment.DocLinksData.CheckDocLinkExists(parentDocIDs[0], docID))
					DocumentEnvironment.DocLinksData.AddDocLink(parentDocIDs[0], docID);
				Console.WriteLine("{0}: Parent: {1}, Child: {2}", DateTime.Now.ToString("HH:mm:ss fff"), parentDocIDs[0], docID);
				parentDocIDs.RemoveAt(0);
				Send(docID);
			}
			else
			{
				SendFromChild(docID);
			}
		}
	}
}