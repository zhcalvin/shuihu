#!/usr/bin/env bash
# Renders the soundtrack (tools/MusicSynth/Songs) and encodes it into the Unity project as OGG Vorbis.
# WAVs and spectrograms for checking go to Artifacts/music (not in git).
set -euo pipefail
root="$(cd "$(dirname "$0")/../.." && pwd)"
wav_dir="$root/Artifacts/music"
out_dir="$root/ShuihuFighter/Assets/_Shuihu/Resources/Music"
mkdir -p "$wav_dir" "$out_dir"
dotnet run -c Release --project "$root/tools/MusicSynth" -- "$wav_dir"
for wav in "$wav_dir"/*.wav; do
  id="$(basename "$wav" .wav)"
  ffmpeg -loglevel error -y -i "$wav" -c:a libvorbis -q:a 5 "$out_dir/$id.ogg"
  ffmpeg -loglevel error -y -i "$wav" -lavfi "showspectrumpic=s=1600x512:legend=1:scale=log" "$wav_dir/$id.png"
done
ls -la "$out_dir"
