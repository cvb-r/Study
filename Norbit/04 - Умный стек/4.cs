using System;
using System.Collections;
using System.Collections.Generic;

#region SmartStack Class

/// <summary>
/// Реализация структуры данных "Умный стек" на базе массива.
/// </summary>
public class SmartStack<T> : IEnumerable<T>
{
    #region Fields

    private const int DefaultCapacity = 4;
    private T[] _items;
    private int _count;

    #endregion

    #region Constructors

    public SmartStack()
    {
        _items = new T[DefaultCapacity];
        _count = 0;
    }

    public SmartStack(int capacity)
    {
        if (capacity < 0)
            throw new ArgumentOutOfRangeException(nameof(capacity), "Ёмкость не может быть отрицательной!");
            
        _items = new T[capacity];
        _count = 0;
    }

    public SmartStack(IEnumerable<T> collection)
    {
        if (collection == null)
            throw new ArgumentNullException(nameof(collection));
            
        var tempList = new List<T>(collection);
        _items = new T[tempList.Count];
        _count = 0;
        
        for (var i = tempList.Count - 1; i >= 0; i--)
        {
            Push(tempList[i]);
        }
    }

    #endregion

    #region Properties

    public int Count => _count;
    public int Capacity => _items.Length;

    #endregion

    #region Core Methods

    public void Push(T item)
    {
        if (_count == _items.Length)
        {
            var newCapacity = _items.Length == 0 
                ? DefaultCapacity 
                : _items.Length * 2;
                
            Array.Resize(ref _items, newCapacity);
        }
        
        _items[_count] = item;
        _count++;
    }

    public void PushRange(IEnumerable<T> collection)
    {
        if (collection == null)
            throw new ArgumentNullException(nameof(collection));
            
        var tempList = new List<T>(collection);
        for (var i = tempList.Count - 1; i >= 0; i--)
        {
            Push(tempList[i]);
        }
    }

    public T Pop()
    {
        if (_count == 0)
            throw new InvalidOperationException("Стек пуст!");
            
        _count--;
        var item = _items[_count];
        _items[_count] = default;
        return item;
    }

    public T Peek()
    {
        if (_count == 0)
            throw new InvalidOperationException("Стек пуст!");
            
        return _items[_count - 1];
    }

    public bool Contains(T item)
    {
        for (var i = 0; i < _count; i++)
        {
            if (EqualityComparer<T>.Default.Equals(_items[i], item))
                return true;
        }
        return false;
    }

    #endregion

    #region IEnumerable Implementation

    public IEnumerator<T> GetEnumerator()
    {
        for (var i = _count - 1; i >= 0; i--)
        {
            yield return _items[i];
        }
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    #endregion

    #region Indexer

    public T this[int index]
    {
        get
        {
            if (index < 0 || index >= _count)
                throw new ArgumentOutOfRangeException(nameof(index), "Индекс выходит за пределы массива!");
                
            return _items[_count - 1 - index];
        }
    }

    #endregion
}

#endregion