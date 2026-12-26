#!/bin/sh
# tools/blender/run.sh <car> <out dir> <views>
exec "/c/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup -P tools/blender/car.py -- "$@"
