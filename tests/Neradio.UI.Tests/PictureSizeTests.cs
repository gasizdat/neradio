namespace Neradio.UI.Tests;

// The size both platforms keep a picked picture at.
public sealed class PictureSizeTests
{
    [Fact]
    public void LargePicture()
    {
        Assert.Equal((512, 384), PictureSize.Scaled(4000, 3000));
    }

    [Fact]
    public void SmallPicture()
    {
        Assert.Equal((200, 100), PictureSize.Scaled(200, 100));
    }

    [Fact]
    public void PortraitPicture()
    {
        Assert.Equal((384, 512), PictureSize.Scaled(3000, 4000));
    }

    // The shorter side would round to nothing.
    [Fact]
    public void ThinPicture()
    {
        Assert.Equal((512, 1), PictureSize.Scaled(5000, 1));
    }

    // Its shorter side keeps the 48 px it needs to show.
    [Fact]
    public void LongThinPicture()
    {
        Assert.Equal((640, 48), PictureSize.Scaled(1600, 120));
    }

    [Fact]
    public void TallThinPicture()
    {
        Assert.Equal((48, 640), PictureSize.Scaled(120, 1600));
    }

    [Fact]
    public void PictureOfTheLimitsSize()
    {
        Assert.Equal((512, 512), PictureSize.Scaled(512, 512));
    }
}
