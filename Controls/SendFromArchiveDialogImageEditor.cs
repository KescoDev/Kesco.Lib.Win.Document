using Kesco.Lib.Win.Document.Classes;
using Kesco.Lib.Win.Document.Components;
using Kesco.Lib.Win.DocumentImageEditor;
using Kesco.Lib.Win.DocumentImageEditor.Models;

using static Kesco.Lib.Win.Document.Components.DocumentModelItemToSend;

namespace Kesco.Lib.Win.Document.Controls
{
	/// <summary>
	/// редактор изображений, используемый в форме отправки.
	/// дополнительные возможности: 
	/// 1. неограниченный кэш
	/// 2. построение (или взятие из кэша) ImageModel и её загрузка в редактор по объекту DocumentModelItemToSend;
	/// 3. построение (или взятие из кэша) ImageModel по объекту DocumentModelItemToSend без загрузки в редактор;
	/// </summary>
	/// <param name="settings"></param>
	public class SendFromArchiveDialogImageEditor(ImageEditorControlSettings settings) : 
		DocViewImageEditor(settings, ImageCacheSettings.InternalCache, new DocumentImageEditorLogger(), 0)
	{
		protected override void OptionalImageModelAction(ImageModel im, DocumentModelBase dm, DocumentModelItemBase dmi, ImageIdentifier ii)
		{
			if (dmi is DocumentModelItemToSend dmits)
			{
				im.DocumentNameChanged += (o, e) =>
				{
					dmits.CustomFileToSendName = im.DocumentNameChosen;
					dmits.UseAutoFileToSendName = string.IsNullOrEmpty(im.DocumentNameChosen) || im.DocumentNameChosen == im.DocumentNameOrigin;
				};

				im.ImageFileFormatChanged += (o, e) => dmits.RaiseProperyEvent(PropertyType.JustToNotify);
			}

			base.OptionalImageModelAction(im, dm, dmi, ii);
		}

		public void LoadDocumantModelItemToSend(DocumentModelItemToSend dmi)
		{
			if (dmi is null)
			{
				LoadEmptyAsync();
			}
			else
			{
				LoadImageModelUsingCacheAsync(dmi.ParentDocument, dmi);
			}
		}

		public ImageModel GetImageModelFromCacheOrBuildIt(DocumentModelItemToSend dmi, bool tryBuild = true)
		{
			var ii = 
				dmi.ParentDocument.IsDBDocument && dmi is not null ? 
				new ImageIdentifier(dmi) : 
				new ImageIdentifier(dmi.ParentDocument);

			if (!TryGetImageModelFromCache(ii, out ImageModel im))
			{
				im = 
					tryBuild ? 
					BuildImageModelCompleteAndRegisterInCache(dmi.ParentDocument, dmi, dmi is null ? 0 : dmi.CapturedPage) : 
					null;
			}

			return im;
		}
	}
}