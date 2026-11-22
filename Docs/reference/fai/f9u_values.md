# FAI F9U (drone racing): the rules the simulator follows

**Source.** FAI Sporting Code, Section 4 Aeromodelling, Volume F9 Drone Sports, **2026 Edition, Version 2, effective
1 June 2026** (`CIAM-F9-Drones-2026-06-01.pdf` in this folder; drone racing is pages 14 to 27, the brackets are
Annexes A to C on pages 42 to 51). Read on 22 November 2026. F9U is an **official class**. The brackets of Annex C
(16 pilots) and Annex B (32 pilots) were read from the pages themselves, and so were the first round and the bracket
without double elimination of Annex A (64 pilots), and Annex A's double elimination bracket (A.3, page 45) and its
classification (A.4, page 46).

The racing rules file of the simulator takes its values from this page.

## The race
| What | Rule | Paragraph |
|---|---|---|
| Circuit | a closed loop, **three laps** | F9U.2 |
| Pilots in a race | at most **4**; qualifying rounds may fly **6** in a group | F9U.6 |
| Flight time | **3 minutes** to complete 3 consecutive laps, in every stage | F9U.6 |
| Laps that count | only finished laps; an unfinished lap gives no result, placing or tie-break | F9U.6.1 |
| Timing, qualification | starts when the model passes the timing gate (after take-off it must go straight to it) | F9U.6.1 |
| Timing, elimination and final | starts **at the start signal** | F9U.6.1 |
| More than three laps | may be disqualified from the race | F9U.9.1 |

## The start
- The starter says "Pilots, arm your quads".
- After **2 to 4 seconds** one tone starts the race. **No audible countdown.**
- **False start:** a model that leaves its start position before the signal *and goes through the first gate* is
  disqualified from the race. The race goes on for the others where possible.
- A mid-air collision before the first gate that changes a model's path: the starter may call a restart, once per
  race; not if the models went on through the first gate. (F9U.6.2, F9U.8.2)

## Faults
- A missed obstacle, pylon, flag or a circuit cut: **the lap is not validated**, unless the pilot corrects the mistake
  at once and safely; then the lap counts. A collision with another model during that correction: disqualified from
  the race. (F9U.7.2)
- After a crash the model stays on the ground with motors off until the race ends. (F9U.7.3)

## Qualification (F9U.6.3)
- At least **3 rounds**. Groups by blind draw; a different draw each round is recommended, and one draw may not be
  used for more than three rounds. Short groups go to the end of the round; at least 3 pilots a group where possible.
- **Option 1, fastest 3 consecutive laps:** each round's result is the time for the 3 laps (or the laps completed and
  their time). Ranking by each pilot's best result: 3 laps ahead of 2 laps ahead of 1 lap; no time, last. Ties by the
  second best result, then the third. Not recommended with 3 rounds or fewer.
- **Option 2, average of the 3 best lap times** over all rounds (they may come from different rounds). Pilots with only
  2 lap times are ranked after, by the average of the two; then those with 1; no time, last. Ties by the fourth best
  lap time, then the fifth, and so on.
- A reflight is possible only in qualification, for an incident outside the pilot's control; the original flight is
  then cancelled. (F9U.8.1)

## Placing in an elimination or final race (F9U.6.4, F9U.6.5, F9U.9.1)
1. by the time to complete 3 laps;
2. then those who did not finish, by laps completed and the time for those laps (a pilot with no finished lap is
   still ahead of a disqualified one);
3. then the disqualified; several of them, in the order of the qualification ranking;
4. then those who did not fly.

The **two best** of each race go on. A tie for second place is split by the qualification ranking.

## Scenario C: 16 pilots from qualification (Annex C)
**First elimination round** (numbers are places after qualification):

| Race 1 | Race 2 | Race 3 | Race 4 |
|---|---|---|---|
| 1, 8, 9, 16 | 4, 5, 12, 13 | 3, 6, 10, 14 | 2, 7, 11, 15 |

With fewer than 16 pilots the missing places are simply empty: some races fly with 3. (F9U.6.4, note)

**Without double elimination**
- Semi 1: 1st and 2nd of races 1 and 2. Semi 2: 1st and 2nd of races 3 and 4.
- Final: 1st and 2nd of each semi (places 1 to 4). Small final: 3rd and 4th of each semi (places 5 to 8).
- Places 9 to 16: the 3rd and 4th of races 1 to 4, in the order of the qualification ranking.

**With double elimination**

| Race | Who flies |
|---|---|
| 5 | 4th of race 1, 3rd of race 2, 3rd of race 3, 4th of race 4 |
| 6 | 4th of race 2, 3rd of race 1, 3rd of race 4, 4th of race 3 |
| 7 | 1st and 2nd of races 1 and 2 |
| 8 | 1st and 2nd of races 3 and 4 |
| 9 | 4th of race 8, 2nd of race 6, 1st of race 5, 3rd of race 7 |
| 10 | 4th of race 7, 2nd of race 5, 1st of race 6, 3rd of race 8 |
| 11 | 1st and 2nd of races 9 and 10 |
| 12 | 1st and 2nd of races 7 and 8 |
| 13 | 4th of race 12, 2nd of race 11, 1st of race 11, 3rd of race 12 |
| Final | 1st and 2nd of race 12, 1st and 2nd of race 13 |

Places: 1 to 4 from the final; 5 and 6 the 3rd and 4th of race 13; 7 and 8 the 3rd and 4th of race 11; 9 to 12 the
3rd and 4th of races 9 and 10, in the order of the qualification ranking; 13 to 16 the 3rd and 4th of races 5 and 6,
in that order too.

## Scenario B: 32 pilots (Annex B)
**First elimination round:**

| Race | Places after qualification |
|---|---|
| 1 | 1, 16, 24, 32 |
| 2 | 8, 9, 17, 25 |
| 3 | 6, 11, 19, 27 |
| 4 | 4, 13, 21, 29 |
| 5 | 3, 14, 22, 30 |
| 6 | 5, 12, 20, 28 |
| 7 | 7, 10, 18, 26 |
| 8 | 2, 15, 23, 31 |

**Without double elimination:** races 9 to 12 take the 1st and 2nd of races 1 and 2, 3 and 4, 5 and 6, 7 and 8; semi 1
the 1st and 2nd of races 9 and 10, semi 2 of races 11 and 12; then the final and the small final as for 16. Places
9 to 16: the 3rd and 4th of races 9 to 12; places 17 to 32: the 3rd and 4th of races 1 to 8; both in the order of the
qualification ranking.

**With double elimination** (races 9 to 12 as above):

| Race | Who flies |
|---|---|
| 13 | 4th of 1, 3rd of 2, 3rd of 3, 4th of 4 |
| 14 | 4th of 5, 3rd of 6, 3rd of 7, 4th of 8 |
| 15 | 4th of 2, 3rd of 1, 3rd of 4, 4th of 3 |
| 16 | 4th of 6, 3rd of 5, 3rd of 8, 4th of 7 |
| 17 | 3rd of 9, 2nd of 15, 1st of 16, 4th of 10 |
| 18 | 3rd of 11, 2nd of 13, 1st of 14, 4th of 12 |
| 19 | 3rd of 10, 2nd of 16, 1st of 15, 4th of 9 |
| 20 | 3rd of 12, 2nd of 14, 1st of 13, 4th of 11 |
| 21 | 2nd of 19, 1st of 17, 1st of 18, 2nd of 20 |
| 22 | 2nd of 17, 1st of 19, 1st of 20, 2nd of 18 |
| 23 | 1st and 2nd of races 9 and 10 |
| 24 | 1st and 2nd of races 11 and 12 |
| 25 | 3rd of 23, 1st of 21, 2nd of 22, 4th of 24 |
| 26 | 3rd of 24, 1st of 22, 2nd of 21, 4th of 23 |
| 27 | 1st and 2nd of races 25 and 26 |
| 28 | 1st and 2nd of races 23 and 24 |
| 29 | 3rd of 28, 1st of 27, 2nd of 27, 4th of 28 |
| Final | 1st and 2nd of race 28, 1st and 2nd of race 29 |

Places: 1 to 4 from the final; 5 and 6 the 3rd and 4th of race 29; 7 and 8 of race 27; 9 to 12 of races 25 and 26;
13 to 16 of races 21 and 22; 17 to 24 of races 17 to 20; 25 to 32 of races 13 to 16; within each group in the order of
the qualification ranking.

## Scenario A: 64 pilots (Annex A)
**First elimination round** (race: places): 1: 1, 32, 48, 64 · 2: 16, 17, 33, 49 · 3: 8, 25, 41, 57 · 4: 14, 19, 35, 51 ·
5: 4, 29, 45, 61 · 6: 12, 21, 37, 53 · 7: 6, 27, 43, 59 · 8: 10, 23, 39, 55 · 9: 9, 24, 40, 56 · 10: 5, 28, 44, 60 ·
11: 11, 22, 38, 54 · 12: 3, 30, 46, 62 · 13: 13, 20, 36, 52 · 14: 7, 26, 42, 58 · 15: 15, 18, 34, 50 · 16: 2, 31, 47, 63.

**Without double elimination:** as for 32, one round longer: races 17 to 24 take the two best of each pair of
neighbouring races, races 25 to 28 the two best of each pair of those, then the semi-finals, the final and the small
final. (The upper half of A.2 was read; the lower half was taken to mirror it.)

**With double elimination (A.3)**, each race as the page prints it, top to bottom ("3rd of 17" is the pilot placed
third in race 17):

| Races | Take |
|---|---|
| 17 to 24 | 2nd and 1st of one first-round race, 1st and 2nd of the next (17: races 1 and 2 ... 24: races 15 and 16) |
| 25 | 4th of 1, 3rd of 2, 3rd of 3, 4th of 4 |
| 26 | 4th of 5, 3rd of 6, 3rd of 7, 4th of 8 |
| 27 | 4th of 2, 3rd of 1, 3rd of 4, 4th of 3 |
| 28 | 4th of 6, 3rd of 5, 3rd of 8, 4th of 7 |
| 29 | 4th of 9, 3rd of 10, 3rd of 11, 4th of 12 |
| 30 | 4th of 13, 3rd of 14, 3rd of 15, 4th of 16 |
| 31 | 4th of 10, 3rd of 9, 3rd of 12, 4th of 11 |
| 32 | 4th of 14, 3rd of 13, 3rd of 16, 4th of 15 |
| 33 | 3rd of 17, 2nd of 31, 1st of 32, 4th of 18 |
| 34 | 3rd of 19, 2nd of 29, 1st of 30, 4th of 20 |
| 35 | 3rd of 18, 2nd of 32, 1st of 31, 4th of 17 |
| 36 | 3rd of 20, 2nd of 30, 1st of 29, 4th of 19 |
| 37 | 3rd of 21, 2nd of 26, 1st of 25, 4th of 22 |
| 38 | 3rd of 23, 2nd of 28, 1st of 27, 4th of 24 |
| 39 | 3rd of 22, 2nd of 25, 1st of 26, 4th of 21 |
| 40 | 3rd of 24, 2nd of 27, 1st of 28, 4th of 23 |
| 41 | 2nd of 35, 1st of 33, 1st of 34, 2nd of 36 |
| 42 | 2nd of 33, 1st of 35, 1st of 36, 2nd of 34 |
| 43 | 2nd of 39, 1st of 37, 1st of 38, 2nd of 40 |
| 44 | 2nd of 37, 1st of 39, 1st of 40, 2nd of 38 |
| 45 to 48 | 2nd and 1st of 17, 1st and 2nd of 18 (45) ... of 23 and 24 (48) |
| 49 | 3rd of 45, 2nd of 43, 1st of 44, 4th of 46 |
| 50 | 3rd of 47, 2nd of 41, 1st of 42, 4th of 48 |
| 51 | 3rd of 46, 2nd of 44, 1st of 43, 4th of 45 |
| 52 | 3rd of 48, 2nd of 42, 1st of 41, 4th of 47 |
| 53 | 2nd of 51, 1st of 49, 1st of 50, 2nd of 52 |
| 54 | 2nd of 49, 1st of 51, 1st of 52, 2nd of 50 |
| 55, 56 | 2nd and 1st of 45, 1st and 2nd of 46 (55); of 47 and 48 (56) |
| 57 | 3rd of 55, 1st of 53, 2nd of 54, 4th of 56 |
| 58 | 3rd of 56, 1st of 54, 2nd of 53, 4th of 55 |
| 59 | 2nd of 57, 1st of 57, 1st of 58, 2nd of 58 |
| 60 | 2nd of 55, 1st of 55, 1st of 56, 2nd of 56 |
| 61 | 3rd of 60, 1st of 59, 2nd of 59, 4th of 60 |
| Final | 2nd of 61, 2nd of 60, 1st of 60, 1st of 61 |

Places (A.4): 1 to 4 from the final; 5 and 6 the 3rd and 4th of race 61; 7 and 8 of race 59; 9 to 12 of races 57 and
58; 13 to 16 of races 53 and 54; 17 to 24 of races 49 to 52; 25 to 32 of races 41 to 44; 33 to 48 of races 33 to 40;
49 to 64 of races 25 to 32; within each group in the order of the qualification ranking.

## The final (F9U.6.5)
- One race unless the organiser announced otherwise.
- **Successive finals:** the final is over as soon as one finalist has won **two** final races; that pilot wins the
  event. For places 2 to 4, each final race gives 1 point to the first, 2 to the second, 3 to the third, 4 to the
  fourth; the lower sum is placed higher; a tie is split by the placing in the last final race. Not for the small
  final.

## Small events (F9U.6, note)
With fewer than 16 pilots the event may be one stage of a fixed number of rounds: in each race a pilot gets points
equal to their place, and the final placing is by the sum of the points over all rounds (the lower the better).

## What the simulator does of its own, outside the FAI text
- **Eight pilots or fewer in an elimination:** the FAI scenarios start at 16. With 5 to 8 pilots the simulator starts
  at the semi-finals (semi 1: places 1, 4, 5, 8; semi 2: places 2, 3, 6, 7), with 4 or fewer at the final.
- "Races of up to 8 with the top half advancing" (`EDU_PLAN.md` §5) is a preset of ours, not an FAI format.
- Between 33 and 63 pilots the 64 bracket is used with the missing places empty (as 17 to 31 use the 32 bracket).
