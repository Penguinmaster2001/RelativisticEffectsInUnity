
using System;
using System.Collections;
using System.Collections.Generic;

namespace RelativisticEffectsInUnity
{
    /// <summary>
    /// Simple circular buffer of history states.
    /// </summary>
    [Serializable]
    public class StateHistory<T>: IEnumerable<T>
    {
        public int HistoryLength { get => _history.Length; }

        private readonly T[] _history;
        private int _cur = 0;




        public StateHistory(int historyLength = 512, T initial = default)
        {
            _history = new T[historyLength];
            Push(initial);
        }



        /// <summary>
        /// Get or set the ith prev state
        /// </summary>
        /// <param name="i"></param>
        /// <returns></returns>
        public T this[int i]
        {
            get => _history[(_history.Length + _cur - i) % _history.Length];
            set => _history[(_history.Length + _cur - i) % _history.Length] = value;
        }



        public void Push(T state)
        {
            _cur = (_cur + 1) % _history.Length;
            _history[_cur] = state;
        }



        public T Current => this[0];
        public T Last => this[1];



        public IEnumerator<T> GetEnumerator()
        {
            for (int i = 0; i < _history.Length; i++)
            {
                yield return this[i];
            }
        }



        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();



        public void Clear()
        {
            // TODO: proper trajectory history
            // NOP
        }
    }
}
