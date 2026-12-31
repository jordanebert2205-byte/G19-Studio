# Code signing policy

Weathered Orchid maintains G19 Studio. Version 1.0.1 is **unsigned**. We have not been approved by SignPath Foundation. A SHA-256 checksum checks file integrity and does not establish the identity of a publisher.

## Responsibilities

- Author and committer, reviewer of external changes, and release approver — [@jordanebert2205-byte](https://github.com/jordanebert2205-byte) (Weathered Orchid).
- External changes require maintainer review, including changes to build scripts and workflows. The project currently has one maintainer. This is not an independent two-person review.
- All contributors with project access must use multi-factor authentication on GitHub and SignPath before participating in signing.

## Release process

1. Review source, dependencies, setup actions and the workflow at the intended commit.
2. Build on a GitHub-hosted Windows runner from that commit. Only G19 Studio binaries built from this repository are candidates for signing. Windows provides WinUSB separately.
3. If accepted, use SignPath origin verification and enforce the G19 Studio product name and matching versions. Sign the application before embedding it in the installer, then sign the final installer. Require manual approval for each release. Never publish a signing key or token.
4. Verify both signatures before labelling a release signed. Publish checksums calculated after the last signing step. Keep unsigned releases clearly labelled.

The proposed provider is [SignPath.io](https://signpath.io/) through [SignPath Foundation](https://signpath.org/). After approval the attribution will read “Free code signing provided by [SignPath.io](https://signpath.io/), certificate by [SignPath Foundation](https://signpath.org/)”.

[Privacy policy](PRIVACY.md) · [Report an issue](https://github.com/jordanebert2205-byte/G19-Studio/issues)
