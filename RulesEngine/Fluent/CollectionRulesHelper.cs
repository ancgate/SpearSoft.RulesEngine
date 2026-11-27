using System;
using System.Collections;
using System.Collections.Generic;
using SpearSoft.RulesEngine.Rules;

namespace SpearSoft.RulesEngine.Fluent
{
    /// <summary>
    /// Rules on collections. The collection-level rules (MustNotBeEmpty, MustHave*Count, MustContain) go after
    /// <c>Setup(o => o.Items)</c>; the uniqueness rules go after <c>SetupEach(o => o.Items)</c> and report each repeated element.
    /// All of them accept List&lt;T&gt;, T[], IReadOnlyList&lt;T&gt;, IEnumerable&lt;T&gt;, IQueryable&lt;T&gt;, etc.
    /// </summary>
    public static class CollectionRulesHelper
    {
        #region Collection-level rules
        /// <summary>
        /// The collection must have at least one element. A null collection fails.
        /// </summary>
        public static M MustNotBeEmpty<M, T, R>(this IMustPassRule<M, T, R> mpr)
            where R : IEnumerable
        {
            return mpr.MustPassRule(new NotEmptyRule<R>());
        }

        /// <summary>
        /// The collection must have at least <paramref name="min"/> elements. A null collection counts as empty.
        /// Message arguments: {0} min, {2} actual count.
        /// </summary>
        public static M MustHaveMinCount<M, T, R>(this IMustPassRule<M, T, R> mpr, int min)
            where R : IEnumerable
        {
            return mpr.MustPassRule(new CountRule<R>(min, null));
        }

        /// <summary>
        /// The collection must have at most <paramref name="max"/> elements. A null collection counts as empty.
        /// Message arguments: {1} max, {2} actual count.
        /// </summary>
        public static M MustHaveMaxCount<M, T, R>(this IMustPassRule<M, T, R> mpr, int max)
            where R : IEnumerable
        {
            return mpr.MustPassRule(new CountRule<R>(0, max));
        }

        /// <summary>
        /// The collection must have between <paramref name="min"/> and <paramref name="max"/> elements (inclusive).
        /// Message arguments: {0} min, {1} max, {2} actual count.
        /// </summary>
        public static M MustHaveCountBetween<M, T, R>(this IMustPassRule<M, T, R> mpr, int min, int max)
            where R : IEnumerable
        {
            return mpr.MustPassRule(new CountRule<R>(min, max));
        }

        /// <summary>
        /// The collection must contain <paramref name="item"/>. For an IQueryable this runs as a query.
        /// Message argument: {0} the item.
        /// </summary>
        public static M MustContain<M, T, R, E>(this IMustPassRule<M, T, R> mpr, E item)
            where R : IEnumerable<E>
        {
            return mpr.MustPassRule(new ContainsRule<R, E>(item));
        }

        /// <summary>
        /// The collection must contain <paramref name="item"/>, compared with <paramref name="comparer"/>.
        /// </summary>
        public static M MustContain<M, T, R, E>(this IMustPassRule<M, T, R> mpr, E item, IEqualityComparer<E> comparer)
            where R : IEnumerable<E>
        {
            if (comparer == null) throw new ArgumentNullException("comparer");
            return mpr.MustPassRule(new ContainsRule<R, E>(item, comparer));
        }
        #endregion

        #region Per-element rules (after SetupEach)
        /// <summary>
        /// Each element must appear only once. Repeats are reported at their own index, e.g. <c>Tags[4]</c>.
        /// Message arguments: {0} the repeated element, {1} index of its first occurrence.
        /// </summary>
        public static M MustBeUnique<M, T, E>(this IMustPassRule<M, ElementContext<T, E>, E> mpr)
        {
            return mpr.MustPassRule(new UniqueRule<T, E, E>(e => e, null, false));
        }

        /// <summary>
        /// Each element must appear only once, compared with <paramref name="comparer"/>.
        /// </summary>
        public static M MustBeUnique<M, T, E>(this IMustPassRule<M, ElementContext<T, E>, E> mpr, IEqualityComparer<E> comparer)
        {
            if (comparer == null) throw new ArgumentNullException("comparer");
            return mpr.MustPassRule(new UniqueRule<T, E, E>(e => e, comparer, false));
        }

        /// <summary>
        /// No two elements may have the same key, e.g. <c>.SetupEach(o => o.Lines).MustBeUniqueBy(l => l.Sku)</c>.
        /// Null elements are skipped. Message arguments: {0} the repeated key, {1} index of its first occurrence.
        /// </summary>
        public static M MustBeUniqueBy<M, T, E, K>(this IMustPassRule<M, ElementContext<T, E>, E> mpr, Func<E, K> keySelector)
        {
            return mpr.MustPassRule(new UniqueRule<T, E, K>(keySelector, null));
        }

        /// <summary>
        /// No two elements may have the same key, compared with <paramref name="comparer"/>.
        /// </summary>
        public static M MustBeUniqueBy<M, T, E, K>(this IMustPassRule<M, ElementContext<T, E>, E> mpr, Func<E, K> keySelector, IEqualityComparer<K> comparer)
        {
            if (comparer == null) throw new ArgumentNullException("comparer");
            return mpr.MustPassRule(new UniqueRule<T, E, K>(keySelector, comparer));
        }
        #endregion
    }
}
