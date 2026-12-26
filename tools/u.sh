#!/usr/bin/env bash
# Shorthand for driving this project's open Editor: tools/u.sh <group> <command> [flags]
export UNITY_PROJECT_PATH="$(cd "$(dirname "$0")/.." && pwd -W)"
exec unity command "$@" --caller plugin --skill unity-pipeline
