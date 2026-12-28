using System;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using System.Text.RegularExpressions;
using E = System.Linq.Expressions.Expression;

namespace CoreInspector
{
    internal sealed class ExpressionParser
    {
        private static readonly Regex Token = new Regex(
            @"\G\s*([a-zA-Z_]\w*|\d+(?:\.\d+)?[fF]?|""(?:[^""\\]|\\.)*""|&&|\|\||==|!=|>=|<=|\S)");
        private readonly Expression root;
        private Match match;
        private string Current => match.Groups[1].Value;

        public ExpressionParser(Expression root, string source)
        {
            this.root = root;
            string text = source.Trim();
            if (text.Length > 512)
                throw new ArgumentException("Expression exceeds 512 characters.");
            match = Token.Match(text.StartsWith("@") ? text.Substring(1) : text);
        }

        public Expression Parse()
        {
            var result = Conditional();
            if (match.Success)
                throw new ArgumentException($"Unexpected token '{Current}'.");
            return result;
        }

        private bool Take(string token)
        {
            if (Current != token)
                return false;

            match = match.NextMatch();
            return true;
        }

        private void Expect(string token)
        {
            if (!Take(token))
                throw new ArgumentException($"Expected '{token}' before '{Current}'.");
        }

        private Expression Conditional()
        {
            var test = Binary(1);
            if (!Take("?"))
                return test;

            var yes = Conditional();
            Expect(":");
            var no = Conditional();
            Align(ref yes, ref no);
            return E.Condition(test, yes, no);
        }

        private static int Priority(string op) => op switch
        {
            "||" => 1,
            "&&" => 2,
            "==" or "!=" => 3,
            "<" or ">" or "<=" or ">=" => 4,
            "+" or "-" => 5,
            "*" or "/" or "%" => 6,
            _ => 0
        };

        private Expression Binary(int minimum)
        {
            var left = Unary();
            while (Priority(Current) >= minimum)
            {
                string op = Current;
                Take(op);
                var right = Binary(Priority(op) + 1);
                Align(ref left, ref right);
                left = E.MakeBinary(Operation(op), left, right);
            }

            return left;
        }

        private static ExpressionType Operation(string op) => op switch
        {
            "||" => ExpressionType.OrElse,
            "&&" => ExpressionType.AndAlso,
            "==" => ExpressionType.Equal,
            "!=" => ExpressionType.NotEqual,
            "<" => ExpressionType.LessThan,
            ">" => ExpressionType.GreaterThan,
            "<=" => ExpressionType.LessThanOrEqual,
            ">=" => ExpressionType.GreaterThanOrEqual,
            "+" => ExpressionType.Add,
            "-" => ExpressionType.Subtract,
            "*" => ExpressionType.Multiply,
            "/" => ExpressionType.Divide,
            "%" => ExpressionType.Modulo,
            _ => throw new ArgumentException(op)
        };

        private static void Align(ref Expression left, ref Expression right)
        {
            if (left.Type == right.Type)
                return;

            if (IsNumber(left.Type) && IsNumber(right.Type))
            {
                left = E.Convert(left, typeof(double));
                right = E.Convert(right, typeof(double));
            }
            else if (left is ConstantExpression { Value: null } && !right.Type.IsValueType)
                left = E.Constant(null, right.Type);
            else if (right is ConstantExpression { Value: null } && !left.Type.IsValueType)
                right = E.Constant(null, left.Type);
        }

        private static bool IsNumber(Type type) =>
            !type.IsEnum && Type.GetTypeCode(type) is >= TypeCode.SByte and <= TypeCode.Double;

        private Expression Unary()
        {
            if (Take("!"))
            {
                var operand = Unary();
                if (operand.Type != typeof(bool))
                    throw new ArgumentException("Expected a boolean after '!'.");
                return E.Not(operand);
            }
            if (Take("-"))
                return E.Negate(Unary());

            var value = Primary();
            while (Take("."))
                value = Member(value);
            return value;
        }

        private Expression Primary()
        {
            if (Take("("))
            {
                var value = Conditional();
                Expect(")");
                return value;
            }
            if (Take("true")) return E.Constant(true);
            if (Take("false")) return E.Constant(false);
            if (Take("null")) return E.Constant(null);
            if (Take("this")) return root;

            string token = Current;
            if (token.Length > 0 && char.IsDigit(token[0]))
            {
                Take(token);
                if (token.EndsWith("f", StringComparison.OrdinalIgnoreCase))
                    return E.Constant(float.Parse(token.TrimEnd('f', 'F'), CultureInfo.InvariantCulture));
                if (token.Contains("."))
                    return E.Constant(double.Parse(token, CultureInfo.InvariantCulture));
                return E.Constant(int.Parse(token, CultureInfo.InvariantCulture));
            }
            if (token.Length >= 2 && token[0] == '"')
            {
                Take(token);
                return E.Constant(Regex.Unescape(token.Substring(1, token.Length - 2)));
            }
            return Member(root);
        }

        private Expression Member(Expression owner)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public |
                                       BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            string name = Current;
            if (name.Length == 0)
                throw new ArgumentException("Expected a value or member name.");

            Take(name);
            for (var type = owner.Type; type != null; type = type.BaseType)
            {
                var field = type.GetField(name, flags);
                if (field != null)
                    return E.Field(owner, field);

                var property = type.GetProperty(name, flags);
                if (property != null && property.CanRead && property.GetIndexParameters().Length == 0)
                    return E.Property(owner, property);
            }

            throw new ArgumentException($"Unknown member '{name}' on {owner.Type.Name}.");
        }
    }
}
