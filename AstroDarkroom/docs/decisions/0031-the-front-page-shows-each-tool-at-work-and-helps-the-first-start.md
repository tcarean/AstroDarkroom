# 0031. The front page shows each tool at work and helps the first start

Date: 2026-11-30
Status: accepted 2026-11-30

## Context

On 2026-11-22 the owner asked how people make a free, open-source program known, without paying
for it. The answer was that a visitor decides in a few seconds, from the first screen of the
repository's page, and that most of them arrive from a forum post or a search. Read with that
eye, the front page (ADRs 0008 and 0021) had four gaps: its first screen did not say that the
tools work beside Siril, the program most of its readers use; its only picture was the launcher,
a list of buttons, and no tool showed a result; it said that SmartScreen asks before the first
start but not what to press, the moment where most first-time users give up; and it asked for
the `log` folder when reporting a problem without saying where to report it. The owner approved
all four changes proposed in chat, with their wording and the choice of screenshots.

## Decision

- The first paragraph of "What is Astro Darkroom" says that the suite works beside Siril: it
  opens a night's folder laid out the way Siril lays it out, and the files Siril writes.
- Each tool's section shows one screenshot of a result, between its paragraph and the link to its
  manual: DarksCheck's Summary tab, FlatCheck's Structure tab, LightsCheck's Rejected tab,
  ImageVisualCompare's window, CopyWcs's window and AstroPhotoAnalyzer's Soft proof tab with a
  comparison. Each is the wiki's own file, embedded by its raw.githubusercontent.com address, as
  the launcher's screenshot is (ADR 0021), and its alternative text says what it shows.
- "Download" names SmartScreen's two steps, **More info** then **Run anyway**, and says that the
  hash is what tells the file is the published one.
- "Download" links the repository's Issues page as the place to report a problem with the `log`
  folder attached.
- Beside the page, the repository's About fields on GitHub, which the owner sets by hand: a
  description that names the whole suite, free and for Windows, beside Siril; topics for the
  frames, the formats and the platform; the wiki as the website. They are not in the repository.
- The repository's social preview, the picture GitHub shows when its link is shared, is
  `Icon/social-preview.png`, 1280 x 640, drawn by `Icon/make_social_preview.py` and uploaded by
  the owner in the repository's settings. It shows the suite's name and icon, the front page's
  motto, the six tools with their icons, "Free and open source · Windows" and "Works beside
  Siril", and the wiki's screenshot of the launcher. It carries no version of its own. At the
  owner's word it does not name the two languages.

## Alternatives rejected

- **Copies of the screenshots in the repository.** Two copies of each picture, and the front
  page's would go stale when the wiki's is replaced (ADR 0021).
- **One picture for the whole suite, a collage.** One more file to keep in step, and the reader
  looking at one tool's section would not see that tool.
- **New screenshots taken for the front page.** The wiki's already show each tool's main result,
  and they are the ones the manuals explain.

## Consequences

- The front page shows seven of the wiki's pictures: a new screenshot under the same name in the
  wiki changes the front page too, and a renamed or moved one breaks it (the wiki's paths are
  case-sensitive, `img/LightCheck/` without an s).
- The screenshots show the windows as they were taken, with the folder of a test night and, in
  DarksCheck's, the camera that took the frames. ADR 0020 governs the page's text, and the
  alternative texts name neither; the manuals already show the same pictures.
- The SmartScreen sentence changes if the executables are ever signed.
- The social preview is drawn from the wiki's screenshot of the launcher, which shows the
  version it was taken on. When that screenshot or an icon changes, the script runs again and
  the owner uploads the new picture; GitHub does not read it from the repository.
