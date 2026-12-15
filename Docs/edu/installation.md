# Installing the simulator in a school

For whoever looks after the school's PCs. Nothing here needs the internet.

## What is installed
One installer, `Ushqyr_Edu_Setup_<version>.exe` (about 430 MB without the real places), with four parts:

| Part | What it is | Size |
|---|---|---|
| The simulator | A student's seat and the teacher's console are the same program; the licence says which PC may open the console | about 0.7 GB |
| Programming tools | Python 3.11 with numpy and pymavlink, for students' programs. Without it the Programming pages still open, but a program cannot be run | about 120 MB |
| Video export | ffmpeg, for saving a replay as a video | about 130 MB |
| Real places of Kazakhstan | ten cities and three natural places, each chosen on its own; with any of them a shared pack | Kyzylorda about 90 MB, the shared pack about 40 MB (trial packs; the others are not measured yet) |

The program goes to `C:\Program Files\Ushqyr` (all users) or to the user's own programs folder (one user, no
administrator needed). **Class data** (students, results, replays), settings and the licence are kept apart from the
program, in `%USERPROFILE%\AppData\LocalLow\Ushqyr`.

## By hand
Run the installer, choose "Install for all users" if you are an administrator, choose the parts, and tick "Allow the
simulator through the Windows firewall" (offered to administrators only).

## Without questions (a whole room)
```
Ushqyr_Edu_Setup_1.6.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /ALLUSERS ^
    /COMPONENTS="seat,programming,video" /TASKS="firewall,desktopicon" ^
    /LICENCE="\\server\share\room12.ushqyr-licences" /LOG="C:\Temp\ushqyr-install.log"
```
- `/COMPONENTS`: `seat` is always installed; leave `programming` or `video` out to save space.
  Real places: add `places` for all, or single ones, for example `places\almaty_centre,places\nature_burabay`
  (the names are in `Tools/Installer/UshqyrEdu.iss`). The simulator's menu shows only the places that are installed. They
  are in the installer only when the school build has written their packs.
- `/TASKS`: `firewall` adds one rule (below); `desktopicon` puts an icon on the desktop.
- `/LICENCE`: a licence file, or the bundle for the whole room; it is copied beside the program and each PC takes
  its own licence from it at its first start. See `licence.md`.

## The network
Everything stays inside the room. The simulator opens no connection to the internet.

| What | Port | Who listens |
|---|---|---|
| The class (teacher's console and seats) | TCP 47810, and UDP 47811 for finding the teacher's PC | the teacher's PC; the seats hear the UDP call |
| A race or a soccer match on the network | UDP 7777 | the PC that hosts it |
| Studio, the program link, MAVLink | this PC only (127.0.0.1) | nobody else can reach them |

The installer's firewall rule is **one inbound rule for `Ushqyr.exe`, on private and domain networks only**
(named "Ushqyr simulator"). It is removed on uninstall. On a network Windows calls "public" the rule does not
apply: set the school's network to private, or the seats will not find the teacher's PC.

## First start
- On a PC whose graphics are built into the processor the simulator starts on the **School PC** quality (720p, no
  shadows). `-quality "School PC"` on the shortcut asks for it anywhere; Settings → Graphics changes it.
- The language is chosen on the first screen: Kazakh, Russian or English.

## Updating
Run the newer installer over the old one (the same switches). Class data and the licence stay. The old program
files are removed first, so nothing of an earlier (also an ordinary, internet) version is left in the folder.

## Removing
"Add or remove programs" → Ushqyr, or silently: `"C:\Program Files\Ushqyr\unins000.exe" /VERYSILENT`. The
uninstaller asks whether to keep the class data and the settings; silently it keeps them unless `/REMOVEDATA` is
given. With the data removed, nothing of the simulator is left on the PC.

## Not there yet
- The installer is not signed: Windows shows "unknown publisher" (a code-signing certificate is the customer's to buy).
- The installer's own pages are in Russian and English, not Kazakh (Inno Setup has no Kazakh translation of its own).
- An update file smaller than the whole installer, and pushing updates from the teacher's PC.
- It has been run on one PC, silently, for one user, over an older version, and uninstalled. Not yet: a clean PC,
  an administrator's install for all users, and the firewall rule.
