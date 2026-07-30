using System;
using System.Collections.Generic;
using System.Globalization;

namespace HesapMakinesi.Core;

public enum AngleMode
{
    Degrees,
    Radians
}

public sealed class ExpressionException : Exception
{
    public ExpressionException(string message) : base(message) { }
}

public sealed class ExpressionEvaluator
{
    private enum TokenType
    {
        Number,
        Identifier,
        Plus,
        Minus,
        Star,
        Slash,
        Caret,
        Percent,
        LeftParen,
        RightParen,
        End
    }

    private readonly struct Token
    {
        public readonly TokenType Type;
        public readonly string Text;
        public readonly double Value;

        public Token(TokenType type, string text, double value = 0)
        {
            Type = type;
            Text = text;
            Value = value;
        }
    }

    private static readonly HashSet<string> KnownFunctions = new(StringComparer.OrdinalIgnoreCase)
    {
        "sin", "cos", "tan", "asin", "acos", "atan", "log", "ln", "sqrt", "exp"
    };

    private List<Token> _tokens = new();
    private int _pos;
    public AngleMode AngleMode { get; set; } = AngleMode.Degrees;

    public double Evaluate(string expression)
    {
        if (string.IsNullOrWhiteSpace(expression))
            throw new ExpressionException("Boş ifade");

        _tokens = Tokenize(expression);
        _pos = 0;

        double result = ParseExpression();

        if (Current.Type != TokenType.End)
            throw new ExpressionException($"Beklenmeyen karakter: '{Current.Text}'");

        if (double.IsNaN(result) || double.IsInfinity(result))
            throw new ExpressionException("Geçersiz sonuç");

        return result;
    }

    private List<Token> Tokenize(string expr)
    {
        var tokens = new List<Token>();
        int i = 0;
        while (i < expr.Length)
        {
            char c = expr[i];

            if (char.IsWhiteSpace(c)) { i++; continue; }

            if (char.IsDigit(c) || c == '.')
            {
                int start = i;
                while (i < expr.Length && (char.IsDigit(expr[i]) || expr[i] == '.'))
                    i++;
                string numText = expr.Substring(start, i - start);
                if (!double.TryParse(numText, NumberStyles.Float, CultureInfo.InvariantCulture, out double num))
                    throw new ExpressionException($"Geçersiz sayı: '{numText}'");
                tokens.Add(new Token(TokenType.Number, numText, num));
                continue;
            }

            if (char.IsLetter(c) || c == 'π')
            {
                int start = i;
                while (i < expr.Length && char.IsLetter(expr[i]))
                    i++;
                string ident = expr.Substring(start, i - start);
                tokens.Add(new Token(TokenType.Identifier, ident));
                continue;
            }

            switch (c)
            {
                case '+': tokens.Add(new Token(TokenType.Plus, "+")); i++; break;
                case '-': tokens.Add(new Token(TokenType.Minus, "-")); i++; break;
                case '*': case '×': tokens.Add(new Token(TokenType.Star, "*")); i++; break;
                case '/': case '÷': tokens.Add(new Token(TokenType.Slash, "/")); i++; break;
                case '^': tokens.Add(new Token(TokenType.Caret, "^")); i++; break;
                case '%': tokens.Add(new Token(TokenType.Percent, "%")); i++; break;
                case '(': tokens.Add(new Token(TokenType.LeftParen, "(")); i++; break;
                case ')': tokens.Add(new Token(TokenType.RightParen, ")")); i++; break;
                default:
                    throw new ExpressionException($"Tanınmayan karakter: '{c}'");
            }
        }
        tokens.Add(new Token(TokenType.End, ""));
        return tokens;
    }

    private Token Current => _tokens[_pos];

    private Token Advance()
    {
        Token t = _tokens[_pos];
        if (_pos < _tokens.Count - 1) _pos++;
        return t;
    }

    // Expression -> Term ((+|-) Term)*
    private double ParseExpression()
    {
        double value = ParseTerm();
        while (Current.Type is TokenType.Plus or TokenType.Minus)
        {
            var op = Advance();
            double rhs = ParseTerm();
            value = op.Type == TokenType.Plus ? value + rhs : value - rhs;
        }
        return value;
    }

    // Term -> Power ((*|/|%) Power)*
    private double ParseTerm()
    {
        double value = ParsePower();
        while (Current.Type is TokenType.Star or TokenType.Slash or TokenType.Percent)
        {
            var op = Advance();
            double rhs = ParsePower();
            if (op.Type == TokenType.Star) value *= rhs;
            else if (op.Type == TokenType.Slash)
            {
                if (rhs == 0) throw new ExpressionException("Sıfıra bölme hatası");
                value /= rhs;
            }
            else value %= rhs;
        }
        return value;
    }

    // Power -> Unary (^ Power)?  (sağa birleşimli)
    private double ParsePower()
    {
        double value = ParseUnary();
        if (Current.Type == TokenType.Caret)
        {
            Advance();
            double exponent = ParsePower();
            value = Math.Pow(value, exponent);
        }
        return value;
    }

    // Unary -> ('-'|'+') Unary | Primary
    private double ParseUnary()
    {
        if (Current.Type == TokenType.Minus)
        {
            Advance();
            return -ParseUnary();
        }
        if (Current.Type == TokenType.Plus)
        {
            Advance();
            return ParseUnary();
        }
        return ParsePrimary();
    }

    // Primary -> Number | '(' Expression ')' | Identifier ['(' Expression ')']
    private double ParsePrimary()
    {
        var token = Current;

        if (token.Type == TokenType.Number)
        {
            Advance();
            return token.Value;
        }

        if (token.Type == TokenType.LeftParen)
        {
            Advance();
            double value = ParseExpression();
            Expect(TokenType.RightParen, ")");
            return value;
        }

        if (token.Type == TokenType.Identifier)
        {
            Advance();
            string name = token.Text;

            if (KnownFunctions.Contains(name))
            {
                Expect(TokenType.LeftParen, "(");
                double arg = ParseExpression();
                Expect(TokenType.RightParen, ")");
                return ApplyFunction(name, arg);
            }

            return name.ToLowerInvariant() switch
            {
                "pi" => Math.PI,
                "e" => Math.E,
                _ => throw new ExpressionException($"Bilinmeyen tanımlayıcı: '{name}'")
            };
        }

        if (token.Type == TokenType.End)
            throw new ExpressionException("İfade eksik");

        throw new ExpressionException($"Beklenmeyen karakter: '{token.Text}'");
    }

    private void Expect(TokenType type, string display)
    {
        if (Current.Type != type)
            throw new ExpressionException($"'{display}' bekleniyordu");
        Advance();
    }

    private double ApplyFunction(string name, double arg)
    {
        double angleArg = AngleMode == AngleMode.Degrees ? arg * Math.PI / 180.0 : arg;

        switch (name.ToLowerInvariant())
        {
            case "sin": return Math.Sin(angleArg);
            case "cos": return Math.Cos(angleArg);
            case "tan": return Math.Tan(angleArg);
            case "asin":
                RequireRange(arg, -1, 1, "asin");
                return ToDisplayAngle(Math.Asin(arg));
            case "acos":
                RequireRange(arg, -1, 1, "acos");
                return ToDisplayAngle(Math.Acos(arg));
            case "atan": return ToDisplayAngle(Math.Atan(arg));
            case "log":
                if (arg <= 0) throw new ExpressionException("log yalnızca pozitif sayılar için tanımlıdır");
                return Math.Log10(arg);
            case "ln":
                if (arg <= 0) throw new ExpressionException("ln yalnızca pozitif sayılar için tanımlıdır");
                return Math.Log(arg);
            case "sqrt":
                if (arg < 0) throw new ExpressionException("Negatif sayının karekökü alınamaz");
                return Math.Sqrt(arg);
            case "exp": return Math.Exp(arg);
            default:
                throw new ExpressionException($"Bilinmeyen fonksiyon: '{name}'");
        }
    }

    private double ToDisplayAngle(double radians) =>
        AngleMode == AngleMode.Degrees ? radians * 180.0 / Math.PI : radians;

    private static void RequireRange(double value, double min, double max, string fn)
    {
        if (value < min || value > max)
            throw new ExpressionException($"{fn} için değer [{min}, {max}] aralığında olmalı");
    }
}
