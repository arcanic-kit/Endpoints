#!/usr/bin/env bash
# Merges the Cobertura reports of a test run (every test project, every target framework), writes a Markdown summary
# (to the GitHub job summary on Actions), and fails when coverage drops below the minimums.
#
# Usage: .github/scripts/coverage-report.sh <results-directory>
# Minimums, in percent: COVERAGE_MIN_LINE (default 90) and COVERAGE_MIN_BRANCH (default 80).
# Needs the local tools: dotnet tool restore.
set -euo pipefail

results="${1:?Usage: coverage-report.sh <results-directory>}"
report="$results/report"
min_line="${COVERAGE_MIN_LINE:-90}"
min_branch="${COVERAGE_MIN_BRANCH:-80}"

dotnet tool run reportgenerator -- \
  "-reports:$results/**/*.cobertura*.xml" \
  "-targetdir:$report" \
  "-reporttypes:MarkdownSummaryGithub;JsonSummary" \
  "-verbosity:Warning"

if [ -n "${GITHUB_STEP_SUMMARY:-}" ]; then
  cat "$report/SummaryGithub.md" >> "$GITHUB_STEP_SUMMARY"
fi

read_metric() {
  sed -n "s/.*\"$1\": *\([0-9.]*\).*/\1/p" "$report/Summary.json" | head -n 1
}

line="$(read_metric linecoverage)"
branch="$(read_metric branchcoverage)"
echo "Line coverage: $line% (minimum $min_line%). Branch coverage: $branch% (minimum $min_branch%)."

status=0
if awk -v value="$line" -v min="$min_line" 'BEGIN { exit !(value < min) }'; then
  echo "::error::Line coverage $line% is below the minimum of $min_line%."
  status=1
fi
if awk -v value="$branch" -v min="$min_branch" 'BEGIN { exit !(value < min) }'; then
  echo "::error::Branch coverage $branch% is below the minimum of $min_branch%."
  status=1
fi

exit "$status"
