# Privacy

Steam Deck Controller reads the local Steam Deck HID and sends input to Windows and the local
ViGEmBus driver. It does not download dependencies, send diagnostics, open web links, or make
network requests. Setup uses the local driver installer included in the release; it has no
download step. Windows, games, and apps opened by an assigned shortcut have their own network
behavior.

The release includes Microsoft's .NET Desktop Runtime and, in setup only, the original
Nefarius-signed ViGEmBus 1.22.0 installer. The build checks the driver's publisher and SHA-256.
ViGEmBus is an archived kernel driver, not a guarantee of zero risk; leave the driver option
unchecked if you only want Desktop keyboard and mouse mapping. Upstream reports that version
1.22.0 removes the updater.

Developer preparation and CI fetch pinned source, build tooling, and runtime packs. Nothing
fetches those inputs when installing or running the mapper.
