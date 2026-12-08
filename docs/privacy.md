# Privacy

Steam Deck Controller reads the local Steam Deck HID and sends input to Windows and ViGEmBus.
It makes no network requests, sends no diagnostics, and opens no web links. Setup uses its
bundled driver installer. Windows, games, and apps opened by shortcuts have their own network
behavior.

ViGEmBus is an archived kernel driver. Skip it for Desktop-only use. Upstream reports that
version 1.22.0 removes the updater. [Release preparation](development.md) and CI fetch pinned
source, tooling, and runtime packs and verify the driver installer before packaging.
