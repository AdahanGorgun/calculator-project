using System;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using HesapMakinesi.Core;

namespace HesapMakinesi.ViewModels;

public sealed class CalculatorViewModel : INotifyPropertyChanged
{
    private readonly ExpressionEvaluator _evaluator = new();

    private string _expression = "";
    private bool _justEvaluated;
    private bool _hasError;
    private double _memory;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Display => string.IsNullOrEmpty(_expression) ? "0" : _expression;

    public string AngleModeLabel => _evaluator.AngleMode == AngleMode.Degrees ? "DEG" : "RAD";

    public string MemoryIndicator => _memory != 0 ? "M" : "";

    public RelayCommand AppendCommand { get; }
    public RelayCommand EqualsCommand { get; }
    public RelayCommand ClearCommand { get; }
    public RelayCommand ClearEntryCommand { get; }
    public RelayCommand BackspaceCommand { get; }
    public RelayCommand ToggleAngleModeCommand { get; }
    public RelayCommand MemoryClearCommand { get; }
    public RelayCommand MemoryRecallCommand { get; }
    public RelayCommand MemoryAddCommand { get; }
    public RelayCommand MemorySubtractCommand { get; }

    public CalculatorViewModel()
    {
        AppendCommand = new RelayCommand(p => Append(p as string ?? ""));
        EqualsCommand = new RelayCommand(_ => EvaluateExpression());
        ClearCommand = new RelayCommand(_ => Clear());
        ClearEntryCommand = new RelayCommand(_ => ClearEntry());
        BackspaceCommand = new RelayCommand(_ => Backspace());
        ToggleAngleModeCommand = new RelayCommand(_ => ToggleAngleMode());
        MemoryClearCommand = new RelayCommand(_ => MemoryClear());
        MemoryRecallCommand = new RelayCommand(_ => MemoryRecall());
        MemoryAddCommand = new RelayCommand(_ => MemoryAdjust(1));
        MemorySubtractCommand = new RelayCommand(_ => MemoryAdjust(-1));
    }

    private static bool IsDigit(string token) => token.Length == 1 && char.IsDigit(token[0]);
    private static bool IsOperator(string token) => token is "+" or "-" or "*" or "/" or "^" or "%";

    private void Append(string token)
    {
        if (string.IsNullOrEmpty(token)) return;

        if (_hasError)
        {
            _expression = "";
            _hasError = false;
        }

        if (_justEvaluated)
        {
            _justEvaluated = false;
            if (IsDigit(token) || token == ".")
                _expression = "";
            else if (!IsOperator(token))
                _expression = "";
        }

        if (token == ".")
        {
            // aynı sayı segmentinde ikinci noktayı engelle
            int i = _expression.Length - 1;
            while (i >= 0 && (char.IsDigit(_expression[i]) || _expression[i] == '.'))
            {
                if (_expression[i] == '.') return;
                i--;
            }
        }

        _expression += token;
        RaiseDisplayChanged();
    }

    private void EvaluateExpression()
    {
        if (string.IsNullOrWhiteSpace(_expression))
            return;

        string toEvaluate = AutoCloseParens(_expression);

        try
        {
            double result = _evaluator.Evaluate(toEvaluate);
            _expression = FormatNumber(result);
            _justEvaluated = true;
            _hasError = false;
        }
        catch (ExpressionException ex)
        {
            _expression = ex.Message;
            _hasError = true;
            _justEvaluated = true;
        }

        RaiseDisplayChanged();
    }

    private static string AutoCloseParens(string expr)
    {
        int open = 0;
        foreach (char c in expr)
        {
            if (c == '(') open++;
            else if (c == ')') open--;
        }
        return open > 0 ? expr + new string(')', open) : expr;
    }

    private static string FormatNumber(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
            throw new ExpressionException("Geçersiz sonuç");

        string text = value.ToString("G12", CultureInfo.InvariantCulture);
        return text;
    }

    private void Clear()
    {
        _expression = "";
        _hasError = false;
        _justEvaluated = false;
        RaiseDisplayChanged();
    }

    private void ClearEntry()
    {
        if (_hasError)
        {
            Clear();
            return;
        }

        int i = _expression.Length - 1;
        while (i >= 0 && (char.IsDigit(_expression[i]) || _expression[i] == '.'))
            i--;

        _expression = _expression[..(i + 1)];
        RaiseDisplayChanged();
    }

    private void Backspace()
    {
        if (_hasError)
        {
            Clear();
            return;
        }

        if (_expression.Length > 0)
        {
            _expression = _expression[..^1];
            RaiseDisplayChanged();
        }
    }

    private void ToggleAngleMode()
    {
        _evaluator.AngleMode = _evaluator.AngleMode == AngleMode.Degrees
            ? AngleMode.Radians
            : AngleMode.Degrees;
        OnPropertyChanged(nameof(AngleModeLabel));
    }

    private void MemoryClear()
    {
        _memory = 0;
        OnPropertyChanged(nameof(MemoryIndicator));
    }

    private void MemoryRecall()
    {
        Append(FormatNumber(_memory));
    }

    private void MemoryAdjust(int sign)
    {
        if (_hasError || string.IsNullOrWhiteSpace(_expression)) return;

        try
        {
            double current = _evaluator.Evaluate(AutoCloseParens(_expression));
            _memory += sign * current;
            OnPropertyChanged(nameof(MemoryIndicator));
        }
        catch (ExpressionException)
        {
            // geçersiz ifade varsa bellek değişmez
        }
    }

    private void RaiseDisplayChanged() => OnPropertyChanged(nameof(Display));

    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
