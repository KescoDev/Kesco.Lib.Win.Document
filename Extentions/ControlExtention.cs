using System;
using System.Threading;
using System.Windows.Forms;

namespace Kesco.Lib.Win.Document.Extentions
{
	/// <summary>
	/// Расширение System.Windows.Forms.Control
	/// </summary>
	public static class ControlExtention
	{
		/// <summary>
		/// Маршлинг произвольного потока в основной UI поток. Синхронно.
		/// </summary>
		/// <param name="control"></param>
		/// <param name="methodDelegate"></param>
		public static void UiThreadInvoke(this Control control, Action methodDelegate)
		{
			if (control != null && control.IsHandleCreated && !control.IsDisposed && !control.Disposing)
			{
				if (DocumentEnvironment.UIThreadSynchronizationContext != null)
				{
					Action task = () => DocumentEnvironment.UIThreadSynchronizationContext.Send(state => methodDelegate(), null);
					var result = task.BeginInvoke(null, null);
					result.AsyncWaitHandle.WaitOne();
				}
				else
				{
					control.Invoke(methodDelegate);
				}
			}
		}

		/// <summary>
		/// выполнет действие с курсором ожидания, как на контроле, так и на родительской форме, возвращая курсор к текущему после завершения действия
		/// </summary>
		/// <param name="control">контрол</param>
		/// <param name="action">действие</param>
		public static void ProvideActionWithWaitCursor(this Control control, Action action)
		{
			control.SafeThreadInvoke(() =>
			{
				var parentForm = control.FindForm();
				Cursor parentFormCurrentCursor = null;
				Cursor controlCurrentCursor = control.Cursor;
				control.Cursor = Cursors.WaitCursor;

				if (parentForm is not null)
				{
					parentFormCurrentCursor = parentForm.Cursor;
					parentForm.Cursor = Cursors.WaitCursor;
				}

				action();

				control.Cursor = controlCurrentCursor;

				if (parentForm is not null && parentFormCurrentCursor is not null)
				{
					parentForm.Cursor = parentFormCurrentCursor;
				}
			});
		}

		/// <summary>
		/// Маршлинг произвольного потока в основной UI поток. Асинхронно.
		/// </summary>
		/// <param name="control"></param>
		/// <param name="methodDelegate"></param>
		public static void UiThreadBeginInvoke(this Control control, Action methodDelegate)
		{
			if (control != null && control.IsHandleCreated && !control.IsDisposed && !control.Disposing)
			{
				if (DocumentEnvironment.UIThreadSynchronizationContext != null)
				{
					ThreadPool.QueueUserWorkItem(
						state1 => DocumentEnvironment.UIThreadSynchronizationContext.Post(
							state2 => methodDelegate(), null));
				}
				else
				{
					control.BeginInvoke(methodDelegate);
				}
			}
		}

		/// <summary>
		/// открывает форму с имитацией модальности без блокировки основного потока
		/// </summary>
		/// <param name="parentForm">родительская форма, из которой вызывается форма form</param>
		/// <param name="form">вызываемая фoрма</param>
		public static void OpenFormAsPseudoModalDialog(this Form parentForm, Form form) 
		{
			if (parentForm != null && form != null)
			{
				parentForm.Enabled = false;
				form.Owner = parentForm;
				form.FormClosed += (o, e) => parentForm.Enabled = true;
				form.Show();
			}
		}

		/// <summary>
		/// открывает форму с имитацией модальности без блокировки основного потока
		/// </summary>
		/// <param name="control">контрол, на котором вызывается форма form</param>
		/// <param name="form">вызываемая фoрма</param>
		public static void OpenFormAsPseudoModalDialog(this Control control, Form form) =>
			OpenFormAsPseudoModalDialog(control.FindForm(), form);

		public static void SafeThreadInvoke(this Control control, Action action)
		{
			if (control is null || control.Disposing || control.IsDisposed)
			{
				return;
			}
			else
			{
				if (control.InvokeRequired)
				{
					control.Invoke(action);
				}
				else
				{
					action();
				}
			}
		}
	}
}