namespace Common.Utility.Models.Drawer;

/// <summary>
/// Represents different currency denominations in cents.
/// The integer values correspond to their cent values (e.g., 100 = $1.00).
/// </summary>
public enum Denominations
{
    /// <summary> Represents a 1-cent coin (1¢). </summary>
    OneCent,

    /// <summary> Represents a 5-cent coin (5¢). </summary>
    FiveCents,

    /// <summary> Represents a 10-cent coin (10¢). </summary>
    TenCents,

    /// <summary> Represents a 25-cent coin (25¢). </summary>
    TwentyFiveCents,

    /// <summary> Represents a 50-cent coin (50¢). </summary>
    FiftyCents,

    /// <summary> Represents a 100-cent coin (100¢). </summary>
    OneHundredCents,

    /// <summary> Represents a 1-dollar note ($1.00). </summary>
    OneDollar,

    /// <summary> Represents a 2-dollar note ($2.00). </summary>
    TwoDollars,

    /// <summary> Represents a 5-dollar note ($5.00). </summary>
    FiveDollars,

    /// <summary> Represents a 10-dollar note ($10.00). </summary>
    TenDollars,

    /// <summary> Represents a 20-dollar note ($20.00). </summary>
    TwentyDollars,

    /// <summary> Represents a 50-dollar note ($50.00). </summary>
    FiftyDollars,

    /// <summary> Represents a 100-dollar note ($100.00). </summary>
    OneHundredDollars
}

public static class DenominationsExtensions
{
    private static readonly Dictionary<Denominations, int> CentValues = new()
    {
        [Denominations.OneCent] = 1,
        [Denominations.FiveCents] = 5,
        [Denominations.TenCents] = 10,
        [Denominations.TwentyFiveCents] = 25,
        [Denominations.FiftyCents] = 50,
        [Denominations.OneHundredCents] = 100,
        [Denominations.OneDollar] = 100,
        [Denominations.TwoDollars] = 200,
        [Denominations.FiveDollars] = 500,
        [Denominations.TenDollars] = 1000,
        [Denominations.TwentyDollars] = 2000,
        [Denominations.FiftyDollars] = 5000,
        [Denominations.OneHundredDollars] = 10000
    };

    public static int GetCentValue(this Denominations denomination)
        => CentValues[denomination];


    /// <summary>
    /// Converts a denomination to its display-friendly string format.
    /// </summary>
    /// <param name="denomination">The denomination to format.</param>
    /// <returns>A string representation of the denomination (e.g., "25¢", "$1.00").</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown if the denomination is not recognized.
    /// </exception>
    public static string ToDisplayString(this Denominations denomination)
    {
        return denomination switch
        {
            Denominations.OneCent => "1¢",
            Denominations.FiveCents => "5¢",
            Denominations.TenCents => "10¢",
            Denominations.TwentyFiveCents => "25¢",
            Denominations.FiftyCents => "50¢",
            Denominations.OneHundredCents => "100¢",
            Denominations.OneDollar => "$1.00",
            Denominations.TwoDollars => "$2.00",
            Denominations.FiveDollars => "$5.00",
            Denominations.TenDollars => "$10.00",
            Denominations.TwentyDollars => "$20.00",
            Denominations.FiftyDollars => "$50.00",
            Denominations.OneHundredDollars => "$100.00",
            _ => throw new ArgumentOutOfRangeException(nameof(denomination), "Unknown denomination")
        };
    }


    /// <summary>
    /// Converts a denomination to its API-friendly string format without currency symbols.
    /// </summary>
    /// <param name="denomination">The denomination to format.</param>
    /// <returns>A decimal string representation of the denomination (e.g., ".01", "1", "100").</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown if the denomination is not recognized.
    /// </exception>
    public static string ToApiString(this Denominations denomination)
    {
        return denomination switch
        {
            Denominations.OneCent => ".01",
            Denominations.FiveCents => ".05",
            Denominations.TenCents => ".10",
            Denominations.TwentyFiveCents => ".25",
            Denominations.FiftyCents => ".50",
            Denominations.OneHundredCents => ".100",
            Denominations.OneDollar => "1",
            Denominations.TwoDollars => "2",
            Denominations.FiveDollars => "5",
            Denominations.TenDollars => "10",
            Denominations.TwentyDollars => "20",
            Denominations.FiftyDollars => "50",
            Denominations.OneHundredDollars => "100",
            _ => throw new ArgumentOutOfRangeException(nameof(denomination), "Unknown denomination")
        };
    }
}