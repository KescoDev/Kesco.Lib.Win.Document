using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Kesco.Lib.Win.Document.Components
{
	/// <summary>
	/// представляет документ (из базы данных или внешней папки) со всеми свойствами и коллекцией компонентов.
	/// </summary>
	public class DocumentModel : DocumentModel<DocumentModelItem>
	{
		private readonly List<FileSystemEventArgs> fileChanges = [];
		private readonly FileSystemWatcher watcher = null;
		private readonly object fileChangesLocker = new object();
		private readonly object tuneLocker = new object();

		private string fileNameCurrent = null;
		private int formCount = 0;//показывает числов форм, в которых обрабатывается данная documentModel.
					  //можно использовать для освобождения ресурсов ресивера и т.п. (когда ==0)
		private bool isTuning = false;
		private Receive.Receive dataBaseDocumentReceiver;

		public string FileNameCurrent => fileNameCurrent;
		public DocumentModelItem MainImage => ItemsForView.FirstOrDefault(x => x.IsMainImage);
		public bool HasDocLinks { get; set; } = false;
		public List<FileSystemEventArgs> FileChanges => fileChanges;
		public bool FileHasBeenChanged { get; private set; } = false;
		public bool FileHasBeenDeleted { get; private set; } = false;
		public bool FileHasBeenRenamed { get; private set; } = false;
		public bool HasBeenTuned { get; set; } = false;
		public bool IsTuning
		{
			get
			{
				lock (tuneLocker)
				{
					return isTuning;
				}
			}
			set
			{
				lock (tuneLocker)
				{
					isTuning = value;
				}
			}
		}

		public int FormCount => formCount;

		public DocumentModel(DocumentInitParameters docInitParams) : base(docInitParams) 
		{
			if (
				docInitParams.DocumentSource != DocumentSource.DataBase &&
				docInitParams.DocumentSource != DocumentSource.FileBytes &&
				!string.IsNullOrEmpty(docInitParams.FileName) &&
				File.Exists(docInitParams.FileName))
			{
				this.fileNameCurrent = fileName;
				watcher = new FileSystemWatcher();
				SetupFileWatcher(watcher);
			}
		}

		public event MessageReceivedEventHandler<string> MessageReceivedEvent;

		/// <summary>
		/// изменяет имя документа
		/// </summary>
		/// <param name="name"></param>
		private void SetNewFileName(string name)
		{
			fileNameCurrent = name;
			OnPropertyChanged(new PropertyChangedEventArgs(nameof(FileChanges)));
		}

		/// <summary>
		/// настраивает компоненты документа
		/// </summary>
		public void Tune() => DocumentEnvironment.TuneDocumentModel(this);

		/// <summary>
		/// регистрирует использование docementModel в новой форме (главной или отдельном окне)
		/// </summary>
		public int AddForm() => Interlocked.Increment(ref formCount);

		/// <summary>
		/// отмечает, что данная documentModel перестала использоваться в какой-либо одной из форм. 
		/// если форм становится 0, отключается ресивер
		/// </summary>
		public int SubstructForm()
		{
			if (Interlocked.Decrement(ref formCount) == 0 && dataBaseDocumentReceiver is not null && dataBaseDocumentReceiver.Started)
			{
				dataBaseDocumentReceiver.Received -= MessageReceived;
				dataBaseDocumentReceiver.Exit();
				dataBaseDocumentReceiver.Dispose();
				dataBaseDocumentReceiver = null;
			}

			return formCount;
		}

		/// <summary>
		/// запускает слушатель сообщений базы данных об изменениях документа 
		/// </summary>
		/// <param name="connectionStringDocument"></param>
		/// <param name="subscribeTable"></param>
		public void StartDataBaseDocumentReceiverAsync(string connectionStringDocument, string subscribeTable)
		{
			new Task(() =>
			{
				if (dataBaseDocumentReceiver is null)
				{
					try
					{
						Console.WriteLine("{0}: new Receive {1}", DateTime.Now.ToString("HH:mm:ss fff"), DocumentID);
						dataBaseDocumentReceiver = new Receive.Receive(connectionStringDocument, subscribeTable, 14, DocumentID, 3);
						Console.WriteLine("{0}: ReservePort start {1}", DateTime.Now.ToString("HH:mm:ss fff"), DocumentID);
						dataBaseDocumentReceiver.Received += MessageReceived;
						dataBaseDocumentReceiver.ReservePort();
						Console.WriteLine("{0}: ReservePort end {1}", DateTime.Now.ToString("HH:mm:ss fff"), DocumentID);

						if (!dataBaseDocumentReceiver.Started)
						{
							dataBaseDocumentReceiver.Start(false);
						}
					}
					catch (Exception ex)
					{
						Data.Env.WriteToLog(ex, "Не удалось установить подписку на изменения");
					}
				}
			}).Start();
		}

		/// <summary>
		/// отображает список изменений файла документа (если документ - -вайл из внешних папок)
		/// </summary>
		/// <returns></returns>
		public List<FileSystemEventArgs> GetFileChanges()
		{
			lock (fileChangesLocker)
			{
				return [..fileChanges];
			}
		}

		private bool MessageReceived(string receivedString, int parameter)
		{
			try
			{
#if AdvancedLogging
                Lib.Log.Logger.EnterMethod(this, "SubFormDialog receiver_Received  rStr = " + receivedString);
#endif

				Console.WriteLine("{0}: Received : {1}", DateTime.Now.ToString("HH:mm:ss fff"), receivedString);
				Match m = Regex.Match(receivedString, @"^(?<code>\d*)(\|(?<msg>.*))?$");

				if (m.Success)
				{
					int messCode = int.Parse(m.Groups["code"].Value);
					string msg = m.Groups["msg"].Value;

					if (messCode == 14)
					{
						MessageReceivedEvent?.Invoke(this, new MessageReceivedEventArgs<string>(msg));
					}
				}
			}
			catch (Exception ex)
			{
				Data.Env.WriteToLog(ex, "message: " + receivedString + ", parameter: " + parameter.ToString());
			}
			finally
			{
#if AdvancedLogging
                Lib.Log.Logger.LeaveMethod(this, "SubFormDialog receiver_Received  rStr = " + receivedString);
#endif
			}

			return true;
		}

		/// <summary>
		/// отслеживание изменения файла в файловой системе
		/// </summary>
		/// <param name="watcher"></param>
		private void SetupFileWatcher(FileSystemWatcher watcher)
		{
			watcher.Path = Path.GetDirectoryName(fileNameCurrent);
			watcher.Filter = Path.GetFileName(fileNameCurrent);
			watcher.NotifyFilter = NotifyFilters.LastAccess | NotifyFilters.LastWrite | NotifyFilters.FileName;

			void OnFileChanged(object _, FileSystemEventArgs e)
			{
				lock (fileChangesLocker)
				{
					FileChanges.Add(e);
				}

				FileHasBeenChanged = true;
				OnPropertyChanged(new PropertyChangedEventArgs(nameof(FileChanges)));
			}

			void OnFileDeleted(object _, FileSystemEventArgs e)
			{
				lock (fileChangesLocker)
				{
					FileChanges.Add(e);
				}

				FileHasBeenDeleted = true;
				OnPropertyChanged(new PropertyChangedEventArgs(nameof(FileChanges)));

				watcher.Changed -= OnFileChanged;
				watcher.Deleted -= OnFileDeleted;
				watcher.Renamed -= OnFileRenamed;
			}

			void OnFileRenamed(object _, FileSystemEventArgs e)
			{
				lock (fileChangesLocker)
				{
					FileChanges.Add(e);
				}

				FileHasBeenRenamed = true;

				watcher.Changed -= OnFileChanged;
				watcher.Deleted -= OnFileDeleted;
				watcher.Renamed -= OnFileRenamed;

				SetNewFileName(e.FullPath);
				watcher.Path = Path.GetDirectoryName(fileNameCurrent);
				watcher.Filter = Path.GetFileName(fileNameCurrent);

				watcher.Changed += OnFileChanged;
				watcher.Deleted += OnFileDeleted;
				watcher.Renamed += OnFileRenamed;
			}

			watcher.Changed += OnFileChanged;
			watcher.Deleted += OnFileDeleted;
			watcher.Renamed += OnFileRenamed;

			watcher.EnableRaisingEvents = true;
		}
	}

	public delegate void MessageReceivedEventHandler<T>(object sender, MessageReceivedEventArgs<T> e);

	public class MessageReceivedEventArgs<T>(T message) : EventArgs
	{
		public T Message { get; private set; } = message;
	}
}