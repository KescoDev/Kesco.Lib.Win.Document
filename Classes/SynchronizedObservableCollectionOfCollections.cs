using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;

namespace Kesco.Lib.Win.Document.Classes
{
	/// <summary>
	/// класс для управления SynchronizedCollection, элементы которой -- коллекции, об изменении которых и об изменении свойств их элементов необходимо оповещать
	/// </summary>
	/// <typeparam name="T"></typeparam>
	public class SynchronizedObservableCollectionOfCollections<T> : IList<T>, ICollection<T>, IEnumerable<T>, IEnumerable, INotifyCollectionChanged
		where T : INotifyCollectionChanged, INotifyCollectionItemPropertyChanged
	{
		private readonly SynchronizedCollection<T> synchronizedCollection;

		#region Public properties
		public object SyncRoot => synchronizedCollection.SyncRoot;
		public int Count => synchronizedCollection.Count;
		public bool IsReadOnly => ((ICollection<T>)this.synchronizedCollection).IsReadOnly;
		public bool IsFixedSize => ((IList)this.synchronizedCollection).IsFixedSize;
		public bool IsSynchronized => ((ICollection)this.synchronizedCollection).IsSynchronized;
		#endregion

		public SynchronizedObservableCollectionOfCollections()
		{
			synchronizedCollection = new SynchronizedCollection<T>();
		}
		public SynchronizedObservableCollectionOfCollections(object syncRoot)
		{
			synchronizedCollection = new SynchronizedCollection<T>(syncRoot);
		}
		public SynchronizedObservableCollectionOfCollections(object syncRoot, IEnumerable<T> list)
		{
			synchronizedCollection = new SynchronizedCollection<T>(syncRoot, list);
		}
		public SynchronizedObservableCollectionOfCollections(object syncRoot, params T[] list)
		{
			synchronizedCollection = new SynchronizedCollection<T>(syncRoot, list);
		}

		/// <summary>
		/// Событие изменения основной коллекции
		/// </summary>
		public event NotifyCollectionChangedEventHandler CollectionChanged;

		/// <summary>
		/// Событие изменения коллекции элемента
		/// </summary>
		public event NotifyCollectionItemCollectionChangedEventHandler CollectionItemCollectionChanged;

		/// <summary>
		/// Событие изменение свойства элемента коллекции элемента основной коллекции
		/// </summary>
		public event NotifyCollectionItemCollectionItemPropertyChangedEventHandler CollectionItemCollectionItemPropertyChanged;

		#region Public methods
		public T this[int index]
		{
			get => synchronizedCollection[index];
			set
			{
				var oldItem = synchronizedCollection[index];
				var res = synchronizedCollection[index] = value;

				var e = new NotifyCollectionChangedEventArgs(
					NotifyCollectionChangedAction.Replace,
					new List<T>() { res },
					new List<T>() { oldItem },
					index);

				oldItem.CollectionChanged -= NotifyCollectionItemCollectionChanged;
				oldItem.CollectionItemPropertyChanged -= NotifyCollectionItemCollectionItemPropertyChanged;
				res.CollectionChanged += NotifyCollectionItemCollectionChanged;
				oldItem.CollectionItemPropertyChanged += NotifyCollectionItemCollectionItemPropertyChanged;

				OnNotifyCollectionChanged(e);
			}
		}

		public void Add(T item)
		{
			synchronizedCollection.Add(item);

			var e = new NotifyCollectionChangedEventArgs(
				NotifyCollectionChangedAction.Add,
				new List<T>() { item });

			item.CollectionChanged += NotifyCollectionItemCollectionChanged;
			item.CollectionItemPropertyChanged += NotifyCollectionItemCollectionItemPropertyChanged;

			OnNotifyCollectionChanged(e);
		}

		public void Clear()
		{
			var oldItems = synchronizedCollection.ToArray();

			synchronizedCollection.Clear();

			var e = new NotifyCollectionChangedEventArgs(
				NotifyCollectionChangedAction.Reset,
				oldItems);

			foreach (var oldItem in oldItems)
			{
				oldItem.CollectionChanged -= NotifyCollectionItemCollectionChanged;
				oldItem.CollectionItemPropertyChanged -= NotifyCollectionItemCollectionItemPropertyChanged;
			}

			OnNotifyCollectionChanged(e);
		}

		public bool Contains(T item)
		{
			return synchronizedCollection.Contains(item);
		}

		public void CopyTo(T[] array, int arrayIndex)
		{
			synchronizedCollection.CopyTo(array, arrayIndex);
		}

		public IEnumerator<T> GetEnumerator()
		{
			return ((IEnumerable<T>)this.synchronizedCollection).GetEnumerator();
		}

		public int IndexOf(T item)
		{
			return synchronizedCollection.IndexOf(item);
		}

		public void Insert(int index, T item)
		{
			synchronizedCollection.Insert(index, item);

			var e = new NotifyCollectionChangedEventArgs(
				NotifyCollectionChangedAction.Add,
				new List<T> { item },
				index);

			item.CollectionChanged += NotifyCollectionItemCollectionChanged;
			item.CollectionItemPropertyChanged += NotifyCollectionItemCollectionItemPropertyChanged;

			OnNotifyCollectionChanged(e);
		}

		public bool Remove(T oldItem)
		{
			var res = synchronizedCollection.Remove(oldItem);

			if (res)
			{
				var e = new NotifyCollectionChangedEventArgs(
					NotifyCollectionChangedAction.Remove,
					new List<T> { oldItem });

				oldItem.CollectionChanged -= NotifyCollectionItemCollectionChanged;
				oldItem.CollectionItemPropertyChanged -= NotifyCollectionItemCollectionItemPropertyChanged;

				OnNotifyCollectionChanged(e);
			}

			return res;
		}

		public void RemoveAt(int index)
		{
			var oldItem = synchronizedCollection[index];
			synchronizedCollection.RemoveAt(index);

			var e = new NotifyCollectionChangedEventArgs(
				NotifyCollectionChangedAction.Remove,
				new List<T> { oldItem },
				index);

			oldItem.CollectionChanged -= NotifyCollectionItemCollectionChanged;
			oldItem.CollectionItemPropertyChanged -= NotifyCollectionItemCollectionItemPropertyChanged;

			OnNotifyCollectionChanged(e);
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			return synchronizedCollection.GetEnumerator();
		}
		#endregion

		#region Event methods
		private void OnNotifyCollectionChanged(NotifyCollectionChangedEventArgs e)
		{
			CollectionChanged?.Invoke(this, e);
		}

		private void NotifyCollectionItemCollectionChanged(object o, NotifyCollectionChangedEventArgs e)
		{
			OnNotifyCollectionItemCollectionChanged(new NotifyCollectionItemCollectionChangedEventArgs(o, e));
		}

		private void OnNotifyCollectionItemCollectionChanged(NotifyCollectionItemCollectionChangedEventArgs e)
		{
			CollectionItemCollectionChanged?.Invoke(this, e);
		}

		private void NotifyCollectionItemCollectionItemPropertyChanged(object o, CollectionItemPropertyChangedEventArgs e)
		{
			OnNotifyCollectionItemCollectionItemPropertyChanged(new NotifyCollectionItemCollectionItemPropertyChangedEventArgs(o, e));
		}

		private void OnNotifyCollectionItemCollectionItemPropertyChanged(NotifyCollectionItemCollectionItemPropertyChangedEventArgs e)
		{
			CollectionItemCollectionItemPropertyChanged?.Invoke(this, e);
		}

		private void NotifyItemCollectionChanged_(object o, NotifyCollectionChangedEventArgs e)
		{
			OnNotifyCollectionItemCollectionChanged(new NotifyCollectionItemCollectionChangedEventArgs(o, e));
		}
		#endregion
	}

	public interface INotifyCollectionItemPropertyChanged
	{
		event NotifyCollectionItemPropertyChangedEventHandler CollectionItemPropertyChanged;
	}

	/// <summary>
	/// Делегат оповещения об изменении коллекции элемента основной коллекции
	/// </summary>
	/// <param name="sender"></param>
	/// <param name="e"></param>
	public delegate void NotifyCollectionItemCollectionChangedEventHandler(object sender, NotifyCollectionItemCollectionChangedEventArgs e);

	/// <summary>
	/// Параметры оповещения об изменении коллекции элемента основной коллекции
	/// </summary>
	public class NotifyCollectionItemCollectionChangedEventArgs : EventArgs
	{
		public NotifyCollectionItemCollectionChangedEventArgs(object item, NotifyCollectionChangedEventArgs e)
		{
			CollectionItemCollectionChangedEventArgs = e;
			CollectionItem = item;
		}

		public NotifyCollectionChangedEventArgs CollectionItemCollectionChangedEventArgs;
		public object CollectionItem;
	}

	/// <summary>
	/// Делегат оповещения изменения свойств элемента коллекции элемента основной коллекции
	/// </summary>
	/// <param name="sender"></param>
	/// <param name="e"></param>
	public delegate void NotifyCollectionItemPropertyChangedEventHandler(object sender, CollectionItemPropertyChangedEventArgs e);

	/// <summary>
	/// Параметры изменения свойств элемента коллекции элемента основной коллекции (элемент + свойство)
	/// </summary>
	public class CollectionItemPropertyChangedEventArgs : EventArgs
	{
		public CollectionItemPropertyChangedEventArgs(object collectionItem, PropertyChangedEventArgs e)
		{
			PropertyChangedEventArgs = e;
			CollectionItem = collectionItem;
		}

		public PropertyChangedEventArgs PropertyChangedEventArgs;
		public object CollectionItem;
	}

	/// <summary>
	/// Делегат оповещения изменения свойств элемента коллекции элемента основной коллекции 
	/// с указанием и элемента основной коллекции и подэлемента и изменённых свойств подэлемента 
	/// </summary>
	/// <param name="sender"></param>
	/// <param name="e"></param>
	public delegate void NotifyCollectionItemCollectionItemPropertyChangedEventHandler(object sender, NotifyCollectionItemCollectionItemPropertyChangedEventArgs e);

	/// <summary>
	/// Параметры изменения свойств элемента коллекции элемента основной коллекции (элемент + свойство) в привязке в к элементу основной коллекции
	/// </summary>
	public class NotifyCollectionItemCollectionItemPropertyChangedEventArgs : EventArgs
	{
		public NotifyCollectionItemCollectionItemPropertyChangedEventArgs(object item, CollectionItemPropertyChangedEventArgs e)
		{
			CollectionItemPropertyChangedEventArgs = e;
			CollectionItem = item;
		}

		public CollectionItemPropertyChangedEventArgs CollectionItemPropertyChangedEventArgs;
		public object CollectionItem;
	}
}