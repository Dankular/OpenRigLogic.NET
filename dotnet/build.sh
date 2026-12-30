#!/bin/sh
# Linux build and smoke tests. Needs git, cmake, a C++ compiler and the .NET 8 and 10 SDKs.
set -e
cd "$(dirname "$0")"
cmake -S native -B build -DCMAKE_BUILD_TYPE=Release "$@"
cmake --build build --parallel 2 --target openriglogic_c make_test_dna
./build/make_test_dna build/test.dna
dotnet build tests/Smoke -c Release -nologo
LD_LIBRARY_PATH="$PWD/build" dotnet tests/Smoke/bin/Release/net8.0/Smoke.dll build/test.dna
dotnet build tests/StrideSmoke -c Release -nologo
LD_LIBRARY_PATH="$PWD/build" dotnet tests/StrideSmoke/bin/Release/net10.0/StrideSmoke.dll build/test.dna
