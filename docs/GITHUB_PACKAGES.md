# GitHub Packages releases for ArcWpf

ArcWpf is packaged for **GitHub Packages / NuGet**. The tag-triggered release workflow publishes a package to the repository owner's NuGet feed. Package visibility is controlled in the package's access settings.

- Package ID: `ArcWpf`
- Feed: `https://nuget.pkg.github.com/imnbwd/index.json`
- Framework: `net10.0-windows`
- Release trigger: push a semantic-version tag such as `v0.1.0` or `v0.2.0-preview.1`
- Build and validation: Windows runner, .NET 10, solution Build + Test, NuGet pack + **standalone WPF consumer compile**
- Publish credentials: workflow-scoped `GITHUB_TOKEN` with `packages: write`; no repository secret or personal access token (PAT) is needed for publishing from ArcWpf
- Package visibility: verify actual visibility and access after the first publish

## Workflow boundaries

### `Windows CI`: every PR and push

`.github/workflows/ci.yml` performs all existing solution tests, then creates a local, unpublished `ArcWpf.0.0.0-ci.1.nupkg`. The packaging check:

1. Inspects the archive for `README.md`, `LICENSE`, Apache-2.0 package metadata, the 128 × 128 PNG package icon, and the compiled `net10.0-windows` ArcWpf DLL.
2. Restores `tests/ArcWpf.PackageSmoke/ArcWpf.PackageSmoke.csproj` only from that package folder. This project has a `PackageReference`, not a `ProjectReference`.
3. Compiles a WPF consumer with `ArcWindow`, themed XAML, `FormField`, a read-only DataGrid, and `ArcMessageBox` API use.

No step in this workflow can publish to GitHub Packages; CI permissions are `contents: read` only. The package smoke project is deliberately not added to `ArcWpf.slnx` because it must consume a previously packed NuGet, not library source.

### `Publish NuGet package`: tag only

`.github/workflows/publish-nuget.yml` runs only when a tag beginning with `v` is pushed. Before publishing, it validates:

- A semantic version matching `vX.Y.Z` or `vX.Y.Z-preview.N` (no arbitrary branch labels).
- The tagged commit is already in `main`.
- Windows restore, build, and all tests succeed.
- NuGet pack and the independent WPF consumer smoke build succeed.

Only the final publishing job step configures the authenticated GitHub Packages source using the ephemeral `GITHUB_TOKEN`. Credentials are never committed to a repo file. The source is removed after publishing; the runner itself is ephemeral. Publishing a version again is not skipped silently: package versions are immutable, and duplicates should fail so an operator can investigate.

GitHub Packages automatically associates a new NuGet package with the repository specified by the project's `RepositoryUrl`, subject to the account's package/repository access policy.

## First release — intentionally manual

Once `main` is green, and you decide the package is ready to distribute:

```powershell
git fetch origin
git switch main
git pull --ff-only origin main
git tag v0.1.0
git push origin v0.1.0
```

This creates the tag and triggers a real package publish. Do not run these commands until you want the first actual GitHub Packages version. Subsequent releases use new, never-before-published tags, for example `v0.1.1`. Normal merges to `main` do not auto-increment versions or publish packages.

Afterward, check GitHub Actions → **Publish NuGet package**, then open the package under your account's Packages settings and verify the intended visibility and repository/user access permissions. If the package already existed, do not assume its existing visibility just because the workflow is new.

## Install in a different WPF project

### Windows developer workstation

Create a GitHub personal access token (classic) with `read:packages` and ensure the token's account has permission to the package. NuGet's GitHub registry currently supports PAT (classic) for CLI authentication; fine-grained PATs may not work.

Register the NuGet source for your developer environment (substitute your actual GitHub username and token; keep the token out of source control):

```powershell
dotnet nuget add source "https://nuget.pkg.github.com/imnbwd/index.json" --name imnbwd-github --username YOUR_GITHUB_USERNAME --password YOUR_PAT_CLASSIC
```

On Windows, NuGet can encrypt stored package-source passwords for the current user. Do not commit credentials or `NuGet.Config` files containing tokens. Prefer your organization's credential-management workflow, and be careful about tokens exposed in terminal history.

Then add a `PackageReference` to the new project's `.csproj` using the version that you actually published:

```xml
<ItemGroup>
  <PackageReference Include="ArcWpf" Version="0.1.0" />
</ItemGroup>
```

`0.1.0` is an example until the initial release is pushed. You must also merge `/ArcWpf;component/Themes/Theme.xaml` or `WindowOnly.xaml` into `App.xaml` and set up `ThemeManager`; see the main README's five-minute integration section.

### Consuming from another GitHub Actions repository

GitHub Packages access is controlled per package. After publishing, grant the consuming repository read access under the package's **Manage Actions access** settings. In that repository's workflow, request:

```yaml
permissions:
  contents: read
  packages: read
```

A workflow in an explicitly authorized consuming repository may use its own `GITHUB_TOKEN` to authenticate the NuGet source. For packages associated with different repositories without this permission, a PAT (classic) with the appropriate `read:packages` scope may be required.

### Upgrades and version policy

Package publication and application upgrades are separate. Pin a concrete ArcWpf version in consuming projects and upgrade only after app-level CI passes (manually or via a dependency-update pull request). Avoid floating versions for shared UI packages.

## Security, licensing, and usage limits

- GitHub Packages package consumption is subject to account permissions and package visibility. ArcWpf adopts Apache-2.0; verify rights to relicense any extracted code and preserve required notices before external distribution.
- Normal PRs and branch pushes have no `packages: write` permission in the ArcWpf CI workflow. Publishing is limited to a deliberate tag push on a commit in `main`. Protect `v*` tags using GitHub repository rules if multiple collaborators can create tags.
- For predictable costs, review GitHub's **Billing → Budgets and alerts** for Packages storage/download usage and Windows Actions minutes. Do not assume billing caps are preconfigured.
- The package includes its README, the Apache-2.0 license text and SPDX license metadata. This does not change the package's access settings.
- The repository already has Windows runtime tests for the project reference. The package consumer validation additionally tests packing and downstream compilation, but it is not a substitute for manual light/dark, DPI, window chrome, and modal dialog UI verification before a first release.

## Troubleshooting

| Problem | Check |
| --- | --- |
| Workflow skipped after merge | Expected: the publishing workflow is tag-only, not `main`-push-based. |
| Tag fails validation | Tag must be semver and point to an existing `main` commit. |
| Package cannot be found from a consumer | Verify the version actually exists, feed URL, package access, and local token credentials. |
| Consumer CI gets 401/403 | Grant the consuming repo access to this package and set `permissions: packages: read`, or use an authorized PAT (classic) if repository permissions cannot be granted. |
| NuGet package already exists | Never reuse a version; publish the next version with a new tag. |
| Build passes but local package smoke fails | Check packed DLL/README, framework identifier, NuGet source, and exact PackageReference version. |
| Package shown publicly | Review package visibility/access. Do not assume that source visibility guarantees package visibility. |

Official GitHub references: [Working with the NuGet registry](https://docs.github.com/en/packages/working-with-a-github-packages-registry/working-with-the-nuget-registry), [Configuring a package's access control and visibility](https://docs.github.com/en/packages/learn-github-packages/configuring-a-packages-access-control-and-visibility), [GitHub Actions authentication](https://docs.github.com/en/packages/learn-github-packages/publishing-and-installing-a-package-with-github-actions).
