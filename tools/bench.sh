#!/bin/sh
# tools/bench.sh <track> <quality 0-3> <seconds> <dlss 0-3> [more player args]: runs the build, prints frame times, peak video memory and log errors.
cd "$(dirname "$0")/.."; t=$1 q=$2 s=$3 d=$4; shift 4; out="$(pwd -W)/Temp_ref/bench"; mkdir -p "$out"; rm -f "$out/$t"_*q$q*; base=$(nvidia-smi --query-gpu=memory.used --format=csv,noheader,nounits | tr -d ' \r')
Builds/Overdrive/Overdrive.exe -bench $t -q $q -seconds $s -dlss $d -out "$out" -logFile "$out/player.log" "$@" >/dev/null & p=$!; peak=0; util=0; n=0
while kill -0 $p 2>/dev/null; do set -- $(nvidia-smi --query-gpu=memory.used,utilization.gpu,clocks.gr --format=csv,noheader,nounits | tr -d ',\r'); [ "$1" -gt $peak ] && peak=$1; last="$2% $3 MHz"; sleep 1; n=$((n + 1)); [ $n -gt $((s + 120)) ] && { kill $p; echo TIMEOUT; }; [ $n = 20 ] && mid=$last; done; wait $p; c=$?
grep -h "^BENCH" "$out/player.log" | cut -c1-900; echo "exit $c; gpu MB before $base, peak $peak (game about $((peak - base))); mid-run $mid"; grep -iE "error|exception|warning" "$out/player.log" | grep -viE "^BENCH|crashreport" | sort | uniq -c | head -${ERR:-6} | cut -c1-220
