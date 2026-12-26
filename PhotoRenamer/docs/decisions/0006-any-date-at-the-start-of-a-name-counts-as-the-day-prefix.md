# 0006. Any date at the start of a name counts as the day prefix

Date: 2026-12-26
Status: accepted 2026-12-26

## Context

The owner asked that a photo that already has the prefix is not renamed again. With a text as
prefix that has one meaning. With the day there are two: the name starts with the photo's own day,
or with any day. Among the photos measured on 2026-12-26, 56 names started with `yyyyMMdd_`, and in
all 56 that was the photo's own day, so today's files do not tell the two apart.

## Decision

With the day as prefix, a name that starts with any calendar date from 1990 on, written
`yyyyMMdd_`, already has the prefix. With a text, a name that starts with that text and `_`, letter
case ignored, as Windows compares names.

## Alternatives rejected

- **Only the photo's own day.** A photo renamed by hand with the day of the trip, or one whose
  camera clock was corrected later, would become `20260813_20260812_DSC_0142.NEF`.

## Consequences

Running the program twice on a folder changes nothing the second time. A name with a wrong day
stays wrong; correcting it is not this program's work.
