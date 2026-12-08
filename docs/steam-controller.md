# Install and use Steam Deck Controller

1. Exit and uninstall any older Steam Deck Tools bundle, or remove its portable folder from your startup tasks.
   Don't install over the old folder: this controller installs separately and does not remove old programs.
2. Run the Windows x64 setup. For Handheld, leave **ViGEmBus driver** selected. Setup includes and
   runs the offline, signed [ViGEmBus 1.22.0 installer](https://github.com/nefarius/ViGEmBus/releases/tag/v1.22.0).
   If the vendor installer reports an upgrade failure, uninstall the older ViGEmBus release, reboot
   if Windows asks, and rerun setup. Uninstalling Steam Deck Controller does not remove the shared driver.
3. Leave **Run on startup (Desktop and Xbox mode)** selected to start it automatically the next
   time you sign in. To start now, launch **Steam Deck Controller** from Start.
   For the portable build, extract the ZIP and run `SteamController.exe`; the ZIP does not install the
   driver or register a startup task. No separate .NET or Visual C++ redistributable is needed by
   the controller app.

## Run on startup

Setup registers a local Task Scheduler task that runs in the signed-in user's session, including
on battery and when Windows signs directly into Xbox mode. Setup may request administrator access
to install it; the controller itself runs without elevation or a UAC prompt. Windows can still
block its keyboard and mouse input in elevated apps.

The profile is picked automatically: Desktop on the desktop and Handheld in Xbox mode. To stop
automatic startup, exit the controller and rerun setup with **Run on startup** unchecked.
Uninstalling also removes the task.

Close Steam or another controller mapper during the first test to avoid duplicate inputs.
The mapper doesn't edit Steam settings.

## Xbox mode

In **Windows Settings > Gaming > Xbox mode**, enable Xbox mode if available. Enter it
from the Xbox app or with **Win + F11**. As long as the mapper is running, it selects Handheld
on entry and Desktop on exit. It also picks up the current Windows mode at launch.

Hold **Options** (the hamburger button above the right stick) for one second to switch manually
between Desktop and Handheld. You can also switch in the tray menu. A manual choice lasts until
you switch again or Windows changes modes; it isn't saved across restarts. On versions of Windows
without Xbox mode detection, switching manually still works.

See the [complete button mapping](shortcuts.md). Windows sees a virtual Xbox 360 controller,
so the ROG Xbox Ally's dedicated Command Center and Library buttons aren't emulated. Use the
Deck's **...** button to open Game Bar and navigate to the Xbox app's Library.

In Handheld, a gamepad press or tilting a stick from neutral hides the standard Windows pointer; touching or
clicking either trackpad shows it again. It is also restored when you switch to Desktop, disable
the mapper, suspend, or exit normally. Games may draw their own cursor. If Windows forcibly
terminates the mapper while the pointer is hidden, reapply your pointer scheme in Windows or
sign out and back in.
