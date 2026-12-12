using Neradio.UI;
using Windows.Storage;
using Windows.Storage.Pickers;

namespace Neradio.App;

internal sealed class ListFilePicker : IListFilePicker
{
    public async Task<(string Name, Stream Content)?> PickAsync()
    {
        // No type filter: a list is .json or .json.gz, and the reader tells them apart.
        var file = await FilePicker.Default.PickAsync();
        if (file is null)
            return null;
        try
        {
            var content = await file.OpenReadAsync();
            var guarded = new ListFileStream(content);
            return (file.FileName, guarded);
        }
        catch (Exception e) when (ListFileStream.IsPlatformFailure(e))
        {
            throw new IOException(e.Message, e);
        }
    }

    // The dialog, as WinRT's pickers do in a desktop app, needs the window it belongs to.
    public async Task<IListTarget?> ChooseTargetAsync(string suggestedName)
    {
        var picker = new FileSavePicker
        {
            SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
            SuggestedFileName = Path.GetFileNameWithoutExtension(suggestedName),
        };
        picker.FileTypeChoices.Add("Station list", [".json"]);
        var window = (Microsoft.UI.Xaml.Window)Application.Current!.Windows[0].Handler!.PlatformView!;
        var handle = WinRT.Interop.WindowNative.GetWindowHandle(window);
        WinRT.Interop.InitializeWithWindow.Initialize(picker, handle);
        var opened = DateTimeOffset.Now;
        var file = await picker.PickSaveFileAsync();
        if (file is null)
            return null;
        // A file the user chose to replace was made before the dialog opened.
        var isNew = file.DateCreated >= opened;
        return new SavedFile(file, isNew);
    }

    private sealed class SavedFile(StorageFile file, bool isNew) : IListTarget
    {
        public bool IsNew => isNew;

        // Emptied first, as a replaced file may be longer than the export.
        public async Task<Stream> OpenWriteAsync()
        {
            try
            {
                var stream = await file.OpenStreamForWriteAsync();
                stream.SetLength(0);
                return new ListFileStream(stream);
            }
            catch (Exception e) when (ListFileStream.IsPlatformFailure(e))
            {
                throw new IOException(e.Message, e);
            }
        }

        // A file that can't be deleted, as one another app holds, stays: the message already says the
        // export failed.
        public async Task DeleteAsync()
        {
            try
            {
                await file.DeleteAsync();
            }
            catch (Exception e) when (ListFileStream.IsPlatformFailure(e))
            {
            }
        }
    }
}
