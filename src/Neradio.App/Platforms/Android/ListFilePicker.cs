using Android.Content;
using Android.Provider;
using Neradio.UI;
using Uri = Android.Net.Uri;

namespace Neradio.App;

// The system's document picker and save screen, which need no storage permission. MAUI's FilePicker
// copies a picked file whole into the cache before it returns, so a huge or cloud file would be copied
// before the list's cap applies: the content is opened here, and read as it's capped.
internal sealed class ListFilePicker : IListFilePicker
{
    public async Task<(string Name, Stream Content)?> PickAsync()
    {
        var intent = new Intent(Intent.ActionOpenDocument);
        intent.AddCategory(Intent.CategoryOpenable);
        // Android knows no type for .json.gz.
        intent.SetType("*/*");
        var uri = await MainActivity.StartForResultAsync(intent);
        if (uri is null)
            return null;
        var resolver = Platform.AppContext.ContentResolver!;
        try
        {
            var name = NameOf(resolver, uri);
            var content = resolver.OpenInputStream(uri) ?? throw new IOException("The file can't be opened.");
            var guarded = new ListFileStream(content);
            return (name, guarded);
        }
        catch (Exception e) when (ListFileStream.IsPlatformFailure(e))
        {
            throw new IOException(e.Message, e);
        }
    }

    public async Task<IListTarget?> ChooseTargetAsync(string suggestedName)
    {
        var intent = new Intent(Intent.ActionCreateDocument);
        intent.AddCategory(Intent.CategoryOpenable);
        intent.SetType("application/json");
        intent.PutExtra(Intent.ExtraTitle, suggestedName);
        var uri = await MainActivity.StartForResultAsync(intent);
        if (uri is null)
            return null;
        // The save screen gives a taken name a number, as "name (1).json".
        var resolver = Platform.AppContext.ContentResolver!;
        string name;
        try
        {
            name = NameOf(resolver, uri);
        }
        catch (Exception e) when (ListFileStream.IsPlatformFailure(e))
        {
            name = suggestedName;
        }
        return new CreatedDocument(uri, name);
    }

    private static string NameOf(ContentResolver resolver, Uri uri)
    {
        using var cursor = resolver.Query(uri, [IOpenableColumns.DisplayName], null, null, null);
        var name = cursor?.MoveToFirst() == true ? cursor.GetString(0) : null;
        return name ?? uri.LastPathSegment ?? "";
    }

    // The save screen always makes a new document, even for a name that's taken.
    private sealed class CreatedDocument(Uri uri, string name) : IListTarget
    {
        public string Name => name;

        public bool IsNew => true;

        public async Task WriteAsync(byte[] content)
        {
            var resolver = Platform.AppContext.ContentResolver!;
            try
            {
                await using var stream = resolver.OpenOutputStream(uri, "wt") ?? throw new IOException("The file can't be opened.");
                await stream.WriteAsync(content);
            }
            catch (Exception e) when (ListFileStream.IsPlatformFailure(e))
            {
                throw new IOException(e.Message, e);
            }
        }

        // A document that can't be deleted, as one whose provider doesn't delete, stays: the message
        // already says the export failed.
        public Task DeleteAsync()
        {
            var resolver = Platform.AppContext.ContentResolver!;
            try
            {
                DocumentsContract.DeleteDocument(resolver, uri);
            }
            catch (Exception e) when (ListFileStream.IsPlatformFailure(e))
            {
            }
            return Task.CompletedTask;
        }
    }
}
