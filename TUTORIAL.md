# Tutorial: running a macro in the second desktop

This covers the setup from start to finish and the problems we ran into along the way. The example is Natro Macro v1.1.2 in Bee Swarm Simulator, but the first half works for any macro.

- [Set it up](#set-it-up)
- [Let it start by itself](#let-it-start-by-itself)
- [Windows won't accept your password](#windows-wont-accept-your-password)
- [The Windows key and screenshots go to the wrong desktop](#the-windows-key-and-screenshots-go-to-the-wrong-desktop)
- [Everything looks slightly green or yellow](#everything-looks-slightly-green-or-yellow)
- [Natro: "Unable to detect in-game GUI offset"](#natro-unable-to-detect-in-game-gui-offset)
- [Natro keeps resetting](#natro-keeps-resetting)
- [Natro says the graphics quality is wrong](#natro-says-the-graphics-quality-is-wrong)
- [How to find out why a picture doesn't match](#how-to-find-out-why-a-picture-doesnt-match)

## Set it up

On a slower PC you can use `Sparedesk-Lite.exe` instead. The steps are the same. The Natro picture fix below has only been tested with the normal version, at 1920 x 1080.

1. Install the [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) (x64).
2. Download `Sparedesk.exe` from [Releases](../../releases/latest) and open it.
3. Press **Start** and allow the administrator question. It only appears when second desktops need switching on.
4. Enter your Windows password. A PIN doesn't work here.
5. Open your game in the second desktop, then your macro, and start the macro.

You can now use your own desktop as usual. The macro has its own mouse and keyboard.

To get the window out of the way, click **Shrink to the corner**. **Hide** puts the corner view away too, and your programs keep running. Click Sparedesk in the taskbar to bring it back. The first time you hide it, check after a minute that your macro is still working.

## Let it start by itself

1. Press **Start** in Sparedesk, then open your game and macro in the second desktop. Leave the macro stopped.
2. In Sparedesk, click **Show settings** and turn on **Run on a schedule**. Pick your hours and days.
3. Leave **Only when I'm away** on if it should wait until your mouse and keyboard haven't been used for 5 minutes.
4. Set **Macro start key** if your macro doesn't start with F1.
5. Leave the PC awake and signed in, with Sparedesk open.

When it has pressed the key, Sparedesk shows "Pressed F1 at" and the time.

Open the second desktop before you leave. If Sparedesk has to open it while you're away, Windows may ask for your password and wait.

## Windows won't accept your password

If the password is right but Windows still refuses it, your PC may be set to allow only Windows Hello (PIN, face or fingerprint).

1. Open **Settings > Accounts > Sign-in options**.
2. Turn off the setting that only allows Windows Hello sign-in for Microsoft accounts.
3. Lock your PC with Windows + L.
4. On the sign-in screen, choose **Sign-in options**, then the key icon, and sign in once with your password.
5. Press **Start** in Sparedesk again.

If you just changed your Microsoft account password, step 4 matters most: this PC may not know the new password until you've signed in with it once.

## The Windows key and screenshots go to the wrong desktop

Windows key shortcuts always go to your main desktop. In the second desktop, use the mouse: click its own Start button or the folder in its taskbar. If a full-screen game covers the taskbar, leave full screen first (F11 in Roblox).

## Everything looks slightly green or yellow

Windows has a comfort setting called **Screen tint** that colors the whole screen. It's easy to miss, but a macro that looks for exact colors stops working.

1. In the second desktop, open **Settings > Accessibility > Screen tint** and turn it off.
2. Check that **Color filters** and **Night light** are off too.
3. If the color stays, press **Stop** and **Start** in Sparedesk.

In our case, white text was captured as (220, 243, 229) with the tint and (247, 255, 249) without it. Natro allows a difference of only 2 to 5 for that text.

## Natro: "Unable to detect in-game GUI offset"

Natro looks for the word "Pollen" at the top of the game. In v1.1.2 its stored picture of that word no longer matches, so this can appear even when your settings are right. The [picture fix](natro-fix) solves it.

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

1. Take the screenshot inside the second desktop and save it as PNG. A screenshot of the Sparedesk window is a compressed video picture, and its colors are not exact.
2. Don't send it through a chat app, which may compress it.
3. Check the color of some plain white text first. If it's tinted, fix that before anything else.
4. Compare the stored picture with the screenshot pixel by pixel. A few wrong pixels at the letter edges mean the text now looks different.
5. Build the new picture only from pixels that stay the same across several screenshots, then test it on screenshots you didn't use.
6. Keep a copy of the original file.
