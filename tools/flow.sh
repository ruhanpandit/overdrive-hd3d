#!/bin/sh
# tools/flow.sh <keys|pad>: plays the built game from start page to Quit with one simulated device. Prints each step; pictures go to Temp_ref/flow.
cd "$(dirname "$0")/.."; out="$(pwd -W)/Temp_ref/flow"; mkdir -p "$out"; rm -f "$out/$1"_*; Builds/Overdrive/Overdrive.exe -flow $1 -freshsave -out "$out" -logFile "$out/$1_player.log" >/dev/null & p=$!; n=0
while kill -0 $p 2>/dev/null; do sleep 2; n=$((n + 2)); [ $n -gt ${LIMIT:-560} ] && { kill $p; echo TIMEOUT; }; done; wait $p; echo "exit $?"; grep -h "^FLOW" "$out/$1_player.log"; grep -iE "exception|error" "$out/$1_player.log" | grep -v "^FLOW" | sort | uniq -c | head -5 | cut -c1-250
