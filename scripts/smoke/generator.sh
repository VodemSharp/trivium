#!/usr/bin/env bash
# Exercises the generator outside a plain `dotnet build`: the MSBuild design-time command-line pass, a design-time
# compile that runs the generator, generated-file emission, and a published app. Trimmed and AOT publish stay in the M9
# sample validation.
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
project_dir="$repo_root/tests/Trivium.Generators.Smoke"
project="$project_dir/Trivium.Generators.Smoke.csproj"
configuration="${CONFIGURATION:-Release}"
generated="$project_dir/obj/smoke-generated"
assembly="$project_dir/obj/$configuration/net10.0/Trivium.Generators.Smoke.dll"

echo "Restoring the smoke project"
dotnet restore "$project"

echo "Design-time command-line pass"
dotnet msbuild "$project" \
  -t:CoreCompile \
  -p:Configuration="$configuration" \
  -p:DesignTimeBuild=true \
  -p:BuildingProject=false \
  -p:SkipCompilerExecution=true \
  -p:ProvideCommandLineArgs=true \
  -v:minimal

echo "Design-time compile (the generator runs)"
rm -f "$assembly"

dotnet build "$project" \
  -c "$configuration" \
  --nologo \
  -p:DesignTimeBuild=true \
  -p:BuildingProject=false \
  -p:SkipCompilerExecution=false \
  -p:ProvideCommandLineArgs=true \
  -v:minimal

if ! grep -aq "TriviumApplication" "$assembly"; then
  echo "The design-time assembly does not contain the generated application type: $assembly" >&2
  exit 1
fi

echo "Emit the generated files"
rm -rf "$generated"
rm -f "$assembly"

dotnet build "$project" \
  -c "$configuration" \
  --nologo \
  -p:EmitCompilerGeneratedFiles=true \
  -p:CompilerGeneratedFilesOutputPath="$generated" \
  -v:minimal

if [[ -z "$(find "$generated" -name "TriviumApplication.g.cs" -print -quit)" ]]; then
  echo "The generator did not emit TriviumApplication.g.cs under $generated" >&2
  exit 1
fi

echo "Publish"
dotnet publish "$project" -c "$configuration" --nologo -p:PublishTrimmed=false -v:minimal

published="$project_dir/bin/$configuration/net10.0/publish/Trivium.Generators.Smoke.dll"

if [[ ! -f "$published" ]]; then
  echo "The published smoke app is missing: $published" >&2
  exit 1
fi

echo "Run the published app"
dotnet "$published"
