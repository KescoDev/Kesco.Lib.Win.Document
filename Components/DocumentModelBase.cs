using Kesco.Lib.Win.Data.DALC.Documents;
using Kesco.Lib.Win.Document.Classes;
using Kesco.Lib.Win.Document.Items.VarListItem;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;

namespace Kesco.Lib.Win.Document.Components
{
	/// <summary>
	/// базовый класс модели документа со всеми основными свойствами и коллекцией компонентов.
	/// </summary>
	public abstract class DocumentModelBase : 
		INotifyPropertyChanged, INotifyCollectionChanged, INotifyCollectionItemPropertyChanged
	{
		protected readonly DocumentSource documentSource;
		protected string documentName = string.Empty;
		protected readonly int documentID = 0;
		protected readonly string fileName = null;
		protected readonly byte[] fileBytes = null;
		protected SendRight? sendRight = null;

		protected readonly ObservableCollection<DocumentModelItemBase> 
			itemCollection = [];
		public List<DocumentModelItemBase> 
			ItemsForView => [.. itemCollection];
		public List<DocumentModelItemBase> 
			ImagesForView => [.. ItemsForView.Where(x => x.IsImage)];
		public DocumentModelItemBase ItemSelected => 
			HasItems && 
			itemCollection.FirstOrDefault(x => x.IsSelected) is DocumentModelItemBase item ? item : null;

		public DocumentSource DocumentSource => documentSource;
		public int DocumentID => documentID;
		public string DocumentName => documentName;
		public string FileName => fileName;
		public byte[] FileBytes => fileBytes;
		public SendRight? SendRight => sendRight;

		public bool IsDBDocument => documentID is int docId && docId > 0;
		public bool IsFile => !(IsDBDocument || string.IsNullOrEmpty(fileName));
		public bool IsFileBytes => fileBytes is not null && !IsDBDocument;
		public bool HasItems => itemCollection.Any();
		public bool HasImages => itemCollection.Any(x => x.IsImage);
		public bool HasData => itemCollection.Any(x => x.VariantType == VariantType.Data);

		public int CapturedFilePage { get; set; } = 0;

		protected DocumentModelBase() {}

		public DocumentModelBase(DocumentInitParameters properties)
		{
			this.documentSource = properties.DocumentSource;
			this.documentName = properties.DocumentName;
			this.sendRight = properties.SendRight;

			this.itemCollection.CollectionChanged += (o, e) =>
			{
				CollectionChanged?.Invoke(o, e);
			};

			if (documentSource == DocumentSource.DataBase && properties.DocumentID > 0)
			{
				this.documentID = properties.DocumentID;
			}
			else if (documentSource != DocumentSource.DataBase && !string.IsNullOrEmpty(properties.FileName))
			{
				this.fileName = properties.FileName;
			}
			else if (documentSource == DocumentSource.FileBytes && properties.FileBytes is byte[] bytes)
			{
				this.fileBytes = bytes;
			}
		}

		public event NotifyCollectionItemPropertyChangedEventHandler CollectionItemPropertyChanged;
		public event NotifyCollectionChangedEventHandler CollectionChanged;
		public event PropertyChangedEventHandler PropertyChanged;

		/// <summary>
		/// изменяет имя документа
		/// </summary>
		/// <param name="name"></param>
		public void SetNewDocumentName(string name)
		{
			documentName = name;
			OnPropertyChanged(new PropertyChangedEventArgs(nameof(DocumentName)));
		}

		public void SetSendRight(SendRight sendRight) => this.sendRight = sendRight;

		public void UnselectAllItemsExceptItem(DocumentModelItemBase selectedItem)
		{
			foreach (var item in itemCollection)
			{
				if (item != selectedItem)
				{
					item.IsSelected = false;
				}
			}
		}

		protected void OnCollectionItemPropertyChanged(object sender, PropertyChangedEventArgs e)
		{
			var collectionItemPropertyChanged = new CollectionItemPropertyChangedEventArgs(sender, e);
			CollectionItemPropertyChanged?.Invoke(this, collectionItemPropertyChanged);
		}

		protected void OnPropertyChanged(PropertyChangedEventArgs e) => PropertyChanged?.Invoke(this, e);
	}

	/// <summary>
	/// Промежуточный класс для создания публичного ("рабочего") класса модели документа.
	/// При создании класса - наследника от данного класса, в качестве TItem следует использовать 
	/// наследника класса DocumentModelItem<TParent>, где TParent = тип создаваемого класса.
	/// Таким образом, наследники классов DocumentModelItem<TParent> и DocumentModel<TlItem> 
	/// создаются сразу парами, перекрёстно определяя друг другу TItem и TParent через самих себя.
	/// </summary>
	/// <typeparam name="TItem">наследник класса DocumentModellItem<TParent>, 
	/// где TParent -- тип наследника класса DocumentModel<TItem></typeparam>
	public abstract class DocumentModel<TItem> : DocumentModelBase 
		where TItem : DocumentModelItemBase
	{
		public new TItem ItemSelected => base.ItemSelected is TItem item ? item : null;
		public new List<TItem> ItemsForView => [..itemCollection
			.Where(x => x is TItem).Cast<TItem>()];
		public new List<TItem> ImagesForView => [..ItemsForView.Where(x => x.IsImage)];

		protected DocumentModel() : base() { }

		protected DocumentModel(DocumentInitParameters docInitParams) : base(docInitParams) { }

		public void AddItem(TItem item)
		{
			if (item.ParentDocument == this)
			{
				item.PropertyChanged += OnCollectionItemPropertyChanged;
				this.itemCollection.Add(item);
			}
		}

		public void RemoveItem(TItem item)
		{
			if (this.itemCollection.Contains(item))
			{
				item.PropertyChanged -= OnCollectionItemPropertyChanged;
				this.itemCollection.Remove(item);
			}
		}
	}

	public class DocumentInitParameters(DocumentSource documentSource, string documentName)
	{
		public DocumentSource DocumentSource => documentSource;
		public string DocumentName => documentName;
		public int DocumentID { get; set; }
		public string FileName { get; set; }
		public byte[] FileBytes { get; set; }
		public SendRight? SendRight { get; set; }

		public DocumentInitParameters(DocumentModelBase dm) : this(dm.DocumentSource, dm.DocumentName)
		{
			DocumentID = dm.DocumentID;
			FileName = dm.FileName;
			FileBytes = dm.FileBytes;
			SendRight = dm.SendRight;
		}
	}
}