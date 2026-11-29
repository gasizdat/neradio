using Bunit;
using Neradio.Core;

namespace Neradio.UI.Tests;

public sealed class MessagesTests : ScreenContext
{
    private static readonly Uri Stream = new("https://a.example/live");

    public MessagesTests()
    {
        StationList = $$"""{"version": 1, "stations": [{"name": "Jazz Lounge", "streams": ["{{Stream}}"]}]}""";
    }

    // Short messages

    [Fact]
    public void ChangeThatCouldntBeSaved()
    {
        var app = RenderApp();
        var star = app.WaitForElement(".row .star");
        Folder.FailWritesTo = "library.json";

        star.Click();

        var toast = app.WaitForElement(".toast");
        Assert.Equal("The change couldn't be saved.", toast.TextContent);
        Assert.Equal("status", toast.GetAttribute("role"));
        Assert.Empty(Library.Groups.First().Stations);
        Advance(3.9);
        Assert.Single(app.FindAll(".toast"));
        Advance(0.1);
        app.WaitForAssertion(() => Assert.Empty(app.FindAll(".toast")));
    }

    // Screen readers announce a change to a status, but often not a new status.
    [Fact]
    public void StatusIsThereBeforeAMessage()
    {
        var app = RenderApp();

        var status = app.WaitForElement("[role=status]");

        Assert.Equal("", status.TextContent);
        Assert.Empty(app.FindAll(".toast"));
        Messages.Show("Saved");
        app.WaitForAssertion(() => Assert.Equal("Saved", app.Find("[role=status]").TextContent));
        Assert.Single(app.FindAll("[role=status]"));
    }

    // Each message is shown for its own 4 seconds.
    [Fact]
    public void NewMessageReplacesTheOneShown()
    {
        var app = RenderApp();
        Messages.Show("First");
        Advance(3);

        Messages.Show("Second");

        app.WaitForAssertion(() => Assert.Equal("Second", app.Find(".toast").TextContent));
        Advance(2);
        Assert.Equal("Second", app.Find(".toast").TextContent);
        Advance(2);
        app.WaitForAssertion(() => Assert.Empty(app.FindAll(".toast")));
    }

    // An error of another kind, such as a screen's own, isn't a change that couldn't be saved.
    [Fact]
    public void OnlyAFailedSaveIsCaught()
    {
        Assert.Throws<InvalidOperationException>(() => Messages.Save(() => throw new InvalidOperationException()));

        Assert.Null(Messages.Text);
    }

    [Fact]
    public void SavedChange()
    {
        var saved = Messages.Save(() => { });

        Assert.True(saved);
        Assert.Null(Messages.Text);
    }

    [Fact]
    public void FailedSave()
    {
        var saved = Messages.Save(() => throw new SaveFailedException(new IOException()));

        Assert.False(saved);
        Assert.Equal("The change couldn't be saved.", Messages.Text);
    }
}
