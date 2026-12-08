# Steam Deck Controller 0.8.2

This x64 Windows release contains only the Desktop and Handheld controller mappings. Both the
installer and portable ZIP include .NET 10 LTS. Setup also includes the verified ViGEmBus
1.22.0 driver installer so it can enable Handheld mode offline in the same setup. The portable
ZIP requires ViGEmBus to be present already.

Setup can start the controller automatically at Windows sign-in in either Xbox mode or Desktop.
The startup task runs without elevation, even on battery. In Handheld, gamepad input hides the
system pointer and a trackpad touch or click shows it again.

The controller uses Windows HID and input APIs directly, without a third-party DLL or NuGet
runtime dependency. NSIS and zlib are compiled from pinned source.

See [installation](docs/steam-controller.md) and the [button mapping](docs/shortcuts.md).
