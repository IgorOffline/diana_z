#:include common/LunaMusic.cs

// How music is counted, cut at the barlines, grouped under beams and played over MIDI

using System;
using System.Collections.Generic;

List<MusicCase> cases = new List<MusicCase>();

// How many sharps a key has, or flats when below zero, around the circle of fifths
Fifths(
    @"c \lydian", "1",
    @"g \mixolydian", "0",
    @"d \dorian", "0",
    @"e \phrygian", "0",
    @"b \locrian", "0",
    @"bes \dorian", "-4",
    @"cis \locrian", "2",
    @"fis \lydian", "7",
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
    @"ees \minor", "-6",
    @"dis \major", "9",
    @"bes \minor", "-5",
    @"feses \major", "-15");

// What the key does to a letter: 1 for a sharp, -1 for a flat, and twice as much for double ones
Alteration(@"d \major", "f", "1", "c", "1", "g", "0");
Alteration(@"f \major", "b", "-1", "e", "0");
Alteration(@"ees \major", "b", "-1", "e", "-1", "a", "-1", "d", "0");
Alteration(@"cis \major", "f", "1", "b", "1");
Alteration(@"dis \major", "f", "2", "c", "2", "g", "1", "b", "1");
Alteration(@"fes \major", "b", "-2", "e", "-1", "f", "-1");
Alteration(@"g \dorian", "b", "-1", "e", "0");
Alteration(@"cisis \major", "f", "2", "b", "2");

// In ticks, 20160 to a quarter: a dot adds half, and a second one a quarter more
Lasts("4", "20160", "4.", "30240", "4..", "35280", "16..", "8820", "32", "2520", "64..", "2205");
BarLasts("7/4", "141120", "6/8", "60480", "3/64", "3780");

// Notes inside their bar are left alone
Split("4/4", "d4 d4 d4 d4 d4 d4 d4 d4", "d4 d4 d4 d4 d4 d4 d4 d4");
// A note across the barline becomes tied notes, in the fewest written lengths
Split("4/4", "d2 d1", "d2 d2~ d2");
Split("4/4", "r2 d2. r4 r2", "r2 d2~ d4 r4 r2");
// A note longer than a bar is cut at every barline
Split("2/4", "d1.", "d2~ d2~ d2");
// A tied note stays tied on, and rests are cut without ties
Split("4/4", "r2 d1~ d4 r1", "r2 d2~ d2~ d4 r4 r2.");
// Pieces may be as short as a 128th
Split("1/8", "d16.. d16..", "d16.. d64~ d16.");
Split("2/8", "d8 d16. d16.", "d8 d16. d32~ d16");
Split("1/8", "d16. d32. d32.", "d16. d32~ d64 d32.");
Split("1/16", "d32. d32.", "d32. d64~ d32");
Split("1/16", "d64. d32. d8", "d64. d32~ d128~ d128 d32..~ d16~ d128");
Split("1/8", @"\repeat unfold 5 { d64.. } r8", "d64.. d64.. d64.. d64.. d64~ d128. r8");
// And as long as a double whole
Split("4/2", @"d1 d\breve. r\breve", @"d1 d1~ d\breve r\breve");
// The last note would need a piece of 5/256, which cannot be written, so it stays whole
Split("1/16", "d64.. d64.. d64.. r8", "d64.. d64.. d64.. r8");
// A slur goes over all the pieces of its notes, but two slurs on one note do not overlap
Split("4/4", "r2. d2( e2)", "r2. d4~( d4 e4~ e4)");
Split("4/4", "d2.( d2)( e4)", "d2.( d4~) d4( e4)");
// So does a longer slur, but a trill with a wavy line ends where its last note starts, and so do
// words with a dashed one
Split("4/4", @"r2. d2\( e2\)", @"r2. d4~\( d4 e4~ e4\)");
Split("4/4", @"d2.\( d2\)\( e4\)", @"d2.\( d4~\) d4\( e4\)");
Split("4/4", @"r2. d2\startTrillSpan e2\stopTrillSpan",
    @"r2. d4~\startTrillSpan d4 e4~\stopTrillSpan e4");
Split("4/4",
    @"r2. d2\tweak bound-details.left.text ""rit."" \startTextSpan e2\stopTextSpan",
    @"r2. d4~'rit.'\startTextSpan d4 e4~\stopTextSpan e4");
// All pieces of a note have the sides that the music asks for
AskSides(@"\stemUp \tieDown r2. d2", "- Above/Below Above/Below");
// The dynamic of a note that is cut is only at its start
Split("4/4", @"r2. d2\p", @"r2. d4~\p d4");
Split("4/4", @"r2. r2\p", @"r2. r4\p r4");
Split("4/4", @"r2. d2\< e2\!", @"r2. d4~\< d4 e4~\! e4");
Split("4/4", @"r2. d2\cresc e2\dim f4\!", @"r2. d4~\cresc d4 e4~\dim e4 f4\!");
Split("4/4", "r2. d2->", "r2. d4~-> d4");
// A fermata is at its end
Split("4/4", @"r2. d2\fermata r2 r2\fermata",
    @"r2. d4~ d4\fermata r4 r4 r4 r4\fermata");
// So are its ornaments
Split("4/4", @"r2. d2\trill\open", "r2. d4~TrillOpen d4");
// A rest that fills its bar stays whole, however long the bar is
Split("4/4", "R1*2 r1", "rbar4 rbar4 r1");
Split("5/4", @"\time 5/4 R1*5/4 d1", @"\time 5/4 rbar5 d1");
Split("4/4", @"r2. d2\longfermata r2.", @"r2. d4~ d4\longfermata r4 r2");
Split("4/4", @"R1\p\fermata d1", @"rbar4\p\fermata d1");
// Its fingers are at its start
Split("4/4", "r2. d2-1-2 <c-1 e-3>2", "r2. d4~-1-2 d4 <c-1 e-3>4~ <c e>4");
// A bow stroke is at its start
Split("4/4", "r2. d!2 <c e?>2", "r2. d!4~ d4 <c e?>4~ <c e>4");
Split("4/4", @"r2. d2\sustainOn e\sustainOff",
    @"r2. d4~\sustainOn d4 e4~\sustainOff e4");
Split("4/4", @"r2. d2\unaCorda\sostenutoOn e\treCorde\sostenutoOff",
    @"r2. d4~\sostenutoOn\unaCorda d4 e4~\sostenutoOff\treCorde e4");
// A mark is only at the start of a note; its letters have no I, and go on with two after the Z
Split("4/4", @"r2. \mark \default d2 \mark 26 e2", @"r2. \mark A d4~ d4 \mark AA e4~ e4");
Split("4/4", @"\mark 8 d4 \mark 9 d \mark 25 d \mark 26 d",
    @"\mark H d4 \mark J d4 \mark Z d4 \mark AA d4");
Split("4/4", @"\mark 50 d4 \mark 51 d \mark 650 d \mark 651 d",
    @"\mark AZ d4 \mark BA d4 \mark ZZ d4 \mark AAA d4");
// What is at the barline after a note is after its last part
Split("4/4", @"r2. \textMark ""Trio"" d2 e2.", "r2. d4~ from Trio d4 e4~ e2");
Split("4/4", @"r2. d2 \textEndMark ""Fine"" e2. \segnoMark \default",
    "r2. d4~ d4 until Fine e4~ e2 Segno(1)");
Split("4/4", @"\mark ""Solo"" d1", @"\mark Solo d1");
Split("4/4", @"r2. d2\downbow d2\upbow", @"r2. d4~\downbow d4 d4~\upbow d4");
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
    + "])", "0: 0 to 80640, 1: 80640 to 141120, 2: 141120 to 201600");
// A tempo, a key and a clef start at the first piece
Split("4/4", @"d2. \clef alto e2", @"d2. \clef alto e4~ e4");
Split("4/4", @"d2. \key g \major e2", @"d2. \key g \major e4~ e4");
Split("4/4", @"d2. \tempo 4. = 90 e2", @"d2. \tempo 4. = 90 e4~ e4");
Split("4/4", @"d2. \tempo ""a"" 4. = 90 e2", @"d2. \tempo ""a"" 4. = 90 e4~ e4");
Split("4/4", @"d2. e2^""a""_""b""", @"d2. e4~^""a""_""b"" e4");
Split("4/4", @"d2. \tempo ""a"" e2", @"d2. \tempo ""a"" e4~ e4");
// A triplet stays as it is, even over the middle of a bar, and what follows it is cut as usual
Split("4/4", @"d4 \tuplet 3/2 { d4 d d } d2", "d4 d4t d4t d4T d4~ d4");
Split("4/4", @"\tuplet 5/4 { d4 d d d d }", "d4t d4t d4t d4t d4T");
// So does a note whose pieces would be no longer than the strokes of its tremolo
Split("4/4", "d4. d4:16 d4.", "d4. d8~ d8 d4.");
Split("4/4", "d4. d4:8 d4.", "d4. d4 d4.");

// The repeat signs stay around all pieces of a note
Split("4/4", @"\repeat volta 2 { d2. e2 } d2.", "|: d2. e4~ e4 :| 2 d4~ d2");

// Each ending but the first starts a bar; [1-2 is an ending for passes 1 and 2, and ] ends one
Split("4/4", @"\repeat volta 2 { d1 } \alternative { { d2. } { e2. } } e2",
    "|: d1 [1 d2. ] [2 e2. ] e4~ e4");
Split("4/4", @"\repeat volta 3 { d1 } \alternative { { d1. } { e1 } } e2",
    "|: d1 [1-2 d1~ d2 ] [3 e1 ] e2");
// Repeats that start and end together stay around all pieces too
Split("4/4", @"\repeat volta 3 { \repeat volta 2 { d1. } } d2", "|: |: d1~ d2 :| 2 :| 3 d2");

// What is between repeat signs is played as often as the second one says
Unfolded("d4 e4 r2", "d4 e4 r2");
Unfolded(@"\repeat volta 2 { d4 e4 } r2", "d4 e4 d4 e4 r2");
Unfolded(@"d4 \repeat volta 3 { e4 } \repeat volta 2 { fis4 } r4", "d4 e4 e4 e4 fis4 fis4 r4");
Unfolded(@"\repeat volta 2 { \tempo ""a"" d4 e4 }",
    @"\tempo ""a"" d4 e4 \tempo ""a"" d4 e4");
Unfolded(@"\repeat volta 2 { \tempo 4 = 90 d4\p e4( } d4)",
    @"\tempo 4 = 90 d4\p e4( \tempo 4 = 90 d4\p e4( d4)");

// Every pass has its own ending, and what comes next is played once
Unfolded(@"\repeat volta 2 { d1 } \alternative { { e4 } { fis4 } } r4",
    "d1 e4 d1 fis4 r4");
Unfolded(@"e1 \repeat volta 4 { d1 } \alternative { { e4 } { fis4 } { g4 } } r4",
    "e1 d1 e4 d1 e4 d1 fis4 d1 g4 r4");
Unfolded(@"\repeat volta 2 { d1 } \alternative { { e4 } { fis1 } } \repeat volta 2 { g1 }",
    "d1 e4 d1 fis1 g1 g1");

// A repeat inside another one is played as often in each pass
Unfolded(@"\repeat volta 2 { d4 \repeat volta 2 { e4 } fis4 } r4",
    "d4 e4 e4 fis4 d4 e4 e4 fis4 r4");
Unfolded(@"\repeat volta 2 { \repeat volta 2 { d4 } e4 }", "d4 d4 e4 d4 d4 e4");
Unfolded(@"\repeat volta 2 { d4 \repeat volta 3 { e4 } } r4", "d4 e4 e4 e4 d4 e4 e4 e4 r4");
Unfolded(@"\repeat volta 2 { \repeat volta 2 { d4 } } r4", "d4 d4 d4 d4 r4");
Unfolded(@"\repeat volta 2 { d4 \repeat volta 2 { e4 \repeat volta 2 { fis4 } } } r4",
    "d4 e4 fis4 fis4 e4 fis4 fis4 d4 e4 fis4 fis4 e4 fis4 fis4 r4");
Unfolded(@"\repeat volta 2 { d4 \repeat volta 2 { e4 } \repeat volta 2 { fis4 } } r4",
    "d4 e4 e4 fis4 fis4 d4 e4 e4 fis4 fis4 r4");
// Either of the two may have endings, or both
Unfolded(@"\repeat volta 2 { \repeat volta 2 { d1 } \alternative { { e1 } { fis1 } } } r1",
    "d1 e1 d1 fis1 d1 e1 d1 fis1 r1");
Unfolded(@"\repeat volta 2 { d1 \repeat volta 2 { e1 } } \alternative { { fis1 } { g1 } } r1",
    "d1 e1 e1 fis1 d1 e1 e1 g1 r1");
Unfolded(@"\repeat volta 2 { d1 } \alternative { { \repeat volta 2 { e1 } } { fis1 } } r1",
    "d1 e1 e1 d1 fis1 r1");
Unfolded(@"\repeat volta 2 { d1 } \alternative { { e1 } { \repeat volta 2 { fis1 } } } r1",
    "d1 e1 d1 fis1 fis1 r1");
Unfolded(@"\repeat volta 3 { d1 } \alternative { { \repeat volta 2 { e1 } \alternative "
    + "{ { fis1 } { g1 } } } { a1 } } r1",
    "d1 e1 fis1 e1 g1 d1 e1 fis1 e1 g1 d1 a1 r1");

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
Beams("2/2", "d8 d8 d8 d128 d128 d64 d32 d16 d2", "d8[ d8] d8[ d128 d128 d64 d32 d16] d2");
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
// Five eighths in the time of four share a beam for half a bar, and seven sixteenths one for a beat
Beams("4/4", @"\tuplet 5/4 { d8 d d d d } d8 d d d", "d8t[ d8t d8t d8t d8T] d8[ d8 d8 d8]");
Beams("4/4", @"\tuplet 7/4 { d16 d d d d d d } d8 d d2",
    "d16t[ d16t d16t d16t d16t d16t d16T] d8[ d8] d2");
Beams("6/8", @"\tuplet 2/3 { d8 d } \tuplet 4/3 { d8 d d d }", "d8t[ d8T] d8t[ d8t d8t d8T]");
// Ten sixteenths in the time of eight fill two beats, each with a beam of its own
Beams("4/4", @"\tuplet 10/8 { d16 d d d d d d d d d } d2",
    "d16t[ d16t d16t d16t d16t] d16t[ d16t d16t d16t d16T] d2");
// Three eighths of a triplet fill a beat; they do not count as plain eighths
Beams("4/4", @"\tuplet 3/2 { d8 d d } d8 d d d", "d8t[ d8t d8T] d8[ d8] d8[ d8]");
Beams("4/4", @"\tuplet 3/2 { d8 r d } \tuplet 3/2 { d4 d8 }", "d8t r8t d8T d4t d8T");
// A dotted eighth off the beat does not go on over the next beat
Beams("3/4", "r4 d16 d8. d8 r8", "r4 d16[ d8.] d8 r8");
Beams("3/4", "r4 r16 d8. d8 d8", "r4 r16 d8. d8[ d8]");
Beams("3/8", "r16 d8. d8", "r16 d8. d8");
Beams("3/8", "d8. d16 d8", "d8.[ d16 d8]");
// Grace notes are not in the way
Beams("4/4", @"d8 \grace { e16 f } d8 d d d2", "d8[ d8 d8 d8] d2");
// Those set by hand, also over rests, and the others go around them
Beams("4/4", "d8[ d] d d d[ d d d]", "d8[ d8] d8[ d8] d8[ d8 d8 d8]");
Beams("4/4", "d8 d[ d] d d2", "d8 d8[ d8] d8 d2");
Beams("4/4", "d8 d d[ r d] d d4", "d8[ d8] d8[ r8 d8] d8 d4");
Beams("3/4", "d8 d d d[ d d]", "d8[ d8 d8] d8[ d8 d8]");
Beams("4/4", @"d8\noBeam d d d d d\noBeam d d", "d8 d8[ d8 d8] d8 d8 d8[ d8]");
Beams("4/4", @"\tuplet 3/2 { d16 d d } d8 d2.", "d16t[ d16t d16T d8] d2.");

// Dots last longer, ties are held and rests are silent: fis is struck once, and the rest ends it
// Each moment waited for is in seconds from the start; true lets the musician go on
Plays("d4. e8 fis2~ fis4 r4", true,
    "6 seconds: on 50, off 50, on 52, off 52, on 54, off 54; waits for 1.5, 2, 4, 5, 6");
// The shortest notes and rests keep their place in time
Plays("d32 r64 e64 r16 f8", true,
    "1 seconds: on 50, off 50, on 52, off 52, on 53, off 53;"
    + " waits for 0.125, 0.1875, 0.25, 0.5, 1");
Plays("d128 e128. r64 d8", true,
    "0.64063 seconds: on 50, off 50, on 52, off 52, on 50, off 50;"
    + " waits for 0.03125, 0.07813, 0.14063, 0.64063");
// And a double whole lasts as long as two whole ones
Plays(@"d\breve e1", true, "12 seconds: on 50, off 50, on 52, off 52; waits for 8, 12");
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
// Five in the time of four, and two in the time of three
Plays(@"\tuplet 5/4 { d8 e d e d } e4", true,
    "3 seconds: on 50, off 50, on 52, off 52, on 50, off 50, on 52, off 52, on 50, off 50,"
    + " on 52, off 52; waits for 0.4, 0.8, 1.2, 1.6, 2, 3");
Plays(@"\tuplet 2/3 { d8 e } d", true,
    "2 seconds: on 50, off 50, on 52, off 52, on 50, off 50; waits for 0.75, 1.5, 2");
// A tremolo strikes a note again and again, also in a triplet and in a chord
Plays("d4:8 e", true,
    "2 seconds: on 50, off 50, on 50, off 50, on 52, off 52; waits for 0.5, 1, 2");
Plays("<d f>4:8", true,
    "1 seconds: on 50, on 53, off 50, off 53, on 50, on 53, off 50, off 53; waits for 0.5, 1");
Plays(@"\tuplet 3/2 { d4:8 e f }", true,
    "2 seconds: on 50, off 50, on 50, off 50, on 52, off 52, on 53, off 53;"
    + " waits for 0.33333, 0.66667, 1.33333, 2");
// The first stroke of it holds a tie on, and the last one is held
Plays("d4~ d:8~ d", true, "3 seconds: on 50, off 50, on 50, off 50; waits for 1, 1.5, 2, 3");
// Each stroke is short in a staccato
Plays("d4:8-.", true,
    "1 seconds: on 50, off 50, on 50, off 50; waits for 0.25, 0.5, 0.75, 1");
// A slide is only a line: each note keeps its own pitch
Plays(@"d4\glissando e", true, "2 seconds: on 50, off 50, on 52, off 52; waits for 1, 2");
// A slur changes nothing here: notes last until the next one anyway
Plays("d4( e)", true, "2 seconds: on 50, off 50, on 52, off 52; waits for 1, 2");
// Each dynamic is for all the notes struck from there on: louder ones are struck harder
Strikes(@"d4 d\ppp d\pp d\p d\mp d\mf d\f d\ff d\fff d", "90 53 62 69 77 86 95 101 107 107");
Strikes(@"<d f>4\f r d d\p", "95 95 95 69");
Strikes(@"d4\ppppp d\pppp d\ffff d\fffff", "31 43 116 120");
// A sudden one is for its own note: at least as loud as an f, and louder than what is before it
Strikes(@"d4\ppp d\sf d d\mf d\sfz d d\f d\fz d d\fff d\rfz d",
    "53 95 53 86 114 86 95 123 95 107 127 107");
// After these it is soft
Strikes(@"d4\f d\fp d d\ff d\sfp d", "95 123 69 101 127 69");
// It ends a hairpin, which goes as far as it would without it
Strikes(@"d4\p\< d\sfz d d\f", "69 123 95 95");
Strikes(@"d4\p\< d\fp d", "69 127 69");
// The note that is held on stays as loud as it was struck
Strikes(@"d4\f~ d\p d", "95 69");
// A hairpin leads evenly to the dynamic at its end
Strikes(@"d4\p\< d d d\f d", "69 78 86 95 95");
// A longer note gets more of it
// A word in its place sounds the same
Strikes(@"d4\p\cresc d d d\f d", "69 78 86 95 95");
Strikes(@"d4\f\decresc d d d\p", "95 86 78 69");
Strikes(@"d4\f\dim d d d\p", "95 86 78 69");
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
// Grace notes are as loud as what is before them, without the accent of the note after them
Strikes(@"d4\p \grace e8 d4\f \grace e8 d4->", "69 69 95 95 115");
// No louder than MIDI can
Strikes(@"d4\fff\< d d d\!", "107 114 120 127");
// On a rest they are for what follows it, and a hairpin goes on until the rest it ends at
Strikes(@"d4\f r\p d", "95 69");
Strikes(@"d4\< d r\! d", "90 104 118");
Strikes(@"r4\p\< d d\f", "82 95");
// Accents are struck harder, and the short ones a little
Strikes("d4 d-. d-! d-- d-_ d-> d-^", "90 94 96 90 90 110 127");
Strikes(@"d4\p-> d d\f->-. d\fff->", "89 69 119 127");
// Only the first stroke of a tremolo has the accent, and a hairpin goes on over all of them
Strikes("d4:8-> d", "110 90 90");
Strikes(@"d2:8\p\< d4\f", "69 76 82 88 95");
// Each of two voices has its own loudness, also in the next two, and is as loud as the staff
// before that; then the staff goes on as it was
Strikes(@"c4\mf << { d\p e } \\ { g\f a } >> b", "86 69 69 86");
StrikesSecond(@"c4\mf << { d\p e } \\ { g\f a } >> b", "95 95");
StrikesOf(2, @"c4\mf << { d\p e } \\ { g\f a } \\ { b\ff c' } >> b", "101 101");
StrikesOf(3, @"c4\mf << { d\p } \\ { g\f } \\ { b } \\ { e\pp } >> r2", "62");
// Over a repeat sign the second voice plays like the same music on its own
StrikesOf(0, @"\repeat volta 2 { e2\p e\< } e2 e\f", "69 69 82 95");
StrikesSecond(@"<< { \repeat volta 2 { c'1 } d' } \\ { e2\p e\< e2 e\f } >>",
    "69 69 82 95");
StrikesOf(0, @"\repeat volta 2 { e1\p~ } e", "69");
StrikesSecond(@"<< { \repeat volta 2 { c'1 } d' } \\ { e1\p~ e } >>", "69");
Strikes(@"c4\mf << { d e\p } \\ { g a } >> b", "86 86 69 86");
StrikesSecond(@"c4\mf << { d e\p } \\ { g a } >> b", "86 86");
Strikes(@"<< { d4\p } \\ { g\f } >> << { e } \\ { a } >> c << { d } \\ { g } >>", "69 69 90 90");
StrikesSecond(@"<< { d4\p } \\ { g\f } >> << { e } \\ { a } >> c << { d } \\ { g } >>",
    "95 95 90");
Strikes(@"<< { d4\p\< e f g\f } \\ { a4\f\> a a a\p } >>", "69 78 86 95");
StrikesSecond(@"<< { d4\p\< e f g\f } \\ { a4\f\> a a a\p } >>", "95 86 78 69");
StrikesSecond(@"c4\p\< << { d e } \\ { g g\f } >> c\f", "78 95");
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
// A bow stroke is only drawn
Plays(@"d4\downbow r e\upbow", true,
    "3 seconds: on 50, off 50, on 52, off 52; waits for 1, 2, 3");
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
// So does one in another voice, in every pass
Plays(@"<< { d1 } \\ { s2 \tempo 4 = 120 s2 } >>", true,
    "3 seconds: on 50, off 50; waits for 3");
Plays(@"<< { \repeat volta 2 { d1 } e } \\ { s2 \tempo 4 = 120 s2 s1 } >>", true,
    "7 seconds: on 50, off 50, on 50, off 50, on 52, off 52; waits for 3, 5, 7");
// A triplet inside a triplet is faster still, also in the strokes of a tremolo
Plays(@"\tuplet 3/2 { d2 \tuplet 3/2 { e4 d e } d2 } r1", true,
    "8 seconds: on 50, off 50, on 52, off 52, on 50, off 50, on 52, off 52, on 50, off 50;"
    + " waits for 1.33333, 1.77778, 2.22222, 2.66667, 4, 8");
Plays(@"\tuplet 3/2 { \tuplet 3/2 { d2:8 e4 } d2 d }", true,
    "4 seconds: on 50, off 50, on 50, off 50, on 50, off 50, on 50, off 50, on 52, off 52,"
    + " on 50, off 50, on 50, off 50;"
    + " waits for 0.22222, 0.44444, 0.66667, 0.88889, 1.33333, 2.66667, 4");
// So are the voices inside a triplet
Plays(@"\tuplet 3/2 { d2 << { e2 d } \\ { c1 } >> }", true,
    "4 seconds: on 50, off 50, on 52, off 52, on 50, off 50; waits for 1.33333, 2.66667, 4");
// A pickup is played right away
PlaysIn(@"4/4 \partial 4", "d4 e1", true,
    "5 seconds: on 50, off 50, on 52, off 52; waits for 1, 5");
// A bar of 4/4 has 80640 ticks, and one of 3/4 has 60480; the last bar may be only begun
Bars("4/4", "0: 0 to 80640, 1: 80640 to 161280", "d1 d4");
Bars("4/4", "0: 0 to 80640, 1: 80640 to 141120, 2: 141120 to 201600", @"d1 \time 3/4 d1.");
Bars("4/4", "0: 0 to 80640, 1: 80640 to 141120, 2: 141120 to 181440",
    @"d1 \time 3/4 d2. \time 2/4 d2");
Bars("4/4", "0: 0 to 60480, 1: 60480 to 120960", @"\time 3/4 d1.");
// Whichever staff a change is in, also when it is in both, but not when they do not agree
Bars("4/4", "0: 0 to 80640, 1: 80640 to 141120", "d1 d2.", @"d1 \time 3/4 d2.");
Bars("4/4", "0: 0 to 80640, 1: 80640 to 141120", @"d1 \time 3/4 d2.", @"d1 \time 3/4 d2.");
// An ending may stop inside a bar, but the next one starts a bar, in every staff
Bars("4/4", "0: 0 to 80640, 1: 80640 to 141120, 2: 141120 to 221760, 3: 221760 to 302400",
    @"\repeat volta 2 { d1 } \alternative { { d2. } { d2. } } d4 d1");
Bars("4/4", "0: 0 to 80640, 1: 80640 to 141120, 2: 141120 to 201600, 3: 201600 to 262080",
    @"\repeat volta 2 { d1 } \alternative { { d2. } { d2. } } d2.",
    @"\repeat volta 2 { d1 } \alternative { { d2. } { \time 3/4 d2. } } d2.");
Bars("4/4", "no meter", @"d1 \time 2/4 d2", @"d1 \time 3/4 d2.");
// One in the second of two voices is for all of them too, also at the start
Bars("4/4", "0: 0 to 80640, 1: 80640 to 141120, 2: 141120 to 201600",
    @"<< { c'1 d'2. } \\ { e1 \time 3/4 f2. } >> d2.");
Bars("4/4", "0: 0 to 80640, 1: 80640 to 141120, 2: 141120 to 201600",
    @"<< { c'1 d'2. } \\ { e1 f2. } \\ { g1 \time 3/4 a2. } >> d2.");
Bars("4/4", "0: 0 to 60480, 1: 60480 to 120960", @"<< { d'2. } \\ { \time 3/4 d2. } >> d2.");
// Grace notes sound at the end of what is before them, which is as much shorter, but not by more
// than half; before the first note they take the time from that one
Plays(@"d4 \grace e8 fis4", true,
    "2 seconds: on 50, off 50, on 52, off 52, on 54, off 54; waits for 0.8875, 1, 2");
Plays(@"d8 \grace { e8 e8 e8 e8 } fis4", true,
    "1.5 seconds: on 50, off 50, on 52, off 52, on 52, off 52, on 52, off 52, on 52, off 52,"
    + " on 54, off 54; waits for 0.25, 0.3125, 0.375, 0.4375, 0.5, 1.5");
Plays(@"\grace e8 fis4", true,
    "1 seconds: on 52, off 52, on 54, off 54; waits for 0.1125, 1");
Plays(@"d4-. \grace e8 fis4", true,
    "2 seconds: on 50, off 50, on 52, off 52, on 54, off 54; waits for 0.5, 0.8875, 1, 2");
Plays(@"d4~ \grace e8 d4", true,
    "2 seconds: on 50, on 52, off 52, off 50; waits for 0.8875, 1, 2");
Plays(@"r4 \grace <d e>16 fis4", true,
    "2 seconds: on 50, on 52, off 50, off 52, on 54, off 54; waits for 0.94375, 1, 2");
Plays(@"\repeat volta 2 { \grace e8 d4 }", true,
    "2 seconds: on 52, off 52, on 50, off 50, on 52, off 52, on 50, off 50;"
    + " waits for 0.1125, 0.8875, 1, 2");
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

// A rest lasts as long as its bar
Plays(@"\time 5/4 R1*5/2 \time 3/8 R4. \time 4/4 d4", true,
    "12.5 seconds: on 50, off 50; waits for 5, 10, 11.5, 12.5");

// Under an octave sign the notes sound as they are written in Luna
Plays(@"\ottava 1 d4 \ottava 0 e4", true,
    "2 seconds: on 50, off 50, on 52, off 52; waits for 1, 2");

// A q sounds like the chord that it repeats
Plays("<d fis>4 q", true,
    "2 seconds: on 50, on 54, off 50, off 54, on 50, on 54, off 50, off 54; waits for 1, 2");

// So does a length alone
Plays("d4 8 8", true,
    "2 seconds: on 50, off 50, on 50, off 50, on 50, off 50; waits for 1, 1.5, 2");

// Silence is as long without a rest
Plays("d4 s e", true, "3 seconds: on 50, off 50, on 52, off 52; waits for 1, 2, 3");

// A new line of music is only seen
Plays(@"d1 \break", true, "4 seconds: on 50, off 50; waits for 4");

// A breath mark does not shorten its note
Plays(@"d4 \breathe e4", true, "2 seconds: on 50, off 50, on 52, off 52; waits for 1, 2");

// Ties to nothing and from nothing change nothing that is played
Plays(@"d4\laissezVibrer d\repeatTie", true,
    "2 seconds: on 50, off 50, on 50, off 50; waits for 1, 2");

// The notes of an arpeggio still start together
Plays(@"<d e>4\arpeggio", true, "1 seconds: on 50, on 52, off 50, off 52; waits for 1");

// A barline takes no time, wherever it is
Plays(@"d4 \bar ""||"" e4", true, "2 seconds: on 50, off 50, on 52, off 52; waits for 1, 2");

// An ornament is only drawn
Plays(@"d4\trill e4\stopped", true, "2 seconds: on 50, off 50, on 52, off 52; waits for 1, 2");

// The pedal goes down before its note is struck, and up after the note before it ends
Plays(@"d4\sustainOn e f\sustainOff\sustainOn g\sustainOff", true,
    "4 seconds: pedal 127, on 50, off 50, on 52, off 52, pedal 0, pedal 127, on 53, off 53,"
    + " pedal 0, on 55, off 55; waits for 1, 2, 3, 4");
// It goes down once, and up at the end when the music does not say where
Plays(@"d4\sustainOn e\sustainOn", true,
    "2 seconds: pedal 127, on 50, off 50, on 52, off 52, pedal 0; waits for 1, 2");
Plays(@"d4\sustainOn r\sustainOff", true,
    "2 seconds: pedal 127, on 50, off 50, pedal 0; waits for 1, 2");
Plays(@"d4\sustainOn e", false, "2 seconds: pedal 127, on 50, off 50, pedal 0; waits for 1");
// The middle pedal goes down after its note is struck, as it holds only what sounds already; the
// left one goes down before
Plays(@"d4\sostenutoOn\unaCorda e\sostenutoOff\sostenutoOn f\sostenutoOff\treCorde", true,
    "3 seconds: soft 127, on 50, sostenuto 127, off 50, sostenuto 0, on 52, sostenuto 127, off 52,"
    + " sostenuto 0, soft 0, on 53, off 53; waits for 1, 2, 3");
Plays(@"d4\sostenutoOn\unaCorda e\unaCorda", true,
    "2 seconds: soft 127, on 50, sostenuto 127, off 50, on 52, off 52, soft 0, sostenuto 0;"
    + " waits for 1, 2");
// The strokes of a tremolo press it only once
Plays(@"d4:8\sustainOn", true,
    "1 seconds: pedal 127, on 50, off 50, on 50, off 50, pedal 0; waits for 0.5, 1");

// Two voices are cut at the same barlines, each into notes of its own; with ( ) is the second one
Split("4/4", @"r2 << { c'1 } \\ { e4 f2. } >> r2", "r2 c'2~ with (e4 f4~ f2) c'2 r2");
Split("4/4", @"r2 << { c'4 d' e'2 } \\ { e1 } >> r2", "r2 c'4 with (e2~ e2) d'4 e'2 r2");
Split("4/4", @"r2 << { c'1 } \\ { e4 f2. } \\ { g2 a } \\ { b2. c'4 } >> r2",
    "r2 c'2~ with (e4 f4~ f2) with (g2 a2) with (b2~ b4 c'4) c'2 r2");
// Each of them has beams, but none goes from one voice to two, or back
Beams("4/4", @"c8 << { d8 e f } \\ { d4. } >> g8 a b c", "c8 d8[ with (d4.) e8 f8] g8[ a8 b8 c8]");
// The second one rests where there is one, also with what is for the whole staff
Voices("c4 d2", "c4 d2");
Voices(@"c4\p << { d8 e } \\ { g4 } >> <a b>2\sustainOn", @"c4\p d8 with (g4) e8 <a b>2\sustainOn",
    @"r4\p g4 r2");
Voices(@"<< { c4 } \\ { e8 f } >> << { d4 } \\ { g } >> r2",
    "c4 with (e8 f8) d4 with (g4) r2", "e8 f8 g4 r2");
// The third and the fourth one rest also while there are only two
Voices(@"<< { c4 } \\ { e8 f } \\ { g4 } \\ { a8 b } >> << { d4 } \\ { g } >> r2",
    "c4 with (e8 f8) with (g4) with (a8 b8) d4 with (g4) r2", "e8 f8 g4 r2", "g4 r4 r2",
    "a8 b8 r4 r2");
Voices(@"<< { c4 } \\ { e } >> << { d8 e } \\ { g4 } \\ { a } >> r2",
    "c4 with (e4) d8 with (g4) with (a4) e8 r2", "e4 g4 r2", "r4 a4 r2");

// One that goes to another staff rests where it is not, so that the pedals of each staff hold only
// the notes on it; a second voice starts on its own staff again
string low = @" \new Staff = ""low"" { c1 }";
VoicesOfScore(@"\new Staff = ""high"" { c4\p \change Staff = ""low"" d e2\f }" + low,
    @"c4\p r4 r2\f on 0", @"r4\p d4 e2\f on 1", "c1 on 1");
VoicesOfScore(@"\new Staff { r4 \change Staff = ""low"" d2. }" + low, "r4 d2. on 1", "c1 on 1");
VoicesOfScore(
    @"\new Staff { << { c2 } \\ { e4 \change Staff = ""low"" f } >> << { d2 } \\ { g2 } >> }" + low,
    "c2 with (e4 f4) d2 with (g2) on 0", "e4 r4 g2 on 0", "r4 f4 r2 on 1", "c1 on 1");

// Both press the pedals of their staff, also in the middle of a note of their own
PlaysSecond(@"<< { d4\sustainOn e f\sustainOff e } \\ { c1 } >>",
    "4 seconds: pedal 127, on 48, pedal 0, off 48; waits for 2, 4");
Plays(@"<< { d1 } \\ { c4 c\sostenutoOn c c\sostenutoOff } >>", true,
    "4 seconds: on 50, sostenuto 127, sostenuto 0, off 50; waits for 1, 3, 4");
PlaysSecond(@"<< { d4\sustainOn e\sustainOff } \\ { c c\sustainOn } >> r2",
    "4 seconds: pedal 127, on 48, off 48, pedal 0, pedal 127, on 48, off 48, pedal 0;"
    + " waits for 1, 2, 4");
PlaysSecond(@"<< { c4 } \\ { e } >> d\sustainOn e2\sustainOff",
    "4 seconds: on 52, off 52, pedal 127, pedal 0; waits for 1, 2, 4");
// Before a first grace note the pedal stays up, as it comes with the note itself
Plays(@"\grace d8 e4\sustainOn r2.", true,
    "4 seconds: on 50, off 50, pedal 127, on 52, off 52, pedal 0; waits for 0.1125, 1, 4");
Plays(@"<< { d1 } \\ { c4 c\sustainOn c2 } >>", false,
    "4 seconds: on 50, off 50; waits for 1");

// One musician plays the first voice, and another one the second
Plays(@"c4 << { d } \\ { e8 f } >> r2", true,
    "4 seconds: on 48, off 48, on 50, off 50; waits for 1, 2, 4");
PlaysSecond(@"c4 << { d } \\ { e8 f } >> r2",
    "4 seconds: on 52, off 52, on 53, off 53; waits for 1, 1.5, 2, 4");
PlaysSecond(@"\repeat volta 2 { << { c4 } \\ { e } >> } r2",
    "4 seconds: on 52, off 52, on 52, off 52; waits for 1, 2, 4");
PlaysSecond(@"<< { c1 } \\ { e2~ e } >>", "4 seconds: on 52, off 52; waits for 2, 4");
PlaysSecond(@"<< { c4 d } \\ { e4:8 f } >>",
    "2 seconds: on 52, off 52, on 52, off 52, on 53, off 53; waits for 0.5, 1, 2");
// The grace notes of a voice take their time from that voice only
Plays(@"<< { c4 d } \\ { e4 \grace g8 f4 } >>", true,
    "2 seconds: on 48, off 48, on 50, off 50; waits for 1, 2");
PlaysSecond(@"<< { c4 d } \\ { e4 \grace g8 f4 } >>",
    "2 seconds: on 52, off 52, on 55, off 55, on 53, off 53; waits for 0.8875, 1, 2");
PlaysSecond(@"<< { c4 d } \\ { \tuplet 3/2 { e4 f g } } >>",
    "2 seconds: on 52, off 52, on 53, off 53, on 55, off 55; waits for 0.66667, 1.33333, 2");
PlaysSecond(@"\tuplet 3/2 { d2 << { e2 d } \\ { c4 d e2 } >> }",
    "4 seconds: on 48, off 48, on 50, off 50, on 52, off 52; waits for 1.33333, 2, 2.66667, 4");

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
        for group in beam_groups(part, &whole(meter, &[part]), &[]) {
            notes[group.start] = marked(&notes[group.start], '[');
            notes[group.end - 1] = marked(&notes[group.end - 1], ']');
        }
        notes.join(" ")
    }

    /// The mark comes before a second voice
    fn marked(note: &str, mark: char) -> String {
        match note.split_once(" with ") {
            Some((own, second)) => format!("{own}{mark} with {second}"),
            None => format!("{note}{mark}"),
        }
    }

    /// The same for every staff of a score, with the staff that the notes are on
    fn voices_of_score(score: &Score) -> String {
        let mut all: Vec<String> = Vec::new();
        for (index, staff) in score.staves.iter().enumerate() {
            for voice in voices(&staff.events, index) {
                all.push(format!("{} on {}", written(&voice.events).join(" "), voice.staff));
            }
        }
        all.join(" / ")
    }

    /// The sides of the stem and tie of each piece, or - for a rest
    fn sides(part: &[Event], meter: &Meter) -> String {
        let mut all: Vec<String> = Vec::new();
        for event in split_by_bar(part, meter) {
            all.push(match (event.side(Sign::Stem), event.side(Sign::Tie)) {
                (Some(stem), Some(tie)) => format!("{stem:?}/{tie:?}"),
                _ => "-".to_string(),
            });
        }
        all.join(" ")
    }

    /// What each voice of a staff plays
    fn all_voices(part: &[Event]) -> String {
        let mut all: Vec<String> = Vec::new();
        for voice in voices(part, 0) {
            all.push(written(&voice.events).join(" "));
        }
        all.join(" / ")
    }

    /// The events in Luna, each with its length
    fn written(events: &[Event]) -> Vec<String> {
        events.iter().map(|event| {
            let mut pitches: Vec<String> =
                event.pitches().iter().map(|pitch| note(*pitch)).collect();
            for one in event.shown_accidentals() {
                pitches[one.note] += if one.has_parentheses { "?" } else { "!" };
            }
            for one in event.note_fingers() {
                pitches[one.note] += &format!("-{}", one.finger);
            }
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
            let wedge = match (event.hairpin_word(), event.hairpin()) {
                (Some(word), _) => format!("\\{}", word.text().trim_end_matches('.')),
                (None, Some(Hairpin::Crescendo)) => "\\<".to_string(),
                (None, Some(Hairpin::Decrescendo)) => "\\>".to_string(),
                (None, None) => String::new(),
            };
            let mut up = String::new();
            let mut down = String::new();
            for (pedal, on, off) in [
                (Pedal::Sustain, "\\sustainOn", "\\sustainOff"),
                (Pedal::Sostenuto, "\\sostenutoOn", "\\sostenutoOff"),
                (Pedal::Soft, "\\unaCorda", "\\treCorde"),
            ] {
                up += if event.lifts_pedal(pedal) { off } else { "" };
                down += if event.presses_pedal(pedal) { on } else { "" };
            }
            let accent = if event.articulations().is_empty() { "" } else { "->" };
            let fermata = match event.fermata() {
                Some(Fermata::Short) => "\\shortfermata",
                Some(Fermata::Normal) => "\\fermata",
                Some(Fermata::Long) => "\\longfermata",
                Some(Fermata::VeryLong) => "\\verylongfermata",
                None => "",
            };
            let bow = match event.bow() {
                Some(Bow::Down) => "\\downbow",
                Some(Bow::Up) => "\\upbow",
                None => "",
            };
            let marks = format!("{tie}{end}{start}{stop}{loud}{wedge}{accent}{fermata}{bow}");
            let marks = marks + &up + &down;
            let mut lines = String::new();
            lines += if event.ends_phrase() { "\\)" } else { "" };
            lines += if event.starts_phrase() { "\\(" } else { "" };
            lines += if event.ends_trill_line() { "\\stopTrillSpan" } else { "" };
            lines += if event.starts_trill_line() { "\\startTrillSpan" } else { "" };
            lines += if event.ends_words_line() { "\\stopTextSpan" } else { "" };
            if let Some(words) = event.words_with_line() {
                lines += &format!("'{words}'\\startTextSpan");
            }
            let marks = marks + &lines;
            let fingers: Vec<String> = event.fingers().iter().map(|f| format!("-{f}")).collect();
            let mut marks = marks + &fingers.concat();
            for words in event.texts_over() {
                marks += &format!("^\"{words}\"");
            }
            for words in event.texts_under() {
                marks += &format!("_\"{words}\"");
            }
            for technique in event.techniques() {
                marks += &format!("{technique:?}");
            }
            let key = match event.key() {
                Some(key) => format!("\\key {:?} \\{:?} ", key.letter, key.mode).to_lowercase(),
                None => String::new(),
            };
            let clef = match event.clef() {
                Some(Clef::ALTO) => String::from("\\clef alto "),
                Some(clef) => format!("{clef:?} "),
                None => String::new(),
            };
            let time = match event.time() {
                Some(time) => {
                    let beat = number(Length::new(time.beat, 0));
                    format!("\\time {}/{beat} ", time.beats)
                }
                None => String::new(),
            };
            let words = match event.tempo_words() {
                Some(words) => format!("\"{words}\" "),
                None => String::new(),
            };
            let speed = match event.tempo() {
                Some(tempo) => format!("{} = {} ", number(tempo.beat), tempo.per_minute),
                None => String::new(),
            };
            let mark = match event.mark() {
                Some(mark) => format!("\\mark {} ", mark.text()),
                None => String::new(),
            };
            let has_tempo = event.tempo_words().is_some() || event.tempo().is_some();
            let tempo = if has_tempo { format!("\\tempo {words}{speed}") } else { String::new() };
            let from = "|: ".repeat(event.repeat_starts() as usize);
            let mut to = String::new();
            for passes in event.repeat_passes() {
                to.push_str(&format!(" :| {passes}"));
            }
            let ending = match event.ending() {
                Some(ending) if ending.first == ending.last => format!("[{} ", ending.first),
                Some(ending) => format!("[{}-{} ", ending.first, ending.last),
                None => String::new(),
            };
            let to = " ]".repeat(event.ending_ends() as usize) + &to;
            let to = match event.sign_after() {
                Some(sign) => format!("{to} {sign:?}"),
                None => to,
            };
            let to = match event.words_after() {
                Some(words) => format!("{to} until {words}"),
                None => to,
            };
            let to = match event.words_before() {
                Some(words) => format!("{to} from {words}"),
                None => to,
            };
            let length = match event.fills_bar_of() {
                Some(time) => format!("bar{}", time.beats),
                None => number(event.length()),
            };
            let mut with = String::new();
            for voice in event.other_voices() {
                with.push_str(&format!(" with ({})", written(voice).join(" ")));
            }
            format!("{from}{ending}{clef}{key}{time}{tempo}{mark}{what}{length}{marks}{to}{with}")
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
        // t is a length in a tuplet, and T the last one of it
        let tuplet = match length.tuplet {
            None => "",
            Some(tuplet) if tuplet.is_last => "T",
            Some(_) => "t",
        };
        let dots = ".".repeat(length.dots as usize);
        let duration = match length.duration {
            Duration::DoubleWhole => String::from("\\breve"),
            duration => duration.number().to_string(),
        };
        format!("{duration}{dots}{tuplet}")
    }

    /// Keeps what is sent on MIDI channel 1
    #[derive(Clone, Default)]
    struct Recorder(Arc<Mutex<Vec<String>>>);

    impl diana_midi_spi::MidiSink for Recorder {
        fn send(&mut self, message: &[u8]) -> Result<(), String> {
            match message[0] {
                0x90 => self.0.lock().unwrap().push(format!("on {}", message[1])),
                0x80 => self.0.lock().unwrap().push(format!("off {}", message[1])),
                0xB0 => {
                    let name = match message[1] {
                        64 => "pedal",
                        66 => "sostenuto",
                        67 => "soft",
                        _ => "other",
                    };
                    self.0.lock().unwrap().push(format!("{name} {}", message[2]))
                }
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
            name: InstrumentName::default(),
            clef: Clef::BASS,
            key,
            time: meter.time,
            pickup: meter.pickup,
            events: events.to_vec(),
        }).collect();
        Score { title: None, composer: None, staves, pianos: Vec::new() }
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

    /// How hard the notes of one voice of this staff are struck
    fn strikes(meter: Meter, part: &[Event], voice: usize) -> String {
        let strikes = Strikes::default();
        let player = diana_audio::MidiPlayer::new(Some(Box::new(strikes.clone())));
        let mut clock = Clock { moments: Vec::new(), goes_on: true };
        let part = voices(part, 0)[voice].events.clone();
        diana_audio::Musician::new("test", part, meter, Vec::new(), Vec::new(), player)
            .play(&mut clock);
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

    /// The first voice of the first of the staves, at the tempos of all of them
    fn plays(meter: Meter, staves: &[&[Event]], goes_on: bool) -> String {
        plays_voice(meter, staves, 0, goes_on)
    }

    fn plays_voice(meter: Meter, staves: &[&[Event]], voice: usize, goes_on: bool) -> String {
        let recorder = Recorder::default();
        let player = diana_audio::MidiPlayer::new(Some(Box::new(recorder.clone())));
        let played = score(meter, staves).unfolded();
        let meter = played.meter().expect("the staves agree");
        let tempos = played.tempo_changes();
        let part = voices(&played.staves[0].events, 0)[voice].events.clone();
        let pedals = diana_music::pedal_changes(&played.staves[0].events);
        let mut musician =
            diana_audio::Musician::new("test", part, meter, tempos, pedals, player);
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

void AskSides(string notes, string expected)
{
    string part = LunaMusic.Part(notes);
    string meter = "&whole(" + LunaMusic.Meter("4/4") + ", &[" + part + "])";
    string question = "sides(" + part + ", " + meter + ")";
    Ask("sides of " + notes, question, expected);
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

// What the second voice plays
void PlaysSecond(string notes, string expected)
{
    string question = "plays_voice(" + LunaMusic.Meter("4/4") + ", &[" + LunaMusic.Part(notes)
        + "], 1, true)";
    Ask("second voice of " + notes, question, expected);
}

// The voices one after the other, each as it is played
void Voices(string notes, params string[] expected)
{
    Ask("voices of " + notes, "all_voices(" + LunaMusic.Part(notes) + ")",
        string.Join(" / ", expected));
}

void VoicesOfScore(string staves, params string[] expected)
{
    Ask("voices of " + staves, "voices_of_score(" + LunaMusic.Score(staves) + ")",
        string.Join(" / ", expected));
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
    string question = "strikes(" + LunaMusic.Meter("4/4") + ", " + LunaMusic.Part(notes) + ", 0)";
    Ask("strikes of " + notes, question, expected);
}

void StrikesSecond(string notes, string expected)
{
    StrikesOf(1, notes, expected);
}

// The same for the voice at this place, where 0 is the first one
void StrikesOf(int voice, string notes, string expected)
{
    string question = "strikes(" + LunaMusic.Meter("4/4") + ", " + LunaMusic.Part(notes) + ", "
        + voice + ")";
    Ask("strikes of voice " + voice + " of " + notes, question, expected);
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
