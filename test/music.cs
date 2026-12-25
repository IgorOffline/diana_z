#:include common/LunaMusic.cs

// How music is counted, cut at the barlines, grouped under beams and played over MIDI

using System;
using System.Collections.Generic;

List<MusicCase> cases = new List<MusicCase>();

// How many sharps a key has, or flats when below zero, around the circle of fifths
Fifths(
    @"c \major", "0",
    @"d \major", "2",
    @"f \major", "-1",
    @"cis \major", "7",
    @"a \minor", "0",
    @"d \minor", "-1",
    @"fis \minor", "3",
    @"gis \minor", "5",
    @"bes \major", "-2",
    @"ces \major", "-7",
    @"ees \minor", "-6");

// What the key does to a letter: 1 for a sharp, -1 for a flat
Alteration(@"d \major", "f", "1", "c", "1", "g", "0");
Alteration(@"f \major", "b", "-1", "e", "0");
Alteration(@"ees \major", "b", "-1", "e", "-1", "a", "-1", "d", "0");

// In ticks, 192 to a quarter: a dot adds half, and a second one a quarter more
Lasts("4", "192", "4.", "288", "4..", "336", "16..", "84", "32", "24", "64..", "21");
BarLasts("7/4", "1344", "6/8", "576", "3/64", "36");

// Notes inside their bar are left alone
Split("4/4", "d4 d4 d4 d4 d4 d4 d4 d4", "d4 d4 d4 d4 d4 d4 d4 d4");
// A note across the barline becomes tied notes, in the fewest written lengths
Split("4/4", "d2 d1", "d2 d2~ d2");
Split("4/4", "r2 d2. r4 r2", "r2 d2~ d4 r4 r2");
// A note longer than a bar is cut at every barline
Split("2/4", "d1.", "d2~ d2~ d2");
// A tied note stays tied on, and rests are cut without ties
Split("4/4", "r2 d1~ d4 r1", "r2 d2~ d2~ d4 r4 r2.");
// Pieces may be as short as a 64th
Split("1/8", "d16.. d16..", "d16.. d64~ d16.");
Split("2/8", "d8 d16. d16.", "d8 d16. d32~ d16");
// The fifth note would need a piece of 3/256, which cannot be written, so it stays whole
Split("1/8", @"\repeat unfold 5 { d64.. } r8", "d64.. d64.. d64.. d64.. d64.. r8");
// A slur goes over all the pieces of its notes, but two slurs on one note do not overlap
Split("4/4", "r2. d2( e2)", "r2. d4~( d4 e4~ e4)");
Split("4/4", "d2.( d2)( e4)", "d2.( d4~) d4( e4)");
// The dynamic of a note that is cut is only at its start
Split("4/4", @"r2. d2\p", @"r2. d4~\p d4");
Split("4/4", @"r2. r2\p", @"r2. r4\p r4");
Split("4/4", @"r2. d2\< e2\!", @"r2. d4~\< d4 e4~\! e4");
Split("4/4", "r2. d2->", "r2. d4~-> d4");
// A fermata is at its end
Split("4/4", @"r2. d2\fermata r2 r2\fermata",
    @"r2. d4~ d4\fermata r4 r4 r4 r4\fermata");
// A chord is cut like a note, all of it at once
Split("4/4", "r2. <c e>2", "r2. <c e>4~ <c e>4");
// A note across the middle of an even bar is cut there, unless it starts the bar
Split("4/4", "d4 d2 d4", "d4 d4~ d4 d4");
Split("4/4", "d2. r4 d1", "d2. r4 d1");
Split("2/4", "d8 d4 d8", "d8 d8~ d8 d8");
Split("6/8", "d8 d8 d4 d8 d8", "d8 d8 d8~ d8 d8 d8");
// A bar with an odd number of beats has no middle
Split("3/4", "d4 d2", "d4 d2");
Split("7/4", "d4 d4 d1 d4", "d4 d4 d1 d4");
// The first barline comes after the pickup
Split(@"4/4 \partial 4", "d4 d1 d2", "d4 d1 d2");
Split(@"4/4 \partial 4", "d2 d1", "d4~ d4 d4~ d2~ d4");
// What starts the pickup is not cut at the middle, but what comes after it is
Split(@"4/4 \partial 2.", "d2. d1", "d2. d1");
Split(@"4/4 \partial 2..", "d4 d2 d8", "d4 d8~ d4. d8");
// Where the time changes, the bars after it are cut in the new way
Split("4/4", @"d1 \time 3/4 d2 d2", @"d1 \time 3/4 d2 d4~ d4");
Split("4/4", @"\time 3/4 d2. \time 6/8 d4 d4 d4", @"\time 3/4 d2. \time 6/8 d4 d8~ d8 d4");
// Also right after a pickup, which a music block cannot have
string afterPickup = "&[(" + LunaMusic.Part("d4") + ")[0].clone(), (" + LunaMusic.Part("e1")
    + ")[0].clone().with_time(" + LunaMusic.Time("3/4") + ")]";
Ask("a pickup and a new time", "split(" + LunaMusic.Meter(@"4/4 \partial 4") + ", " + afterPickup
    + ")", @"d4 \time 3/4 e2.~ e4");
Ask("bars after a pickup", "bars(" + LunaMusic.Meter(@"4/4 \partial 4") + ", &[" + afterPickup
    + "])", "0: 0 to 768, 1: 768 to 1344, 2: 1344 to 1920");
// A tempo, a key and a clef start at the first piece
Split("4/4", @"d2. \clef alto e2", @"d2. \clef alto e4~ e4");
Split("4/4", @"d2. \key g \major e2", @"d2. \key g \major e4~ e4");
Split("4/4", @"d2. \tempo 4. = 90 e2", @"d2. \tempo 4. = 90 e4~ e4");
// A triplet stays as it is, even over the middle of a bar, and what follows it is cut as usual
Split("4/4", @"d4 \tuplet 3/2 { d4 d d } d2", "d4 d4t d4t d4T d4~ d4");

// The repeat signs stay around all pieces of a note
Split("4/4", @"\repeat volta 2 { d2. e2 } d2.", "|: d2. e4~ e4 :| 2 d4~ d2");

// Each ending but the first starts a bar; [1-2 is an ending for passes 1 and 2, and ] ends one
Split("4/4", @"\repeat volta 2 { d1 } \alternative { { d2. } { e2. } } e2",
    "|: d1 [1 d2. ] [2 e2. ] e4~ e4");
Split("4/4", @"\repeat volta 3 { d1 } \alternative { { d1. } { e1 } } e2",
    "|: d1 [1-2 d1~ d2 ] [3 e1 ] e2");

// What is between repeat signs is played as often as the second one says
Unfolded("d4 e4 r2", "d4 e4 r2");
Unfolded(@"\repeat volta 2 { d4 e4 } r2", "d4 e4 d4 e4 r2");
Unfolded(@"d4 \repeat volta 3 { e4 } \repeat volta 2 { fis4 } r4", "d4 e4 e4 e4 fis4 fis4 r4");
Unfolded(@"\repeat volta 2 { \tempo 4 = 90 d4\p e4( } d4)",
    @"\tempo 4 = 90 d4\p e4( \tempo 4 = 90 d4\p e4( d4)");

// Every pass has its own ending, and what comes next is played once
Unfolded(@"\repeat volta 2 { d1 } \alternative { { e4 } { fis4 } } r4",
    "d1 e4 d1 fis4 r4");
Unfolded(@"e1 \repeat volta 4 { d1 } \alternative { { e4 } { fis4 } { g4 } } r4",
    "e1 d1 e4 d1 e4 d1 fis4 d1 g4 r4");
Unfolded(@"\repeat volta 2 { d1 } \alternative { { e4 } { fis1 } } \repeat volta 2 { g1 }",
    "d1 e4 d1 fis1 g1 g1");

// Eighths in one beat are grouped, and a rest or a lone one is not
Beams("4/4", "d8 d8 d4 r8 d8 d4", "d8[ d8] d4 r8 d8 d4");
Beams("4/4", "<c e>8 d8 <d f>4 r2", "<c e>8[ d8] <d f>4 r2");
// Plain eighths share a beam for half a bar of 4/4, and otherwise they go by the beat
Beams("4/4", "d8 d8 d8 d8 d8 d8 d8 d8", "d8[ d8 d8 d8] d8[ d8 d8 d8]");
Beams("4/4", "d4 d8 d8 d8 d8 r8 d8", "d4 d8[ d8] d8[ d8] r8 d8");
Beams("4/4", "r8 d8 d8 d8 d2", "r8 d8[ d8 d8] d2");
Beams("2/4", "d8 d8 d8 d8", "d8[ d8] d8[ d8]");
Beams("5/4", "d8 d8 d8 d8 d2.", "d8[ d8] d8[ d8] d2.");
// Where there are sixteenths they go by the beat, also the eighths before them
Beams("4/4", "d8. d16 d16 d16 d8", "d8.[ d16] d16[ d16 d8]");
Beams("4/4", "d8 d8 d16 d16 d8 d2", "d8[ d8] d16[ d16 d8] d2");
Beams("4/4", "d8 d8 d8 d8 d16 d16 d4.", "d8[ d8 d8 d8] d16[ d16] d4.");
// 6/8 goes a dotted quarter at a time; in 3/4 plain eighths share a beam for all of the bar, or
// for what is left of it after a beat with sixteenths
Beams("6/8", "d8 d8 d8 d8 d8 d8", "d8[ d8 d8] d8[ d8 d8]");
Beams("3/4", "d8 d8 d8 d8 d8 d8", "d8[ d8 d8 d8 d8 d8]");
Beams("3/4", "d8 d8 d8 d8 d16 d16 d8", "d8[ d8 d8 d8] d16[ d16 d8]");
Beams("3/4", "d8 d16 d16 d8 d8 d8 d8", "d8[ d16 d16] d8[ d8 d8 d8]");
Beams("3/8", "d8 d8 d8", "d8[ d8 d8]");
// These have beats of unequal length, and in 7/8 each eighth is one
Beams("5/8", "d8 d8 d8 d8 d8", "d8[ d8 d8] d8[ d8]");
Beams("8/8", "d8 d8 d8 d8 d8 d8 d8 d8", "d8[ d8 d8] d8[ d8 d8] d8[ d8]");
Beams("7/8", "d8 d8 d8 d8 d8 d16 d16 d8", "d8 d8 d8 d8 d8 d16[ d16] d8");
Beams("4/8", "d8 d8 d8 d8", "d8[ d8] d8[ d8]");
Beams("2/8", "d8 d8", "d8[ d8]");
// A half is a long beat, and sixteenths only stay in it in 2/2 and 3/2
Beams("2/2", "d8 d8 d8 d8 d16 d16 d16 d16 d16 d16 d16 d16",
    "d8[ d8 d8 d8] d16[ d16 d16 d16 d16 d16 d16 d16]");
Beams("4/2", "d8 d8 d8 d8 d16 d16 d16 d16 d16 d16 d16 d16 d1",
    "d8[ d8 d8 d8] d16[ d16 d16 d16] d16[ d16 d16 d16] d1");
Beams("6/4", "d8 d8 d8 d8 d8 d8 d16 d16 d16 d16 d8 d8 d4",
    "d8[ d8 d8 d8 d8 d8] d16[ d16 d16 d16] d8[ d8] d4");
// Thirty-seconds and 64ths go a quarter at a time, even in 2/2 and 3/2, and in 9/4 and 12/4
Beams("4/4", "d32 d32 d32 d32 d64 d64 d64 d64 d16 d2.",
    "d32[ d32 d32 d32 d64 d64 d64 d64 d16] d2.");
Beams("2/2", "d8 d8 d8 d32 d32 d32 d32 d2", "d8[ d8] d8[ d32 d32 d32 d32] d2");
Beams("3/2", "d8 d8 d8 d64 d64 d32 d16 d1", "d8[ d8] d8[ d64 d64 d32 d16] d1");
Beams("9/4", "d8 d8 d8 d32 d32 d16 d4 d1.", "d8[ d8] d8[ d32 d32 d16] d4 d1.");
Beams("9/4", "d8 d8 d8 d16 d16 d4 d1.", "d8[ d8 d8 d16 d16] d4 d1.");
Beams("3/8", "d8 d16 d32 d32 d8", "d8[ d16 d32 d32 d8]");
// A repeat sign ends a beam, also in the middle of a bar
Beams("4/4", @"d2 \repeat volta 2 { d8 d8 } d8 d8", "d2 |: d8[ d8 :| 2] d8[ d8]");
Beams("3/4", @"d8 d8 d8 \repeat volta 2 { d8 d8 d8 }", "d8[ d8 d8] |: d8[ d8 d8 :| 2]");
// Where the time changes, so do the beams
Beams("4/4", @"\time 3/4 d8 d8 d2 \time 4/4 d8 d8 d8 d8 d2",
    @"\time 3/4 d8[ d8] d2 \time 4/4 d8[ d8 d8 d8] d2");
Beams("4/4", @"d1 \time 6/8 d8 d8 d8 d8 d8 d8", @"d1 \time 6/8 d8[ d8 d8] d8[ d8 d8]");
Beams("4/4", @"\time 2/4 d4 d8 d8 \time 3/4 d8 d8 d2",
    @"\time 2/4 d4 d8[ d8] \time 3/4 d8[ d8] d2");
// The dotted eighth goes on over the start of beat 2, where no note starts to end the beam
Beams("2/4", "d8 d8. d16 d8", "d8[ d8. d16 d8]");
// The pickup is the end of a bar, so it has the beats of that end
Beams(@"4/4 \partial 4.", "d8 d8 d8 d8 d8 d8 d8", "d8[ d8 d8] d8[ d8 d8 d8]");
Beams(@"6/8 \partial 8", "d8 d8 d8 d8", "d8 d8[ d8 d8]");
// Three eighths of a triplet fill a beat; they do not count as plain eighths
Beams("4/4", @"\tuplet 3/2 { d8 d d } d8 d d d", "d8t[ d8t d8T] d8[ d8] d8[ d8]");
Beams("4/4", @"\tuplet 3/2 { d8 r d } \tuplet 3/2 { d4 d8 }", "d8t r8t d8T d4t d8T");
Beams("4/4", @"\tuplet 3/2 { d16 d d } d8 d2.", "d16t[ d16t d16T d8] d2.");

// Dots last longer, ties are held and rests are silent: fis is struck once, and the rest ends it
// Each moment waited for is in seconds from the start; true lets the musician go on
Plays("d4. e8 fis2~ fis4 r4", true,
    "6 seconds: on 50, off 50, on 52, off 52, on 54, off 54; waits for 1.5, 2, 4, 5, 6");
// The shortest notes and rests keep their place in time
Plays("d32 r64 e64 r16 f8", true,
    "1 seconds: on 50, off 50, on 52, off 52, on 53, off 53;"
    + " waits for 0.125, 0.1875, 0.25, 0.5, 1");
// The five kinds of a, and then a c flat and a b sharp on the far side of the octave
Plays("aeses4 aes a ais aisis ces' bis", true,
    "7 seconds: on 55, off 55, on 56, off 56, on 57, off 57, on 58, off 58, on 59, off 59,"
    + " on 59, off 59, on 60, off 60; waits for 1, 2, 3, 4, 5, 6, 7");
// The notes of a chord start and end together
Plays("<c e g>4 d", true,
    "2 seconds: on 48, on 52, on 55, off 48, off 52, off 55, on 50, off 50; waits for 1, 2");
// A tie holds only what comes again, here c: e ends there, and g starts
Plays("<c e>4~ <c g>", true,
    "2 seconds: on 48, on 52, off 52, on 55, off 48, off 55; waits for 1, 2");
Plays("c4~ <c e>4~ e", true,
    "3 seconds: on 48, on 52, off 48, off 52; waits for 1, 2, 3");
// Two names of one key on the piano are struck once
Plays("<cis des>4", true, "1 seconds: on 49, off 49; waits for 1");
// Three in the time of two, and then back in time
Plays(@"\tuplet 3/2 { d8 e d~ } d8", true,
    "1.5 seconds: on 50, off 50, on 52, off 52, on 50, off 50;"
    + " waits for 0.33333, 0.66667, 1, 1.5");
// A slur changes nothing here: notes last until the next one anyway
Plays("d4( e)", true, "2 seconds: on 50, off 50, on 52, off 52; waits for 1, 2");
// Each dynamic is for all the notes struck from there on: louder ones are struck harder
Strikes(@"d4 d\ppp d\pp d\p d\mp d\mf d\f d\ff d\fff d", "90 53 62 69 77 86 95 101 107 107");
Strikes(@"<d f>4\f r d d\p", "95 95 95 69");
// The note that is held on stays as loud as it was struck
Strikes(@"d4\f~ d\p d", "95 69");
// A hairpin leads evenly to the dynamic at its end
Strikes(@"d4\p\< d d d\f d", "69 78 86 95 95");
// A longer note gets more of it
Strikes(@"d4\p\< d2 d8 d d4\ff", "69 77 93 97 101");
// Without a dynamic at its end, or when that one is the other way, it goes a fixed step
Strikes(@"d4\< d d d\! d", "90 99 109 118 118");
Strikes(@"d4\f\< d d d\p", "95 104 114 69");
Strikes(@"d4\p\> d d d\!", "69 60 50 41");
// The dynamic counts too when it comes later, with a rest before it
Strikes(@"d4\p\< d d d\! r d\f", "69 78 86 95 95");
// Back to where it came from, or on to the next dynamic, past the louder one of the two
Strikes(@"d4\p\< d d\> d d\! d", "69 84 98 84 69 69");
Strikes(@"d4\f\< d d\> d d\pp", "95 99 103 82 62");
// Two in a row that go the same way share it
Strikes(@"d4\p\< d d\< d d\f", "69 76 82 88 95");
// No louder than MIDI can
Strikes(@"d4\fff\< d d d\!", "107 114 120 127");
// On a rest they are for what follows it, and a hairpin goes on until the rest it ends at
Strikes(@"d4\f r\p d", "95 69");
Strikes(@"d4\< d r\! d", "90 104 118");
Strikes(@"r4\p\< d d\f", "82 95");
// Accents are struck harder, and the short ones a little
Strikes("d4 d-. d-! d-- d-_ d-> d-^", "90 94 96 90 90 110 127");
Strikes(@"d4\p-> d d\f->-. d\fff->", "89 69 119 127");
// A staccato lasts half as long, but half a second at most; without a \tempo a quarter is
// a second long
Plays("d4-. e", true,
    "2 seconds: on 50, off 50, on 52, off 52; waits for 0.5, 1, 2");
Plays("d1-. e4", true,
    "5 seconds: on 50, off 50, on 52, off 52; waits for 0.5, 4, 5");
// A staccatissimo is an eighth of a second, a portato three quarters of the note
Plays("d4-! e-_", true,
    "2 seconds: on 50, off 50, on 52, off 52; waits for 0.125, 1, 1.75, 2");
// What is tied on is not cut short, but the end of it is
Plays("d4-.~ d-.", true, "2 seconds: on 50, off 50; waits for 0.5, 1, 1.5, 2");
Plays("<c e>4-.~ <c g>", true,
    "2 seconds: on 48, on 52, off 52, on 55, off 48, off 55; waits for 0.5, 1, 2");
Plays("d4-. e", false, "2 seconds: on 50, off 50; waits for 0.5");
// A fermata is only drawn
Plays(@"d4\fermata r\fermata e", true,
    "3 seconds: on 50, off 50, on 52, off 52; waits for 1, 2, 3");
// A tempo holds until the next one, and a dot belongs to its beat: here a quarter lasts half a
// second, then a second, and then two
Plays(@"\tempo 4 = 120 d4 r \tempo 4. = 40 e \tempo 8 = 60 r", true,
    "4 seconds: on 50, off 50, on 52, off 52; waits for 0.5, 1, 2, 4");
// The tempo at the start of a note decides how long half a second of it is
Plays(@"\tempo 4 = 240 d1-. \tempo 4 = 30 d-.", true,
    "9 seconds: on 50, off 50, on 50, off 50; waits for 0.5, 1, 1.5, 9");
// One in another staff holds too, also when it starts during a note
PlaysWith(@"r4 \tempo 4 = 120 r2.", "d2 e",
    "2.5 seconds: on 50, off 50, on 52, off 52; waits for 1.5, 2.5");
// A pickup is played right away
PlaysIn(@"4/4 \partial 4", "d4 e1", true,
    "5 seconds: on 50, off 50, on 52, off 52; waits for 1, 5");
// A bar of 4/4 has 768 ticks, and one of 3/4 has 576; the last bar may be only begun
Bars("4/4", "0: 0 to 768, 1: 768 to 1536", "d1 d4");
Bars("4/4", "0: 0 to 768, 1: 768 to 1344, 2: 1344 to 1920", @"d1 \time 3/4 d1.");
Bars("4/4", "0: 0 to 768, 1: 768 to 1344, 2: 1344 to 1728", @"d1 \time 3/4 d2. \time 2/4 d2");
Bars("4/4", "0: 0 to 576, 1: 576 to 1152", @"\time 3/4 d1.");
// Whichever staff a change is in, also when it is in both, but not when they do not agree
Bars("4/4", "0: 0 to 768, 1: 768 to 1344", "d1 d2.", @"d1 \time 3/4 d2.");
Bars("4/4", "0: 0 to 768, 1: 768 to 1344", @"d1 \time 3/4 d2.", @"d1 \time 3/4 d2.");
// An ending may stop inside a bar, but the next one starts a bar, in every staff
Bars("4/4", "0: 0 to 768, 1: 768 to 1344, 2: 1344 to 2112, 3: 2112 to 2880",
    @"\repeat volta 2 { d1 } \alternative { { d2. } { d2. } } d4 d1");
Bars("4/4", "0: 0 to 768, 1: 768 to 1344, 2: 1344 to 1920, 3: 1920 to 2496",
    @"\repeat volta 2 { d1 } \alternative { { d2. } { d2. } } d2.",
    @"\repeat volta 2 { d1 } \alternative { { d2. } { \time 3/4 d2. } } d2.");
Bars("4/4", "no meter", @"d1 \time 2/4 d2", @"d1 \time 3/4 d2.");
// The time does not change how long a note is
Plays(@"d1 \time 6/8 e4.", true,
    "5.5 seconds: on 50, off 50, on 52, off 52; waits for 4, 5.5");

// A repeat is played again, and what a tie holds on goes over to the other pass
Plays(@"\repeat volta 2 { d4 e4 } fis4", true,
    "5 seconds: on 50, off 50, on 52, off 52, on 50, off 50, on 52, off 52, on 54, off 54;"
    + " waits for 1, 2, 3, 4, 5");
Plays(@"\repeat volta 2 { d4 d4~ } d4", true,
    "5 seconds: on 50, off 50, on 50, off 50, on 50, off 50; waits for 1, 2, 3, 4, 5");
Plays(@"\repeat volta 2 { d1 } \alternative { { e4 } { fis4 } }", true,
    "10 seconds: on 50, off 50, on 52, off 52, on 50, off 50, on 54, off 54;"
    + " waits for 4, 5, 9, 10");
// The tempo is that of the pass, also when another staff has it
Plays(@"\repeat volta 2 { \tempo 4 = 120 d4 \tempo 4 = 60 e4 }", true,
    "3 seconds: on 50, off 50, on 52, off 52, on 50, off 50, on 52, off 52;"
    + " waits for 0.5, 1.5, 2, 3");
PlaysWith(@"\repeat volta 2 { \tempo 4 = 120 d4 \tempo 4 = 60 e4 }", @"\repeat volta 2 { d2 }",
    "3 seconds: on 50, off 50, on 50, off 50; waits for 1.5, 3");

// A musician stopped in the middle of a note still ends it
Plays("d4 e4", false, "2 seconds: on 50, off 50; waits for 1");

string[] crates = { "body/diana_audio", "body/diana_clock_spi", "body/diana_midi_spi" };
const string Rust = """
    use diana_music::*;
    use std::sync::{Arc, Mutex};

    fn split(meter: Meter, part: &[Event]) -> String {
        written(&split_by_bar(part, &whole(meter, &[part]))).join(" ")
    }

    /// [ starts a beam and ] ends it
    fn beams(meter: Meter, part: &[Event]) -> String {
        let mut notes = written(part);
        for group in beam_groups(part, &whole(meter, &[part])) {
            notes[group.start].push('[');
            notes[group.end - 1].push(']');
        }
        notes.join(" ")
    }

    /// The events in Luna, each with its length
    fn written(events: &[Event]) -> Vec<String> {
        events.iter().map(|event| {
            let pitches: Vec<String> = event.pitches().iter().map(|pitch| note(*pitch)).collect();
            let what = match pitches.len() {
                0 => "r".to_string(),
                1 => pitches[0].clone(),
                _ => format!("<{}>", pitches.join(" ")),
            };
            let tie = if event.is_tied() { "~" } else { "" };
            let end = if event.ends_slur() { ")" } else { "" };
            let start = if event.starts_slur() { "(" } else { "" };
            let loud = match event.dynamic() {
                Some(dynamic) => format!("\\{dynamic:?}").to_lowercase(),
                None => String::new(),
            };
            // A dynamic or a hairpin ends one too, without a sign of its own
            let is_plain = event.dynamic().is_none() && event.hairpin().is_none();
            let stop = if event.ends_hairpin() && is_plain { "\\!" } else { "" };
            let wedge = match event.hairpin() {
                Some(Hairpin::Crescendo) => "\\<",
                Some(Hairpin::Decrescendo) => "\\>",
                None => "",
            };
            let accent = if event.articulations().is_empty() { "" } else { "->" };
            let fermata = if event.has_fermata() { "\\fermata" } else { "" };
            let marks = format!("{tie}{end}{start}{stop}{loud}{wedge}{accent}{fermata}");
            let key = match event.key() {
                Some(key) => format!("\\key {:?} \\{:?} ", key.letter, key.mode).to_lowercase(),
                None => String::new(),
            };
            let clef = match event.clef() {
                Some(clef) => format!("\\clef {clef:?} ").to_lowercase(),
                None => String::new(),
            };
            let time = match event.time() {
                Some(time) => {
                    let beat = number(Length::new(time.beat, 0));
                    format!("\\time {}/{beat} ", time.beats)
                }
                None => String::new(),
            };
            let tempo = match event.tempo() {
                Some(tempo) => {
                    format!("\\tempo {} = {} ", number(tempo.beat), tempo.per_minute)
                }
                None => String::new(),
            };
            let from = if event.starts_repeat() { "|: " } else { "" };
            let to = match event.repeat_passes() {
                Some(passes) => format!(" :| {passes}"),
                None => String::new(),
            };
            let ending = match event.ending() {
                Some(ending) if ending.first == ending.last => format!("[{} ", ending.first),
                Some(ending) => format!("[{}-{} ", ending.first, ending.last),
                None => String::new(),
            };
            let to = if event.ends_ending() { " ]".to_string() } else { to };
            let length = number(event.length());
            format!("{from}{ending}{clef}{key}{time}{tempo}{what}{length}{marks}{to}")
        }).collect()
    }

    fn note(pitch: Pitch) -> String {
        let letter = format!("{:?}", pitch.letter).to_lowercase();
        let accidental = match pitch.accidental {
            Accidental::DoubleFlat => "eses",
            Accidental::Flat => "es",
            Accidental::Natural => "",
            Accidental::Sharp => "is",
            Accidental::DoubleSharp => "isis",
        };
        let up = "'".repeat((pitch.octave - 3).max(0) as usize);
        let down = ",".repeat((3 - pitch.octave).max(0) as usize);
        format!("{letter}{accidental}{up}{down}")
    }

    fn number(length: Length) -> String {
        // t is a length in a triplet, and T the last one of it
        let triplet = match length.triplet {
            None => "",
            Some(TripletPart::Inside) => "t",
            Some(TripletPart::Last) => "T",
        };
        let dots = ".".repeat(length.dots as usize);
        format!("{}{dots}{triplet}", length.duration.number())
    }

    /// Keeps what is sent on MIDI channel 1
    #[derive(Clone, Default)]
    struct Recorder(Arc<Mutex<Vec<String>>>);

    impl diana_midi_spi::MidiSink for Recorder {
        fn send(&mut self, message: &[u8]) -> Result<(), String> {
            match message[0] {
                0x90 => self.0.lock().unwrap().push(format!("on {}", message[1])),
                0x80 => self.0.lock().unwrap().push(format!("off {}", message[1])),
                other if other & 0x0F == 0 => {
                    self.0.lock().unwrap().push(format!("message {other:X}"))
                }
                _ => {}
            }
            Ok(())
        }
    }

    /// Keeps how hard each note on MIDI channel 1 is struck
    #[derive(Clone, Default)]
    struct Strikes(Arc<Mutex<Vec<String>>>);

    impl diana_midi_spi::MidiSink for Strikes {
        fn send(&mut self, message: &[u8]) -> Result<(), String> {
            if message[0] == 0x90 {
                self.0.lock().unwrap().push(message[2].to_string());
            }
            Ok(())
        }
    }

    fn score(meter: Meter, staves: &[&[Event]]) -> Score {
        let key = Key { letter: Letter::C, accidental: Accidental::Natural, mode: Mode::Major };
        let staves = staves.iter().map(|events| Staff {
            clef: Clef::Bass,
            key,
            time: meter.time,
            pickup: meter.pickup,
            events: events.to_vec(),
        }).collect();
        Score { staves }
    }

    /// The meter that music starts with, together with the changes in these staves
    fn whole(meter: Meter, staves: &[&[Event]]) -> Meter {
        score(meter, staves).meter().expect("the staves agree")
    }

    /// Where each bar starts and ends
    fn bars(meter: Meter, staves: &[&[Event]]) -> String {
        let end = meter.start() + staves[0].iter().map(|event| event.length().ticks()).sum::<u32>();
        let Some(whole) = score(meter, staves).meter() else {
            return "no meter".to_string();
        };
        let bars: Vec<String> = whole.bars(end).iter().map(|bar| {
            format!("{}: {} to {}", bar.index, bar.start, bar.end)
        }).collect();
        bars.join(", ")
    }

    /// The first of the staves as it is played
    fn unfolded(meter: Meter, staves: &[&[Event]]) -> String {
        written(&score(meter, staves).unfolded().staves[0].events).join(" ")
    }

    fn strikes(meter: Meter, part: &[Event]) -> String {
        let strikes = Strikes::default();
        let player = diana_audio::MidiPlayer::new(Some(Box::new(strikes.clone())));
        let mut clock = Clock { moments: Vec::new(), goes_on: true };
        let part = part.to_vec();
        diana_audio::Musician::new("test", part, meter, Vec::new(), player).play(&mut clock);
        strikes.0.lock().unwrap().join(" ")
    }

    /// Never sleeps, and keeps every moment it should wait for
    struct Clock {
        moments: Vec<String>,
        goes_on: bool,
    }

    impl diana_clock_spi::Waiter for Clock {
        fn wait_until(&mut self, since_start: std::time::Duration) -> bool {
            self.moments.push(seconds(since_start));
            self.goes_on
        }
    }

    /// Rounded to a hundred thousandth
    fn seconds(time: std::time::Duration) -> String {
        ((time.as_secs_f64() * 100_000.0).round() / 100_000.0).to_string()
    }

    /// The first of the staves, at the tempos of all of them
    fn plays(meter: Meter, staves: &[&[Event]], goes_on: bool) -> String {
        let recorder = Recorder::default();
        let player = diana_audio::MidiPlayer::new(Some(Box::new(recorder.clone())));
        let played = score(meter, staves).unfolded();
        let meter = played.meter().expect("the staves agree");
        let tempos = played.tempo_changes();
        let part = played.staves[0].events.clone();
        let mut musician = diana_audio::Musician::new("test", part, meter, tempos, player);
        let lasts = seconds(musician.duration());
        let mut clock = Clock { moments: Vec::new(), goes_on };
        musician.play(&mut clock);
        let sent = recorder.0.lock().unwrap().join(", ");
        format!("{lasts} seconds: {sent}; waits for {}", clock.moments.join(", "))
    }
    """;
string[] questions = new string[cases.Count];
for (int i = 0; i < questions.Length; i++) questions[i] = cases[i].Question;
string[] answers = LunaMusic.Ask("music", crates, Rust, questions);
for (int i = 0; i < answers.Length; i++)
{
    Check.Equal(cases[i].Name, cases[i].Expected, answers[i]);
}

return Check.Result();

// Most of these take pairs, one after the other: pairs[i] is what is asked about, pairs[i + 1]
// the answer

void Fifths(params string[] pairs)
{
    for (int i = 0; i < pairs.Length; i += 2)
    {
        Ask("fifths of " + pairs[i], LunaMusic.Key(pairs[i]) + ".fifths()", pairs[i + 1]);
    }
}

void Alteration(string key, params string[] pairs)
{
    for (int i = 0; i < pairs.Length; i += 2)
    {
        string letter = LunaMusic.Letter(pairs[i]);
        string question = LunaMusic.Key(key) + ".alteration(" + letter + ")";
        Ask(key + " does to " + pairs[i], question, pairs[i + 1]);
    }
}

void Lasts(params string[] pairs)
{
    for (int i = 0; i < pairs.Length; i += 2)
    {
        string question = LunaMusic.Length(pairs[i]) + ".ticks()";
        Ask("length of " + pairs[i], question, pairs[i + 1]);
    }
}

void BarLasts(params string[] pairs)
{
    for (int i = 0; i < pairs.Length; i += 2)
    {
        string question = LunaMusic.Time(pairs[i]) + ".bar_ticks()";
        Ask("a bar of " + pairs[i], question, pairs[i + 1]);
    }
}

void Split(string meter, string notes, string expected)
{
    string question = "split(" + LunaMusic.Meter(meter) + ", " + LunaMusic.Part(notes) + ")";
    Ask(meter + " split " + notes, question, expected);
}

void Bars(string meter, string expected, params string[] staves)
{
    List<string> parts = new List<string>();
    foreach (string staff in staves) parts.Add(LunaMusic.Part(staff));
    string question = "bars(" + LunaMusic.Meter(meter) + ", &[" + string.Join(", ", parts) + "])";
    Ask(meter + " bars of " + string.Join(" over ", staves), question, expected);
}

void Unfolded(string notes, string expected)
{
    string question = "unfolded(" + LunaMusic.Meter("4/4") + ", &[" + LunaMusic.Part(notes) + "])";
    Ask(notes + " as played", question, expected);
}

void Beams(string meter, string notes, string expected)
{
    string question = "beams(" + LunaMusic.Meter(meter) + ", " + LunaMusic.Part(notes) + ")";
    Ask(meter + " beams " + notes, question, expected);
}

void Plays(string notes, bool goesOn, string expected)
{
    PlaysIn("4/4", notes, goesOn, expected);
}

// What is played of the notes, with another staff that is not played
void PlaysWith(string other, string notes, string expected)
{
    string staves = LunaMusic.Part(notes) + ", " + LunaMusic.Part(other);
    string question = "plays(" + LunaMusic.Meter("4/4") + ", &[" + staves + "], true)";
    Ask(notes + " with " + other, question, expected);
}

void PlaysIn(string meter, string notes, bool goesOn, string expected)
{
    string inRust = goesOn ? "true" : "false";
    string question = "plays(" + LunaMusic.Meter(meter) + ", &[" + LunaMusic.Part(notes) + "], "
        + inRust + ")";
    Ask(meter + " plays " + notes, question, expected);
}

// How hard each of the notes is struck, up to 127
void Strikes(string notes, string expected)
{
    string question = "strikes(" + LunaMusic.Meter("4/4") + ", " + LunaMusic.Part(notes) + ")";
    Ask("strikes of " + notes, question, expected);
}

// They are all asked together at the end, in one Rust program
void Ask(string name, string question, string expected)
{
    cases.Add(new MusicCase(name, question, expected));
}

/// <summary>A question in Rust, and what it should answer</summary>
class MusicCase
{
    public readonly string Name;
    public readonly string Question;
    public readonly string Expected;

    public MusicCase(string name, string question, string expected)
    {
        Name = name;
        Question = question;
        Expected = expected;
    }
}
