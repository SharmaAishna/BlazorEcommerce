#!/bin/bash
# Runs the test project after Claude changes a code file, so a mistake shows up at once.
# Claude Code passes the edited file as JSON on standard input.
# Exit code 2 sends the failure back to Claude, which then fixes it before going on.

file=$(python3 -c 'import json,sys; d=json.load(sys.stdin); print(d.get("tool_input",{}).get("file_path",""))')

# Only code changes need the tests: skip notes, settings and other files
case "$file" in
  *.cs|*.razor|*.cshtml|*.csproj) ;;
  *) exit 0 ;;
esac

cd "${CLAUDE_PROJECT_DIR:-$(pwd)}" || exit 0
output=$(dotnet test BlazorEcommerce.Tests --nologo -v quiet 2>&1)
if [ $? -ne 0 ]; then
  echo "Tests failed after changing $file:" >&2
  echo "$output" | grep -E 'error|\[FAIL\]|Failed!|Assert' | head -20 >&2
  exit 2
fi
exit 0
