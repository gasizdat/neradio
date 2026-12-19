# Design

## Context

Every logo in the app is a `LogoTile`: a square `span.logo` with the initials tile, and the picture
as an `<img>` over it when there is one. The `<img>` fills the span, `inset: 0` at 100% by 100%,
with `object-fit: cover` and a `--surface-2` background. Each spot only sets the span's `--size`:
24 px in the side bar, 28 px in the add-to-group sheet, 40 or 48 px in the player bar, 44 px in
Browse's rows, 48 px on the group cards, 64 px in the name and logo sheet, 72 px on a group's page,
and 200 or 280 px on Now playing. The span's `overflow: hidden` and its border radius round the
corners.

The pictures the user picks are kept whole, at most 512 px on their longer side, and at least 48 px
on their shorter side. The station lists' logos are whatever their URLs serve.

**Goals:** the whole picture in every spot, with nothing cropped or stretched.

**Non-Goals:** a crop the user chooses; a different background per picture; the system's media
controls, which show the logo through Windows' and Android's own players.

## Decisions

### `object-fit: contain` on the one rule

`.logo img` changes from `cover` to `contain`. The `<img>` box stays the full square, so the
picture is scaled to fit inside it, centred, and the box's own background fills the rest. As
`LogoTile` draws every logo, the one rule reaches every spot, and no spot needs a change of its own.

*Alternative:* sizing the `<img>` to the picture's ratio, with `max-width` and `max-height` in a
centred grid cell. It shows the span's background in the bars, but needs the picture's size before
it loads, and gains nothing `contain` doesn't do.

### The bars are `--surface-2`, the `<img>`'s background

The `<img>` keeps its `--surface-2` background, so the bars beside a wide or tall picture are the
same neutral tone as behind a transparent PNG today. A transparent `<img>` would let the initials
tile show through: its colour, and the initials themselves peeking out above and below a wide
picture.

*Alternative:* the tile's own colour in the bars, with the initials hidden while a picture shows.
It colours the bars per station, which the picture may clash with, and needs markup changes for a
look the owner didn't ask for.

## Risks / Trade-offs

- [A long, thin picture is a sliver in a small spot] A picture kept at 640 by 48 px shows 44 by
  about 3 px in Browse's rows. → It's whole, as asked. The 48 px rule still keeps it from the
  initials tile, and Now playing shows it at 280 by 21 px.
- [A station list's wide wordmark shows smaller than before] → It shows whole instead of cut to its
  middle letters, which was worse. Square icons, most of the lists' logos, look as before.
- [Rounded corners] The span rounds its corners, at a radius of 0.22 times the spot's size. A
  picture wider or taller than about 1.79:1 has its corners clear of that curve, so they're not cut.
  A narrower one, such as a 4:3 or 3:2 photo, loses a small curve from each corner: at 280 px, a 3:2
  picture loses about 2 px along its top and bottom and 15 px down its sides. A square picture is
  rounded as now.
