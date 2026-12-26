# Test data

Two kinds, one manifest.

- `fixtures/` is in the repo: small files, hand-checked, each listed in `manifest.json` with its
  SHA-256, where it came from and which requirement or validation case it demonstrates.
  `RepoInvariantTests` fails if a fixture is not in the manifest. `.gitattributes` marks them
  `-text`: git never converts their line endings, so the hash holds in every clone and worktree,
  and a fixture that needs CRLF keeps it (the kit's ADR 0014).
- `large` files are outside the repository, in the owner's `E:/Photografie/Astro/code-testdata/PhotoRenamer`
  (`TestData.DefaultLargeDir`), or in the folder `PHOTORENAMER_TESTDATA_LARGE` names: copies of the
  real photos V-001 reads. The manifest lists them with `"location": "large"`. Tests reach them
  through `TestData.Large(name)`, only read them, and return early with a message when they are
  absent. `scripts/check-testdata.ps1` looks in `large/` here unless the variable is set, so it
  reports them absent in the gate; to check their hashes, set the variable to that folder first.

After changing a fixture on purpose:

```bash
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/check-testdata.ps1 -Update
```

Then explain the change in the commit and, if a validation case depends on it, in `docs/validation.md`.
Generating data in the test (a synthetic writer) beats a stored file whenever the generator is
simpler than the file is large.
