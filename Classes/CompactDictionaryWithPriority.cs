using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace Kesco.Lib.Win.Document.Classes
{
	/// <summary>
	/// словарь опционально ограниченного размера. если словарь заполнен и добавляется новый элемент, то удаляется элемент с наименьшим приоритетом.
	/// при добавлении элемента или обращению к нему, его приоритет становится максимальным.
	/// потокобезопасность организована через блокировку.
	/// опция ограничения размера задаётся параметром size. если параметр <= 0, то словарь неограничен по размеру, в противном случае его размер = size
	/// </summary>
	/// <typeparam name="TKey">тип ключа</typeparam>
	/// <typeparam name="TValue">тип значения</typeparam>
	/// <param name="size">размер словаря. если size <= 0, словарь неограничен</param>
	public class CompactDictionaryWithPriority<TKey, TValue>(int size)
	{
		private readonly int size = size;
		private readonly ConcurrentDictionary<TKey, TValue> dictionary = [];
		private readonly LinkedList<TKey> llist = [];

		/// <summary>
		/// если true, словарь неограничен
		/// </summary>
		public bool Unlimited => size <= 0;

		/// <summary>
		/// размер словаря
		/// </summary>
		public int Size => size;

		/// <summary>
		/// обновление коллекции. добавляется пара ключ-значение и элемент получает максимальный приоритет. если ключ уже присутствует в коллекции, 
		/// то просто максимизируется приоритет
		/// </summary>
		/// <param name="key">ключ</param>
		/// <param name="value">значение</param>
		/// <param name="refresh">если true и ключ уже присутствует, значение обновляется</param>
		/// <param name="actionForExcludedItem">действие с элементом, который исключается из коллекции</param>
		public void SetItem(TKey key, TValue value, bool refresh = true, Action<TValue> actionForExcludedItem = null)
		{
			if (dictionary.TryGetValue(key, out TValue compare))//ключ уже присутствует
			{
				if (refresh)
				{
					dictionary.TryUpdate(key, value, compare);
				}

				if (!llist.Last().Equals(key))
				{
					llist.Remove(key);
					llist.AddLast(key);
				}
			}
			else//новый элемент
			{
				if (dictionary.TryAdd(key, value))
				{
					llist.AddLast(key);

					while (!Unlimited && dictionary.Count > size)//коллекция полна
					{
						var firstKey = llist.First();

						if (dictionary.TryGetValue(firstKey, out TValue firstItem))
						{
							llist.RemoveFirst();

							if (dictionary.TryRemove(firstKey, out _))
							{
								if (!(actionForExcludedItem is null))
								{
									actionForExcludedItem(firstItem);
								}
							}
						}
					}
				}
			}
		}

		/// <summary>
		/// получение элемента по ключу. если элемент присутствует в коллекции, его приоритет максимизируется
		/// </summary>
		/// <param name="key">ключ</param>
		/// <param name="value">значение по ключу</param>
		/// <returns>true, если элемент присутствует в коллекции</returns>
		public bool GetItemByKey(TKey key, out TValue value)
		{
			if (dictionary.TryGetValue(key, out TValue item))//ключ уже присутствует
			{
				if (!llist.Last().Equals(key))
				{
					llist.Remove(key);
					llist.AddLast(key);
				}

				value = item;
				return true;
			}
			else//такого ключа нет
			{
				value = default;
				return false;
			}
		}

		/// <summary>
		/// удаляет значение по ключу
		/// </summary>
		/// <param name="key"></param>
		public void RemoveKey(TKey key, Action<TValue> actionForExcludedItem)
		{
			if (dictionary.TryRemove(key, out TValue item))
			{
				llist.Remove(key);

				if (!(actionForExcludedItem is null))
				{
					actionForExcludedItem(item);
				}
			}
		}

		/// <summary>
		/// удаляет значение по ключу
		/// </summary>
		/// <param name="key"></param>
		public void Clear(Action<TKey, TValue> actionForExcludedItem)
		{
			foreach (var key in dictionary.Keys.ToList())
			{
				if (dictionary.TryRemove(key, out TValue item))
				{
					llist.Remove(key);

					if (!(actionForExcludedItem is null))
					{
						actionForExcludedItem(key, item);
					}
				}
			}
		}

		/// <summary>
		/// ищет ключ по значению
		/// </summary>
		/// <param name="item">значение, по которому ищется</param>
		/// <param name="key">искомый ключ. если значения нет в словаре, то TKey.default</param>
		/// <returns>true, если значение найдено в словаре</returns>
		public bool GetKey(TValue item, out TKey key)
		{
			key = default;

			var keys = dictionary.Keys.ToList();

			foreach (var k in keys)
			{
				if (dictionary.TryGetValue(k, out TValue val) && val.Equals(item))
				{
					key = k;
					return true;
				}
			}

			return false;
		}
	}
}