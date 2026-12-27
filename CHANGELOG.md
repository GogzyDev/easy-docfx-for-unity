# Changelog

## [1.0.3](https://github.com/GogzyDev/easy-docfx-for-unity/compare/v1.0.2...v1.0.3) (2026-12-27)

### Bug Fixes

* leave out nested types of types that aren't documented ([#4](https://github.com/GogzyDev/easy-docfx-for-unity/issues/4)) ([b7a1940](https://github.com/GogzyDev/easy-docfx-for-unity/commit/b7a1940a876bb92d83bd9fd4fdc6bc2ecfb66616))

## [1.0.2](https://github.com/GogzyDev/easy-docfx-for-unity/compare/v1.0.1...v1.0.2) (2026-12-16)

### Bug Fixes

* move the GitHub Actions sample to unity-builder v6 ([0d3d82c](https://github.com/GogzyDev/easy-docfx-for-unity/commit/0d3d82c2a0088cf57c6e7f63589f2c83e72e0281))

## [1.0.1](https://github.com/GogzyDev/easy-docfx-for-unity/compare/v1.0.0...v1.0.1) (2026-12-15)

### Bug Fixes

* use unity-builder v5 in the GitHub Actions sample ([45e9e7a](https://github.com/GogzyDev/easy-docfx-for-unity/commit/45e9e7a9a76b859361928b8b36e0d0e33fc2b8d6))

## [1.0.0](https://github.com/GogzyDev/easy-docfx-for-unity/compare/v0.1.0...v1.0.0) (2026-12-15)

First stable release. The scripting API (`EasyDocFXGenerator`, `EasyDocFXEvents`, `DocsCommandLine`, `[DocsHelpURL]`
and their types) and the settings format are stable from here: 1.x versions add to them without breaking them. New in
this release: a Getting Started sample, profiles from code, and events that other tools can use to add pages to the site.

### ⚠ BREAKING CHANGES

* pass event arguments as classes and let a handler fail a run

### Features

* add a Getting Started sample ([13f161c](https://github.com/GogzyDev/easy-docfx-for-unity/commit/13f161c34485cdb747cc2ebbde59b52b5031050c))
* add a read-only profile view to EasyDocFXGenerator ([3e77743](https://github.com/GogzyDev/easy-docfx-for-unity/commit/3e77743e4a6930da706ebbf2de135233445541ce))
* hide DocsHelpURL on API pages by default ([b3c1cf3](https://github.com/GogzyDev/easy-docfx-for-unity/commit/b3c1cf306866e0bb731e336ab119a7a3d5dd1b7f))
* let code add profiles and set the active one ([a3d1f8e](https://github.com/GogzyDev/easy-docfx-for-unity/commit/a3d1f8e346a1d16d866ee589f161012b834a5679))
* pass event arguments as classes and let a handler fail a run ([2f60dbc](https://github.com/GogzyDev/easy-docfx-for-unity/commit/2f60dbc7035de1f5437ca91ff8df19320d34ec44))

### Bug Fixes

* move the GitHub Actions sample to unity-builder v6 ([42b29fb](https://github.com/GogzyDev/easy-docfx-for-unity/commit/42b29fbc44792d13c9839c88b9373b33fd50c280))

## [0.1.0](https://github.com/GogzyDev/easy-docfx-for-unity/releases/tag/0.1.0) (2026-12-14)

Initial release: generate DocFX documentation for Unity projects from Project Settings, batchmode, the Unity CLI or CI.
See the [documentation](https://gogzydev.github.io/easy-docfx-for-unity/) for the features.
