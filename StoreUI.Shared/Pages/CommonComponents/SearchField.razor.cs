using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using System.Timers;
using MudBlazor.Utilities;


namespace StoreUI.Pages.Pages.CommonComponents
{
    public partial class SearchField
    {
        private string _searchText = string.Empty;
        private System.Timers.Timer _debounceTimer;
        private string _pendingSearchText = string.Empty;

        /// <summary>
        /// Gets or sets the search text.
        /// </summary>
        [Parameter]
        public string SearchText
        {
            get => _searchText;
            set
            {
                InitDebounce();
                if (_searchText == value) return;
                _searchText = value;

                // Store the current value to compare after debounce
                _pendingSearchText = value;

                // Reset and restart the debounce timer
                _debounceTimer.Stop();
                _debounceTimer.Start();
            }
        }

        private void InitDebounce()
        {  // Set up the debounce timer
            if(_debounceTimer == null) { 
                _debounceTimer = new System.Timers.Timer(DebounceInterval);
                _debounceTimer.Elapsed += OnDebounceElapsed;
                _debounceTimer.AutoReset = false;
            }
        }

        public void Dispose()
        {
            _debounceTimer?.Dispose();
        }

        /// <summary>
        /// Debounce delay in milliseconds. Default is 300ms.
        /// </summary>
        [Parameter]
        public int DebounceInterval { get; set; } = 500;


        [Parameter]
        public bool IsShowProgressIndicator { get; set; } = false;
        /// <summary>
        /// Event callback for when the search text changes.
        /// </summary>
        [Parameter]
        public EventCallback<string> SearchTextChanged { get; set; }

        /// <summary>
        /// Event callback for when the user presses Enter.
        /// </summary>
        [Parameter]
        public EventCallback<string> OnSearch { get; set; }

        /// <summary>
        /// The placeholder text to display.
        /// </summary>
        [Parameter]
        public string Placeholder { get; set; } = "Search";

        /// <summary>
        /// The variant of the text field.
        /// </summary>
        [Parameter]
        public Variant Variant { get; set; } = Variant.Outlined;

        /// <summary>
        /// The color of the search icon.
        /// </summary>
        [Parameter]
        public Color AdornmentColor { get; set; } = Color.Default;

        /// <summary>
        /// Whether the search field should take up the full width of its container.
        /// </summary>
        [Parameter]
        public bool FullWidth { get; set; } = true;

        /// <summary>
        /// Whether changes are applied immediately.
        /// </summary>
        [Parameter]
        public bool Immediate { get; set; } = true;

        /// <summary>
        /// Whether the search field is disabled.
        /// </summary>
        [Parameter]
        public bool Disabled { get; set; }

        /// <summary>
        /// Additional CSS class for the search field container.
        /// </summary>
        [Parameter]
        public string AdditionalClass { get; set; } = string.Empty;

        /// <summary>
        /// CSS class for the Search field container.
        /// </summary>
        [Parameter]
        public string Class { get; set; } = string.Empty;
        
        /// <summary>
        /// CSS class for the Search text field.
        /// </summary>
        [Parameter]
        public string TextFieldClass { get; set; } = string.Empty;

        /// <summary>
        /// CSS style for the MudTextField.
        /// </summary>
        [Parameter]
        public string Style { get; set; } = string.Empty;

        /// <summary>
        /// Event handler for key up events.
        /// </summary>
        [Parameter]
        public EventCallback<KeyboardEventArgs> OnKeyUp { get; set; }

        /// <summary>
        /// Event handler for key press events.
        /// </summary>
        [Parameter]
        public EventCallback<KeyboardEventArgs> OnKeyPress { get; set; }

        private string ContainerClass =>
            new CssBuilder()
                .AddClass("search-container")
                .AddClass("mb-4")
                .AddClass(Class)
                .ToString();
        
        private string InnerTextFieldClass =>
            new CssBuilder()
                .AddClass("search-field")
                .AddClass(TextFieldClass)
                .ToString();

        /// <summary>
        /// Handles the key press event.
        /// </summary>
        private async Task HandleKeyPress(KeyboardEventArgs args)
        {
            if (args.Key == "Enter")
            {
                await OnSearch.InvokeAsync(SearchText);
            }
        }

        /// <summary>
        /// Clears the search text.
        /// </summary>
        public void ClearSearch()
        {
            SearchText = string.Empty;
            _pendingSearchText = string.Empty;
            _debounceTimer.Stop(); // Stop any pending debounce
            SearchTextChanged.InvokeAsync(string.Empty); // Invoke immediately for clearing
        }

        private void OnDebounceElapsed(object? sender, ElapsedEventArgs e)
        {
            bool isWhiteSpace = !string.IsNullOrEmpty(_pendingSearchText) &&
                                _pendingSearchText.All(char.IsWhiteSpace);
            if (isWhiteSpace)
            {
                return;
            }
            // Invoke the callback on the UI thread
            InvokeAsync(() =>
            {
                _pendingSearchText = _pendingSearchText?.Trim() ?? string.Empty;
                SearchTextChanged.InvokeAsync(_pendingSearchText);
            });
        }
        /*
                protected override void OnInitialized()
                {
                    if (OnKeyPress.HasDelegate == false)
                    {
                        OnKeyPress = EventCallback.Factory.Create<KeyboardEventArgs>(this, HandleKeyPress);
                    }
                }*/
    }
}
