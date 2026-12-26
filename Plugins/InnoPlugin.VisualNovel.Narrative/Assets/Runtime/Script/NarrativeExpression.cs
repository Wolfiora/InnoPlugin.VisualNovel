using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Inno.Plugin.VisualNovel.Narrative;

/// <summary>
/// Represents a parsed, side-effect free script expression such as <c>affection >= 3 and not met_rival</c>.
/// </summary>
public sealed class NarrativeExpression
{
    private static readonly string[] FUNCTIONS = ["abs", "min", "max", "floor", "ceil", "round", "clamp", "str", "num", "len", "random", "seen"];

    private readonly Node m_root;

    private NarrativeExpression(
        string source,
        Node root,
        string[] variables
    ) {
        this.source = source;
        m_root = root;
        this.variables = variables;
    }

    /// <summary>
    /// Gets the original expression text.
    /// </summary>
    public string source { get; }

    /// <summary>
    /// Gets the distinct variable names read by the expression.
    /// </summary>
    public IReadOnlyList<string> variables { get; }

    /// <summary>
    /// Gets the names of the built-in functions.
    /// </summary>
    public static IReadOnlyList<string> functions => FUNCTIONS;

    /// <summary>
    /// Parses an expression.
    /// </summary>
    /// <param name="source">The expression text.</param>
    /// <returns>The parsed expression.</returns>
    /// <exception cref="NarrativeExpressionException">The text is not a valid expression.</exception>
    public static NarrativeExpression Parse(string source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var parser = new Parser(source);
        Node root = parser.ParseAll();
        return new NarrativeExpression(source, root, parser.variables.ToArray());
    }

    /// <summary>
    /// Evaluates the expression.
    /// </summary>
    /// <param name="context">The source of variables and deterministic services.</param>
    /// <returns>The resulting value.</returns>
    public NarrativeValue Evaluate(INarrativeExpressionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return Evaluate(m_root, context);
    }

    private static NarrativeValue Evaluate(
        Node node,
        INarrativeExpressionContext context
    ) {
        switch (node.kind)
        {
            case NodeKind.Literal:
                return node.value;
            case NodeKind.Variable:
                return context.GetVariable(node.name);
            case NodeKind.Unary:
            {
                NarrativeValue operand = Evaluate(node.left!, context);
                return node.name == "not" ? NarrativeValue.From(!operand.isTruthy) : NarrativeValue.From(-operand.AsNumber());
            }
            case NodeKind.Call:
                return Call(node, context);
        }
        if (node.name == "and")
        {
            NarrativeValue first = Evaluate(node.left!, context);
            return NarrativeValue.From(first.isTruthy && Evaluate(node.right!, context).isTruthy);
        }
        if (node.name == "or")
        {
            NarrativeValue first = Evaluate(node.left!, context);
            return NarrativeValue.From(first.isTruthy || Evaluate(node.right!, context).isTruthy);
        }
        NarrativeValue left = Evaluate(node.left!, context);
        NarrativeValue right = Evaluate(node.right!, context);
        bool textual = left.kind == NarrativeValueKind.Text || right.kind == NarrativeValueKind.Text;
        switch (node.name)
        {
            case "+":
                return textual ? NarrativeValue.From(left.ToString() + right.ToString()) : NarrativeValue.From(left.AsNumber() + right.AsNumber());
            case "-":
                return NarrativeValue.From(left.AsNumber() - right.AsNumber());
            case "*":
                return NarrativeValue.From(left.AsNumber() * right.AsNumber());
            case "/":
                return NarrativeValue.From(right.AsNumber() == 0 ? 0 : left.AsNumber() / right.AsNumber());
            case "%":
                return NarrativeValue.From(right.AsNumber() == 0 ? 0 : left.AsNumber() % right.AsNumber());
            case "==":
                return NarrativeValue.From(left.Equals(right));
            case "!=":
                return NarrativeValue.From(!left.Equals(right));
        }
        int order = textual
            ? string.CompareOrdinal(left.ToString(), right.ToString())
            : left.AsNumber().CompareTo(right.AsNumber());
        return node.name switch
        {
            "<" => NarrativeValue.From(order < 0),
            "<=" => NarrativeValue.From(order <= 0),
            ">" => NarrativeValue.From(order > 0),
            _ => NarrativeValue.From(order >= 0)
        };
    }

    private static NarrativeValue Call(
        Node node,
        INarrativeExpressionContext context
    ) {
        NarrativeValue[] arguments = new NarrativeValue[node.arguments.Count];
        for (int i = 0; i < arguments.Length; i++)
        {
            arguments[i] = Evaluate(node.arguments[i], context);
        }
        double Number(int index) => index < arguments.Length ? arguments[index].AsNumber() : 0;
        switch (node.name)
        {
            case "abs":
                return NarrativeValue.From(Math.Abs(Number(0)));
            case "min":
                return NarrativeValue.From(Math.Min(Number(0), Number(1)));
            case "max":
                return NarrativeValue.From(Math.Max(Number(0), Number(1)));
            case "floor":
                return NarrativeValue.From(Math.Floor(Number(0)));
            case "ceil":
                return NarrativeValue.From(Math.Ceiling(Number(0)));
            case "round":
                return NarrativeValue.From(Math.Round(Number(0), MidpointRounding.AwayFromZero));
            case "clamp":
                return NarrativeValue.From(Math.Clamp(Number(0), Math.Min(Number(1), Number(2)), Math.Max(Number(1), Number(2))));
            case "str":
                return NarrativeValue.From(arguments.Length > 0 ? arguments[0].ToString() : string.Empty);
            case "num":
                return NarrativeValue.From(Number(0));
            case "len":
                return NarrativeValue.From(arguments.Length > 0 ? arguments[0].ToString().Length : 0);
            case "random":
                return NarrativeValue.From(context.NextRandom((int)Number(0), (int)Number(1)));
            default:
                return NarrativeValue.From(arguments.Length > 0 && context.IsSeen(arguments[0].ToString()));
        }
    }

    private enum NodeKind
    {
        Literal,
        Variable,
        Unary,
        Binary,
        Call
    }

    private sealed class Node
    {
        public NodeKind kind;
        public string name = string.Empty;
        public NarrativeValue value;
        public Node? left;
        public Node? right;
        public List<Node> arguments = [];
    }

    private sealed class Parser(string text)
    {
        private int m_position;

        public List<string> variables { get; } = [];

        public Node ParseAll()
        {
            Node node = ParseOr();
            SkipSpace();
            if (m_position < text.Length)
            {
                throw new NarrativeExpressionException($"Unexpected '{text[m_position]}' in expression.", m_position);
            }
            return node;
        }

        private Node ParseOr()
        {
            Node left = ParseAnd();
            while (TakeWord("or") || Take("||"))
            {
                left = new Node { kind = NodeKind.Binary, name = "or", left = left, right = ParseAnd() };
            }
            return left;
        }

        private Node ParseAnd()
        {
            Node left = ParseNot();
            while (TakeWord("and") || Take("&&"))
            {
                left = new Node { kind = NodeKind.Binary, name = "and", left = left, right = ParseNot() };
            }
            return left;
        }

        private Node ParseNot()
        {
            SkipSpace();
            if (TakeWord("not") || (Peek() == '!' && Peek(1) != '=' && Take("!")))
            {
                return new Node { kind = NodeKind.Unary, name = "not", left = ParseNot() };
            }
            return ParseComparison();
        }

        private Node ParseComparison()
        {
            Node left = ParseSum();
            while (true)
            {
                string? found = null;
                foreach (string candidate in new[] { "==", "!=", "<=", ">=", "<", ">" })
                {
                    if (Take(candidate))
                    {
                        found = candidate;
                        break;
                    }
                }
                if (found is null)
                {
                    return left;
                }
                left = new Node { kind = NodeKind.Binary, name = found, left = left, right = ParseSum() };
            }
        }

        private Node ParseSum()
        {
            Node left = ParseProduct();
            while (true)
            {
                if (Take("+"))
                {
                    left = new Node { kind = NodeKind.Binary, name = "+", left = left, right = ParseProduct() };
                }
                else if (Take("-"))
                {
                    left = new Node { kind = NodeKind.Binary, name = "-", left = left, right = ParseProduct() };
                }
                else
                {
                    return left;
                }
            }
        }

        private Node ParseProduct()
        {
            Node left = ParseUnary();
            while (true)
            {
                string? found = Take("*") ? "*" : Take("/") ? "/" : Take("%") ? "%" : null;
                if (found is null)
                {
                    return left;
                }
                left = new Node { kind = NodeKind.Binary, name = found, left = left, right = ParseUnary() };
            }
        }

        private Node ParseUnary()
        {
            if (Take("-"))
            {
                return new Node { kind = NodeKind.Unary, name = "-", left = ParseUnary() };
            }
            return ParsePrimary();
        }

        private Node ParsePrimary()
        {
            SkipSpace();
            if (m_position >= text.Length)
            {
                throw new NarrativeExpressionException("Expression ends unexpectedly.", m_position);
            }
            char current = text[m_position];
            if (current == '(')
            {
                m_position++;
                Node inner = ParseOr();
                if (!Take(")"))
                {
                    throw new NarrativeExpressionException("Missing ')'.", m_position);
                }
                return inner;
            }
            if (current == '"' || current == '\'')
            {
                return new Node { kind = NodeKind.Literal, value = NarrativeValue.From(ReadString(current)) };
            }
            if (char.IsDigit(current) || current == '.')
            {
                int start = m_position;
                while (m_position < text.Length && (char.IsDigit(text[m_position]) || text[m_position] == '.'))
                {
                    m_position++;
                }
                if (!double.TryParse(text.AsSpan(start, m_position - start), NumberStyles.Float, CultureInfo.InvariantCulture, out double number))
                {
                    throw new NarrativeExpressionException("Invalid number.", start);
                }
                if (m_position < text.Length && text[m_position] == '%')
                {
                    int next = m_position + 1;
                    while (next < text.Length && text[next] == ' ')
                    {
                        next++;
                    }
                    if (next >= text.Length || !(char.IsLetterOrDigit(text[next]) || text[next] == '(' || text[next] == '_'))
                    {
                        m_position++;
                        number /= 100.0;
                    }
                }
                return new Node { kind = NodeKind.Literal, value = NarrativeValue.From(number) };
            }
            if (IsIdentifierStart(current))
            {
                int start = m_position;
                while (m_position < text.Length && IsIdentifierPart(text[m_position]))
                {
                    m_position++;
                }
                string name = text[start..m_position];
                if (name is "true" or "True")
                {
                    return new Node { kind = NodeKind.Literal, value = NarrativeValue.From(true) };
                }
                if (name is "false" or "False")
                {
                    return new Node { kind = NodeKind.Literal, value = NarrativeValue.From(false) };
                }
                SkipSpace();
                if (m_position < text.Length && text[m_position] == '(')
                {
                    if (Array.IndexOf(FUNCTIONS, name) < 0)
                    {
                        throw new NarrativeExpressionException($"Unknown function '{name}'.", start);
                    }
                    m_position++;
                    var call = new Node { kind = NodeKind.Call, name = name };
                    if (!Take(")"))
                    {
                        do
                        {
                            call.arguments.Add(ParseOr());
                        }
                        while (Take(","));
                        if (!Take(")"))
                        {
                            throw new NarrativeExpressionException("Missing ')'.", m_position);
                        }
                    }
                    return call;
                }
                if (!variables.Contains(name))
                {
                    variables.Add(name);
                }
                return new Node { kind = NodeKind.Variable, name = name };
            }
            throw new NarrativeExpressionException($"Unexpected '{current}' in expression.", m_position);
        }

        private string ReadString(char quote)
        {
            int start = m_position++;
            var builder = new StringBuilder();
            while (m_position < text.Length && text[m_position] != quote)
            {
                if (text[m_position] == '\\' && m_position + 1 < text.Length)
                {
                    m_position++;
                }
                builder.Append(text[m_position++]);
            }
            if (m_position >= text.Length)
            {
                throw new NarrativeExpressionException("Unterminated text literal.", start);
            }
            m_position++;
            return builder.ToString();
        }

        private char Peek(int ahead = 0) => m_position + ahead < text.Length ? text[m_position + ahead] : '\0';

        private void SkipSpace()
        {
            while (m_position < text.Length && char.IsWhiteSpace(text[m_position]))
            {
                m_position++;
            }
        }

        private bool Take(string token)
        {
            SkipSpace();
            if (string.CompareOrdinal(text, m_position, token, 0, token.Length) != 0)
            {
                return false;
            }
            if ((token == "<" || token == ">") && Peek(1) == '=')
            {
                return false;
            }
            m_position += token.Length;
            return true;
        }

        private bool TakeWord(string word)
        {
            SkipSpace();
            if (string.CompareOrdinal(text, m_position, word, 0, word.Length) != 0)
            {
                return false;
            }
            int end = m_position + word.Length;
            if (end < text.Length && IsIdentifierPart(text[end]))
            {
                return false;
            }
            m_position = end;
            return true;
        }
    }

    internal static bool IsIdentifierStart(char value) => char.IsLetter(value) || value == '_';

    internal static bool IsIdentifierPart(char value) => char.IsLetterOrDigit(value) || value == '_' || value == '.';
}
