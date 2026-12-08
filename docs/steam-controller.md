# Install and use Steam Deck Controller

Exit and uninstall any older Steam Deck Tools bundle, or remove its portable startup tasks.
Use a separate install folder; setup does not remove the old bundle.

- **Setup:** Leave **ViGEmBus driver** selected for Handheld. Setup bundles the signed
  [ViGEmBus 1.22.0 installer](https://github.com/nefarius/ViGEmBus/releases/tag/v1.22.0).
  If the driver upgrade fails, uninstall the old driver, reboot if prompted, and rerun setup.
  Uninstalling the mapper leaves the shared driver in place. Launch **Steam Deck Controller** from Start.
- **Portable:** Extract the ZIP and run `SteamController.exe`. Install ViGEmBus separately for
  Handheld; the ZIP does not include the driver or register a startup task.

Both Windows x64 builds include the .NET 10 Desktop Runtime. The mapper does not need a
Visual C++ redistributable. Close Steam or other mappers for the first test to avoid duplicate
inputs. Steam settings are not changed.

## Run on startup

Leave **Run on startup (Desktop and Xbox mode)** selected in setup to register a sign-in task.
It runs in the signed-in user's session, even on battery or when signing directly into Xbox mode.
Setup may need administrator access; the mapper runs without elevation, so Windows can block its
keyboard and mouse input in elevated apps. To remove the task, uninstall the mapper or exit it
and rerun setup with **Run on startup** unchecked.

## Xbox mode

Enable **Windows Settings > Gaming > Xbox mode** if available. Enter it from the Xbox app or with
**Win + F11**. At launch and when Windows changes modes, the mapper selects Handheld in Xbox mode
and Desktop otherwise.

Hold **Options** (the hamburger button above the right stick) for one second or use the tray menu
to switch manually, even without Xbox mode detection. The choice resets on restart or when
Windows changes modes.

Windows sees an Xbox 360 controller, not the ROG Xbox Ally's Command Center or Library buttons.
Use **...** to open Game Bar and navigate to the Xbox app's Library. See [button mappings](shortcuts.md).

In Handheld, pressing a gamepad button or tilting a stick from neutral hides the Windows pointer.
Touching or clicking a trackpad, switching to Desktop, disabling the mapper, suspending, or
exiting normally restores it. Games may draw their own cursor. If the pointer stays hidden after
a forced exit, reapply your Windows pointer scheme or sign out and back in.
