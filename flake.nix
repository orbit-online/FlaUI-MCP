{
  description = "FlaUI-MCP cross-built for win-x64 from Linux";

  # Its own nixpkgs, not a consumer's: nix/deps.json pins the Windows runtime packs to this SDK's version
  inputs.nixpkgs.url = "github:NixOS/nixpkgs/nixos-26.05";

  outputs =
    { nixpkgs, ... }:
    {
      packages.x86_64-linux.default =
        nixpkgs.legacyPackages.x86_64-linux.callPackage ./nix/package.nix
          { };
    };
}
