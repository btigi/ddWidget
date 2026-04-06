using Windows.ApplicationModel.DataTransfer;

namespace DdWidget.Services;

internal static class ClipboardSta
{
    /// <summary>Clipboard APIs must run on STA; widget provider process is MTA.</summary>
    public static void SetText(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        Exception? err = null;
        var t = new Thread(() =>
        {
            try
            {
                var package = new DataPackage();
                package.SetText(text);
                Clipboard.SetContent(package);
                Clipboard.Flush();
            }
            catch (Exception ex)
            {
                err = ex;
            }
        });
        t.SetApartmentState(ApartmentState.STA);
        t.IsBackground = true;
        t.Start();
        t.Join();

        if (err is not null)
        {
            throw err;
        }
    }
}
