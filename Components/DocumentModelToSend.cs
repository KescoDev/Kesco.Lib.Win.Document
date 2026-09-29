using Kesco.Lib.Win.Data.DALC.Documents;

using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows.Forms;

namespace Kesco.Lib.Win.Document.Components
{
	/// <summary>
	/// модель представления документа для формы отправки.
	/// особенности. компонента перечисления itemCollection строится не только для изображений документов из базы данных, 
	/// но и для файлов (любого типа)
	/// </summary>
	public class DocumentModelToSend(DocumentInitParameters docInitParams) : DocumentModel<DocumentModelItemToSend>(docInitParams)
	{
		public bool HasValidImages => ValidImages.Any();
		public bool HasOnlyOneValidImage => ValidImages.Count() == 1;
		public DocumentModelItemToSend TheOnlyImage => HasOnlyOneValidImage ? ValidImages.First() : null;
		public IEnumerable<DocumentModelItemToSend> ValidImages => ImagesForView.Where(x => !x.Error);
		public new SendRight SendRight => sendRight is null ? SendRight.CanNone : (SendRight)sendRight;

		public TroubleType Trouble { get; set; } = TroubleType.NoTrouble;
		public TreeNode NodeTag { get; set; }

		public DocumentModelToSend(DocumentModel dmb) : this(new DocumentInitParameters(dmb))
		{
			if (dmb.IsDBDocument)
			{
				if (!dmb.HasBeenTuned)
				{
					dmb.Tune();
				}

				foreach (var img in dmb.ImagesForView)
				{
					AddItem(new DocumentModelItemToSend(this, img));
				}
			}
			else if (dmb.IsFile)
			{
				AddItem(new DocumentModelItemToSend(this));
			}
		}

		#region public methods
		/// <summary>
		/// возвращает строковое название ошибки добавления документа в пул отправок из Архива
		/// </summary>
		/// <param name="resources">менеджер ресурсов для применения локализации</param>
		/// <returns>название ошибки</returns>
		public string TroubleName(ComponentResourceManager resources)
		{
			return Trouble switch
			{
				TroubleType.HasAlreadyBeenAdded => resources.GetString($"{TroubleType.HasAlreadyBeenAdded}"),
				TroubleType.NoEmailRule => resources.GetString($"{TroubleType.NoEmailRule}"),
				TroubleType.NoDiskRule => resources.GetString($"{TroubleType.NoDiskRule}"),
				TroubleType.HasNoValidImages => resources.GetString($"{TroubleType.HasNoValidImages}"),
				TroubleType.CannotOpenTheFile => resources.GetString($"{TroubleType.CannotOpenTheFile}"),
				_ => resources.GetString($"{TroubleType.NoTrouble}"),
			};
		}
		#endregion
	}

	/// <summary>
	/// Типы ошибок добавления документа в пул отправки из Архива
	/// Не менять названия, т.к. используются в ресурсах
	/// </summary>
	public enum TroubleType
	{
		NoTrouble,
		HasAlreadyBeenAdded,
		NoDiskRule,
		NoEmailRule,
		HasNoValidImages,
		CannotOpenTheFile,
	}
}