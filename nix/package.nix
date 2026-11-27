# FlaUI-MCP cross-built for win-x64 as one self-contained exe, for a Windows VM to carry. deps.json locks NuGet,
# Windows runtime packs included, whose versions follow the SDK's: after changing a package reference or bumping
# nixpkgs, `nix build .#default.fetch-deps && ./result nix/deps.json`
{
  buildDotnetModule,
  dotnetCorePackages,
  lib,
}:
buildDotnetModule {
  pname = "flaui-mcp";
  version = "0.2.1-vm-agent";
  src = lib.fileset.toSource {
    root = ../.;
    fileset = lib.fileset.unions [
      ../src
      ../FlaUI.Mcp.slnx
    ];
  };
  projectFile = "src/FlaUI.Mcp/FlaUI.Mcp.csproj";
  nugetDeps = ./deps.json;
  dotnet-sdk = dotnetCorePackages.sdk_10_0;
  runtimeId = "win-x64";
  selfContainedBuild = true;
  # WinForms targets build on Linux only with this
  dotnetFlags = [ "-p:EnableWindowsTargeting=true" ];
  dotnetInstallFlags = [
    "-p:PublishSingleFile=true"
    "-p:EnableCompressionInSingleFile=true"
    "-p:IncludeNativeLibrariesForSelfExtract=true"
    "-p:DebugType=none"
  ];
  # A Windows exe: nothing to wrap, patch or strip
  executables = [ ];
  dontFixup = true;
  meta = {
    description = "MCP server for Windows desktop automation through UI Automation";
    homepage = "https://github.com/orbit-online/FlaUI-MCP";
    license = lib.licenses.mit;
    platforms = lib.platforms.linux;
  };
}
