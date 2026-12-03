# GitHub Packages releases for ArcWpf

ArcWpf is packaged for **GitHub Packages / NuGet**. Every push to `main` triggers the release workflow, which publishes a package to the repository owner's NuGet feed only after all validation succeeds. Package visibility is controlled in the package's access settings.

- Package ID: `ArcWpf`
- Feed: `https://nuget.pkg.github.com/imnbwd/index.json`
- Framework: `net10.0-windows`
- Release trigger: push/merge to `main` (not PRs, feature branches, or tags)
- Automatic version: `0.1.<GITHUB_RUN_NUMBER>`; the major/minor prefix is maintained in the workflow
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

### `Publish NuGet package`: automatic on main

`.github/workflows/publish-nuget.yml` runs on pushes to `main`, including merged PRs. It resolves an immutable version from the workflow's `VERSION_PREFIX` and GitHub-provided `GITHUB_RUN_NUMBER`, builds and tests the exact pushed commit, packs the library with source commit metadata, and compiles an independent WPF consumer from that package. Publication occurs only after these checks pass.

For example, with prefix `0.1`, workflow run number 1 publishes `0.1.1`, run 2 publishes `0.1.2`. These are examples, not guarantees of the first actual version. Failed runs may leave gaps. A rerun uses the same version, and a new push has a new run number. Different releases are allowed to finish independently; package version ordering is determined by SemVer, not completion time. If a version already exists, publication fails rather than overwriting or silently skipping it. If the workflow is recreated or the prefix is changed, ensure the computed version has not already been published.

Only the final publishing step configures the authenticated GitHub Packages source using the ephemeral `GITHUB_TOKEN`, and passes that same token to `dotnet nuget push --api-key`. Credentials are never committed. The source is removed afterward; the runner is ephemeral. The workflow summary records the version, feed and source commit on success.

GitHub Packages associates the package with the repository specified by its `RepositoryUrl`, subject to account/package access policy. This is not a publication to public nuget.org.

## First automatic release

Merge the workflow change into `main`. No manual tag, API key or local pack/push is required. Check GitHub Actions → **Publish NuGet package** for the actual version and result. After the first successful release, verify package visibility and grant NFlux and other consumers read access under **Manage Actions access**. An existing package may require explicit repository permissions.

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
  <PackageReference Include="ArcWpf" Version="0.1.1" />
</ItemGroup>
```

`0.1.1` is an example; use the exact version shown by a successful publish run. You must also merge `/ArcWpf;component/Themes/Theme.xaml` or `WindowOnly.xaml` into `App.xaml` and set up `ThemeManager`; see the main README's five-minute integration section.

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
- Normal PRs and branch pushes have no `packages: write` permission in the ArcWpf CI workflow. Publishing is limited to pushes to `main`. Protect `main` with required reviews and CI where appropriate; feature branches and PRs cannot publish.
- For predictable costs, review GitHub's **Billing → Budgets and alerts** for Packages storage/download usage and Windows Actions minutes. Do not assume billing caps are preconfigured.
- The package includes its README, the Apache-2.0 license text and SPDX license metadata. This does not change the package's access settings.
- The repository already has Windows runtime tests for the project reference. The package consumer validation additionally tests packing and downstream compilation, but it is not a substitute for manual light/dark, DPI, window chrome, and modal dialog UI verification before a first release.

## Troubleshooting

| Problem | Check |
| --- | --- |
| Publish workflow did not start | Verify the push targeted `main` and Actions are enabled. |
| Version validation fails | Check the numeric major.minor `VERSION_PREFIX`. |
| Package cannot be found from a consumer | Verify the version actually exists, feed URL, package access, and local token credentials. |
| Publish gets 403 | Check the job token has `packages: write`, the push passes `--api-key` with `GITHUB_TOKEN`, and an existing package grants the ArcWpf repository write access under Manage Actions access. Do not commit a token. |
| Consumer CI gets 401/403 | Grant the consuming repo access to this package and set `permissions: packages: read`, or use an authorized PAT (classic) if repository permissions cannot be granted. |
| NuGet package already exists | A rerun retains its original version. Verify the existing package; a new main push produces a new run number. Never overwrite a package. |
| Build passes but local package smoke fails | Check packed DLL/README, framework identifier, NuGet source, and exact PackageReference version. |
| Package shown publicly | Review package visibility/access. Do not assume that source visibility guarantees package visibility. |

Official GitHub references: [Working with the NuGet registry](https://docs.github.com/en/packages/working-with-a-github-packages-registry/working-with-the-nuget-registry), [Configuring a package's access control and visibility](https://docs.github.com/en/packages/learn-github-packages/configuring-a-packages-access-control-and-visibility), [GitHub Actions authentication](https://docs.github.com/en/packages/learn-github-packages/publishing-and-installing-a-package-with-github-actions).
