using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;

namespace SpearSoft.RulesEngine.Rules
{
    /// <summary>
    /// Counting helpers that don't load more than needed: ICollection uses Count, IQueryable runs Any()/Count() as a query.
    /// </summary>
    internal static class CollectionHelper
    {
        public static bool Any(IEnumerable source)
        {
            if (source == null) return false;

            var collection = source as ICollection;
            if (collection != null) return collection.Count > 0;

            var queryable = source as IQueryable;
            if (queryable != null) return Execute<bool>(queryable, "Any");

            var enumerator = source.GetEnumerator();
            try
            {
                return enumerator.MoveNext();
            }
            finally
            {
                var disposable = enumerator as IDisposable;
                if (disposable != null) disposable.Dispose();
            }
        }

        public static int Count(IEnumerable source)
        {
            if (source == null) return 0;

            var collection = source as ICollection;
            if (collection != null) return collection.Count;

            var queryable = source as IQueryable;
            if (queryable != null) return Execute<int>(queryable, "Count");

            int count = 0;
            var enumerator = source.GetEnumerator();
            try
            {
                while (enumerator.MoveNext()) count++;
            }
            finally
            {
                var disposable = enumerator as IDisposable;
                if (disposable != null) disposable.Dispose();
            }
            return count;
        }

        private static TResult Execute<TResult>(IQueryable queryable, string method)
        {
            var call = Expression.Call(typeof(Queryable), method, new[] { queryable.ElementType }, queryable.Expression);
            return queryable.Provider.Execute<TResult>(call);
        }
    }

    /// <summary>
    /// The collection must have at least one element. A null collection fails.
    /// </summary>
    public class NotEmptyRule<R> : IRule<R>
        where R : IEnumerable
    {
        public ValidationResult Validate(R value)
        {
            return CollectionHelper.Any(value) ? ValidationResult.Success : ValidationResult.Fail();
        }

        public string RuleKind
        {
            get { return RuleKinds.NotEmptyRule; }
        }
    }

    /// <summary>
    /// The number of elements must be between <c>min</c> and <c>max</c> (inclusive). A null collection counts as empty.
    /// Message arguments: {0} min, {1} max (null when there is none), {2} actual count.
    /// </summary>
    public class CountRule<R> : IRule<R>
        where R : IEnumerable
    {
        private readonly int _min;
        private readonly int? _max;

        public CountRule(int min, int? max)
        {
            if (min < 0) throw new ArgumentOutOfRangeException("min", "min must not be negative.");
            if (max.HasValue && max.Value < min) throw new ArgumentOutOfRangeException("max", "max must be greater than or equal to min.");
            _min = min;
            _max = max;
        }

        public ValidationResult Validate(R value)
        {
            var count = CollectionHelper.Count(value);
            if (count >= _min && (!_max.HasValue || count <= _max.Value)) return ValidationResult.Success;
            return ValidationResult.Fail(_min, _max, count);
        }

        public string RuleKind
        {
            get { return RuleKinds.CountRule; }
        }
    }

    /// <summary>
    /// The collection must contain an item. An IQueryable is checked with a query (no comparer), so it isn't loaded.
    /// A null collection fails. Message argument: {0} the expected item.
    /// </summary>
    public class ContainsRule<R, E> : IRule<R>
        where R : IEnumerable<E>
    {
        private readonly E _item;
        private readonly IEqualityComparer<E> _comparer;

        public ContainsRule(E item)
            : this(item, null)
        {
        }

        /// <param name="comparer">Null means default equality.</param>
        public ContainsRule(E item, IEqualityComparer<E> comparer)
        {
            _item = item;
            _comparer = comparer;
        }

        public ValidationResult Validate(R value)
        {
            if (value == null) return ValidationResult.Fail(_item);

            bool contains;
            var queryable = value as IQueryable<E>;
            if (queryable != null && _comparer == null)
                contains = Queryable.Contains(queryable, _item);
            else
                contains = Enumerable.Contains(value, _item, _comparer);

            return contains ? ValidationResult.Success : ValidationResult.Fail(_item);
        }

        public string RuleKind
        {
            get { return RuleKinds.ContainsRule; }
        }
    }

    /// <summary>
    /// Used after SetupEach: an element fails when an earlier element has the same key, so only the repeats are reported.
    /// Message arguments: {0} the duplicated key, {1} index of its first occurrence.
    /// </summary>
    /// <remarks>
    /// With a key selector, null elements are skipped (combine with MustNotBeNull). Without one, the element is the key
    /// and repeated nulls count as duplicates.
    /// </remarks>
    public class UniqueRule<T, E, K> : IRule<ElementContext<T, E>>
    {
        private sealed class KeyIndex
        {
            public K[] Keys;
            public int[] FirstIndex;
        }

        private readonly Func<E, K> _keySelector;
        private readonly IEqualityComparer<K> _comparer;
        private readonly bool _skipNullElements;

        public UniqueRule(Func<E, K> keySelector, IEqualityComparer<K> comparer)
            : this(keySelector, comparer, true)
        {
        }

        internal UniqueRule(Func<E, K> keySelector, IEqualityComparer<K> comparer, bool skipNullElements)
        {
            if (keySelector == null) throw new ArgumentNullException("keySelector");
            _keySelector = keySelector;
            _comparer = comparer ?? EqualityComparer<K>.Default;
            _skipNullElements = skipNullElements;
        }

        public ValidationResult Validate(ElementContext<T, E> value)
        {
            if (value == null) throw new ArgumentNullException("value");

            //Index the whole collection once per validation pass, not once per element.
            var index = (KeyIndex)value.GetOrAddState(this, () => BuildIndex(value.Items));
            var first = index.FirstIndex[value.Index];
            if (first == value.Index) return ValidationResult.Success;
            return ValidationResult.Fail(index.Keys[value.Index], first);
        }

        private KeyIndex BuildIndex(IReadOnlyList<E> items)
        {
            var result = new KeyIndex { Keys = new K[items.Count], FirstIndex = new int[items.Count] };
            var firstByKey = new Dictionary<K, int>(_comparer);
            int firstNullKey = -1;

            for (int i = 0; i < items.Count; i++)
            {
                result.FirstIndex[i] = i;
                var item = items[i];
                if (item == null && _skipNullElements) continue;

                var key = _keySelector(item);
                result.Keys[i] = key;

                //Dictionary doesn't take null keys, so track the first null key separately.
                if (key == null)
                {
                    if (firstNullKey < 0) firstNullKey = i;
                    else result.FirstIndex[i] = firstNullKey;
                    continue;
                }

                int first;
                if (firstByKey.TryGetValue(key, out first)) result.FirstIndex[i] = first;
                else firstByKey[key] = i;
            }
            return result;
        }

        public string RuleKind
        {
            get { return RuleKinds.UniqueRule; }
        }
    }
}
