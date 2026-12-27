#!/bin/sh
# Baut Stockfish 18 (Tag sf_18, unverändert) für Android arm64, statisch, mit 16-KB-Seitenausrichtung
# (Play-Store-Pflicht seit Ende 2025). Ergebnis ersetzt Assets/Plugins/Android/libstockfish.so.
# Voraussetzungen: Git Bash, Unity-NDK (r27c), Internet für Quellcode + Netze.
set -e
NDK="/c/Program Files/Unity/Hub/Editor/6000.2.7f2/Editor/Data/PlaybackEngines/AndroidPlayer/NDK/toolchains/llvm/prebuilt/windows-x86_64/bin"
git clone --depth 1 --branch sf_18 https://github.com/official-stockfish/Stockfish.git sf18
cd sf18/src
for n in nn-c288c895ea92.nnue nn-37f18f62d772.nnue; do
  curl -sSL --fail -o "$n" "https://tests.stockfishchess.org/api/nn/$n"
  [ "$(sha256sum $n | cut -c1-12)" = "$(echo $n | cut -c4-15)" ] || { echo "Prüfsumme falsch: $n"; exit 1; }
done
SHA=$(git rev-parse HEAD | cut -c1-8); DATE=$(git show -s --date=format:'%Y%m%d' --format=%cd HEAD)
"$NDK/clang++.exe" --target=aarch64-linux-android29 -stdlib=libc++ -std=c++17 -O3 -funroll-loops -fno-exceptions \
  -DNDEBUG -DIS_64BIT -DUSE_POPCNT -DUSE_NEON=8 -DUSE_PTHREADS -DARCH=armv8 -DGIT_SHA=$SHA -DGIT_DATE=$DATE \
  -flto=full -static -Wl,-z,max-page-size=16384 -o libstockfish.so \
  benchmark.cpp bitboard.cpp evaluate.cpp main.cpp misc.cpp movegen.cpp movepick.cpp position.cpp search.cpp \
  thread.cpp timeman.cpp tt.cpp uci.cpp ucioption.cpp tune.cpp syzygy/tbprobe.cpp nnue/nnue_accumulator.cpp \
  nnue/nnue_misc.cpp nnue/network.cpp nnue/features/half_ka_v2_hm.cpp nnue/features/full_threats.cpp \
  engine.cpp score.cpp memory.cpp
"$NDK/llvm-strip.exe" libstockfish.so
echo "fertig: $(pwd)/libstockfish.so"
