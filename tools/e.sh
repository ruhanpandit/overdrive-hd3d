#!/bin/sh
# tools/e.sh <timeout s> '<C# statements>': run code in the Editor. Prints the result, or the first lines of the error.
cd "$(dirname "$0")/.."; r=$(tools/u.sh script eval --timeout "$1" --code "$2" 2>&1); case "$r" in *"  at "*) echo "ERROR $(echo "$r" | grep -v '^  at Unity.Pipeline\|^  at System\|^$' | head -5 | cut -c1-300)"; exit 1;; *) echo "$r" | tail -1 | cut -c1-600;; esac
