# Changelog

All notable changes to this project. Format: [Keep a Changelog](https://keepachangelog.com/en/1.1.0/);
versions follow [SemVer](https://semver.org/). The version number itself lives in `Directory.Build.props`.

## [Unreleased]

### Added

- The window: choose a folder copied from a camera, see every new name, press one button. In front
  of each name goes the day the photo was taken (`20260812_DSC_0142.NEF`) or a text of your own
  (R-001, R-002, R-004 to R-008).
- The day comes from the photo's EXIF; a photo without it gets the date of its file, marked in the
  list as not certain (R-003).
- The `.xmp` files of darktable, Lightroom and Camera Raw are renamed with their photos, both or neither
  (R-009).
- After a rename, a button puts the old names back (R-010).
- The interface in English and Romanian, chosen by `--lang en` or `--lang ro` (R-011).
- A diagnostic log beside the program, with both names of every photo renamed (R-015, R-016).

### Internal

- The project starts from the kit (ADR 0001): the gate, the shared scripts, skills and rules, the
  core library with its version, the licence notice on every source file, the requirements
  and the window's mockup.
