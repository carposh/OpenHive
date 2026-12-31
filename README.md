# OpenHive

Formerly called Sparedesk.

A free, open source Windows app that opens a second desktop in a window. The second desktop has its own mouse and keyboard, so a macro can run in there while you keep using your PC.

It was made for Bee Swarm Simulator (BSS) on Roblox: run Natro Macro or another Bee Swarm macro in the background, AFK or overnight, without it taking over your mouse. It works with other games and macros too.

A free, open source alternative to Sidehive. Not affiliated with or endorsed by Sidehive.

OpenHive is not affiliated with Roblox, Bee Swarm Simulator or the Natro Team.

## What it does

- Opens a second Windows desktop at 1920 x 1080, signed in as you.
- Opens the programs you choose in it, from top to bottom. You can switch each one on or off.
- Presses your macro's start key as soon as the macro is ready, or after 30 seconds at most. That's F1, unless you change it.
- Runs on a schedule, on the days and hours you pick. It can wait until your mouse and keyboard haven't been used for 5 minutes. Scheduled runs start hidden and show a Windows message.
- Shrinks to a small view in the corner of your screen. **Hide** puts that view away while your programs keep running, and a click on OpenHive in the taskbar brings it back.

## OpenHive or OpenHive Lite

Both have the same features. Lite is for slower PCs:

| | OpenHive | OpenHive Lite |
|---|---|---|
| Second desktop | 1920 x 1080 | 1366 x 768, about half the pixels for your game to draw |
| Wallpaper and menu animations in the second desktop | On | Off |
| OpenHive's own window | Drawn by the graphics card | Drawn without it, which uses less memory |

Lite is new. Natro Macro starts and joins the game in it, but we haven't tested it for long. If your macro can't find things on the smaller screen, use the normal version. Only run one of them at a time.

## Sound

Sound from the second desktop is off. To hear it, turn on **Sound from the second desktop** under **Settings**. It changes the next time you press Start.

## Your startup apps

Opening the second desktop signs in to Windows again, which would open your startup apps a second time. OpenHive holds back the ones that start for your user account, and switches them on again about a minute later. They still start with your PC as usual. If you want one of them in the second desktop, add it under **Programs**. Apps installed to start for every user may still open.

## What you need

- Windows 11 Pro, 64-bit. That is the only edition it has been tested on.
- The [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) (x64).
- Your Windows password. Windows asks for it when the second desktop opens, and a PIN doesn't work there. OpenHive never sees or stores it.

## How to use it

1. Download `OpenHive.exe` or `OpenHive-Lite.exe` from [Releases](../../releases/latest) and open it. The file isn't signed, so Windows may show a warning.
2. Press **Start**. The first time, Windows asks for administrator permission to switch on second desktops.
3. Enter your Windows password when Windows asks.
4. Open your game and your macro in the second desktop, or add them under **Programs** so they open by themselves.

**Stop** closes everything in the second desktop.

## Running on a schedule

Turn on **Run on a schedule** under **Settings**. The PC has to be awake and signed in, with OpenHive open.

Windows may ask for your password when the second desktop opens. The safest way to run while you're away is to press Start and open your game and macro before you leave. When the schedule begins, OpenHive presses the start key in the desktop that is already open, hides itself and shows a Windows message. It doesn't close a desktop you opened yourself when the schedule ends.

If the start key also stops your macro, leave the macro stopped until the schedule starts it.

Windows may also warn about downloaded macro files and block an automatic start. The [tutorial](TUTORIAL.md#let-it-start-by-itself) shows how to stop that, step by step.

**Using Natro Macro?** Under **Programs**, switch off **Roblox Player** and keep **START** on. If Roblox is open on its home screen, Natro thinks you're already in the game and shows the GUI offset warning.

## Tutorial and Natro fix

- [Tutorial](TUTORIAL.md): full setup, and fixes for the problems we ran into.
- [Picture fix for Natro Macro v1.1.2](natro-fix): stops the GUI offset warning and the endless resetting.

## Good to know

- Screen tint, color filters and night light can change colors in the second desktop. That can break macros that look for exact colors.
- Some games don't allow macros. Check the rules of your game first.

## Undo the Windows change

OpenHive switches on a Windows feature called child sessions. To switch it off again, run this in a terminal opened as administrator, in the folder with the app:

```powershell
.\OpenHive.exe --disable
```

## Build it yourself

With the .NET 8 SDK:

```powershell
dotnet publish -c Release -o dist
dotnet publish -c Release -p:Lite=true -o dist
```

The second command builds OpenHive Lite.

`OpenHive.exe --selftest` runs the built-in checks and writes the result to `openhive-selftest.txt` in your temp folder.

## License

MIT. See [LICENSE](LICENSE). The files in `natro-fix` come from Natro Macro and stay under the [GNU GPL v3](natro-fix/LICENSE.md).
