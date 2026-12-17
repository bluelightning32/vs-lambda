#!/bin/bash
# Runs the unit test suite, forwarding any extra arguments (e.g., --filter ...)
# to `dotnet test`. Works both normally and inside sandboxes with a read-only $HOME.

# Exit immediately if a command fails (-e), if an unset variable is referenced (-u),
# or if any command in a pipeline fails (-o pipefail).
set -euo pipefail

# Resolve the repository root directory containing this script as an absolute path.
# Unlike `readlink -f`, `cd && pwd` keeps the logical path (preserving symlinks
# rather than resolving them to their physical targets) and works on macOS too.
ROOT="$(cd "$(dirname "$0")" && pwd)"

# Find the single .slnx solution file in the repository root so this script can
# be reused across different mod repositories without hardcoding the filename.
# `shopt -s nullglob` makes unmatched globs expand to an empty array instead of
# keeping the literal "*.slnx" pattern as a 1-element array.
shopt -s nullglob
SLNX_FILES=("$ROOT"/*.slnx)
shopt -u nullglob
if [ "${#SLNX_FILES[@]}" -ne 1 ]; then
  echo "Error: expected exactly one .slnx file in $ROOT, found ${#SLNX_FILES[@]}." >&2
  exit 1
fi
SLNX="${SLNX_FILES[0]}"

# Verify that VINTAGE_STORY points to a readable Vintage Story install directory
# before invoking dotnet (avoids hundreds of missing-assembly compiler errors).
if [ -z "${VINTAGE_STORY:-}" ] || [ ! -f "$VINTAGE_STORY/VintagestoryLib.dll" ]; then
  echo "Error: VINTAGE_STORY must point to the Vintage Story install directory containing VintagestoryLib.dll (currently '${VINTAGE_STORY:-}')." >&2
  echo "See readme.md for setup instructions (or grant read access to it if running in a sandbox)." >&2
  exit 1
fi

# Extract every `<Project Path="..." />` from the .slnx file and verify each
# project exists on disk (catches uninitialized git submodules like storytest).
PROJECT_PATHS=()
while IFS= read -r proj_path; do
  PROJECT_PATHS+=("$proj_path")
  if [ ! -f "$ROOT/$proj_path" ]; then
    echo "Error: missing project '$proj_path' referenced by $(basename "$SLNX")." >&2
    echo "If it is a git submodule, run: git submodule update --init --recursive (see readme.md)." >&2
    exit 1
  fi
done < <(sed -n 's/.*<Project[[:space:]]\+Path="\([^"]*\)".*/\1/p' "$SLNX")

# Verify that Rocq (`coqc`) is available before running tests.
# Remove this function and its call if reusing this script for a mod that does
# not require Rocq.
check_coqc() {
  if [ -n "${COQC:-}" ] && [ ! -x "$COQC" ]; then
    echo "Error: this mod requires Rocq (coqc), but COQC is set to '$COQC', which is not an executable file (see readme.md)." >&2
    exit 1
  elif [ -z "${COQC:-}" ] && ! command -v coqc >/dev/null 2>&1; then
    echo "Error: this mod requires Rocq (coqc), but 'coqc' was not found in PATH and COQC is not set (see readme.md)." >&2
    exit 1
  fi
}
check_coqc

if [ ! -w "$HOME" ]; then
  # In a sandbox with a read-only $HOME, dotnet and NuGet fail trying to write
  # files under $HOME:
  #   - ~/.dotnet/*.sentinel (first-use, ASP.NET cert, and toolpath sentinels)
  #   - ~/.dotnet/corefx/Runtime/SharedMemory/ (file-backed lock files that .NET
  #     on Linux uses for named cross-process mutexes such as NuGet-Migrations)
  #   - ~/.nuget/NuGet/NuGet.Config and ~/.local/share/NuGet/Migrations/
  #   - ~/.config/VintagestoryData/Logs/
  # Point HOME to a writable directory inside the gitignored obj/ folder instead.
  DOTNET_HOME="$ROOT/obj/dotnet-home"
  mkdir -p "$DOTNET_HOME"

  # Point NuGet at the existing (read-only) package cache before overriding HOME,
  # so packages do not need to be re-downloaded into DOTNET_HOME.
  # `${VAR:-default}` uses $NUGET_PACKAGES if the caller already set it, and
  # otherwise defaults to "$HOME/.nuget/packages".
  export NUGET_PACKAGES="${NUGET_PACKAGES:-$HOME/.nuget/packages}"

  # Redirect user-home writes (NuGet.Config, SharedMemory mutex files,
  # VintagestoryData/Logs) into the writable DOTNET_HOME directory.
  export HOME="$DOTNET_HOME"

  # Tell the dotnet CLI where to store its own state (e.g., .dotnet/*.sentinel)
  # rather than probing the system user database for the original home directory.
  export DOTNET_CLI_HOME="$DOTNET_HOME"

  # Suppress the "Welcome to .NET!" first-run banner when DOTNET_HOME is fresh.
  export DOTNET_NOLOGO=1

  # --no-restore avoids network access in the sandbox. Stream output directly to
  # the console and capture the exit code so that on failure we can check for
  # missing or outdated NuGet restore state below.
  EXIT_CODE=0
  dotnet test "$SLNX" -c Debug --no-restore --logger:"console;verbosity=detailed" "$@" || EXIT_CODE=$?

  if [ "$EXIT_CODE" -ne 0 ]; then
    # `dotnet test` returns exit code 1 for any failure (test, build, or restore),
    # so inspect the filesystem for common NuGet setup/restore issues:
    #   1. The NuGet package cache directory is missing or empty.
    #   2. Any project in the .slnx file is missing its obj/project.assets.json.
    needs_restore=false
    shopt -s nullglob
    cached_pkgs=("$NUGET_PACKAGES"/*)
    shopt -u nullglob

    if [ ! -d "$NUGET_PACKAGES" ] || [ "${#cached_pkgs[@]}" -eq 0 ]; then
      needs_restore=true
    else
      for proj_path in "${PROJECT_PATHS[@]}"; do
        proj_dir="$(dirname "$ROOT/$proj_path")"
        if [ ! -f "$proj_dir/obj/project.assets.json" ]; then
          needs_restore=true
          break
        fi
      done
    fi

    if [ "$needs_restore" = true ]; then
      echo "" >&2
      echo "Hint: test.sh ran with --no-restore because \$HOME is read-only (sandbox mode)." >&2
      echo "NuGet packages appear to be missing or out of date; run 'dotnet restore' outside the sandbox first." >&2
    fi
  fi
  exit "$EXIT_CODE"
else
  exec dotnet test "$SLNX" -c Debug --logger:"console;verbosity=detailed" "$@"
fi
