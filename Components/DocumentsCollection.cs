using Kesco.Lib.Win.Data.DALC.Documents;
using Kesco.Lib.Win.Document.Classes;
using Kesco.Lib.Win.Document.DragDropper;

using System;
using System.Collections.Generic;
using System.Linq;

namespace Kesco.Lib.Win.Document.Components
{
	public class DocumentsCollection : IDraggedContent
	{
		private readonly SynchronizedObservableCollectionOfCollections<DocumentModel> documents = new SynchronizedObservableCollectionOfCollections<DocumentModel>();
		private readonly DocumentSource documentSource;
		private readonly bool haveBeenSendRejected = false;

		public SynchronizedObservableCollectionOfCollections<DocumentModel> Documents => documents;
		public DocumentSource DocumentSource => documentSource;
		public bool HaveBeenSendRejected => haveBeenSendRejected;

		public DocumentsCollection(DocumentModel dm)
		{
			this.documentSource = dm.DocumentSource;
			documents.Add(dm);
		}

		public DocumentsCollection(DocumentSource documentSource, bool haveBeenSendRejected = false)
		{
			this.documentSource = documentSource;
			this.haveBeenSendRejected = haveBeenSendRejected;
		}

		public DocumentsCollection(Dictionary<int, SendRight> sendRights, CompactDictionaryWithPriority<DocumentIdentifier, DocumentModel> dict = null, bool haveBeenSendRejected = false)
		{
			this.documentSource = DocumentSource.DataBase;
			this.haveBeenSendRejected = haveBeenSendRejected;

			foreach (var pair in sendRights)
			{
				//documents.Add(new DocumentModel(null, pair.Key) { SendRight = pair.Value });
				var docInitParams = new DocumentInitParameters(DocumentSource.DataBase, null) 
				{
					SendRight = pair.Value,
					DocumentID = pair.Key 
				};

				var di = new DocumentIdentifier(new DocumentModel(docInitParams));

				if (dict is not null && dict.GetItemByKey(di, out DocumentModel dm))
				{
					documents.Add(dm);
				}
				else
				{
					documents.Add(new DocumentModel(docInitParams));
				}
			}
		}

		public DocumentModel AddDocumentAsFile(string documentName, string fileName, SendRight? sendRight)
		{
			if (documentSource == DocumentSource.DataBase)
			{
				throw new ArgumentException("For DBDocument you need use DocumentID");
			}

			//var document = new DocumentModel(documentSource, documentName, fileName) { SendRight = sendRight };
			var docInitParams = new DocumentInitParameters(documentSource, documentName)
			{
				SendRight = sendRight,
				FileName = fileName
			};

			var document = new DocumentModel(docInitParams);
			documents.Add(document);
			return document;
		}

		public DocumentModel AddDBDocument(string documentName, SendRight? sendRight, int documentID, int imageID = 0)
		{
			if (documentSource != DocumentSource.DataBase)
			{
				throw new ArgumentException("For Document as file you need use fileName");
			}

			//var document = new DocumentModel(documentName, documentID, imageID);
			var docInitParams = new DocumentInitParameters(DocumentSource.DataBase, documentName)
			{
				DocumentID = documentID,
			};
			var document = new DocumentModel(docInitParams);
			document.AddItem(new DocumentModelItem(document, imageID, Items.VarListItem.VariantType.Image));
			documents.Add(document);
			return document;
		}

		public DocumentModel AddDBDocument(DocumentModel dm)
		{
			documents.Add(dm);
			return dm;
		}

		public IEnumerable<int> GetDocIDs() => documents.Select(x => (int)x.DocumentID);

		public bool Any() => documents.Any();
	}

	public enum DocumentSource
	{
		FreeFolder,
		ImageFolder,
		ScanFolder,
		FaxFolder,
		DataBase,
		FileBytes,
	}
}
