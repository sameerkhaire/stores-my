namespace Common.Utility.Models.Drawer;

/// <summary>
/// Represents the aggregated data needed to close a drawer, including cash, checks, cards, and source accounts.
/// </summary>
public class CloseDrawerData : IEquatable<CloseDrawerData>
{
    /// <summary>
    /// The cash data for the drawer.
    /// </summary>
    public CashData Cash { get; set; } = new();

    /// <summary>
    /// The list of checks.
    /// </summary>
    public List<CheckData> Checks { get; set; } = new();

    /// <summary>
    /// The list of card transactions to include in the drawer close.
    /// </summary>
    public List<CardData> Cards { get; set; } = new();

    /// <summary>
    /// The list of source account transactions to include in the drawer close.
    /// </summary>
    public List<SourceAccountData> SourceAccounts { get; set; } = new();

    /// <summary>
    /// The total amount of selected checks.
    /// </summary>
    public decimal CheckTotal =>
        Checks.Where(c => c.IsSelected)
            .Sum(c => c.Amount);

    /// <summary>
    /// The total amount of all card transactions.
    /// </summary>
    public decimal CardTotal =>
        Cards.Sum(c => c.Amount);

    /// <summary>
    /// The total amount of all source account transactions.
    /// </summary>
    public decimal SourceAccountTotal =>
        SourceAccounts.Sum(s => s.Amount);

    /// <summary>
    /// Gets the grand total amount (cash + checks + cards + source accounts) for the drawer close.
    /// </summary>
    public decimal GrandTotal =>
        Cash.Amount
        + CheckTotal
        + CardTotal
        + SourceAccountTotal;

    public bool Equals(CloseDrawerData? other)
    {
        if (other is null) return false;
        return Cash.Equals(other.Cash) &&
               Checks.SequenceEqual(other.Checks) &&
               Cards.SequenceEqual(other.Cards) &&
               SourceAccounts.SequenceEqual(other.SourceAccounts) &&
               CheckTotal.Equals(other.CheckTotal) &&
               CardTotal.Equals(other.CardTotal) &&
               SourceAccountTotal.Equals(other.SourceAccountTotal) &&
               GrandTotal.Equals(other.GrandTotal);
    }

    public override bool Equals(object? obj) => Equals(obj as CloseDrawerData);

    public override int GetHashCode() =>
        HashCode.Combine(Cash, Checks, Cards, SourceAccounts, CheckTotal, CardTotal, SourceAccountTotal, GrandTotal);
}

/// <summary>
/// Represents the cash data, including the total amount and denominations.
/// </summary>
public class CashData : IEquatable<CashData>
{
    public decimal Amount { get; set; }

    public IReadOnlyDictionary<Denominations, DenominationEntry> Denominations { get; set; } =
        new Dictionary<Denominations, DenominationEntry>();

    public bool Equals(CashData? other)
    {
        if (other is null) return false;
        return Amount == other.Amount &&
               Denominations.SequenceEqual(other.Denominations);
    }

    public override bool Equals(object? obj) => Equals(obj as CashData);

    public override int GetHashCode() =>
        HashCode.Combine(Amount, Denominations);
}

/// <summary>
/// Represents the data for a card, including card number, card name, and amount.
/// </summary>
public class CardData : IEquatable<CardData>
{
    public string CardNumber { get; set; } = string.Empty;

    public string CardName { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public bool Equals(CardData? other)
    {
        if (other is null) return false;
        return CardNumber == other.CardNumber &&
               CardName == other.CardName &&
               Amount == other.Amount;
    }

    public override bool Equals(object? obj) => Equals(obj as CardData);

    public override int GetHashCode() =>
        HashCode.Combine(CardNumber, CardName, Amount);
}

/// <summary>
/// Represents the data for a source account, including account number, account name, and amount.
/// </summary>
public class SourceAccountData : IEquatable<SourceAccountData>
{
    public string AccountNumber { get; set; } = string.Empty;

    public string AccountName { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public bool Equals(SourceAccountData? other)
    {
        if (other is null) return false;
        return AccountNumber == other.AccountNumber &&
               AccountName == other.AccountName &&
               Amount == other.Amount;
    }

    public override bool Equals(object? obj) => Equals(obj as SourceAccountData);

    public override int GetHashCode() =>
        HashCode.Combine(AccountNumber, AccountName, Amount);
}

/// <summary>
/// Represents the data for a check, including check number, check name, and amount.
/// </summary>
public class CheckData : IEquatable<CheckData>
{
    public string CheckNumber { get; set; } = string.Empty;

    public string CheckName { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public bool IsSelected { get; set; }

    public bool Equals(CheckData? other)
    {
        if (other is null) return false;
        return CheckNumber == other.CheckNumber &&
               CheckName == other.CheckName &&
               Amount == other.Amount;
    }

    public override bool Equals(object? obj) => Equals(obj as CheckData);

    public override int GetHashCode() =>
        HashCode.Combine(CheckNumber, CheckName, Amount);
}