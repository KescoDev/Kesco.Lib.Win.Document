using System.ComponentModel;
using VariantType = Kesco.Lib.Win.Document.Items.VarListItem.VariantType;


namespace Kesco.Lib.Win.Document.Components
{
	/// <summary>
	/// базовый класс компонента модели документа
	/// </summary>
	public class DocumentModelItemBase : INotifyPropertyChanged
	{
		protected readonly DocumentModelBase parentDocument = null;
		protected readonly int id = -1;
		protected readonly VariantType variantType;
		protected bool isSelected = false;

		#region properties
		public DocumentModelBase ParentDocument => parentDocument;
		public int ID => id;
		public VariantType VariantType => variantType;

		public bool IsMainImage { get; set; } = false;
		public int CapturedPage { get; set; } = 0;

		public bool IsSelected
		{
			get => isSelected;
			set
			{
				if (isSelected != value)
				{
					if (value)
					{
						parentDocument.UnselectAllItemsExceptItem(this);
					}

					isSelected = value;
					OnPropertyChanged(new PropertyChangedEventArgs(nameof(IsSelected)));
				}
			}
		}
		public bool IsData => this.VariantType is VariantType vt && vt == VariantType.Data;
		public bool Is1S => 
			this.VariantType is VariantType vt && 
			(vt == VariantType.ICConnect || vt == VariantType.ICMRConnect);
		public bool IsImage
		{
			get
			{
				return this.VariantType switch
				{
					VariantType.Image or
					VariantType.ImageOriginal or
					VariantType.ImageOriginalPrinted or
					VariantType.ImagePrinted or
					VariantType.MainImage or
					VariantType.MainImageOriginal or
					VariantType.MainImageOriginalPrinted or
					VariantType.MainImagePrinted => true,
					_ => false,
				};
			}
		}
		#endregion

		private DocumentModelItemBase(DocumentModelBase parentDocument) =>
			this.parentDocument = parentDocument;

		protected DocumentModelItemBase(
			DocumentModelBase parentDocument, int id, VariantType variantType) : 
			this(parentDocument)
		{
			this.id = id;
			this.variantType = variantType;
		}

		public event PropertyChangedEventHandler PropertyChanged;

		protected void OnPropertyChanged(PropertyChangedEventArgs e) => 
			PropertyChanged?.Invoke(this, e);
	}

	/// <summary>
	/// Промежуточный класс для создания публичного ("рабочего") класса компонента модели документа.
	/// При создании класса - наследника от данного класса, в качестве TParent следует использовать наследника 
	/// класса DocumentModel<TlItem>, где TItem = тип создаваемого класса.
	/// Таким образом, наследники классов DocumentModelItem<TParent> и DocumentModel<TlItem> создаются сразу парами, 
	/// перекрёстно определяя друг другу TItem и TParent через самих себя.
	/// </summary>
	/// <typeparam name="TParent">наследник класса DocumentModel<TlItem>, где TItem -- 
	/// тип наследника класса DocumentModelItem<TParent></typeparam>
	public class DocumentModelItem<TParent> : DocumentModelItemBase 
		where TParent : DocumentModelBase
	{
		protected DocumentModelItem(TParent parentDocument, int id, VariantType variantType) : 
			base(parentDocument, id, variantType){}

		public new TParent ParentDocument => this.parentDocument is TParent pd ? pd : null;
	}
}