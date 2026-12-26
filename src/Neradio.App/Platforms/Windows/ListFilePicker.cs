using System.Runtime.InteropServices.WindowsRuntime;
using Neradio.UI;
using Windows.Storage;
using Windows.Storage.Pickers;

namespace Neradio.App;

internal sealed class ListFilePicker : IListFilePicker
{
    public async Task<(string Name, Stream Content)?> PickAsync()
    {
        // No type filter: a list has one of several endings, and the reader goes by the content.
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
        var file = await picker.PickSaveFileAsync();
        if (file is null)
            return null;
        // The dialog makes a new file empty. An empty file the user chose to replace holds nothing to
        // lose, while a creation time would fail: Windows gives a file made just after one of the same
        // name was deleted the deleted one's.
        var properties = await file.GetBasicPropertiesAsync();
        var isNew = properties.Size == 0;
        return new SavedFile(file, isNew);
    }

    private sealed class SavedFile(StorageFile file, bool isNew) : IListTarget
    {
        public string Name => file.Name;

        public bool IsNew => isNew;

        // Through a transaction, which replaces the file only once all of it is written.
        public async Task WriteAsync(byte[] content)
        {
            try
            {
                using var transaction = await file.OpenTransactedWriteAsync();
                transaction.Stream.Size = 0;
                var buffer = content.AsBuffer();
                await transaction.Stream.WriteAsync(buffer);
                await transaction.CommitAsync();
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
