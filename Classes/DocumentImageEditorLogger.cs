using System;
using Kesco.Lib.Win.DocumentImageEditor.Models;
using Kesco.Lib.Win.DocumentImageEditor.Tools;

namespace Kesco.Lib.Win.Document.Classes
{
	public class DocumentImageEditorLogger : ILogger
	{
		void ILogger.Log(Exception ex, string text, ImageModel im)
		{
			Data.Env.WriteToLog(ex, text);
		}
	}
}