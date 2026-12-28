using System;
using System.Collections.Generic;
using System.Linq.Expressions;

namespace CoreInspector
{
    public static class ExpressionResolver
    {
        // Editor main thread only. Cache the compiled accessor, never a target or its result.
        private static readonly Dictionary<(Type, string), Func<object, object>> Cache = new();

        public static object Evaluate(object target, string expression)
        {
            if (target == null)
                throw new ArgumentNullException(nameof(target));
            if (string.IsNullOrWhiteSpace(expression))
                throw new ArgumentException("Expected a condition.");

            var key = (target.GetType(), expression);
            if (!Cache.TryGetValue(key, out var accessor))
            {
                var input = Expression.Parameter(typeof(object), "target");
                var root = Expression.Convert(input, key.Item1);
                var body = new ExpressionParser(root, expression).Parse();
                accessor = Expression.Lambda<Func<object, object>>(
                    Expression.Convert(body, typeof(object)), input).Compile();
                Cache.Add(key, accessor);
            }

            return accessor(target);
        }

        public static bool EvaluateCondition(object target, string expression)
        {
            return Evaluate(target, expression) is bool value
                ? value
                : throw new ArgumentException($"Expected a boolean result for '{expression}'.");
        }
    }
}
