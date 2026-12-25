using System.Diagnostics;
using MindAttic.Browser.Contract;
using MindAttic.Components.Electron.Host;

namespace MindAttic.Browser.UiHost;

/// <summary>Writes screenshots into the capture folder, under names made here from the page's site and the time.</summary>
public sealed class ScreenshotFiles(TimeProvider time, ILogger<ScreenshotFiles> logger)
{
    /// <summary>One at a time: a large picture takes a few hundred megabytes while it is cropped.</summary>
    private readonly Lock saving = new();

    /// <summary>Checks and crops the picture and writes it; gives the file's full path.</summary>
    public string Save(string captureFolder, string? url, string pngBase64, CropBox? crop)
    {
        if (pngBase64.Length > (InputLimits.PictureBytes + 2) / 3 * 4)
            throw InputLimits.Invalid("png", $"png is larger than {InputLimits.PictureBytes / 1024 / 1024} MB.");
        lock (saving)
        {
            var picture = Picture(pngBase64, crop);
            var root = Path.GetFullPath(captureFolder);
            var file = Path.GetFullPath(CaptureFiles.NextScreenshot(root, Subject(url), time.GetLocalNow()));
            if (!file.StartsWith(Path.TrimEndingDirectorySeparator(root) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("The screenshot's name leads out of the capture folder.");
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                using var stream = new FileStream(file, FileMode.CreateNew, FileAccess.Write);
                stream.Write(picture);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(ex, "Could not save the screenshot");
                throw new HostMethodException(JsonRpcErrorCodes.Refused, $"Could not save the screenshot: {ex.Message}");
            }
            logger.LogInformation("Saved screenshot {File}", file);
            return file;
        }
    }

    /// <summary>Opens the site's capture folder in Explorer, or the capture folder when the site has none yet.</summary>
    public (string Folder, bool Opened) OpenFolder(string captureFolder, string? url)
    {
        var root = Path.GetFullPath(captureFolder);
        var site = Path.Combine(root, Subject(url));
        var folder = Directory.Exists(site) ? site : root;
        if (!Directory.Exists(folder)) return (folder, false);
        // Quoted by hand: Explorer takes a comma in an unquoted path for the start of an option.
        using var explorer = Process.Start(new ProcessStartInfo("explorer.exe", $"\"{folder}\"") { UseShellExecute = true });
        return (folder, true);
    }

    /// <summary>A page without a site of its own (about:blank) goes under the app's name, as in the WPF Browser.</summary>
    private static string Subject(string? url) =>
        CaptureFiles.Subject(url, new BrowserTarget("", null, null, BrowserSettingsStore.AppBucket));

    private static byte[] Picture(string pngBase64, CropBox? crop)
    {
        try
        {
            var picture = PngPicture.Parse(Convert.FromBase64String(pngBase64));
            if (crop is null) return picture.Crop(new PixelBox(0, 0, picture.Width, picture.Height));
            // Checked as sent, and taken apart, so that a huge number can't wrap round and pass.
            if (crop.X < 0 || crop.Y < 0 || crop.Width <= 0 || crop.Height <= 0
                || crop.Width > picture.Width - crop.X || crop.Height > picture.Height - crop.Y)
                throw InputLimits.Invalid("crop", "crop is not inside the picture.");
            return picture.Crop(new PixelBox((int)crop.X, (int)crop.Y, (int)crop.Width, (int)crop.Height));
        }
        catch (Exception ex) when (ex is FormatException or InvalidDataException)
        {
            throw InputLimits.Invalid("png", ex is FormatException ? "png is not base64." : ex.Message);
        }
    }
}
