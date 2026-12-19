using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;

namespace SpearSoft.RulesEngine.Tests
{
    /// <summary>
    /// An in-memory IQueryable that records how it is used, standing in for an EF DbSet:
    /// <see cref="ExecutedMethods"/> lists the operators run as a query (Contains, Any, Count, ...),
    /// <see cref="Enumerations"/> counts how often all rows were pulled into memory.
    /// </summary>
    public class RecordingQueryable<T> : IQueryable<T>
    {
        private readonly IQueryable<T> _inner;
        private readonly RecordingProvider _provider;

        public RecordingQueryable(params T[] items)
        {
            _inner = items.AsQueryable();
            _provider = new RecordingProvider(_inner.Provider);
        }

        public List<string> ExecutedMethods { get { return _provider.ExecutedMethods; } }
        public int Enumerations { get; private set; }

        public Type ElementType { get { return typeof(T); } }
        public Expression Expression { get { return _inner.Expression; } }
        public IQueryProvider Provider { get { return _provider; } }

        public IEnumerator<T> GetEnumerator()
        {
            Enumerations++;
            return _inner.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        private class RecordingProvider : IQueryProvider
        {
            private readonly IQueryProvider _inner;
            public readonly List<string> ExecutedMethods = new List<string>();

            public RecordingProvider(IQueryProvider inner)
            {
                _inner = inner;
            }

            public object Execute(Expression expression)
            {
                Record(expression);
                return _inner.Execute(expression);
            }

            public TResult Execute<TResult>(Expression expression)
            {
                Record(expression);
                return _inner.Execute<TResult>(expression);
            }

            public IQueryable CreateQuery(Expression expression)
            {
                return _inner.CreateQuery(expression);
            }

            public IQueryable<TElement> CreateQuery<TElement>(Expression expression)
            {
                return _inner.CreateQuery<TElement>(expression);
            }

            private void Record(Expression expression)
            {
                var call = expression as MethodCallExpression;
                ExecutedMethods.Add(call == null ? expression.NodeType.ToString() : call.Method.Name);
            }
        }
    }
}
