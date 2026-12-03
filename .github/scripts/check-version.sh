#!/usr/bin/env bash
# Checks the version settings in src/Directory.Build.props against the latest release tag (vX.Y.Z on origin):
#   - PackageValidationBaselineVersion is that release, so pack fails on breaking API changes against it;
#   - VersionPrefix is above it, so local and PR builds don't reuse a published version.
# Before the first release there is nothing to check.
#
# Usage: .github/scripts/check-version.sh [latest-release]   (the argument overrides the tag lookup, for testing)
set -euo pipefail

props="src/Directory.Build.props"

latest="${1:-$(git ls-remote --tags --refs origin 'v*' \
  | sed 's|.*refs/tags/v||' \
  | grep -E '^[0-9]+\.[0-9]+\.[0-9]+$' \
  | sort -V | tail -n 1 || true)}"

if [ -z "$latest" ]; then
  echo "No release yet: nothing to check."
  exit 0
fi

prefix="$(sed -n 's|.*<VersionPrefix>\(.*\)</VersionPrefix>.*|\1|p' "$props")"
baseline="$(sed -n 's|.*<PackageValidationBaselineVersion>\(.*\)</PackageValidationBaselineVersion>.*|\1|p' "$props")"
status=0

if [ "$baseline" != "$latest" ]; then
  echo "::error file=$props::PackageValidationBaselineVersion is '${baseline:-not set}'. Set it to $latest, the latest release, so pack checks the API against it."
  status=1
fi

if [ "$prefix" = "$latest" ] || [ "$(printf '%s\n%s\n' "$prefix" "$latest" | sort -V | tail -n 1)" != "$prefix" ]; then
  echo "::error file=$props::VersionPrefix is '$prefix'. Set it above $latest, the latest release."
  status=1
fi

if [ "$status" -eq 0 ]; then
  echo "Version settings match the latest release $latest (VersionPrefix $prefix, baseline $baseline)."
fi

exit "$status"
