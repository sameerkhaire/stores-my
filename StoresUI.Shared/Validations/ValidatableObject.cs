using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using FluentValidation;

namespace StoresUI.Shared.Validations;

public class ValidatableObject<T> : INotifyPropertyChanged, IValidity
{
    private IEnumerable<string> _errors;
    private bool _isValid;
    private T _value;

    public ValidatableObject()
    {
        _isValid = true;
        _errors = [];
    }

    /// <summary>
    /// Gets the list of validation rules applied to the object.
    /// </summary>
    public List<IValidationRule<T>> Validations { get; } = [];

    /// <summary>
    /// Gets the list of validation error messages.
    /// </summary>
    public IEnumerable<string> Errors
    {
        get => _errors;
        private set
        {
            if (Equals(_errors, value)) 
                return;
            
            _errors = value;
            OnPropertyChanged(nameof(Errors));
        }
    }

    public string ErrorMessage { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the value of the object.
    /// </summary>
    public T Value
    {
        get => _value;
        set
        {
            if (EqualityComparer<T>.Default.Equals(_value, value))
                return;

            _value = value;
            OnPropertyChanged(nameof(Value));
        }
    }

    /// <summary>
    /// Gets a value indicating whether the object is valid.
    /// </summary>
    public bool IsValid
    {
        get => _isValid;
        private set
        {
            if (_isValid != value)
            {
                _isValid = value;
                OnPropertyChanged(nameof(IsValid));
            }
        }
    }

    /// <summary>
    /// Validates the current value against all the specified validation rules.
    /// </summary>
    /// <returns><c>true</c> if the value is valid; otherwise, <c>false</c>.</returns>
    public bool ValidateAll()
    {
        Errors = Validations
                     ?.Where(v => !v.Check(Value))
                     ?.Select(v => v.ValidationMessage)
                     ?.ToArray()
                 ?? Enumerable.Empty<string>();

        IsValid = !Errors.Any();

        return IsValid;
    }
    public bool Validate()
    {
        ErrorMessage = string.Empty;
        foreach (var validation in Validations)
        {
            var isNotValid = !validation.Check(Value);
            if (isNotValid)
            {
                ErrorMessage = validation.ValidationMessage;
                break;
            }
        }
        IsValid = string.IsNullOrEmpty(ErrorMessage);

        return IsValid;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}