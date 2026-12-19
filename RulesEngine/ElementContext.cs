using System;
using System.Collections.Generic;

namespace SpearSoft.RulesEngine
{
    /// <summary>
    /// One element of a collection being validated with <c>SetupEach(...)</c>.
    /// </summary>
    /// <remarks>
    /// Value rules after SetupEach (MustNotBeNull, MustBeOneOf, MustMatchRegex, ...) check <see cref="Value"/>.
    /// Cross-field rules receive the context itself, so they can compare an element with its parent:
    /// <c>.SetupEach(o => o.Quantities).MustBeLessThanOrEqualTo(x => x.Parent.MaxQuantity)</c>.
    /// </remarks>
    /// <typeparam name="T">Type of the object that owns the collection.</typeparam>
    /// <typeparam name="E">Element type.</typeparam>
    public sealed class ElementContext<T, E>
    {
        private readonly Dictionary<object, object> _state;

        public ElementContext(T parent, E value, int index, IReadOnlyList<E> items)
            : this(parent, value, index, items, new Dictionary<object, object>(), false)
        {
        }

        internal ElementContext(T parent, E value, int index, IReadOnlyList<E> items, Dictionary<object, object> state, bool isInOrderPass)
        {
            if (items == null) throw new ArgumentNullException("items");
            Parent = parent;
            Value = value;
            Index = index;
            Items = items;
            _state = state;
            IsInOrderPass = isInOrderPass;
        }

        /// <summary>
        /// True when the engine validates the elements in index order, sharing state between them, and an element that
        /// failed an earlier rule may not reach later ones. Rules can then build their state as elements arrive.
        /// False for a context created on its own.
        /// </summary>
        internal bool IsInOrderPass { get; private set; }

        /// <summary>
        /// Gets the object that owns the collection.
        /// </summary>
        public T Parent { get; private set; }

        /// <summary>
        /// Gets the element being validated.
        /// </summary>
        public E Value { get; private set; }

        /// <summary>
        /// Gets the element's position in the collection.
        /// </summary>
        public int Index { get; private set; }

        /// <summary>
        /// Gets all elements of the collection (materialized once per validation).
        /// </summary>
        public IReadOnlyList<E> Items { get; private set; }

        /// <summary>
        /// State shared by every element of one validation pass, e.g. so a uniqueness rule indexes the collection once.
        /// </summary>
        internal object GetOrAddState(object key, Func<object> factory)
        {
            object result;
            if (!_state.TryGetValue(key, out result))
            {
                result = factory();
                _state[key] = result;
            }
            return result;
        }

        public override string ToString()
        {
            return string.Format("[{0}] {1}", Index, Value);
        }
    }
}
