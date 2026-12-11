namespace Wtt.Domain.Planning;

/// <summary>
/// The days carried into a year, «Übertrag»: the number typed for it, else the proposal from last year's left — provisional
/// while it may still change once last year's public holidays are stored.
/// </summary>
public sealed record CarryOver(HalfDays Amount, bool Typed, bool Provisional)
{
    public static CarryOver Nothing { get; } = new(HalfDays.Zero, Typed: false, Provisional: false);
}

/// <summary>The carry-over the person typed for a year, replacing the proposal; it lies within ±<see cref="MaxDays"/> days.</summary>
public sealed record CarryOverNumber
{
    public const int MaxDays = 366;

    public static readonly HalfDays Max = new(MaxDays * 2);

    public CarryOverNumber(int year, HalfDays amount)
    {
        if (amount > Max || amount < HalfDays.Zero - Max)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, $"A typed carry-over lies between -{MaxDays} and {MaxDays} days.");
        }

        Year = year;
        Amount = amount;
    }

    public int Year { get; }

    public HalfDays Amount { get; }
}
