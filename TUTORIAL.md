# Tutorial: running a macro in the second desktop

This covers the setup from start to finish and the problems we ran into along the way. The example is Natro Macro v1.1.2 in Bee Swarm Simulator, but the first half works for any macro.

- [Set it up](#set-it-up)
- [Let it start by itself](#let-it-start-by-itself)
- [Windows won't accept your password](#windows-wont-accept-your-password)
- [The Windows key and screenshots go to the wrong desktop](#the-windows-key-and-screenshots-go-to-the-wrong-desktop)
- [Everything looks slightly green or yellow](#everything-looks-slightly-green-or-yellow)
- [Other apps open in the second desktop](#other-apps-open-in-the-second-desktop)
- [The macro opens but doesn't start](#the-macro-opens-but-doesnt-start)
- [Natro starts but does nothing ("No BSS Found")](#natro-starts-but-does-nothing-no-bss-found)
- [Natro: "Unable to detect in-game GUI offset"](#natro-unable-to-detect-in-game-gui-offset)
- [Natro keeps resetting](#natro-keeps-resetting)
- [Natro says the graphics quality is wrong](#natro-says-the-graphics-quality-is-wrong)
- [How to find out why a picture doesn't match](#how-to-find-out-why-a-picture-doesnt-match)

## Set it up

On a slower PC you can use `OpenHive-Lite.exe` instead. The steps are the same. The Natro picture fix below has only been tested with the normal version, at 1920 x 1080.

1. Install the [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) (x64).
2. Download `OpenHive.exe` from [Releases](../../releases/latest) and open it.
3. Press **Start** and allow the administrator question. It only appears when second desktops need switching on.
4. Enter your Windows password. A PIN doesn't work here.
5. Open your game in the second desktop, then your macro, and start the macro.

You can now use your own desktop as usual. The macro has its own mouse and keyboard.

To get the window out of the way, click **Shrink to the corner**. **Hide** puts the corner view away too, and your programs keep running. Click OpenHive in the taskbar to bring it back. The first time you hide it, check after a minute that your macro is still working.

## Let it start by itself

This uses Natro Macro as the example. Do steps 1 to 4 once.

1. **Stop Windows asking about the macro file.** Windows warns about downloaded files, and that box would block an automatic start. First check that you downloaded the macro from its official page. Then, in the second desktop, open Natro's `START.bat`. When "Open File - Security Warning" appears, untick **Always ask before opening this file** and click **Run**. If the box appears again for AutoHotkey, do the same there.
2. **Add your programs.** In OpenHive, under **Programs**, click **Add a program** and choose `START.bat`. With Natro, don't add Roblox too: Roblox opens on its home screen, and Natro then thinks you're already in the game. If you've already added it, click **Remove** next to **Roblox Player** under **Programs** and keep **START**.
3. **Check the start key.** OpenHive presses F1 as soon as your macro is ready, or after 30 seconds at most. That's right for Natro. For another macro, click **Show settings**, click the **Macro start key** box and press its key. Raise the number of seconds if your macro needs longer to open.
4. **Set the schedule.** Turn on **Run on a schedule** and pick your hours and days. Leave **Only when I'm away** on if it should wait until your mouse and keyboard haven't been used for 5 minutes.
5. **Before you leave,** press **Start**, join the game in the second desktop and open the macro, but leave the macro stopped. Keep the PC awake and signed in, with OpenHive open.

When the schedule starts, OpenHive presses the key, hides itself and shows a Windows message. Click the message, or OpenHive in the taskbar, to see the corner view. **Expand** brings back the full window and shows "Pressed F1 at" and the time.

Good to know:

- If the second desktop is closed when the schedule starts, OpenHive opens it, hides it and opens your programs. Windows may ask for your password first and wait for you, so step 5 is safer.
- If Roblox is completely closed when Natro starts, Natro opens Bee Swarm by itself. In our test that took 22 seconds. It uses the private server link in its settings, or a public server if there is none. If Roblox is open on its home screen, it doesn't join.
- Windows doesn't pop up messages while Do Not Disturb is on.
- When the schedule ends, OpenHive closes a desktop it opened itself. One you opened stays open.

## Windows won't accept your password

If the password is right but Windows still refuses it, your PC may be set to allow only Windows Hello (PIN, face or fingerprint).

1. Open **Settings > Accounts > Sign-in options**.
2. Turn off the setting that only allows Windows Hello sign-in for Microsoft accounts.
3. Lock your PC with Windows + L.
4. On the sign-in screen, choose **Sign-in options**, then the key icon, and sign in once with your password.
5. Press **Start** in OpenHive again.

If you just changed your Microsoft account password, step 4 matters most: this PC may not know the new password until you've signed in with it once.

## The Windows key and screenshots go to the wrong desktop

Windows key shortcuts always go to your main desktop. In the second desktop, use the mouse: click its own Start button or the folder in its taskbar. If a full-screen game covers the taskbar, leave full screen first (F11 in Roblox).

## Everything looks slightly green or yellow

Windows has a comfort setting called **Screen tint** that colors the whole screen. It's easy to miss, but a macro that looks for exact colors stops working.

1. In the second desktop, open **Settings > Accessibility > Screen tint** and turn it off.
2. Check that **Color filters** and **Night light** are off too.
3. If the color stays, press **Stop** and **Start** in OpenHive.

In our case, white text was captured as (220, 243, 229) with the tint and (247, 255, 249) without it. Natro allows a difference of only 2 to 5 for that text.

## Other apps open in the second desktop

Opening the second desktop signs in to Windows again, so Windows would open your startup apps a second time. OpenHive 1.4 and later hold back the ones for your user account during that sign-in and switch them on again about a minute later. For that minute, Task Manager shows them as disabled.

If an app still opens, it's probably set to start for every user of the PC. You can turn it off in **Task Manager > Startup apps**, but then it won't start with your PC either.

## The macro opens but doesn't start

In versions before 1.4.5, the F1 press sometimes got lost, so Natro Macro opened but never started. Get the newest version first: OpenHive now also sends Natro its own start message, which doesn't use the keyboard. The version is shown at the bottom of the side panel.

If it still doesn't start:

1. Look at the panel in OpenHive. It should say that it's pressing F1 as soon as your macro is ready, and then "Pressed F1 at" and the time.
2. Check **Macro start key** under **Show settings**. It must match your macro's own start key.
3. Close OpenHive with **Stop** or the X, not with Task Manager. Otherwise the second desktop keeps running in the background.

## Natro starts but does nothing ("No BSS Found")

Roblox opens and the game loads, but Natro just waits. Its log says "No BSS Found", or "Failed: Claim Hive Slot". You may also see a strip with Mem, CPU, GPU and Ping across the top of the game.

When this happened to us, two Roblox settings were on. Turning both off fixed it:

- **Performance Stats** is that strip. It covers the part of the game where Natro looks for its pictures. Natro can turn it off by itself, but not while it's still stuck joining the game.
- **Fullscreen** should be off if you have Roblox from the Microsoft Store. Natro lists it as a wrong setting there.

Click inside the game in the second desktop, then:

1. If you see the strip, press **Ctrl+F7** to hide it.
2. If Roblox fills the screen without a title bar, press **F11** to leave full screen.
3. Stop the macro and start it again.

If the keys don't help, change the settings file instead:

1. Close Roblox completely. It can overwrite the file while it's open.
2. Press **Windows+R**, paste `%LOCALAPPDATA%\RobloxPCGDK` and press Enter. If that folder doesn't exist, use `%LOCALAPPDATA%\Roblox`.
3. Make a copy of `GlobalBasicSettings_13.xml`, then open the original in Notepad. The number in the name can be different.
4. Find `PerformanceStatsVisible` and `Fullscreen`, change `true` to `false` on both lines, and save.

Both desktops use the same Roblox settings, so this affects OpenHive and OpenHive Lite in the same way.

## Natro: "Unable to detect in-game GUI offset"

Natro looks for the word "Pollen" at the top of the game. In v1.1.2 its stored picture of that word no longer matches, so this can appear even when your settings are right. The [picture fix](natro-fix) solves it.

The warning also appears if you start Natro while Roblox is on its home screen or still loading, because the word isn't there yet. Either join Bee Swarm and wait until you can see the Pollen counter, or close Roblox completely and let Natro open the game. If you run on a schedule, remove Roblox from OpenHive's program list.

## Natro keeps resetting

After a reset, Natro looks for the blue "To Make Honey, Collect Pollen" box to know it's at your hive. If it can't recognize the text, it can mistake a neighbor's yellow hive for the spawn point, walk away and reset again.

Two things caused this for us, and both had to be fixed:

1. Screen tint was on. See [above](#everything-looks-slightly-green-or-yellow).
2. Natro's pictures of that text were outdated. Install the [picture fix](natro-fix).

Afterwards every reset we saw in the log worked on the first try.

## Natro says the graphics quality is wrong

Natro reads this from Roblox's settings file, and that file can still hold an old value when the game is already at its lowest quality. If you've checked it in the game, you can tell Natro to ignore the message. It wasn't the cause of the problems above.

## How to find out why a picture doesn't match

Useful if a game update breaks things again:

1. Take the screenshot inside the second desktop and save it as PNG. A screenshot of the OpenHive window is a compressed video picture, and its colors are not exact.
2. Don't send it through a chat app, which may compress it.
3. Check the color of some plain white text first. If it's tinted, fix that before anything else.
4. Compare the stored picture with the screenshot pixel by pixel. A few wrong pixels at the letter edges mean the text now looks different.
5. Build the new picture only from pixels that stay the same across several screenshots, then test it on screenshots you didn't use.
6. Keep a copy of the original file.
