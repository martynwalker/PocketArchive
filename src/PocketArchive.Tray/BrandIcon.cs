namespace PocketArchive.Tray;

internal static class BrandIcon
{
    public static Icon CreateTrayIcon()
    {
        using var stream = typeof(BrandIcon).Assembly.GetManifestResourceStream("PocketArchive.PA.ico")
            ?? throw new InvalidOperationException("PA icon resource is missing.");
        using var icon = new Icon(stream, 32, 32);
        return (Icon)icon.Clone();
    }
}
