# Design

## Context

`KnownStations` decides which station an entry is, wherever the app reads stations: within a list, as a list is
added, and for the copies in `library.json`. At a start, the lists' stations are known first, and the copies are
matched to them.

A list with `One` and `Two`, each with an ID, and then `Mine` without one, all with the same primary stream,
gives three stations: `Mine` fits both others equally well, so it matches neither. At the next start, its copy fits
all three, and becomes a fourth.

## Goals / Non-Goals

**Goals:** the copy of a station without an ID finds its station at every start.

**Non-Goals:**

- Two of the user's stations that become one. When `Mine` and `One` are both in the user's data and their list
  is removed, the next start knows only the copies, and can match one to the other, as only one of them has an
  ID. That's a station too few rather than one too many, and it follows from another rule, "Matching by stream
  URL". It needs a change of its own, in how the file is read.

## Decisions

### One more step in the tie-break

Of the known stations with the entry's primary stream, a single one is the match, as now. When there are
several, the one without an ID is. The step needs no look at the entry's own ID: an entry with one is only
compared with stations that have none.

*Alternative:* the name decides. Lists rename stations, and nothing keeps `One` from being called `Mine` too.

*Alternative:* the app gives each station without an ID one of its own. The station-identity change rejected
that: such a station could no longer take the catalog's ID.

*Alternative:* the step also takes a station without an ID that has the entry's primary stream as an alternate.
It would find a station that its list has moved meanwhile. But the entry has more in common with the stations
whose primary stream it is, so that would be a guess.

### At most one station without an ID for each primary stream

An entry without an ID becomes a new station only when no known station without an ID has its primary stream, and
a station never loses its ID. So there's never a second one. It follows that:

- the step can't find two, and the spec needn't say what happens then;
- the copy of a station without an ID finds it, as long as its list has kept its primary stream and given it no ID;
- a station that's known already finds itself. The check for that in `KnownStations.Find`, which #154 added
  as Browse can't open with a station listed twice, has nothing left to do, and goes.

This was tried on a throwaway copy of the code. The cases of #156 pass, and so do the 625 Core tests. In
20,000 random orders of entries with and without IDs on two streams, no two stations without an ID had the same
primary stream, and every station found itself.

## Risks / Trade-offs

- [A list has two different stations without an ID and with the same primary stream] → They become one, as they do
  today when no others have the stream. They'd play the same.
- [Two stations with IDs have the old address of a station that its list has moved since, or the address of one that
  its list has given an ID since] → It still gets a copy, but only one: that copy finds itself at each later start.
- [Two copies left by earlier starts have different names or logos of the user's] → The first one's are kept. The
  other's name is lost at the next save, and its picture at that start, when the app deletes pictures that
  nothing uses.

## Migration Plan

None. The file's format stays. The copies that earlier starts have left match their station as the file is
read, so groups and "Recently played" hold it once, and the next save writes it once.
