namespace StoreUI.Pages.Services.Inactivity;

/// <summary>
/// Configuration options for the inactivity subsystem.
/// </summary>
public class InactivityOptions
{
    /// <summary>
    /// If false, the inactivity subsystem is disabled and will not start or raise events.
    /// Defaults to <c>true</c>.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// When true the inactivity tracker will attempt to start automatically when
    /// options are applied/changed. Defaults to <c>true</c>.
    /// </summary>
    public bool AutoStart { get; set; } = true;
    
    /// <summary>
    /// When true, activity/inactivity state will be synchronized across browser tabs/windows
    /// Defaults to <c>false</c>.
    /// </summary>
    /// <remarks>
    /// IMPORTANT: Works only in browser environments.
    /// </remarks>
    public bool MultiTabSync { get; set; } = false;

    /// <summary>
    /// The total inactivity duration after which a timeout is raised. Defaults to 15 minutes.
    /// </summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromMinutes(15);

    /// <summary>
    /// How long before <see cref="Timeout"/> the service should raise a <c>Warning</c> event.
    /// Defaults to 1 minute before timeout.
    /// </summary>
    public TimeSpan WarningBeforeTimeout { get; set; } = TimeSpan.FromMinutes(1);
    
    /// <summary>
    /// Debounce interval in milliseconds used by some event sources to avoid flooding activity events.
    /// Defaults to 200 ms.
    /// </summary>
    public int DebounceMs { get; set; } = 250;
    
    /// <summary>
    /// List of DOM event names the JS activity adapter will listen for. Typical defaults include
    /// mouse, keyboard, touch and visibility events.
    /// </summary>
    public string[] Events { get; set; } =
    [
        "mousemove", "mousedown", "keydown", "scroll", "touchstart", "wheel",
        "visibilitychange", "focus"
    ];
}