# The offline licence: how it works, and what the vendor does

A workstation's licence is a small text file signed by the vendor. The simulator checks it without any network.

## What a school does
1. On the PC: **Teacher's console → Settings → Licence → Save a request file.** The file (`ushqyr-<seat>.ushqyr-request`)
   lands on the desktop. It names the PC by seven short hashes (of the motherboard, the processor, the BIOS version,
   the Windows machine id, the network card, the model, and the simulator's own device id); the identifiers themselves
   are not in it.
2. For a whole room: open the class on the teacher's PC, wait for the seats to connect, then **Save the requests of
   the whole room**: one file, `ushqyr-room.ushqyr-requests`.
3. Send the file to the vendor (e-mail from any PC, or a USB stick).
4. Put the vendor's answer (`.ushqyr-licence` for one PC, `.ushqyr-licences` for a room) on a USB stick, the desktop,
   or in Documents or Downloads, and press **Find a licence file**. For a room: **Give the licences out to the seats**
   on the teacher's PC; every seat takes its own and checks it itself.

## What the vendor does
- **Once:** make the key pair, on the vendor's own PC:
  `pwsh Tools\Licence\New-LicenceKey.ps1 -PrivateKey <a place outside the repository> -PublicCs Assets\_Project\Scripts\Edu\Core\LicencePublicKey.cs`
  and build. From that build on the simulator asks for a licence. The tool refuses to write the private key inside
  the repository. **Done on 23 November 2026:** the private key is kept on the vendor's PC, outside the repository,
  and its public half is in `LicencePublicKey.cs`. Every build made since, and the editor, asks for a licence; builds
  made before say "This build asks for no licence" and stay open. Keep a second copy of the private key somewhere
  safe: without it no new licence can be issued. Never run the tool again with `-Force` unless every licence already
  issued is meant to stop working in new builds.
- **A developer's PC** needs a licence too: save a request from the editor's licence page and issue one for it.
- **For each request:**
  `pwsh Tools\Licence\Issue-Licence.ps1 -Key <private key> -Request room.ushqyr-requests -Customer "School 12" -UpdatesUntil 2028-09-01 -Out room.ushqyr-licences`
  with `-Modules training,racing,soccer,scenarios,programming,teacher` (all when left out) and `-ValidUntil yyyy-MM-dd`
  (no end when left out). The tool compiles the simulator's own licence code, so the two cannot disagree.

## What the simulator checks
| Case | What the PC says |
|---|---|
| The licence's text was changed, or signed with another key | "The licence was changed, or was not issued by the vendor." |
| The licence is for another PC | "The licence was issued for another PC." |
| Past its last day | "The licence has run out." |
| The PC's clock stands more than 26 hours before a time the simulator has already seen | "The PC's clock was turned back." |
| A module that is not in the licence | The licence page is shown in its place; a teacher's "start" of such an exercise shows a message on the seat |

A licence stays good when up to two of the seven identifiers change (a new network card, a BIOS update). A third
change needs a new licence. Two PCs of the same model share two identifiers at most, so one's licence is refused on
the other.

## Limits, said plainly
- An offline licence stops casual copying. It does not stop somebody who changes the program itself.
- The latest time seen is kept in a file of the Windows user; deleting it removes the clock check's memory.
- PCs made from one disk image share the Windows machine id until Windows is prepared properly (sysprep); the other
  identifiers still tell them apart.
- Not built: a trial period, a grace period after a hardware change, an "updates until" check against the build's
  date. These wait for the customer's answer on whether they are wanted.
