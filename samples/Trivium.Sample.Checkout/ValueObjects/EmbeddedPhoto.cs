namespace Trivium.Sample.Checkout.ValueObjects;

/// <summary>An illustrative photo embedded in the sample assembly.</summary>
internal readonly record struct EmbeddedPhoto
{
    private static EmbeddedPhoto DayPass { get; } = new("pass-shop-day.webp");
    private static EmbeddedPhoto WeekPass { get; } = new("pass-shop-week.webp");
    private static EmbeddedPhoto MonthPass { get; } = new("pass-shop-month.webp");
    internal static EmbeddedPhoto Welcome { get; } = new("pass-shop-welcome.webp");

    internal string FileName { get; }

    private EmbeddedPhoto(string fileName)
    {
        FileName = fileName;
    }

    internal Stream Open()
    {
        const string prefix = "Trivium.Sample.Checkout.Assets.";

        var assembly = typeof(EmbeddedPhoto).Assembly;
        var resourceName = prefix + FileName;
        var photoStream = assembly.GetManifestResourceStream(resourceName);

        return photoStream
            ?? throw new InvalidOperationException($"Embedded sample photo '{resourceName}' was not found.");
    }

    internal static EmbeddedPhoto ResolveForTier(string tierId)
    {
        return tierId switch
        {
            "day" => DayPass,
            "week" => WeekPass,
            "month" => MonthPass,
            _ => throw new InvalidOperationException($"Embedded sample photo for tier '{tierId}' was not found.")
        };
    }
}
