### Changed

- **Published images**: `latest` follows the highest published version; a fix release of an older series publishes its tag without moving `latest` back. Only a `vX.Y.Z` tag (three numbers, no suffix) pushed by the maintainer publishes images.

### Removed

- **Wiki**: the generated mirror of `docs/` is disabled; the documentation is read in the repository.
