using Kesco.Lib.Win.Document.Classes;
using Kesco.Lib.Win.DocumentImageEditor;

namespace Kesco.Lib.Win.Document.Controls
{
	internal class DocImageCorrectionBeforSavingEditor : DocViewImageEditor
	{
		public DocImageCorrectionBeforSavingEditor() : base(
			ImageEditorControlSettings.Primitive | ImageEditorControlSettings.CanScale | ImageEditorControlSettings.UseSaveTools,
			ImageCacheSettings.InternalCache,
			new DocumentImageEditorLogger(),
			0)
		{
			labelDocumentTitle.Visible = false;
			buttonDocumentName.Visible = false;
			comboboxImageFileFormatType.Visible = false;
			comboboxTiffAnnotationSaveType.Visible = false;
			comboboxStampSaveType.Visible = false;
		}
	}
}
