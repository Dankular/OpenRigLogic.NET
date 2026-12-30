#!/bin/sh
# Linux build and smoke test. Needs git, cmake, a C++ compiler and the .NET 8 SDK.
set -e
cd "$(dirname "$0")"
cmake -S native -B build -DCMAKE_BUILD_TYPE=Release "$@"
cmake --build build --parallel 2 --target openriglogic_c make_test_dna
./build/make_test_dna build/test.dna
dotnet build tests/Smoke -c Release -nologo
LD_LIBRARY_PATH="$PWD/build" dotnet tests/Smoke/bin/Release/net8.0/Smoke.dll build/test.dna
