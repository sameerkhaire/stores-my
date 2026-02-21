using Microsoft.AspNetCore.Components;
using MudBlazor;
using MudBlazor.Utilities;

namespace StoreUI.Pages.Pages.CommonComponents
{
    public partial class AutoCompleteMultiSelectChipView<T>
    {
        [Parameter] public bool IsRequired { get; set; } = false;
        [Parameter] public string PlaceHolderText { get; set; } = string.Empty;
        [Parameter] public string TitleStyle { get; set; } = string.Empty;
        [Parameter] public List<T> AvailableItems { get; set; } = new();
        [Parameter] public List<T> SelectedValues { get; set; } = new();
        [Parameter] public EventCallback<List<T>> SelectedValuesChanged { get; set; } = new();
        [Parameter] public Func<T, string> DisplayFunc { get; set; } = x => x?.ToString() ?? string.Empty;
        [Parameter] public string Lablevalue { get; set; } = string.Empty;
        [Parameter] public string ErrorText { get; set; } = string.Empty;
        [Parameter] public bool ShowAddAllButton { get; set; } = true;
        [Parameter] public int CompressAfterNumberOfChips { get; set; } = 4;
        [Parameter] public int MaxItemLimit { get; set; } = int.MaxValue;
        [Parameter] public string Class { get; set; } = string.Empty;
        /// <summary>
        /// CSS class for the chip set, adds padding if there are chips.
        /// </summary>
        private string ChipSetStyleClass =>
            new CssBuilder("chip-set")
                .AddClass("pl-2")
                .AddClass("pt-2", SelectedValues.Any())
                .ToString();
        private string FieldClass => 
            new CssBuilder("position-relative")
                .AddClass(Class, !string.IsNullOrEmpty(Class))
            .ToString();
        private bool IsAllSelected { get; set; } = false;
        private T? SelectedItem;
        private MudAutocomplete<T> autocompleteRef;
        private bool showOnlySelected = false;

        private Task<IEnumerable<T>> Search(string value, CancellationToken token)
        {
            if (string.IsNullOrWhiteSpace(value))
                return Task.FromResult(AvailableItems.AsEnumerable());

            var filtered = AvailableItems
                .Where(x => DisplayFunc(x).Contains(value, StringComparison.OrdinalIgnoreCase));

            return Task.FromResult(filtered);
        }

        private void OnItemSelected(T item)
        {
            if (item != null && !SelectedValues.Contains(item))
            {
                SelectedValues.Add(item);
            }

            SelectedItem = default;
        }

        private void RemoveItem(T item)
        {
            SelectedValues.Remove(item); 
            SelectedValuesChanged.InvokeAsync(SelectedValues);
        }

        private void ClearAll()
        {
            SelectedValues.Clear();
            autocompleteRef.FocusAsync();
            autocompleteRef.OpenMenuAsync();
        }

        private void AddAllItems()
        {
            var itemsToAdd = AvailableItems.Except(SelectedValues).ToList();
            SelectedValues.AddRange(itemsToAdd);

            if (autocompleteRef is not null)
            {
                Task.Delay(50);
                autocompleteRef.FocusAsync();
                autocompleteRef.CloseMenuAsync();
            }
        }

        private Task<IEnumerable<T>> GetCurrentSearchFunc(string value, CancellationToken token)
        {
            return showOnlySelected ? SearchSelected(value, token) : Search(value, token);
        }

        private Task<IEnumerable<T>> SearchSelected(string value, CancellationToken token)
        {
            var filtered = SelectedValues
                .Where(x => string.IsNullOrWhiteSpace(value) ||
                            DisplayFunc(x).Contains(value, StringComparison.OrdinalIgnoreCase))
                .ToList();

            return Task.FromResult<IEnumerable<T>>(filtered);
        }

        private void ViewChipSelected()
        {
            showOnlySelected = true;
            autocompleteRef?.FocusAsync();
        }

        private void ToggleSelection(T item, bool isChecked)
        {
            if (isChecked)
            {
                if (!SelectedValues.Contains(item))
                    SelectedValues.Add(item);
            }
            else
            {
                SelectedValues.Remove(item);
            }
            SelectedValuesChanged.InvokeAsync(SelectedValues);
        }

        private void ToggleSelectAll(bool value)
        {
            IsAllSelected = value;

            if (IsAllSelected)
            {
                var itemsToAdd = AvailableItems.Except(SelectedValues).ToList();
                SelectedValues.AddRange(itemsToAdd);

            }
            else
            {
                SelectedValues.Clear();
            }
        }

        private void OnAutocompleteBlur()
        {
            Task.Delay(150).ContinueWith(_ =>
            {
                InvokeAsync(() =>
                {
                    showOnlySelected = false;
                    _ = InvokeAsync(StateHasChanged);
                });
            });
        }

        private string GetLabelClass()
        {
            return IsRequired ? $"required {TitleStyle}" : TitleStyle;
        }
    }
}

