# GitHub Actions workflow

`docs.yml` generates your documentation on every push to `main` and publishes it to GitHub Pages:

1. [GameCI](https://game.ci) runs Unity in batchmode with `-executeMethod EasyDocFX.DocsCommandLine.Generate -collectOnly`,
   which writes `Library/EasyDocFX/`: the manifest, the assemblies it refers to and the build tool.
2. A `dotnet` step builds the site from it, without Unity.
3. The site is uploaded and deployed to GitHub Pages.

To use it, copy `docs.yml` to `.github/workflows/` in your repository, add the Unity license secrets GameCI needs, and
set **Settings > Pages > Source** to **GitHub Actions**. The comments in the file list the options.
