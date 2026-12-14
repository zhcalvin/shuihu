#!/usr/bin/env bash
# Renders the promo video: the music cue (MusicSynth --trailer), then the cut described by trailer.json.
# Needs the recorded takes in Artifacts/trailer/raw (tools/Trailer/capture/TrailerCapture.cs) and the
# AI stills listed in trailer.json (tools/tripo/prompts/trailer_*.txt). Output: Artifacts/trailer/out.
set -euo pipefail
root="$(cd "$(dirname "$0")/../.." && pwd)"
dotnet run -c Release --project "$root/tools/MusicSynth" -- --trailer "$root/Artifacts/trailer/music"
dotnet run -c Release --project "$root/tools/Trailer" -- "$root/tools/Trailer/trailer.json"
ls -la "$root/Artifacts/trailer/out"
# App Store app previews (needs Artifacts/appstore/video_iphone and video_ipad from the "store" capture plan).
if [ -d "$root/Artifacts/appstore/video_ipad" ]; then
  dotnet run -c Release --project "$root/tools/Trailer" -- "$root/tools/Trailer/appstore-preview.json"
  ls -la "$root/Artifacts/appstore/out"
fi
