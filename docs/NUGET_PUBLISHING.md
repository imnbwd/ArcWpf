# Publishing ArcWpf to NuGet.org

ArcWpf uses the public NuGet.org registry, not GitHub Packages. Public distribution requires the maintainer to confirm rights to distribute the code and package contents under the declared license.

- Package ID: `ArcWpf`
- Source: `https://api.nuget.org/v3/index.json`
- Package page: https://www.nuget.org/packages/ArcWpf (available after publication/indexing)
- Framework: `net10.0-windows`
- Workflow: `.github/workflows/publish-nuget.yml`
- Triggers: push/merge to main, or manual Run workflow on main
- Version: `0.1.<GITHUB_RUN_NUMBER>` (prefix in workflow); failed runs can leave gaps

## One-time account setup

1. Sign in to https://www.nuget.org/ with the account that will own ArcWpf. Verify the package ID is available or owned by that account before publishing.
2. Open the account menu → Trusted Publishing → add a GitHub Actions policy.
3. Set the owner to the NuGet.org user or organization intended to own the package. Repository Owner: `imnbwd`; Repository: `ArcWpf`; Workflow File: `publish-nuget.yml` (file name only); Environment: leave empty because the workflow does not use an environment.
4. Scope the policy to the exact package ID `ArcWpf`, allowing new package creation and publishing new versions. Save the policy.
5. In GitHub repository Settings → Secrets and variables → Actions → Variables, add `NUGET_USER` with the NuGet.org profile username (not email; not necessarily the GitHub username). No API key secret or PAT is required.
6. Open GitHub Actions → Publish NuGet package → Run workflow → main, or push to main. Check the workflow summary for the actual published version.

Official documentation: https://learn.microsoft.com/en-us/nuget/nuget-org/trusted-publishing

## Quality and authentication

Windows CI on every push/PR remains read-only. The release workflow restores, builds, runs all tests, packs the library, validates package metadata and compiles an independent WPF NuGet consumer against the actual package. Only after these succeed does NuGet/login obtain a one-hour API key via GitHub OIDC (job permission id-token: write). The push uses the temporary key; no key is stored in source control or repository secrets. A job-level main-branch guard prevents manual runs on other branches from publishing.

Versions are immutable. A rerun uses the original version, while a new manual run or push generates a new run number. Duplicate versions fail explicitly. The workflow records the source commit and package URL on success. No GitHub Packages publication occurs.

## Consume from another project

Once NuGet.org lists a released version, use the default public source and pin that exact version. For example, if 0.1.3 is published:

```powershell
dotnet add package ArcWpf --version 0.1.3
```

Or use `PackageReference` and central package management in the consuming project. The example version is not a guarantee of publication. Merge the ArcWpf theme dictionary and configure ThemeManager as described in the main README. No GitHub Packages credentials are needed for local restore or CI. Verify application compatibility before upgrading. Do not use a floating version.

## Troubleshooting

- Missing NUGET_USER: set the repository Actions variable to the NuGet.org profile name.
- Token exchange fails: verify the policy owner, repository, workflow filename and scopes. Ensure it is active and the workflow runs on main.
- Push returns 403: verify the intended account owns the package ID or has permission to create it, and the policy allows the requested operation.
- Package not found immediately after publish: allow NuGet.org validation/indexing and confirm the exact version on the package page before migrating consumers.
- Existing version: do not overwrite; verify the existing package and start a new run if needed.
- Test or smoke build fails: correct the failure; never bypass the release checks.
