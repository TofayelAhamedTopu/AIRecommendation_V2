#!/usr/bin/env bash
# Builds the complete message for one AI step: the prompt text + all input files, each wrapped in
# <file name="..."> tags. The message is copied to the clipboard (if possible) and saved to
# specs/tools/last-prompt.txt.
#
# Examples:
#   ./specs/tools/make-prompt.sh 01            # clarify   (constitution.md, spec.md)
#   ./specs/tools/make-prompt.sh 04            # plan      (constitution.md, spec.md, plan.md)
#   ./specs/tools/make-prompt.sh 07 T02 src/TempConverter/TemperatureConverter.cs
set -euo pipefail

step="${1:-}"; shift || true
[[ "$step" =~ ^0[1-7]$ ]] || { echo "Usage: make-prompt.sh 01..07 [T<nn>] [extra files]"; exit 1; }

tools="$(cd "$(dirname "$0")" && pwd)"
specs="$(dirname "$tools")"
case "$step" in
  01|02|03) files="constitution.md spec.md" ;;
  04)       files="constitution.md spec.md plan.md" ;;
  05)       files="spec.md plan.md tasks.md" ;;
  06|07)    files="constitution.md spec.md plan.md tasks.md" ;;
esac

prompt_file="$(ls "$specs"/prompts/"$step"-*.md | head -n 1)"
# prompt text = the lines inside the ```text block
prompt="$(awk '/^```text$/{f=1;next} f&&/^```$/{exit} f' "$prompt_file")"

if [[ "$step" == "07" ]]; then
  task="${1:-}"; [[ "$task" =~ ^T[0-9]+$ ]] || { echo "Step 07 needs a task id, e.g.: make-prompt.sh 07 T02"; exit 1; }
  shift
  prompt="${prompt//<Txx>/$task}"
fi

out="$tools/last-prompt.txt"
{
  printf '%s\n\n' "$prompt"
  for f in $files; do
    printf '<file name="specs/%s">\n' "$f"; cat "$specs/$f"; printf '\n</file>\n\n'
  done
  for f in "$@"; do
    [[ -f "$f" ]] || { echo "File not found: $f" >&2; exit 1; }
    printf '<file name="%s">\n' "${f#./}"; cat "$f"; printf '\n</file>\n\n'
  done
} > "$out"

clip="clipboard not available"
if command -v pbcopy >/dev/null; then pbcopy < "$out"; clip="copied to the clipboard"
elif command -v wl-copy >/dev/null; then wl-copy < "$out"; clip="copied to the clipboard"
elif command -v xclip >/dev/null; then xclip -selection clipboard < "$out"; clip="copied to the clipboard"
elif command -v clip.exe >/dev/null; then clip.exe < "$out"; clip="copied to the clipboard"
fi
chars=$(wc -c < "$out")
echo "Prompt $step: $chars characters (~$((chars / 4)) tokens), $clip."
echo "Also saved to $out - paste it as the first message of a NEW conversation."
