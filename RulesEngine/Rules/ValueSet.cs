using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace SpearSoft.RulesEngine.Rules
{
    /// <summary>
    /// The allowed (or forbidden) values of OneOf/NotOneOf. The source stays live: changes to it after Build() are seen.
    /// </summary>
    internal sealed class ValueSet<R>
    {
        private readonly IEnumerable<R> _values;
        private readonly IEqualityComparer<R> _comparer;
        private readonly bool _isDefaultComparer;

        public ValueSet(IEnumerable<R> values, IEqualityComparer<R> comparer)
        {
            if (values == null) throw new ArgumentNullException("values");
            if (comparer == null) throw new ArgumentNullException("comparer");
            _values = values;
            _comparer = comparer;
            _isDefaultComparer = comparer.Equals(EqualityComparer<R>.Default);
        }

        public bool Contains(R value)
        {
            //An IQueryable (e.g. an EF DbSet) is checked with a query instead of loading every row.
            //A custom comparer can't be translated to a query, so that case still enumerates.
            if (_isDefaultComparer)
            {
                var queryable = _values as IQueryable<R>;
                if (queryable != null) return Queryable.Contains(queryable, value);
            }

            //A HashSet with the same comparer answers in O(1).
            var set = _values as HashSet<R>;
            if (set != null && set.Comparer.Equals(_comparer)) return set.Contains(value);

            return _values.Contains(value, _comparer);
        }

        /// <summary>
        /// The validation argument for {0}: prints as "a, b, c". An IQueryable is passed as-is so formatting a message never runs a query.
        /// </summary>
        public object Describe()
        {
            if (_values is IQueryable) return _values;
            return new ValueList(_values);
        }

        /// <summary>
        /// Still enumerable (code that read argument {0} as the collection keeps working), but ToString() lists the values:
        /// "a, b, c", or the first <see cref="MaxListed"/> and "... (n more)" for longer lists ("..." alone when the source
        /// doesn't know its size).
        /// </summary>
        private sealed class ValueList : IEnumerable<R>
        {
            private const int MaxListed = 10;

            private readonly IEnumerable<R> _values;

            public ValueList(IEnumerable<R> values)
            {
                _values = values;
            }

            public IEnumerator<R> GetEnumerator()
            {
                return _values.GetEnumerator();
            }

            IEnumerator IEnumerable.GetEnumerator()
            {
                return GetEnumerator();
            }

            public override string ToString()
            {
                //Read at most one value past the limit: a long or lazy source isn't enumerated to the end just to count it.
                var listed = new List<string>();
                bool truncated = false;
                foreach (var value in _values)
                {
                    if (listed.Count == MaxListed)
                    {
                        truncated = true;
                        break;
                    }
                    listed.Add(value == null ? string.Empty : value.ToString());
                }
                var result = string.Join(", ", listed);
                if (!truncated) return result;

                //Collections know their size, so say how many were left out.
                var count = Count(_values);
                return count.HasValue ? result + ", ... (" + (count.Value - MaxListed) + " more)" : result + ", ...";
            }

            private static int? Count(IEnumerable<R> values)
            {
                var collection = values as ICollection<R>;
                if (collection != null) return collection.Count;
                var readOnly = values as IReadOnlyCollection<R>;
                if (readOnly != null) return readOnly.Count;
                var nonGeneric = values as ICollection;
                if (nonGeneric != null) return nonGeneric.Count;
                return null;
            }
        }
    }
}
