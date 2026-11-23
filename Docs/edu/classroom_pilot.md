# The classroom pilot (ED10): one real lesson, and what to write down

ED10 is done when a real lesson with one teacher and a full class has been run on the school's own PCs and the list
of faults from it is closed. This page is the plan for that lesson. Nothing on it has been done yet: it needs the
room.

## Before the day
| # | What | Who | Done |
|---|---|---|---|
| 1 | A build with the version bumped, and the installer made from it (`Tools\Installer\UshqyrEdu.iss`) | developer | |
| 2 | The licence key pair made and its public half built in (`Docs/edu/licence.md`) | customer | 23 Nov 2026 |
| 3 | One school PC looked at beforehand: its graphics, its Windows version, whether the network is "private" | school IT | |
| 4 | The installer run silently on every PC of the room, from a share or a USB stick (`Docs/edu/installation.md`) | school IT | |
| 5 | Requests gathered, licences issued and given out (if 2 was done) | teacher, customer | |
| 6 | The class list entered on the teacher's PC (Teacher's console → Students), or imported | teacher | |
| 7 | Radios or gamepads on the seats, each tried once in Settings → Input | teacher | |
| 8 | A Kazakh speaker has read the Kazakh screens of the lesson's path | reviewer | |

## The lesson (45 minutes)
| Minutes | What the class does | What it tries |
|---|---|---|
| 0–5 | The teacher opens the class; seats join; students pick their names | The class link on the school's network; "Who is flying?" |
| 5–15 | Training A2 "Take off, hover, land", started on all seats by the teacher; then A3 for those who passed | Start on the seats, the grid of pictures, pause all, a message to one seat |
| 15–22 | A scenario from the teacher's list (a search in the field), started on all seats | Scenarios on weak PCs; the map key; the result going to the journal |
| 22–30 | A race on the Hall circuit, called from the Racing tab; three laps, FAI start | Session networking with the whole room; the result sheet |
| 30–38 | Drone soccer, 20 cm balls, the room in two teams (five a side at most; the rest watch or take turns), the teacher's PC only referees | The match between PCs; contacts; the protocol |
| 38–43 | Programming task 1 in Studio on every seat (blocks) | Studio beside the simulator; Python on school PCs |
| 43–45 | The teacher saves the gradebook and a progress report | XLSX opened in the school's office program; PDF |

## What to write down
- **Every PC:** the processor and graphics, the quality preset it started on, pictures a second in the hall in
  training, in the race and in soccer (F10 shows them, with the slowest picture of the last second).
- **The network:** how long a seat takes to find the teacher's PC; whether Windows asked about the firewall anywhere;
  seats that dropped out and when.
- **Soccer:** did both pilots of a contact see the same bounce; did the scoreboards agree; goals the referee
  disagreed with (use the replay); the protocol printed.
- **The teacher:** every place they stopped and asked what to do. Each is a fault of the screen, not of the teacher.
- **Language:** every text that was wrong, cut off, or left in another language, with a photo of the screen.
- **A network monitor on one seat for the whole lesson** (the school's IT, or the Windows resource monitor): the
  simulator must open no connection outside the room.

## The fault list
One line for each fault: what was done, what happened, what was expected, on which PC, how often. It is closed when
each line is fixed and tried again, or the customer has said it can stay.

| # | Where | What happened | Expected | PC | Fixed in | Tried again |
|---|---|---|---|---|---|---|
| | | | | | | |

## Known before the lesson (from the plan's log)
- Contacts between soccer balls were measured on one PC only; with seven copies sharing it, one in ten ended more
  than 10 cm apart.
- The school preset has not been measured on graphics built into a processor.
- Nobody has flown a soccer match by hand; the computer's defenders are weak.
- QGroundControl has not been tried against the simulator's MAVLink.
- The installer has been run for one user on the developer's PC only (not as an administrator, not with the
  firewall rule, not on a clean PC); it is not signed.
- Kazakh has had no native review; Blockly's own blocks are in Russian under Kazakh.
