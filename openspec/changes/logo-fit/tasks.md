## 1. The whole picture in every logo spot

- [ ] 1.1 In `src/Neradio.UI/wwwroot/neradio.css`, change `.logo img` from `object-fit: cover` to `object-fit: contain`, keeping its `--surface-2` background, and say in the logos' comment that the picture shows whole.

## 2. Tests

- [ ] 2.1 App test in `Neradio.App.Tests`, on Windows and the phone: give the first station a 600 by 400 picture and a group a 400 by 600 one, each with a coloured band along its edges and another colour inside. In both layouts, take a screenshot clipped to each spot named in the Every spot scenario (CDP `Page.captureScreenshot`) and check with `TestPictures.PixelAt` that the band shows at the picture's edges, on both sides, and the background in the bars. In the desktop layout, the side bar's group too.
- [ ] 2.2 In the same test, a square station-list logo fills its spot in Browse's row: its colour at the spot's edges, no background.
- [ ] 2.3 Run the full suite and the app tests on both platforms, and check the screenshots of each screen by eye.
