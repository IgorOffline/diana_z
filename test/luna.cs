#:include common/Translator.cs

// What Luna music becomes in Rust, and the mistakes the translator finds in it

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

// The notes, their lengths and ties
EachMusic(
    "d4 fis",
    "D3 Quarter, F#3 Quarter",
    "d'4 d'' d, d,,",
    "D4 Quarter, D5 Quarter, D2 Quarter, D1 Quarter",
    "c1 c2 c4 c8 c16",
    "C3 Whole, C3 Half, C3 Quarter, C3 Eighth, C3 Sixteenth",
    "c32 c64 r32. <c e>64..",
    "C3 ThirtySecond, C3 SixtyFourth, - ThirtySecond., <C3 E3> SixtyFourth..",
    // A missing length repeats the one before, dots included
    "c4. d r e2.. f",
    "C3 Quarter., D3 Quarter., - Quarter., E3 Half.., F3 Half..",
    "d2~ d4",
    "D3 Half~, D3 Quarter",
    "d2~ | d4",
    "1:15: bar check failed: this | comes 2/4 into a 4/4 bar",
    @"\repeat unfold 2 { d8 r }",
    "D3 Eighth, - Eighth, D3 Eighth, - Eighth",
    @"\repeat unfold 2 { \repeat unfold 2 { d4 } e }",
    "D3 Quarter, D3 Quarter, E3 Quarter, D3 Quarter, D3 Quarter, E3 Quarter");

// The first note or rest of every staff and music block needs a length, even inside \repeat or
// \relative
const string NoLength =
    ": it is the first in its staff or music block, so there is no length to repeat";
// The longest and the shortest notes, a breve being as long as two whole ones
EachMusic(
    @"\time 4/2 c\breve <c e> r | R\breve | s\breve |",
    "C3 DoubleWhole in 4/2, <C3 E3> DoubleWhole, - DoubleWhole, - Bar4_Half, s DoubleWhole",
    @"\time 6/2 c\breve. \breve d1",
    "C3 DoubleWhole. in 6/2, C3 DoubleWhole, D3 Whole",
    "c128 d128. r128 <c e>128",
    "C3 HundredTwentyEighth, D3 HundredTwentyEighth., - HundredTwentyEighth, <C3 E3>"
    + " HundredTwentyEighth",
    @"\time 3/2 \tuplet 3/2 { c\breve 4 }",
    "C3 DoubleWhole/3 in 3/2, C3 Quarter/3!",
    @"\tuplet 3/2 { c128 d e } \tuplet 5/4 { c128 d e f g }",
    "C3 HundredTwentyEighth/3, D3 HundredTwentyEighth/3, E3 HundredTwentyEighth/3!, C3"
    + " HundredTwentyEighth/5:4, D3 HundredTwentyEighth/5:4, E3 HundredTwentyEighth/5:4, F3"
    + " HundredTwentyEighth/5:4, G3 HundredTwentyEighth/5:4!",
    @"c\breve:32",
    "C3 DoubleWhole by ThirtySecond",
    @"\acciaccatura d128 c4 \grace { d128[ e] } c4",
    "{/( D3 HundredTwentyEighth} C3 Quarter, {D3 HundredTwentyEighth [, E3 HundredTwentyEighth"
    + " ]} C3 Quarter",
    "c128 d r64 r32 r16 r8 r2. |",
    "C3 HundredTwentyEighth, D3 HundredTwentyEighth, - SixtyFourth, - ThirtySecond, -"
    + " Sixteenth, - Eighth, - Half.",
    "c128 |",
    "1:16: bar check failed: this | comes 1/128 into a 4/4 bar",
    "s1*3/128 c4",
    "s SixtyFourth, s HundredTwentyEighth, C3 Quarter",
    "s1*1/256 c4",
    "1:14: this is not as long as some number of 128ths, so it cannot be skipped",
    "c128..",
    "1:16: a 128th has at most one dot, like d128.",
    "c128:64",
    "1:15: this :64 must be shorter than its note, like c4:16 or c8:32",
    "c256",
    @"1:12: duration 256 is not supported: use \breve, 1, 2, 4, 8, 16, 32, 64 or 128",
    @"\time 4/128 c4",
    @"1:17: \time 4/128: the beat must be 1, 2, 4, 8, 16, 32 or 64",
    @"\tuplet 4/3 { c128 d e f }",
    @"1:19: a note in this tuplet is too short: use longer ones, or fewer dots, in \tuplet 4/3",
    @"c128[ d\breve]",
    "1:15: a beam joins only eighths and shorter notes: something under this one is longer",
    @"\breve",
    "1:11: a length alone repeats the last note or chord, as in c4 8, but there is none before it");

EachMusic(
    "d e4",
    "1:11: 'd' needs a length, like d4" + NoLength,
    "fis'~ fis'",
    "1:11: 'fis'' needs a length, like fis'4" + NoLength,
    "r d4",
    "1:11: 'r' needs a length, like r4" + NoLength,
    @"\repeat unfold 2 { d } e4",
    "1:30: 'd' needs a length, like d4" + NoLength,
    @"\relative c' { d } e4",
    "1:26: 'd' needs a length, like d4" + NoLength);

// Sharps and flats; a and e can drop the second vowel, so as is aes and es is ees
EachMusic(
    "fis4 fisis bes beses",
    "F#3 Quarter, F##3 Quarter, Bb3 Quarter, Bbb3 Quarter",
    "aes4 as ees es",
    "Ab3 Quarter, Ab3 Quarter, Eb3 Quarter, Eb3 Quarter",
    "aeses4 ases eeses eses",
    "Abb3 Quarter, Abb3 Quarter, Ebb3 Quarter, Ebb3 Quarter",
    // The octave is that of the letter, though ces' sounds like b
    "ces'4 bis",
    "Cb4 Quarter, B#3 Quarter",
    "ees4~ es",
    "Eb3 Quarter~, Eb3 Quarter",
    // They sound the same, but a tie needs the same note
    "cis4~ des",
    "1:15: this ~ ties C#3 to Db3: a tie needs the same pitch on both sides");

// Comments: % to the end of the line, and %{ ... %}
EachMusic(
    "d4 % e f\n g",
    "D3 Quarter, G3 Quarter",
    "d4 % ends with the line, whichever way it ends\r e %\n f",
    "D3 Quarter, E3 Quarter, F3 Quarter",
    "d4 %{ e\n f %} g",
    "D3 Quarter, G3 Quarter",
    // Between any two things, even a note and its length
    "d%{%}8 %{ 50 %%} e",
    "D3 Eighth, E3 Eighth",
    // The first %} ends it, so the second one here only starts a % comment
    "d4 %{ %{ %} e %} f\n g",
    "D3 Quarter, E3 Quarter, G3 Quarter",
    "d4 % { \n e",
    "D3 Quarter, E3 Quarter",
    // Not part of the music, so it can be in any language
    "d4 % čujemo se\n",
    "D3 Quarter",
    "d4 %{ e",
    "1:14: this %{ comment never ends: close it with %}");

// Chords: notes that start and end together
EachMusic(
    "<c e g>4 d",
    "<C3 E3 G3> Quarter, D3 Quarter",
    // In the order they are written, and with a length like any note
    "d8 < g' bes, > <c e>4. r <d f>",
    "D3 Eighth, <G4 Bb2> Eighth, <C3 E3> Quarter., - Quarter., <D3 F3> Quarter.",
    "<c>4",
    "C3 Quarter",
    @"\repeat unfold 2 { <c e>4 }",
    "<C3 E3> Quarter, <C3 E3> Quarter",
    // Inside \relative each note follows the one before it, and the next note the chord's first one
    @"\relative { <c e g>4 <e g c> b }",
    "<C3 E3 G3> Quarter, <E3 G3 C4> Quarter, B2 Quarter",
    @"\relative c' { <e g c,>4 a }",
    "<E4 G4 C4> Quarter, A4 Quarter",
    // Only what both sides have is held on, and one note of it is enough
    "<c e>4~ <c g>",
    "<C3 E3> Quarter~, <C3 G3> Quarter",
    "c4~ <c e>",
    "C3 Quarter~, <C3 E3> Quarter",
    "<c e>4~ <d f>",
    "1:17: this ~ ties <C3 E3> to <D3 F3>: a tie needs the same pitch on both sides",
    "<c e>4~ r",
    "1:17: this ~ ties to a rest: a note of the same pitch must follow",
    "<c e c>4",
    "1:16: C3 is already in this chord",
    "<c e'> d4",
    "1:11: '<c e'>' needs a length, like <c e'>4" + NoLength,
    // The length belongs to the whole chord
    "<c4 e>",
    "1:13: extraneous input '4' expecting {NOTE_NAME, '>'}",
    "<>4",
    "1:12: mismatched input '>' expecting NOTE_NAME");

// Triplets: three notes in the time of two; here /3 is a length in a triplet, and /3! the last one
EachMusic(
    @"\tuplet 3/2 { c8 d e } f",
    "C3 Eighth/3, D3 Eighth/3, E3 Eighth/3!, F3 Eighth",
    // The lengths may differ, and there may be rests, chords and ties, also out of it
    @"\tuplet 3/2 { c8. d16 r8 } \tuplet 3/2 { <c e>4 d8~ } d4",
    "C3 Eighth./3, D3 Sixteenth/3, - Eighth/3!, <C3 E3> Quarter/3, D3 Eighth/3~!, D3 Quarter",
    @"\repeat unfold 2 { \tuplet 3/2 { c8 d e } }",
    "C3 Eighth/3, D3 Eighth/3, E3 Eighth/3!, C3 Eighth/3, D3 Eighth/3, E3 Eighth/3!",
    @"\tuplet 3/2 { \repeat unfold 2 { c8 d e } }",
    "C3 Eighth/3, D3 Eighth/3, E3 Eighth/3, C3 Eighth/3, D3 Eighth/3, E3 Eighth/3!",
    @"\relative { \tuplet 3/2 { c4 e g } c2 | }",
    "C3 Quarter/3, E3 Quarter/3, G3 Quarter/3!, C4 Half",
    @"\tuplet 3/2 { c64 d e } \tuplet 3/2 { c32 d64 }",
    "C3 SixtyFourth/3, D3 SixtyFourth/3, E3 SixtyFourth/3!, C3 ThirtySecond/3,"
    + " D3 SixtyFourth/3!",
    @"\tuplet 3/2 { c2 d | e }",
    "1:30: bar check failed: this | comes 2/3 into a 4/4 bar",
    @"\tuplet 3/2 { c8 d | e }",
    "1:30: bar check failed: this | comes 1/6 into a 4/4 bar",
    @"c2. \tuplet 3/2 { c4 d e }",
    "1:15: this tuplet crosses a barline: it must stay within one 4/4 bar",
    @"\tuplet 3/2 { c8 d }",
    "1:11: a triplet must fill three equal parts, like { c8 d e } or { c4 d8 }",
    @"\tuplet 3/2 { }",
    "1:11: a triplet must fill three equal parts, like { c8 d e } or { c4 d8 }",
    // One inside another: /3/3! is the last one in the inner triplet
    @"\tuplet 3/2 { c4 \tuplet 3/2 { d8 e f } g4 } a",
    "C3 Quarter/3, D3 Eighth/3/3, E3 Eighth/3/3, F3 Eighth/3/3!, G3 Quarter/3!, A3 Quarter",
    @"\tuplet 3/2 { c8 d \tuplet 5/4 { e32 f g f e } }",
    "C3 Eighth/3, D3 Eighth/3, E3 ThirtySecond/3/5:4, F3 ThirtySecond/3/5:4, G3"
    + " ThirtySecond/3/5:4, F3 ThirtySecond/3/5:4, E3 ThirtySecond/3/5:4!!",
    @"\tuplet 3/2 4 { c8 d e \tuplet 3/2 { f4 g8 } a8:32 }",
    "C3 Eighth/3, D3 Eighth/3, E3 Eighth/3!, F3 Quarter/3/3, G3 Eighth/3/3!, A3 Eighth/3! by"
    + " ThirtySecond",
    @"\tuplet 3/2 { \tuplet 3/2 { c8 d e } \tuplet 3/2 { c4:16 d8 } f4 }",
    "C3 Eighth/3/3, D3 Eighth/3/3, E3 Eighth/3/3!, C3 Quarter/3/3 by Sixteenth, D3 Eighth/3/3!,"
    + " F3 Quarter/3!",
    @"\tuplet 3/2 4 { c8 d \tuplet 3/2 { e8 f g } a b }",
    "1:23: a new tuplet starts every 4 here, but a note, rest or tuplet goes on past the start"
    + " of one",
    @"\tuplet 3/2 { c8 d \tuplet 3/2 { e8 f } }",
    "1:30: a triplet must fill three equal parts, like { c8 d e } or { c4 d8 }",
    @"\tuplet 3/2 { \tuplet 3/2 { \tuplet 3/2 { c8 d e } } }",
    @"1:39: this \tuplet is inside two others: only one around it is supported",
    @"\tuplet 5/4 { \tuplet 5/4 { c8 d e f g } c8 }",
    @"1:25: this \tuplet is not supported inside \tuplet 5/4",
    @"\tuplet 3/2 { \tuplet 3/2 { c64 d e } c32 d }",
    "C3 SixtyFourth/3/3, D3 SixtyFourth/3/3, E3 SixtyFourth/3/3!, C3 ThirtySecond/3, D3"
    + " ThirtySecond/3!",
    @"c2. \tuplet 3/2 { c4 \tuplet 3/2 { d8 e f } g4 }",
    "1:15: this tuplet crosses a barline: it must stay within one 4/4 bar");

// Several voices may be in a tuplet, for all of it or for a part
EachMusic(
    @"\tuplet 3/2 { << { c'4 d' e' } \\ { e4 f g } >> }",
    "C4 Quarter/3 with {E3 Quarter/3, F3 Quarter/3, G3 Quarter/3!}, D4 Quarter/3, E4 Quarter/3!",
    @"\tuplet 3/2 { c4 << { d'4 e' } \\ { e4 f } >> }",
    "C3 Quarter/3, D4 Quarter/3 with {E3 Quarter/3, F3 Quarter/3!part}, E4 Quarter/3!",
    @"\tuplet 3/2 { << { c'4 } \\ { e8 f } \\ { g4 } >> d << { c'4 } \\ { e4 } >> }",
    "C4 Quarter/3 with {E3 Eighth/3, F3 Eighth/3!part} with {G3 Quarter/3!part}, D3 Quarter/3,"
    + " C4 Quarter/3! with {E3 Quarter/3!part}",
    @"\tuplet 3/2 4 { c8 << { d'8 e' f' g' a' } \\ { f8 g a4 b8 } >> }",
    "C3 Eighth/3, D4 Eighth/3 with {F3 Eighth/3, G3 Eighth/3!part, A3 Quarter/3, B3 Eighth/3!},"
    + " E4 Eighth/3!, F4 Eighth/3, G4 Eighth/3, A4 Eighth/3!",
    @"\tuplet 3/2 { << { \tuplet 3/2 { c'8 d' e' } } \\ { e4 } >> e4 f }",
    "C4 Eighth/3/3 with {E3 Quarter/3!part}, D4 Eighth/3/3, E4 Eighth/3/3!, E3 Quarter/3, F3"
    + " Quarter/3!",
    @"\tuplet 3/2 { c4 \tuplet 3/2 { d8 << { e'8 f' } \\ { g8 a } >> } d4 }",
    "C3 Quarter/3, D3 Eighth/3/3, E4 Eighth/3/3 with {G3 Eighth/3/3, A3 Eighth/3/3!part!part},"
    + " F4 Eighth/3/3!, D3 Quarter/3!",
    @"\tuplet 3/2 4 { << { c'8 d' e' f' g' a' } \\ { e4 f4 g4 } >> }",
    "1:23: a new tuplet starts every 4 here, but a note, rest or tuplet goes on past the start"
    + " of one",
    @"\tuplet 3/2 { << { c'4 d' e' } \\ { e4 f } >> }",
    "1:45: all voices must be equally long, but this one is shorter than the first: fill the"
    + " shorter one with rests, or with s for silence",
    @"\tuplet 3/2 { << { c4 } \\ { e4 } >> }",
    "1:11: a triplet must fill three equal parts, like { c8 d e } or { c4 d8 }",
    @"\tuplet 3/2 { << { c'4 \repeat volta 2 { d' } e' } \\ { e2. } >> }",
    @"1:34: \repeat volta inside \tuplet is not supported",
    @"\tuplet 16/1 { << { \repeat unfold 16 { c'16 } } \\ { \repeat unfold 32 { c32 } } >> }",
    @"1:19: a note in this tuplet is too short: use longer ones, or fewer dots, in \tuplet 16/1",
    @"<< { \tuplet 3/2 { << { c'4 d' e' } \\ { e2. } >> } } \\ { c2 } >>",
    "1:30: voices inside one of several voices are not supported");

// Other tuplets: /5:4 is a length of five in the time of four
EachMusic(
    @"\tuplet 5/4 { c16 d e f g } a",
    "C3 Sixteenth/5:4, D3 Sixteenth/5:4, E3 Sixteenth/5:4, F3 Sixteenth/5:4, G3 Sixteenth/5:4!,"
    + " A3 Sixteenth",
    @"\tuplet 7/4 { c8. d16 r8 e16 } c4",
    "C3 Eighth./7:4, D3 Sixteenth/7:4, - Eighth/7:4, E3 Sixteenth/7:4!, C3 Quarter",
    @"\time 6/8 \tuplet 2/3 { c8 d } \tuplet 4/3 { c4 d } |",
    "C3 Eighth/2:3 in 6/8, D3 Eighth/2:3!, C3 Quarter/4:3, D3 Quarter/4:3!",
    @"\tuplet 9/8 { c32 d }",
    @"1:11: \tuplet 9/8 must fill 9 equal parts, such as 9 eighths",
    @"\tuplet 5/4 { c4 d e f } g",
    @"1:11: \tuplet 5/4 must fill 5 equal parts, such as 5 eighths",
    @"c2. \tuplet 5/4 { c8 d e f g }",
    "1:15: this tuplet crosses a barline: it must stay within one 4/4 bar",
    @"\tuplet 5/4 { c8 d | e f g }",
    "1:30: bar check failed: this | comes 1/5 into a 4/4 bar",
    @"\tuplet 7/4 { c16 | d e f g a b }",
    "1:29: bar check failed: this | comes 1/28 into a 4/4 bar",
    // With a length after the fraction, a new tuplet starts that often; the notes do not repeat it
    @"\tuplet 3/2 4 { c8 d e f4 g8 } a",
    "C3 Eighth/3, D3 Eighth/3, E3 Eighth/3!, F3 Quarter/3, G3 Eighth/3!, A3 Eighth",
    @"c2 \tuplet 3/2 8 { c16 d e } f",
    "C3 Half, C3 Sixteenth/3, D3 Sixteenth/3, E3 Sixteenth/3!, F3 Sixteenth",
    @"c8 \tuplet 3/2 4 { d e f }",
    "C3 Eighth, D3 Eighth/3, E3 Eighth/3, F3 Eighth/3!",
    @"\time 3/8 \tuplet 2/3 4. { c8 d | e f }",
    "C3 Eighth/2:3 in 3/8, D3 Eighth/2:3!, E3 Eighth/2:3, F3 Eighth/2:3!",
    // The last one may be shorter, and one that is longer than all of the notes changes nothing
    @"\tuplet 3/2 2 { \repeat unfold 3 { c4 d8 } }",
    "C3 Quarter/3, D3 Eighth/3, C3 Quarter/3, D3 Eighth/3!, C3 Quarter/3, D3 Eighth/3!",
    @"\tuplet 3/2 1 { c8 d e }",
    "C3 Eighth/3, D3 Eighth/3, E3 Eighth/3!",
    // They may go on over a barline where one of them starts
    @"c2. \tuplet 3/2 4 { c8 d e | f g a }",
    "C3 Half., C3 Eighth/3, D3 Eighth/3, E3 Eighth/3!, F3 Eighth/3, G3 Eighth/3, A3 Eighth/3!",
    @"c2. \tuplet 3/2 2 { c4 d e }",
    "1:15: this tuplet crosses a barline: it must stay within one 4/4 bar",
    @"\tuplet 3/2 4 { c8 d e4 f8 g }",
    "1:23: a new tuplet starts every 4 here, but a note, rest or tuplet goes on past the start"
    + " of one",
    @"\tuplet 3/2 4 { c8 d e f }",
    "1:11: a triplet must fill three equal parts, like { c8 d e } or { c4 d8 }",
    @"\tuplet 3/2 3 { c8 d e }",
    @"1:23: duration 3 is not supported: use \breve, 1, 2, 4, 8, 16, 32, 64 or 128",
    // Notes too short to last a whole number of ticks
    @"\tuplet 16/1 { \repeat unfold 16 { c64 } }",
    @"1:19: a note in this tuplet is too short: use longer ones, or fewer dots, in \tuplet 16/1",
    @"\tuplet 11/8 { c8 }",
    Unsupported("11/8"),
    @"\tuplet 1/1 { c8 }",
    Unsupported("1/1"),
    @"\tuplet 3/0 { c8 }",
    Unsupported("3/0"),
    @"\tuplet 3/17 { c8 }",
    Unsupported("3/17"),
    @"\tuplet 99999/4 { c8 }",
    Unsupported("99999/4"),
    // The ticks of all that is played must fit in a number
    @"R1*9999 R1*9999 R1*3",
    "1:7: this music is too long: it may last 20000 whole notes, with repeats",
    @"\repeat volta 3 { R1*9999 }",
    "1:7: this music is too long: it may last 20000 whole notes, with repeats");

// Tremolos: "by Sixteenth" is struck again for every sixteenth
EachMusic(
    "c4:16 c c8:32 <c e>2:8",
    "C3 Quarter by Sixteenth, C3 Quarter, C3 Eighth by ThirtySecond, <C3 E3> Half by Eighth",
    // With other marks in any order, spaces, and no length
    "c4-.:16~ c :64\\p",
    "C3 Quarter~ by Sixteenth Staccato, C3 Quarter p by SixtyFourth",
    "c4. : 8 c1:32",
    "C3 Quarter. by Eighth, C3 Whole by ThirtySecond",
    @"\tuplet 3/2 { c4:16 d e:8 }",
    "C3 Quarter/3 by Sixteenth, D3 Quarter/3, E3 Quarter/3! by Eighth",
    "c8..:32 c16.:32",
    "C3 Eighth.. by ThirtySecond, C3 Sixteenth. by ThirtySecond",
    "c4:",
    "1:13: a : needs a number, like c4:16 for repeated sixteenths",
    "c4:12",
    "1:13: a tremolo is :8, :16, :32 or :64, not :12",
    "c1:4",
    "1:13: a tremolo is :8, :16, :32 or :64, not :4",
    "c4:128",
    "1:13: a tremolo is :8, :16, :32 or :64, not :128",
    "c8:8",
    "1:13: this :8 must be shorter than its note, like c4:16 or c8:32",
    "c8..:16",
    "1:15: this :16 does not fill its note: use a shorter one, or fewer dots",
    "c4:16:32",
    "1:16: a note has at most one :",
    "r4:16",
    "1:13: a rest cannot have a :16, only a note can",
    "R1:16",
    "1:13: a rest cannot have a :16, only a note can",
    @"\grace c8:16 d4",
    "1:20: a grace note cannot have a :16, only a ( or beams like d16[ e]",
    // Too short to last a whole number of ticks
    @"\tuplet 16/1 { \repeat unfold 16 { c4:64 } }",
    @"1:19: a note in this tuplet is too short: use longer ones, or fewer dots, in \tuplet 16/1");

// Arpeggios: the notes of a chord one after another
EachMusic(
    @"<c e g>4\arpeggio <d f>8 \arpeggio\p <d f>-.\arpeggio~ <d f>",
    "<C3 E3 G3> Quarter arpeggio, <D3 F3> Eighth arpeggio p,"
    + " <D3 F3> Eighth~ arpeggio Staccato, <D3 F3> Eighth",
    @"c4\arpeggio",
    "C3 Quarter arpeggio",
    @"r4\arpeggio",
    @"1:13: a rest cannot have a \arpeggio, only a note can",
    @"\grace <c e>8\arpeggio c4",
    @"1:24: a grace note cannot have a \arpeggio, only a ( or beams like d16[ e]",
    @"<c e>4\arpeggio\arpeggio",
    @"1:26: a note has at most one \arpeggio");

// A tie to nothing, and one from nothing
EachMusic(
    @"c4\laissezVibrer <c e>\p\repeatTie\laissezVibrer 8 r",
    "C3 Quarter rings, <C3 E3> Quarter rings tied from nothing p, <C3 E3> Eighth, - Eighth",
    @"\repeat volta 2 { c1~ } \alternative { { c } { c\repeatTie } }",
    "|: C3 Whole~, [1/2 C3 Whole ], [2/2 C3 Whole tied from nothing ]",
    @"r4\laissezVibrer",
    @"1:13: a rest cannot have a \laissezVibrer, only a note can",
    @"\grace c8\repeatTie d4",
    @"1:20: a grace note cannot have a \repeatTie, only a ( or beams like d16[ e]",
    @"c4\repeatTie\repeatTie",
    @"1:23: a note has at most one \repeatTie",
    @"c4~\laissezVibrer c",
    @"1:14: a \laissezVibrer is a tie to nothing, but this note is tied to the next one already",
    @"c4~ c\repeatTie",
    @"1:16: a \repeatTie is a tie from nothing, but this note is tied to the one before already");

// Slides go to the next note or chord
EachMusic(
    @"c4\glissando g8 \glissando <a c'>\glissando <b d'>",
    "C3 Quarter slides, G3 Eighth slides, <A3 C4> Eighth slides, <B3 D4> Eighth",
    // With other marks, over a barline, and in tuplets and repeats
    @"c1~\glissando\p | <c e>",
    "C3 Whole~ slides p, <C3 E3> Whole",
    @"\tuplet 3/2 { c8 d e\glissando } f",
    "C3 Eighth/3, D3 Eighth/3, E3 Eighth/3! slides, F3 Eighth",
    @"\repeat unfold 2 { c4\glissando } d",
    "C3 Quarter slides, C3 Quarter slides, D3 Quarter",
    @"c4\glissando",
    @"1:13: this \glissando slides to nothing: a note must follow",
    @"c4\glissando r d",
    @"1:13: this \glissando slides to a rest: a note must follow",
    @"c4\glissando \grace d8 e4",
    @"1:13: a \glissando to grace notes is not supported",
    @"\grace c8\glissando e4",
    @"1:20: a grace note cannot have a \glissando, only a ( or beams like d16[ e]",
    @"r4\glissando c",
    @"1:13: a rest cannot have a \glissando, only a note can",
    @"c4\glissando\glissando d",
    @"1:23: a note has at most one \glissando");

// Slurs: ( starts one after its note, and ) ends it
EachMusic(
    "c4( d e)",
    "C3 Quarter(, D3 Quarter, E3 Quarter)",
    // One can end where the next one starts, whichever is written first
    "c4( d)( e)",
    "C3 Quarter(, D3 Quarter)(, E3 Quarter)",
    "c4( d() e)",
    "C3 Quarter(, D3 Quarter)(, E3 Quarter)",
    // With ties in any order, over chords and rests, and with spaces
    "c4~( c d)~ d",
    "C3 Quarter~(, C3 Quarter, D3 Quarter~), D3 Quarter",
    "<c e>4 (~ <c e> r d )",
    "<C3 E3> Quarter~(, <C3 E3> Quarter, - Quarter, D3 Quarter)",
    // Into, out of and through anything in between
    @"c4( \tuplet 3/2 { d8 e) f( } \relative { g4) }",
    "C3 Quarter(, D3 Eighth/3, E3 Eighth/3), F3 Eighth/3!(, G3 Quarter)",
    @"\repeat unfold 2 { c4( d) }",
    "C3 Quarter(, D3 Quarter), C3 Quarter(, D3 Quarter)",
    "c4( d",
    "1:13: this slur never ends: a later note needs a ), like d4( e)",
    "c4 d)",
    "1:15: this ) ends no slur: an earlier note needs a (, like d4( e)",
    // It cannot end where it starts
    "c4()",
    "1:14: this ) ends no slur: an earlier note needs a (, like d4( e)",
    "c4( d( e)",
    "1:16: this ( starts a slur inside the one from line 1: that one must end with a ) first",
    @"\repeat unfold 2 { c4( d }",
    "1:32: this ( starts a slur inside the one from line 1: that one must end with a ) first",
    "c4(( d)",
    "1:14: a note has at most one (",
    "c4~~ c",
    "1:14: a note has at most one ~",
    "c4( r)",
    "1:16: a rest cannot have a ), only a note can");

// The message for every word that music does not know
const string UnknownClef =
    " is not supported: use treble, french, soprano, mezzosoprano, alto, tenor, baritone,"
    + " varbaritone, bass or subbass, or one of them with _8, ^8, _15 or ^15 between quotes, like"
    + " \\clef \"treble_8\"";
const string NotInMusic =
    " is not allowed in music: write notes like d4 fis8. bes'2~,"
    + @" accidentals to show in any case like cis!4 or cis?4, slurs like d4( e) or d4\( e\),"
    + @" open ties like d4\laissezVibrer or d4\repeatTie,"
    + @" beams like d8[ e], slides like d4\glissando e, dynamics like d4\p, d4\sfz, d4\< e\!"
    + @" or d4\cresc e\!,"
    + @" articulations like d4-. or d4->,"
    + @" fermatas like d4\fermata or d4\longfermata, bow strokes like d4\downbow or d4\upbow,"
    + @" ornaments like d4\trill or d4\startTrillSpan e\stopTrillSpan, tremolos like d4:16, "
    + @"pedals like"
    + @" d4\sustainOn e\sustainOff or d4\unaCorda e\treCorde,"
    + @" fingers like d4-1 or <c-1 e-3>4,"
    + @" words like d4^""pizz."" or d4_""dolce"", or with a line like"
    + @" d4\tweak bound-details.left.text ""rit."" \startTextSpan e\stopTextSpan,"
    + @" chords like <c e g>4 or <c e g>4\arpeggio, q for the last chord again,"
    + @" 8 for the last note or chord again, rests like r4 or R1, s4 or"
    + @" \skip 4 for silence without a rest,"
    + @" bar checks |,"
    + @" barlines like \bar ""||"", \breathe, \caesura, \break, \pageBreak,"
    + @" \tempo ""Allegro"" 4 = 90, \mark \default, \segnoMark \default, \codaMark \default,"
    + @" \textMark ""Trio"", \textEndMark ""Fine"", \key d \major, \clef bass,"
    + @" \ottava 1, directions like \stemUp, \slurDown or \tieNeutral, \time 3/4, \partial 4,"
    + @" \numericTimeSignature, \cadenzaOn, \repeat unfold 2 { },"
    + @" \repeat volta 2 { } \alternative { { } { } },"
    + @" \tuplet 3/2 { }, \grace d8 c4, \afterGrace c2 { d16 e },"
    + @" << { c'4 } \\ { e4 } >>,"
    + @" \relative { }, \fixed c' { }, \transpose c d { }, \change Staff = ""left"","
    + @" or \melody for what is in music melody { }, and close with }";

// Accidentals to show in any case, with a ! or ?: only for the note that has it
EachMusic(
    "cis'!4 cis'? c!4 8",
    "C#4 Quarter shown 0, C#4 Quarter shown 0 in parentheses, C3 Quarter shown 0, C3 Eighth",
    "<c! e g?-5>4 q8 4 c ?4",
    "<C3 E3 G3> Quarter finger 5 for note 2 shown 0 shown 2 in parentheses,"
    + " <C3 E3 G3> Eighth, <C3 E3 G3> Quarter, C3 Quarter shown 0 in parentheses",
    // A -! is still a wedge
    "c!4-! c-!",
    "C3 Quarter shown 0 Staccatissimo, C3 Quarter Staccatissimo",
    @"\relative c' { b!4 c'? } \transpose c d { c!4 }",
    "B3 Quarter shown 0, C5 Quarter shown 0 in parentheses, D3 Quarter shown 0",
    @"\grace cis!8 cis4",
    "{C#3 Eighth shown 0} C#3 Quarter",
    "c!!4",
    "1:13: a note has at most one ! or ?",
    "<c e!?>4",
    "1:16: a note has at most one ! or ?",
    "c4!",
    "1:13: a ! or ? comes after the name of a note and its ' or , marks, and before its length,"
    + " like cis'!4",
    "c!'4",
    "1:13: a ! or ? comes after the name of a note and its ' or , marks, and before its length,"
    + " like cis'!4",
    "r?4",
    "1:12: a ! or ? comes after the name of a note and its ' or , marks, and before its length,"
    + " like cis'!4",
    "<c e>?4",
    "1:16: a ! or ? comes after the name of a note and its ' or , marks, and before its length,"
    + " like cis'!4");

// Dynamics: how loud it is from a note on
EachMusic(
    @"c4\ppp c\pp c\p c\mp",
    "C3 Quarter ppp, C3 Quarter pp, C3 Quarter p, C3 Quarter mp",
    @"c4\mf c\f c\ff c\fff",
    "C3 Quarter mf, C3 Quarter f, C3 Quarter ff, C3 Quarter fff",
    // With the other marks in any order, after a chord, and with spaces
    @"c4\p~( c)\f <c e>\mf~ <c e> \p",
    "C3 Quarter~( p, C3 Quarter) f, <C3 E3> Quarter~ mf, <C3 E3> Quarter p",
    @"\repeat unfold 2 { c4\p d } \tuplet 3/2 { c8\f d e }",
    "C3 Quarter p, D3 Quarter, C3 Quarter p, D3 Quarter,"
    + " C3 Eighth/3 f, D3 Eighth/3, E3 Eighth/3!",
    @"c4\p\f",
    @"1:15: a note has at most one dynamic, and this one has \p already",
    // A rest can have one too, for what follows it
    @"r4\p c r8.\f",
    "- Quarter p, C3 Quarter, - Eighth. f",
    @"r4\p\f",
    @"1:15: a rest has at most one dynamic, and this one has \p already",
    @"r4\p-.",
    "1:15: a rest cannot have a -., only a note can",
    // It needs a space after it too
    @"c4\pd",
    @"1:13: '\pd'" + NotInMusic,
    @"c4\ppppp c\pppp c\ffff c\fffff c\sf c\sfz c\fz c\rfz c\fp c\sfp",
    "C3 Quarter ppppp, C3 Quarter pppp, C3 Quarter ffff, C3 Quarter fffff, C3 Quarter sf,"
    + " C3 Quarter sfz, C3 Quarter fz, C3 Quarter rfz, C3 Quarter fp, C3 Quarter sfp",
    @"c4\< d\sfz\> e\!",
    "C3 Quarter <, D3 Quarter sfz >, E3 Quarter !",
    @"c4\p\sfz",
    @"1:15: a note has at most one dynamic, and this one has \p already",
    @"c4\sffz",
    @"1:13: '\sffz'" + NotInMusic);

// The pedals: down from \sustainOn to \sustainOff, or to the end
EachMusic(
    @"c4\sustainOn d <e g>\sustainOff\sustainOn f\sustainOff",
    "C3 Quarter Sustain down, D3 Quarter, <E3 G3> Quarter Sustain up Sustain down,"
    + " F3 Quarter Sustain up",
    // In any order, and also on rests
    @"r4\p\sustainOn s\sustainOn\sustainOff c2 R1\sustainOff",
    "- Quarter p Sustain down, s Quarter Sustain up Sustain down, C3 Half,"
    + " - Bar4_Quarter Sustain up",
    @"\repeat unfold 2 { c4\sustainOn }",
    "C3 Quarter Sustain down, C3 Quarter Sustain down",
    @"c4\sustainOff",
    @"1:13: this pedal is not down here: an earlier note or rest needs a \sustainOn, like"
    + @" d4\sustainOn e\sustainOff",
    @"c4\sustainOn\sustainOff",
    @"1:23: this pedal is not down here: an earlier note or rest needs a \sustainOn, like"
    + @" d4\sustainOn e\sustainOff",
    @"c4\sostenutoOn d e\sostenutoOff\sostenutoOn f\sostenutoOff",
    "C3 Quarter Sostenuto down, D3 Quarter, E3 Quarter Sostenuto up Sostenuto down,"
    + " F3 Quarter Sostenuto up",
    // All three have nothing to do with each other
    @"c4\unaCorda\sustainOn\sostenutoOn r\treCorde s\sustainOff\unaCorda",
    "C3 Quarter Soft down Sustain down Sostenuto down, - Quarter Soft up,"
    + " s Quarter Sustain up Soft down",
    @"c4\unaCorda d\sustainOff",
    @"1:24: this pedal is not down here: an earlier note or rest needs a \sustainOn, like"
    + @" d4\sustainOn e\sustainOff",
    @"c4\sostenutoOff",
    @"1:13: this pedal is not down here: an earlier note or rest needs a \sostenutoOn, like"
    + @" d4\sostenutoOn e\sostenutoOff",
    @"c4\unaCorda\treCorde",
    @"1:22: this pedal is not down here: an earlier note or rest needs a \unaCorda, like"
    + @" d4\unaCorda e\treCorde",
    @"c4\unaCorda\unaCorda",
    @"1:22: a note has at most one \unaCorda",
    @"c4\sustainOn\sustainOn",
    @"1:23: a note has at most one \sustainOn",
    @"\grace c8\sustainOn d4",
    @"1:20: a grace note cannot have a \sustainOn, only a ( or beams like d16[ e]");

// Hairpins: \< gets louder and \> softer, until a \!, a dynamic or the next hairpin
EachMusic(
    @"c4\< d e\!",
    "C3 Quarter <, D3 Quarter, E3 Quarter !",
    @"c4\p\< d\f\> e\< f\!",
    "C3 Quarter p <, D3 Quarter f >, E3 Quarter <, F3 Quarter !",
    // With the other marks in any order, over chords and rests, and with spaces
    @"<c e>4\>~( <c e> r d \! )",
    "<C3 E3> Quarter~( >, <C3 E3> Quarter, - Quarter, D3 Quarter) !",
    @"c4\<\p d\<\! \repeat unfold 2 { e\> f\! }",
    "C3 Quarter p <, D3 Quarter ! <, E3 Quarter >, F3 Quarter !, E3 Quarter >, F3 Quarter !",
    @"c4\< d",
    @"1:13: this \< never ends: a later note or rest needs a \! or a dynamic, like d4\< e\f",
    // It cannot end where it starts
    @"c4\< d\>\!",
    @"1:17: this \> never ends: a later note or rest needs a \! or a dynamic, like d4\< e\f",
    @"c4\!",
    @"1:13: this \! ends no hairpin: an earlier note or rest needs a \< or \>, like d4\< e\!",
    @"c4\< d\f e\!",
    @"1:21: this \! ends no hairpin: an earlier note or rest needs a \< or \>, like d4\< e\!",
    @"c4\<\> d\!",
    @"1:15: a note has at most one \<, \>, \cresc, \decresc or \dim, and this one"
    + @" has \< already",
    @"c4\< d\!\!",
    @"1:19: a note has at most one \!",
    // From a rest, to a rest, and in a triplet
    @"r4\p\< c r\!\> r\pp",
    "- Quarter p <, C3 Quarter, - Quarter ! >, - Quarter pp",
    @"\tuplet 3/2 { r8\< c r\! }",
    "- Eighth/3 <, C3 Eighth/3, - Eighth/3! !",
    @"r4\!",
    @"1:13: this \! ends no hairpin: an earlier note or rest needs a \< or \>, like d4\< e\!");

// The same with words in place of the wedge, and the two may follow each other
EachMusic(
    @"c4\cresc d e\!",
    "C3 Quarter cresc., D3 Quarter, E3 Quarter !",
    @"c4\p\cresc d\decresc e\dim f\pp",
    "C3 Quarter p cresc., D3 Quarter decresc., E3 Quarter dim., F3 Quarter pp",
    @"r4\cresc s\> c\dim R1\!",
    @"1:30: an R rests for whole bars, like R1 in 4/4: write r for any other rest",
    @"r4\cresc s\> c2\dim R1\!",
    "- Quarter cresc., s Quarter >, C3 Half dim., - Bar4_Quarter !",
    @"c4\cresc d",
    @"1:13: this \cresc never ends: a later note or rest needs a \! or a dynamic, like d4\< e\f",
    @"c4\dim\!",
    @"1:17: this \! ends no hairpin: an earlier note or rest needs a \< or \>, like d4\< e\!",
    @"c4\cresc\< d\!",
    @"1:19: a note has at most one \<, \>, \cresc, \decresc or \dim, and this one has \cresc"
    + " already",
    @"\grace c8\cresc d4\!",
    @"1:20: a grace note cannot have a \cresc, only a ( or beams like d16[ e]");

// Articulations: each has a short name and a long one
EachMusic(
    "c4-. c-! c-- c-_ c-> c-^",
    "C3 Quarter Staccato, C3 Quarter Staccatissimo, C3 Quarter Tenuto, C3 Quarter Portato,"
    + " C3 Quarter Accent, C3 Quarter Marcato",
    @"c4\staccato c\staccatissimo c\tenuto c\portato c\accent c\marcato",
    "C3 Quarter Staccato, C3 Quarter Staccatissimo, C3 Quarter Tenuto, C3 Quarter Portato,"
    + " C3 Quarter Accent, C3 Quarter Marcato",
    // More than one, with the other marks in any order, after a chord, and with spaces
    @"c4->~\p-. c <c e>-- ->",
    "C3 Quarter~ p Accent Staccato, C3 Quarter, <C3 E3> Quarter Tenuto Accent",
    // After a dotted note, and next to what looks like it
    @"c4.-. <c e>8-> \tuplet 3/2 { c8-. d e-. }",
    "C3 Quarter. Staccato, <C3 E3> Eighth Accent,"
    + " C3 Eighth/3 Staccato, D3 Eighth/3, E3 Eighth/3! Staccato",
    "c4-.-.",
    "1:15: a note has at most one -.",
    @"c4-.\staccato",
    @"1:15: a note has at most one \staccato, and this one has -. already",
    "r4-.",
    "1:13: a rest cannot have a -., only a note can",
    "c4-+",
    "1:14: '+'" + NotInMusic,
    "c4-d",
    @"1:13: a - must be right in front of words or a sign, like c4-""dolce"", c4-., c4-1,"
    + @" c4-\fermata or c4-(");

// Fermatas: on notes, chords and rests, with the other marks in any order
EachMusic(
    @"c4\fermata <c e>\fermata r\fermata",
    "C3 Quarter fermata, <C3 E3> Quarter fermata, - Quarter fermata",
    @"c2.-.\fermata\p~ c4 \fermata \tuplet 3/2 { c8 r\ff\fermata e }",
    "C3 Half.~ p fermata Staccato, C3 Quarter fermata,"
    + " C3 Eighth/3, - Eighth/3 ff fermata, E3 Eighth/3!",
    @"c4\fermata\fermata",
    @"1:21: a note has at most one fermata, and this one has \fermata already",
    @"c4\shortfermata <c e>\longfermata r\verylongfermata",
    "C3 Quarter short fermata, <C3 E3> Quarter long fermata, - Quarter verylong fermata",
    @"c4\longfermata\shortfermata",
    @"1:25: a note has at most one fermata, and this one has \longfermata already",
    @"r4\fermata\fermata",
    @"1:21: a rest has at most one fermata, and this one has \fermata already",
    @"c4\veryshortfermata",
    @"1:13: '\veryshortfermata'" + NotInMusic);

// What words cannot have
const string NotDrawable = ": only letters, digits and punctuation can be drawn";

// Words over and under notes, chords and rests, with the other marks in any order
EachMusic(
    @"c4^""pizz."" d_""dolce"" e-""also under"" <c e>^""div."" r^""tacet""",
    "C3 Quarter over 'pizz.', D3 Quarter under 'dolce', E3 Quarter under 'also under',"
    + " <C3 E3> Quarter over 'div.', - Quarter over 'tacet'",
    // As many as there are, in their order, and with spaces
    @"c4^""a""_""b"" ^ ""c""^""c""~\p-> c-1^""d""\trill",
    "C3 Quarter~ p over 'a' over 'c' over 'c' under 'b' Accent,"
    + " C3 Quarter finger 1 over 'd' Trill",
    @"\tuplet 3/2 { c8^""a"" r_""b"" e }",
    "C3 Eighth/3 over 'a', - Eighth/3 under 'b', E3 Eighth/3!",
    // Nothing in them is a comment, a brace or a note
    @"c4^""50% {c4} %{"" \tempo ""a"" d",
    "C3 Quarter over '50% {c4} %{', D3 Quarter 'a'",
    // Only the first bar of several has them
    @"R1*2^""tacet""",
    "- Bar4_Quarter over 'tacet', - Bar4_Quarter",
    @"\relative c' { c4^""a"" b }",
    "C4 Quarter over 'a', B3 Quarter",
    // Without words these are articulations
    @"c4-_ d-^",
    "C3 Quarter Portato, D3 Quarter Marcato",
    @"c4^""""",
    @"1:14: there are no words between these quotes, as in ""Allegro""",
    @"c4^""a",
    @"1:14: these words never end: close them with "" on the same line",
    @"c4_""a\b""",
    @"1:14: words cannot have a '\'" + NotDrawable,
    @"\grace d8^""a"" c4",
    @"1:20: a grace note cannot have a ^""a"", only a ( or beams like d16[ e]");

// With a ^ a sign is over its note, and with a _ under it, wherever it would be otherwise
const string NoSideOver =
    @"1:13: a ^ must be right in front of words or a sign, like c4^""dolce"", c4^., c4^1,"
    + @" c4^\fermata or c4^(";
EachMusic(
    "c4^. c_! c^- c__ c_> c^^",
    "C3 Quarter Staccato (above), C3 Quarter Staccatissimo (below), C3 Quarter Tenuto (above),"
    + " C3 Quarter Portato (below), C3 Quarter Accent (below), C3 Quarter Marcato (above)",
    @"c4^\staccato_\accent^\fermata_\downbow^\trill",
    "C3 Quarter fermata (above) Down bow (below) Trill (above) Staccato (above) Accent (below)",
    @"R1^\fermata r4_\fermata",
    "- Bar4_Quarter fermata (above), - Quarter fermata (below)",
    // A - says nothing about the side
    @"c4-\fermata-\staccato-(-\trill d)",
    "C3 Quarter( fermata Trill Staccato, D3 Quarter)",
    // Fingers, also when they are the same, and those inside a chord
    "c4^1_1-2 <c_1 e^2 g-3>4^4",
    "C3 Quarter finger 1 (above) finger 1 (below) finger 2,"
    + " <C3 E3 G3> Quarter finger 4 (above) finger 1 for note 0 (below)"
    + " finger 2 for note 1 (above) finger 3 for note 2",
    "c4^( d)_( e)",
    "C3 Quarter( (above), D3 Quarter)( (below), E3 Quarter)",
    @"c4^ \fermata^""a""^.",
    "C3 Quarter fermata (above) over 'a' Staccato (above)",
    "c4^._.",
    "1:15: a note has at most one _., and this one has ^. already",
    @"c4^\trill_\trill",
    @"1:21: a note has at most one \trill",
    "r4^.",
    "1:13: a rest cannot have a ^., only a note can",
    @"r4_\trill",
    @"1:13: a rest cannot have a _\trill, only a note can",
    "c4^7",
    "1:13: a finger is 0 to 5, like c4-1, not 7",
    @"\grace c8^. d4",
    "1:20: a grace note cannot have a ^., only a ( or beams like d16[ e]",
    @"\grace c8^( d4)",
    "1:20: a grace note cannot have a ^(, only a ( or beams like d16[ e]",
    "c4^d",
    NoSideOver,
    "c4^~ c",
    NoSideOver,
    @"c4^\p",
    NoSideOver,
    "c8^[ d]",
    NoSideOver,
    "c4_",
    @"1:13: a _ must be right in front of words or a sign, like c4_""dolce"", c4_., c4_1,"
    + @" c4_\fermata or c4_(",
    @"c4_\verylongfermata",
    "C3 Quarter verylong fermata (below)",
    @"c4^\veryshortfermata",
    @"1:14: '\veryshortfermata'" + NotInMusic);

// Stems, slurs and ties by hand, until a neutral one; two voices have their own, and what was
// before them holds again after them
EachMusic(
    @"\stemUp c4 d8 r \stemNeutral e2",
    "C3 Quarter stem (above), D3 Eighth stem (above), - Eighth stem (above), E3 Half",
    @"\slurUp c4( \slurDown d) e( f) \slurNeutral c( d) e2",
    "C3 Quarter( (above), D3 Quarter), E3 Quarter( (below), F3 Quarter),"
    + " C3 Quarter(, D3 Quarter), E3 Half",
    @"\slurUp c4_( d) \tieUp e~ \tieNeutral e",
    "C3 Quarter( (below), D3 Quarter), E3 Quarter~ tie (above), E3 Quarter",
    @"\stemDown <c e>4 s r q",
    "<C3 E3> Quarter stem (below), s Quarter, - Quarter, <C3 E3> Quarter stem (below)",
    @"\repeat unfold 2 { c4 \stemUp d }",
    "C3 Quarter, D3 Quarter stem (above), C3 Quarter stem (above), D3 Quarter stem (above)",
    @"\stemUp << { \slurDown c'4( d') } \\ { \stemUp e4 \stemDown f } >> c'2",
    "C4 Quarter( (below) with {E3 Quarter stem (above), F3 Quarter stem (below)},"
    + " D4 Quarter), C4 Half stem (above)",
    // At the end there is nothing left for it to change
    @"c1 \stemUp",
    "C3 Whole",
    @"<< { c'2 \stemDown } \\ { e } >> c'",
    "C4 Half with {E3 Half}, C4 Half",
    // Right before grace notes it is for them too, but only sometimes
    @"\stemUp \grace d8 c1",
    "{D3 Eighth} C3 Whole stem (above)",
    @"\slurDown \acciaccatura d8 c1",
    "{/( D3 Eighth} C3 Whole",
    @"\slurUp \grace d8 c1",
    "{D3 Eighth} C3 Whole",
    @"c4 \stemDown \grace d8 c2.",
    "1:14: " + NotBeforeGrace(@"\stemDown", "stems"),
    @"\stemUp c4 \stemNeutral \grace d8 c2.",
    "1:22: " + NotBeforeGrace(@"\stemNeutral", "stems"),
    @"c4 \slurUp \acciaccatura d8 c2.",
    "1:14: " + NotBeforeGrace(@"\slurUp", "slur"),
    @"<< { c'2 } \\ { \stemDown \grace d8 c2 } >> r2",
    "1:27: " + NotBeforeGrace(@"\stemDown", "stems"),
    @"\grace { \stemDown d8 } c1",
    @"1:11: \grace can only have plain notes and chords in its { }",
    @"<< { \stemNeutral c'2 } \\ { c2 } >> r2",
    @"1:16: a \stemNeutral in one of several voices is not supported yet:"
    + @" write \stemUp or \stemDown",
    @"<< { c'2 } \\ { c2 \tieNeutral } >> r2",
    @"1:30: a \tieNeutral in one of several voices is not supported yet: write \tieUp or \tieDown",
    @"\stemup c1",
    @"1:11: '\stemup'" + NotInMusic);

// Longer slurs, which can have others inside; a note ends one before it starts the next, whichever
// is written first
EachMusic(
    @"c4\( d( e) f\)",
    @"C3 Quarter\(, D3 Quarter(, E3 Quarter), F3 Quarter\)",
    @"c4(\( d e)\) f",
    @"C3 Quarter(\(, D3 Quarter, E3 Quarter)\), F3 Quarter",
    @"c4\( d\(\) e\) f",
    @"C3 Quarter\(, D3 Quarter\)\(, E3 Quarter\), F3 Quarter",
    @"c4^\( d\) e_\( f\)",
    @"C3 Quarter\( (above), D3 Quarter\), E3 Quarter\( (below), F3 Quarter\)",
    @"\phrasingSlurDown c4\( d(\) \phrasingSlurNeutral e)\( f\)",
    @"C3 Quarter\( (below), D3 Quarter(\), E3 Quarter)\(, F3 Quarter\)",
    @"c4\( << { d'4 } \\ { e } >> f2\)",
    @"C3 Quarter\(, D4 Quarter with {E3 Quarter}, F3 Half\)",
    @"c4\(\( d\)",
    @"1:15: a note has at most one \(",
    @"c4\( d\( e\) f\)",
    @"1:17: this \( is inside the one from line 1: that one must end with a \) first",
    @"c4\( d",
    @"1:13: this \( never ends: a later note needs a \), like d4\( e\)",
    @"c4 d\)",
    @"1:15: this \) ends nothing: an earlier note needs a \(, like d4\( e\)",
    @"r4\( c\)",
    @"1:13: a rest cannot have a \(, only a note can",
    @"c4\( r\)",
    @"1:17: a rest cannot have a \), only a note can",
    @"\grace c8\( d4\)",
    @"1:20: a grace note cannot have a \(, only a ( or beams like d16[ e]",
    @"<< { c'2\( } \\ { c2 } >> d'2\)",
    @"1:19: a \( cannot go into or out of the voices of a << >>",
    @"c4\( << { d4 e\) } \\ { d4 e } >> f4",
    @"1:25: a \) cannot go into or out of the voices of a << >>");

// Trills over several notes; the end may be at a rest
EachMusic(
    @"c4\startTrillSpan d e\stopTrillSpan f",
    "C3 Quarter wave, D3 Quarter, E3 Quarter wave ends, F3 Quarter",
    @"c4_\startTrillSpan d^\startTrillSpan\stopTrillSpan r2\stopTrillSpan",
    "C3 Quarter wave (below), D3 Quarter wave ends wave (above), - Half wave ends",
    @"c1\startTrillSpan R1\stopTrillSpan",
    "C3 Whole wave, - Bar4_Quarter wave ends",
    @"c4\startTrillSpan d",
    @"1:13: this \startTrillSpan never ends: a later note needs a \stopTrillSpan, like "
    + @"d4\startTrillSpan e\stopTrillSpan",
    // One note is not enough
    @"c4\startTrillSpan\stopTrillSpan d",
    @"1:28: this \stopTrillSpan ends nothing: an earlier note needs a \startTrillSpan, like "
    + @"d4\startTrillSpan e\stopTrillSpan",
    @"r4\startTrillSpan d\stopTrillSpan",
    @"1:13: a rest cannot have a \startTrillSpan, only a note can",
    @"c4 d^\stopTrillSpan",
    @"1:15: a ^ must be right in front of words or a sign, like c4^""dolce"", c4^., c4^1,"
    + @" c4^\fermata or c4^(");

// Words with a dashed line, also at rests, and over the end of a line
const string Rit = @"\tweak bound-details.left.text ""rit."" \startTextSpan";
EachMusic(
    "c4" + Rit + @" d e\stopTextSpan f",
    "C3 Quarter 'rit.' - - -, D3 Quarter, E3 Quarter dashes end, F3 Quarter",
    "c4_" + Rit + " r" + Rit + @"\stopTextSpan s2\stopTextSpan",
    "C3 Quarter 'rit.' - - - (below), - Quarter dashes end 'rit.' - - -, s Half dashes end",
    @"\textSpannerDown c2" + Rit.Replace(" ", "\n") + @" d\stopTextSpan",
    "C3 Half 'rit.' - - - (below), D3 Half dashes end",
    "c1" + Rit + @" R1\stopTextSpan",
    "C3 Whole 'rit.' - - -, - Bar4_Quarter dashes end",
    "R1" + Rit + @" c1\stopTextSpan",
    @"1:51: an R cannot have a \startTextSpan: write it after a note, or after an r or s",
    @"c4\startTextSpan d\stopTextSpan",
    @"1:13: a \startTextSpan needs words in front of it, like c4\tweak bound-details.left.text "
    + @"""rit."" \startTextSpan",
    @"c4 \tweak bound-details.left.text ""rit."" d",
    @"1:14: these words need a \startTextSpan after them, like c4\tweak bound-details.left.text "
    + @"""rit."" \startTextSpan",
    @"c4\tweak bound-details.left.text """" \startTextSpan d\stopTextSpan",
    @"1:44: there are no words between these quotes, as in ""Allegro""",
    "c4" + Rit + " d",
    @"1:51: this \startTextSpan never ends: a later note needs a \stopTextSpan, like d4\tweak "
    + @"bound-details.left.text ""rit."" \startTextSpan e\stopTextSpan",
    @"c4\stopTextSpan",
    @"1:13: this \stopTextSpan ends nothing: an earlier note needs a \startTextSpan, like "
    + @"d4\tweak bound-details.left.text ""rit."" \startTextSpan e\stopTextSpan",
    @"c4\tweak color ""red"" \startTextSpan",
    @"1:13: '\tweak'" + NotInMusic);

// Bow strokes: on notes and chords, with the other marks in any order
EachMusic(
    @"c4\downbow <c e>\upbow",
    "C3 Quarter Down bow, <C3 E3> Quarter Up bow",
    @"c2.-.\upbow\p~ c4 \downbow\fermata( \tuplet 3/2 { c8 d\upbow e) }",
    "C3 Half.~ p Up bow Staccato, C3 Quarter( fermata Down bow,"
    + " C3 Eighth/3, D3 Eighth/3 Up bow, E3 Eighth/3!)",
    @"c4\downbow\downbow",
    @"1:21: a note has at most one bow stroke, and this one has \downbow already",
    @"c4\upbow-.\downbow",
    @"1:21: a note has at most one bow stroke, and this one has \upbow already",
    @"r4\downbow",
    @"1:13: a rest cannot have a \downbow, only a note can",
    @"c4\downbows",
    @"1:13: '\downbows'" + NotInMusic);

// Rests for whole bars, however long they are: one event for each bar
EachMusic(
    "R1 c2 d",
    "- Bar4_Quarter, C3 Half, D3 Half",
    "R1*3 R c1",
    "1:16: 'R' needs a length, like R4: the one before it has a *, which is not repeated",
    "c1 R R2*4 R1 * 1",
    "C3 Whole, - Bar4_Quarter, - Bar4_Quarter, - Bar4_Quarter, - Bar4_Quarter",
    @"\time 3/4 R2.*2 R1*3/4 \time 5/4 R1*5/4",
    "- Bar3_Quarter in 3/4, - Bar3_Quarter, - Bar3_Quarter, - Bar5_Quarter in 5/4",
    // The marks are at the first bar, and the changes before it too
    @"\key d \major R1*2\p\< c1\f",
    "- Bar4_Quarter p < in D major, - Bar4_Quarter, C3 Whole f",
    @"\repeat volta 2 { R1*2 }",
    "|: - Bar4_Quarter, - Bar4_Quarter :| 2",
    @"R1\fermata",
    "- Bar4_Quarter fermata",
    @"R1*2\fermata",
    @"1:15: this R rests for 2 bars: write the one with the \fermata by itself",
    @"R1*2\longfermata",
    @"1:15: this R rests for 2 bars: write the one with the \longfermata by itself",
    "R1 d",
    "- Bar4_Quarter, D3 Whole",
    "R1*2 d",
    "1:16: 'd' needs a length, like d4: the one before it has a *, which is not repeated",
    "R2",
    "1:11: an R rests for whole bars, like R1 in 4/4: write r for any other rest",
    "c4 R1",
    "1:14: an R rests for whole bars, like R1 in 4/4: write r for any other rest",
    @"\time 3/4 R1",
    "1:21: an R rests for whole bars, like R1*3/4 in 3/4: write r for any other rest",
    // The second ending starts a bar inside the one before it
    @"\repeat volta 2 { c1 } \alternative { { R2 } { c1 } }",
    "1:51: an R rests for whole bars, like R1 in 4/4: write r for any other rest",
    "R1*0",
    "1:14: a length can be multiplied by 1 to 9999, not 0",
    "R1*1/0",
    "1:14: a length can be multiplied by 1 to 9999, not 1/0",
    "R1*10000",
    "1:14: a length can be multiplied by 1 to 9999, not 10000",
    "R1*5/7",
    "1:11: an R rests for whole bars, like R1 in 4/4: write r for any other rest",
    "R1*5/11",
    "1:14: an R rests for whole bars, and no bar is this long",
    @"\tuplet 3/2 { R1 c2 }",
    "1:25: a tuplet cannot have an R, which rests for whole bars: use r",
    "R1-.",
    "1:13: a rest cannot have a -., only a note can");

// Beams set by hand
EachMusic(
    "c8[ d] e [ r f ]",
    "C3 Eighth [, D3 Eighth ], E3 Eighth [, - Eighth, F3 Eighth ]",
    @"c8-.[ d]\p e\noBeam",
    "C3 Eighth [ Staccato, D3 Eighth ] p, E3 Eighth no beam",
    @"\tuplet 3/2 { c8[ d e } f]",
    "C3 Eighth/3 [, D3 Eighth/3, E3 Eighth/3!, F3 Eighth ]",
    "c8 d]",
    "1:15: this ] ends no beam: an earlier note needs a [, like d8[ e]",
    "c8[]",
    "1:14: this ] ends no beam: an earlier note needs a [, like d8[ e]",
    "c8[ d",
    "1:13: this beam never ends: a later note needs a ], like d8[ e]",
    "c8[ d[ e]",
    "1:16: this [ starts a beam inside the one from line 1: that one must end with a ] on an"
    + " earlier note",
    "c8[ d][ e]",
    "1:17: this [ starts a beam inside the one from line 1: that one must end with a ] on an"
    + " earlier note",
    "c8[ d4 e8]",
    "1:13: a beam joins only eighths and shorter notes: something under this one is longer",
    "c8[ r4 e8]",
    "1:13: a beam joins only eighths and shorter notes: something under this one is longer",
    "r8[ d]",
    "1:13: a rest cannot have a [, only a note can",
    "d2. c8 d[ e f]",
    "1:19: this beam crosses a barline: it must stay within one 4/4 bar",
    @"c8[ d\noBeam e]",
    @"1:16: a note under a beam cannot have a \noBeam",
    "c8[[ d]",
    "1:14: a note has at most one [");

// Grace notes belong to the note after them, and their length goes on to it
EachMusic(
    @"c4 \grace d8 e",
    "C3 Quarter, {D3 Eighth} E3 Eighth",
    @"\acciaccatura { c16[ d] } <e g>4 \appoggiatura <c e>8 d2",
    "{/( C3 Sixteenth [, D3 Sixteenth ]} <E3 G3> Quarter, {( <C3 E3> Eighth} D3 Half",
    @"\slashedGrace c8 d4 \grace c8( d4)",
    "{/ C3 Eighth} D3 Quarter, {( C3 Eighth} D3 Quarter)",
    @"c4( \appoggiatura d8 e4)",
    "C3 Quarter(, {( D3 Eighth} E3 Quarter)",
    @"\tuplet 3/2 { c8 \grace d16 e8 f }",
    "C3 Eighth/3, {D3 Sixteenth} E3 Eighth/3, F3 Eighth/3!",
    @"\repeat unfold 2 { c4 \grace d8 } e4",
    "C3 Quarter, {D3 Eighth} C3 Quarter, {D3 Eighth} E3 Quarter",
    @"\relative { b4 \grace c8 d4 } \transpose c d { \grace e8 f4 }",
    "B3 Quarter, {C4 Eighth} D4 Quarter, {F#3 Eighth} G3 Quarter",
    @"c1 \grace d8 | \clef treble \grace e8 c1",
    "1:14: a note or chord must be right after this \\grace: write a \\clef, for example, before"
    + " it, and all its notes in one { }",
    @"c1 \grace d8 | c1 | \clef treble \grace e8 c1",
    "C3 Whole, {D3 Eighth} C3 Whole, {E3 Eighth} C3 Whole in Treble",
    @"c4 \grace d8",
    "1:14: a note or chord must be right after this \\grace: write a \\clef, for example, before"
    + " it, and all its notes in one { }",
    @"\grace d8 r4",
    "1:11: a note or chord must be right after this \\grace: write a \\clef, for example, before"
    + " it, and all its notes in one { }",
    @"\grace { } c4",
    "1:11: this \\grace has no notes in its { }",
    @"\grace { c8 r } c4",
    "1:11: \\grace can only have plain notes and chords in its { }",
    @"\grace c8-. d4",
    "1:20: a grace note cannot have a -., only a ( or beams like d16[ e]",
    @"\grace <c-1 e>8 d4",
    "1:20: a grace note cannot have a -1, only a ( or beams like d16[ e]",
    @"\grace c8( d4 e)",
    @"1:20: this slur must end at the note after the grace notes, like \grace d8( c4)",
    @"c4( \grace c8( d4)",
    "1:24: this ( starts a slur inside the one from line 1: that one must end with a ) first",
    @"\appoggiatura c8( d4)",
    "1:27: \\appoggiatura has a slur already: leave out this (",
    @"\grace { c16 d( } e4)",
    "1:25: only the first grace note can start a slur: it goes over all",
    @"\grace { c16[ d } e4]",
    "1:23: this beam never ends: a later note needs a ], like d8[ e]",
    @"\grace { c8[ d4] } e4",
    "1:22: a beam joins only eighths and shorter notes: something under this one is longer");

// Small notes at the end of a note: a length or octave goes on from it to them, and from them to
// what follows
EachMusic(
    @"\afterGrace c2\trill { d16[ e] } f",
    "C3 Half Trill ends with {D3 Sixteenth [, E3 Sixteenth ]}, F3 Sixteenth",
    @"\afterGrace <c e>2 g8 q4 \afterGrace q { q8 8 } 4",
    "<C3 E3> Half ends with {G3 Eighth}, <C3 E3> Quarter,"
    + " <C3 E3> Quarter ends with {<C3 E3> Eighth, <C3 E3> Eighth}, <C3 E3> Quarter",
    @"\relative { \afterGrace c'1 { g'16 a } d1 }",
    "C4 Whole ends with {G4 Sixteenth, A4 Sixteenth}, D5 Whole",
    @"\transpose c d { \afterGrace e2 fis8 } \repeat unfold 2 { \afterGrace c4 d8 }",
    "F#3 Half ends with {G#3 Eighth}, C3 Quarter ends with {D3 Eighth},"
    + " C3 Quarter ends with {D3 Eighth}",
    // With other signs at its end, under a tie or a slur, in a triplet and before a grace note
    @"\afterGrace c1~ d16 | \breathe c2 \afterGrace e( { f16 } \grace g8 a2)",
    "C3 Whole~ breath ends with {D3 Sixteenth}, C3 Half,"
    + " E3 Half( ends with {F3 Sixteenth}, {G3 Eighth} A3 Half)",
    @"\tuplet 3/2 { c8 d \afterGrace e { f16 } } \repeat volta 2 { \afterGrace c2. d8 }",
    "C3 Eighth/3, D3 Eighth/3, E3 Eighth/3! ends with {F3 Sixteenth},"
    + " |: C3 Half. :| 2 ends with {D3 Eighth}",
    @"<< { \afterGrace c'2 d'8 } \\ { \afterGrace e2 { f16 } } >> r2",
    "C4 Half ends with {D4 Eighth} with {E3 Half ends with {F3 Sixteenth}}, - Half",
    @"\afterGrace c2",
    @"1:24: an \afterGrace needs small notes after its note, like \afterGrace c2 { d16 e };"
    + " a length alone can only be inside the { }",
    @"c4 \afterGrace d2 4",
    @"1:29: an \afterGrace needs small notes after its note, like \afterGrace c2 { d16 e };"
    + " a length alone can only be inside the { }",
    @"\afterGrace c2 { } d",
    @"1:11: this \afterGrace has no notes in its { }",
    @"\afterGrace c2 { d16 r } e2",
    @"1:11: \afterGrace can only have plain notes and chords in its { }",
    @"\afterGrace r2 { d16 } e2",
    @"1:11: an \afterGrace starts with the note or chord that its small notes belong to, like"
    + @" \afterGrace c2 { d16 e }",
    @"c4 \afterGrace 2 { d16 } e4",
    @"1:14: an \afterGrace starts with the note or chord that its small notes belong to, like"
    + @" \afterGrace c2 { d16 e }",
    @"\afterGrace 15/16 c2 { d16 } e2",
    @"1:23: leave out this 15/16: the small notes of an \afterGrace always come right before what"
    + " follows them",
    // Slurs that start or end at them, or both, also in one of several voices
    @"\afterGrace c2( { d16 e) } f2",
    "C3 Half( ends with {D3 Sixteenth, E3 Sixteenth)}, F3 Half",
    @"\afterGrace c2 { d16( e } f2)",
    "C3 Half ends with {D3 Sixteenth(, E3 Sixteenth}, F3 Half)",
    @"c4( \afterGrace c) { d16[( e)] } c2",
    "C3 Quarter(, C3 Quarter) ends with {D3 Sixteenth( [, E3 Sixteenth) ]}, C3 Half",
    @"\afterGrace c2( { d16)( e } \grace f8 g2)",
    "C3 Half( ends with {D3 Sixteenth)(, E3 Sixteenth}, {F3 Eighth} G3 Half)",
    @"\slurUp \afterGrace c2( { d16) e( } f2)",
    "C3 Half( (above) ends with {D3 Sixteenth), E3 Sixteenth(}, F3 Half)",
    @"<< { c'2 } \\ { \afterGrace e2( <d f>16) } >> \afterGrace c2 d16( | c1)",
    "C4 Half with {E3 Half( ends with {<D3 F3> Sixteenth)}},"
    + " C3 Half ends with {D3 Sixteenth(}, C3 Whole)",
    @"\afterGrace c2 { d16 e) } f2",
    "1:33: this ) ends no slur: an earlier note needs a (, like d4( e)",
    @"\afterGrace c2 { d16( e } f2",
    "1:31: this slur never ends: a later note needs a ), like d4( e)",
    @"\afterGrace c2( { d16( e) } f2)",
    "1:32: this ( starts a slur inside the one from line 1: that one must end with a ) first",
    @"<< { \afterGrace c'2 d'16( } \\ { e2 } >> f2)",
    "1:36: a ( cannot go into or out of the voices of a << >>",
    @"\afterGrace c2 { d16^( e } f2)",
    @"1:31: a small note of an \afterGrace cannot have a ^(, only slurs like d16( e) or beams"
    + " like d16[ e]",
    @"\afterGrace c2 { d16-. } f2",
    @"1:31: a small note of an \afterGrace cannot have a -., only slurs like d16( e) or beams"
    + " like d16[ e]",
    @"\afterGrace c2 { <d-1 f>16 } f2",
    @"1:30: a small note of an \afterGrace cannot have a -1, only slurs like d16( e) or beams"
    + " like d16[ e]",
    @"\afterGrace c2\glissando { d16 } f2",
    @"1:25: a \glissando to grace notes is not supported");
// Ornaments and what string players do: in the order they are written
EachMusic(
    @"c4\trill d\prall e\mordent f\turn g\reverseturn",
    "C3 Quarter Trill, D3 Quarter ShortTrill, E3 Quarter Mordent, F3 Quarter Turn,"
    + " G3 Quarter InvertedTurn",
    @"c4\prallprall d\prallmordent e\upprall f\downprall g\prallup a\pralldown b\lineprall",
    "C3 Quarter LongerTrill, D3 Quarter TrillAndMordent, E3 Quarter TrillFromBelow,"
    + " F3 Quarter TrillFromAbove, G3 Quarter TrillThenUp, A3 Quarter TrillThenDown,"
    + " B3 Quarter TrillAfterLongNote",
    @"c4\upmordent d\downmordent e\slashturn f\haydnturn",
    "C3 Quarter MordentFromBelow, D3 Quarter MordentFromAbove, E3 Quarter SlashedTurn,"
    + " F3 Quarter HaydnTurn",
    @"c4\prallprall\prallprall",
    @"1:24: a note has at most one \prallprall",
    @"r4\haydnturn",
    @"1:13: a rest cannot have a \haydnturn, only a note can",
    @"c4\turnslash",
    @"1:13: '\turnslash'" + NotInMusic,
    @"c4\flageolet d\open e\stopped f\snappizzicato",
    "C3 Quarter Harmonic, D3 Quarter Open, E3 Quarter LeftHandPizzicato,"
    + " F3 Quarter SnapPizzicato",
    @"<c e>4\turn-1\p\trill-.\downbow",
    "<C3 E3> Quarter p Down bow finger 1 Turn Trill Staccato",
    @"c4\trill\turn\trill",
    @"1:24: a note has at most one \trill",
    @"r4\trill",
    @"1:13: a rest cannot have a \trill, only a note can",
    @"c4\trillo",
    @"1:13: '\trillo'" + NotInMusic);

// Fingers: after a note or chord, and in a chord also after each of its notes
EachMusic(
    "c4-1 d-0 e -5",
    "C3 Quarter finger 1, D3 Quarter finger 0, E3 Quarter finger 5",
    // Several, in the order they are written, and with the other marks in any order
    @"c4-1-3 <c e>-.-3\upbow-1 c2-2~\p( c4)",
    "C3 Quarter finger 1 finger 3, <C3 E3> Quarter Up bow finger 3 finger 1 Staccato,"
    + " C3 Half~( p finger 2, C3 Quarter)",
    "<c-1 e g'-4>4 <c-2>-1",
    "<C3 E3 G4> Quarter finger 1 for note 0 finger 4 for note 2,"
    + " C3 Quarter finger 1 finger 2 for note 0",
    @"\relative c' { <c-1 e-3>4 g-5 }",
    "<C4 E4> Quarter finger 1 for note 0 finger 3 for note 1, G3 Quarter finger 5",
    "c4-6",
    "1:13: a finger is 0 to 5, like c4-1, not 6",
    "<c-12 e>4",
    "1:13: a finger is 0 to 5, like c4-1, not 12",
    "<c-1-2 e>4",
    "1:15: a note in a chord has at most one finger: write more after the chord, like <c e>4-1-3",
    "r4-1",
    "1:13: a rest cannot have a -1, only a note can",
    // Without a length it needs one, whatever the finger is
    "c-1 d4",
    "1:11: 'c' needs a length, like c4: it is the first in its staff or music block, so there is"
    + " no length to repeat");

// Tempos: how many beats there are in a minute, from the next note or rest on
const string NothingPlayed =
    @": nothing is played at this \tempo: a note or rest must follow";
EachMusic(
    @"\tempo 4 = 90 c4 d \tempo 8.=120 r <c e>",
    "C3 Quarter at 90 Quarter, D3 Quarter, - Quarter at 120 Eighth., <C3 E3> Quarter",
    // Between any two events: in the middle of a tie, a slur or a triplet, and before a bar check
    @"c1~ \tempo 2 = 40 | c4( \tempo 4 = 90 d) \tuplet 3/2 { e8 \tempo 4 = 80 f g }",
    "C3 Whole~, C3 Quarter( at 40 Half, D3 Quarter) at 90 Quarter,"
    + " E3 Eighth/3, F3 Eighth/3 at 80 Quarter, G3 Eighth/3!",
    // Again in every pass, or only before the first one
    @"\repeat unfold 2 { \tempo 4 = 90 c4\p d }",
    "C3 Quarter p at 90 Quarter, D3 Quarter, C3 Quarter p at 90 Quarter, D3 Quarter",
    @"\tempo 4 = 90 \repeat unfold 2 { c4 }",
    "C3 Quarter at 90 Quarter, C3 Quarter",
    @"\relative { c4 \tempo 4 = 90 g }",
    "C3 Quarter, G2 Quarter at 90 Quarter",
    // The same one twice is one
    @"\tempo 4 = 90 \tempo 4 = 90 c4",
    "C3 Quarter at 90 Quarter",
    @"\tempo 4 = 90 \tempo 4 = 60 c4",
    @"1:25: another \tempo starts at the same time, on line 1: all staves of a score share one",
    // It is not a length for the notes
    @"c2 \tempo 8 = 90 d",
    "C3 Half, D3 Half at 90 Eighth",
    @"\tempo 4 = 90 c",
    "1:25: 'c' needs a length, like c4" + NoLength,
    @"c4 \tempo 4 = 90",
    "1:14" + NothingPlayed,
    @"\tempo 4 = 90",
    "1:11" + NothingPlayed,
    @"\tempo 4 = 19 c4",
    "1:22: a tempo needs 20 to 999 beats a minute, not 19",
    @"\tempo 4 = 1000 c4",
    "1:22: a tempo needs 20 to 999 beats a minute, not 1000",
    // A short beat needs more of them, as 4 quarters a minute are the slowest
    @"\tempo 16 = 20 c4 \tempo 32 = 32 d",
    "C3 Quarter at 20 Sixteenth, D3 Quarter at 32 ThirtySecond",
    @"\tempo 32 = 31 c4",
    "1:23: a tempo needs 32 to 999 beats a minute, not 31",
    @"\tempo 32. = 21 c4",
    "1:24: a tempo needs 22 to 999 beats a minute, not 21",
    @"\tempo 32. = 22 c4",
    "C3 Quarter at 22 ThirtySecond.",
    @"\tempo \breve = 30 c4",
    "C3 Quarter at 30 DoubleWhole",
    // The font has neither of these for a tempo mark, see font.cs
    @"\tempo 128 = 90 c4",
    @"1:18: a tempo cannot count 128ths: use a beat of \breve, 1, 2, 4, 8, 16 or 32",
    @"\tempo 64 = 90 c4",
    @"1:18: a tempo cannot count 64ths: use a beat of \breve, 1, 2, 4, 8, 16 or 32",
    @"\tempo 64. = 90 c4",
    @"1:18: a tempo cannot count 64ths: use a beat of \breve, 1, 2, 4, 8, 16 or 32",
    @"\tempo 3 = 90 c4",
    @"1:18: duration 3 is not supported: use \breve, 1, 2, 4, 8, 16, 32, 64 or 128",
    @"\tempo Allegro c4",
    "1:18: 'Allegro'" + NotInMusic);

// Words of a tempo, with or without how fast it is; alone they are not a tempo of their own
EachMusic(
    @"\tempo ""Allegro"" 4 = 120 c4 d \tempo ""Più mosso""8.=60 r",
    "C3 Quarter at 120 Quarter 'Allegro', D3 Quarter, - Quarter at 60 Eighth. 'Più mosso'",
    @"\tempo 4 = 90 c4 \tempo ""rit."" d",
    "C3 Quarter at 90 Quarter, D3 Quarter 'rit.'",
    // Nothing in them is a comment, a brace or a note
    @"\tempo ""50% {c4} %{"" c4",
    "C3 Quarter '50% {c4} %{'",
    @"\tempo ""Živo – „Скоро“"" c4",
    "C3 Quarter 'Živo – „Скоро“'",
    // Together with other changes, and in every pass that is written out
    @"\key d \major \tempo ""a"" \clef bass c4 \repeat unfold 2 { \tempo ""b"" d }",
    "C3 Quarter 'a' in D major in Bass, D3 Quarter 'b', D3 Quarter 'b'",
    // The same ones twice are one
    @"\tempo ""a"" 4 = 90 \tempo ""a"" 4 = 90 c4",
    "C3 Quarter at 90 Quarter 'a'",
    @"\tempo ""a"" \tempo ""b"" c4",
    @"1:22: another \tempo starts at the same time, on line 1: all staves of a score share one",
    @"\tempo ""a"" \tempo 4 = 90 c4",
    @"1:22: another \tempo starts at the same time, on line 1: all staves of a score share one",
    @"\tempo ""a"" 4 = 90 \tempo 4 = 90 c4",
    @"1:29: another \tempo starts at the same time, on line 1: all staves of a score share one",
    // Words before a repeat change nothing that every pass would have to start with
    @"\tempo ""a"" \repeat volta 2 { c4 \tempo 4 = 60 d }",
    "|: C3 Quarter 'a', D3 Quarter at 60 Quarter :| 2",
    @"\tempo 4 = 90 \repeat volta 2 { c4 \tempo ""rit."" d }",
    "|: C3 Quarter at 90 Quarter, D3 Quarter 'rit.' :| 2",
    @"\tempo ""a"" 4 = 90 \repeat volta 2 { c4 \tempo 4 = 60 d }",
    @"1:11: the tempo changes during the \repeat volta after this \tempo: write this one inside"
        + " its { }, so that every pass starts with it",
    @"c4 \tempo ""a""",
    "1:14" + NothingPlayed,
    @"\tempo """" c4",
    @"1:18: there are no words between these quotes, as in ""Allegro""",
    @"\tempo ""  "" 4 = 90 c4",
    @"1:18: there are no words between these quotes, as in ""Allegro""",
    @"\tempo ""a c4",
    @"1:18: these words never end: close them with "" on the same line",
    "\\tempo \"a\nb\" c4",
    @"1:18: these words never end: close them with "" on the same line",
    @"\tempo ""a \""b\"""" c4",
    @"1:18: words cannot have a '\'" + NotDrawable,
    "\\tempo \"a\tb\" c4",
    @"1:18: words cannot have a U+0009" + NotDrawable,
    "\\tempo \"a\u00ADb\" c4",
    @"1:18: words cannot have a U+00AD" + NotDrawable,
    // The first letters after those that can be drawn
    "\\tempo \"\u0180\" c4",
    "1:18: words cannot have a '\u0180'" + NotDrawable,
    "\\tempo \"\u0460\" c4",
    "1:18: words cannot have a '\u0460'" + NotDrawable,
    @"\tempo ""a"" 4 = 19 c4",
    "1:26: a tempo needs 20 to 999 beats a minute, not 19");

// Rehearsal marks: each \default is one more than the one before, and words do not count
EachMusic(
    @"\mark \default c4 \mark \default d \mark 5 e \mark ""Solo"" f \mark \default r",
    "C3 Quarter mark 1, D3 Quarter mark 2, E3 Quarter mark 5, F3 Quarter mark 'Solo',"
    + " - Quarter mark 6",
    // Written out twice, it counts twice, and a repeat with signs is there once
    @"\repeat unfold 2 { c4 \mark \default } d",
    "C3 Quarter, C3 Quarter mark 1, D3 Quarter mark 2",
    @"\repeat volta 2 { \mark \default c4 \mark \default } d",
    "|: C3 Quarter mark 1 :| 2, D3 Quarter mark 2",
    // Anywhere between two notes, also in front of a length alone
    @"c8[ \mark \default d] \mark 999 4 \mark \default \grace d8 c4",
    "C3 Eighth [, D3 Eighth ] mark 1, D3 Quarter mark 999, {D3 Eighth} C3 Quarter mark 1000",
    @"c4 \mark 3 \mark 3 d",
    "C3 Quarter, D3 Quarter mark 3",
    @"c4 \mark 3 \mark 4 d",
    @"1:22: another \mark is at the same time, on line 1: all staves of a score share one",
    @"c4 \mark \default",
    @"1:14: nothing is played at this \mark: a note or rest must follow",
    @"\mark 0 c4",
    "1:17: a \\mark needs a number from 1, which is an A, to 999",
    @"\mark 1000 c4",
    "1:17: a \\mark needs a number from 1, which is an A, to 999",
    @"\mark "" "" c4",
    @"1:17: there are no words between these quotes, as in ""Allegro""",
    @"\mark \default \mark \default \grace d8 c4",
    @"1:26: there is another \mark here, and grace notes come after one of them: write it only"
    + " once, in one staff");

// Signs to jump to, at the end of a bar: segnos and codas are counted each for themselves
EachMusic(
    @"c1 \segnoMark \default d \codaMark \default e \segnoMark \default f \codaMark 5",
    "C3 Whole Segno(1), D3 Whole Coda(1), E3 Whole Segno(2), F3 Whole Coda(5)",
    // With other things at the same barline, in any order
    @"R1*2 \mark \default \segnoMark 3 \break \bar ""||"" \segnoMark 3 \key d \major c1",
    "- Bar4_Quarter, - Bar4_Quarter // Segno(3) then Double, C3 Whole mark 1 in D major",
    @"\repeat unfold 2 { c1 \segnoMark \default } d",
    "C3 Whole Segno(1), C3 Whole Segno(2), D3 Whole",
    @"\repeat volta 2 { c1 } \alternative { { d \codaMark \default } { e \segnoMark \default } }",
    "|: C3 Whole, [1/2 D3 Whole ] Coda(1), [2/2 E3 Whole ] Segno(1)",
    @"\segnoMark \default c1",
    @"1:11: a \segnoMark comes after a bar of music, not at the start",
    @"c4 \codaMark \default d",
    @"1:14: a \codaMark must be at the end of a bar: this one comes 1/4 into a 4/4 bar",
    @"c1 \segnoMark 0",
    @"1:25: a \segnoMark needs a number from 1, which is the first one, to 999",
    @"c1 \segnoMark \default \codaMark \default d",
    @"1:34: another \segnoMark is at the same time, on line 1: there is only one sign at a time",
    @"c1 \segnoMark 2 \segnoMark \default d",
    @"1:27: another \segnoMark is at the same time, on line 1: there is only one sign at a time",
    @"c1 \segnoMark 2 \segnoMark 2 \grace c8 d1",
    @"1:27: there is another \segnoMark here, and grace notes come after one of them: write it only"
    + " once, in one staff");

// Words that end where a note does, also inside a bar and at the very end
EachMusic(
    @"c1 \textEndMark ""D.S. al Coda"" d4 \textEndMark ""a"" e2. \textEndMark ""Fine""",
    "C3 Whole until 'D.S. al Coda', D3 Quarter until 'a', E3 Half. until 'Fine'",
    @"\textEndMark ""a"" c1",
    @"1:11: a \textEndMark comes after a note or rest, not at the start",
    @"c1 \textEndMark """"",
    @"1:27: there are no words between these quotes, as in ""Allegro""",
    @"c1 \textEndMark ""a"" \textEndMark ""a""",
    @"1:31: another \textEndMark is at the same time, on line 1: write all words in one of them");

// Words that start where a note does; those of both kinds may be at the same time
EachMusic(
    @"\textMark ""Start"" c1 \textMark ""Trio"" \textEndMark ""Fine"" \mark \default d2"
    + @" \textMark ""a"" r",
    "C3 Whole from 'Start' until 'Fine', D3 Half mark 1 from 'Trio', - Half from 'a'",
    @"\repeat unfold 2 { \textMark ""a"" \grace c8 d1 }",
    "{C3 Eighth} D3 Whole from 'a', {C3 Eighth} D3 Whole from 'a'",
    @"c1 \textMark ""a""",
    @"1:14: nothing is played at this \textMark: a note or rest must follow, or use \textEndMark",
    @"\textMark """" c1",
    @"1:21: there are no words between these quotes, as in ""Allegro""",
    @"c1 \textMark ""a"" \textMark ""b"" c",
    @"1:28: another \textMark is at the same time, on line 1: write all words in one of them");

// Changes of the key: from the next note or rest on
EachMusic(
    @"c4 \key g \major d \key bes \minor r <c e>",
    "C3 Quarter, D3 Quarter in G major, - Quarter in Bb minor, <C3 E3> Quarter",
    // Between any two events, with a tempo in any order; ties and slurs go on over it
    @"c1~ \key d \major | c2( \tempo 4 = 90 \key c \major d) | \key f \major \tempo 4 = 80 e",
    "C3 Whole~, C3 Half( in D major, D3 Half) at 90 Quarter in C major,"
    + " E3 Half at 80 Quarter in F major",
    @"\tuplet 3/2 { c8 \key d \major d e }",
    "C3 Eighth/3, D3 Eighth/3 in D major, E3 Eighth/3!",
    @"\relative { c4 \key b \major g }",
    "C3 Quarter, G2 Quarter in B major",
    @"\repeat unfold 2 { \key g \major c4 d }",
    "C3 Quarter in G major, D3 Quarter, C3 Quarter in G major, D3 Quarter",
    // The key does not change the notes: f is F
    @"\key g \major f4",
    "F3 Quarter in G major",
    // The same one twice is one
    @"c4 \key g \major \key g \major d",
    "C3 Quarter, D3 Quarter in G major",
    @"c4 \key g \major \key e \minor d",
    @"1:28: another \key starts at the same time, on line 1: a staff has one at a time",
    @"c4 \key g \major",
    @"1:14: nothing is played after this \key: a note or rest must follow");

// Changes of the clef, which are read in the same way
EachMusic(
    @"c4 \clef treble d \clef alto r \clef tenor <c e>",
    "C3 Quarter, D3 Quarter in Treble, - Quarter in Alto, <C3 E3> Quarter in Tenor",
    // In any order with a key and a tempo; a tie and a slur go on over it
    @"c1~ \clef bass \key d \major | c2( \tempo 4 = 90 \key c \major \clef alto d)",
    "C3 Whole~, C3 Half( in D major in Bass, D3 Half) at 90 Quarter in C major in Alto",
    @"\tuplet 3/2 { c8 \clef alto d e }",
    "C3 Eighth/3, D3 Eighth/3 in Alto, E3 Eighth/3!",
    // It does not change the octaves
    @"\relative { c4 \clef treble b }",
    "C3 Quarter, B2 Quarter in Treble",
    @"\repeat unfold 2 { \clef alto c4 }",
    "C3 Quarter in Alto, C3 Quarter in Alto",
    @"c4 \clef alto \clef alto d",
    "C3 Quarter, D3 Quarter in Alto",
    @"c4 \clef alto \key d \major \clef bass d",
    @"1:39: another \clef starts at the same time, on line 1: a staff has one at a time",
    @"c4 \clef alto",
    @"1:14: nothing is played after this \clef: a note or rest must follow",
    @"c4 \clef percussion d",
    "1:20: clef 'percussion'" + UnknownClef);
// The other clefs, some of which have two names, and those with a small number at them
EachMusic(
    @"\clef french c4 \clef soprano d \clef mezzosoprano e \clef baritone f",
    "C3 Quarter in French, D3 Quarter in Soprano, E3 Quarter in Mezzo_soprano, F3 Quarter in"
    + " Baritone",
    @"\clef varbaritone c4 \clef subbass d \clef violin e",
    "C3 Quarter in F_baritone, D3 Quarter in Subbass, E3 Quarter in Treble",
    @"\clef ""G"" c4 \clef ""G2"" d \clef ""C"" e \clef ""F"" f \clef ""tenor"" g",
    "C3 Quarter in Treble, D3 Quarter in Treble, E3 Quarter in Alto, F3 Quarter in Bass, G3"
    + " Quarter in Tenor",
    @"\clef ""treble_8"" c4 \clef ""bass^8"" d \clef ""alto_15"" e \clef ""C^15"" f",
    "C3 Quarter in Treble(-1), D3 Quarter in Bass(1), E3 Quarter in Alto(-2), F3 Quarter in"
    + " Alto(2)",
    // The same clef by another name, and the same one with a number
    @"c4 \clef treble \clef violin d",
    "C3 Quarter, D3 Quarter in Treble",
    @"c4 \clef treble \clef ""treble_8"" d",
    @"1:27: another \clef starts at the same time, on line 1: a staff has one at a time",
    @"\clef treble_8 c4",
    @"1:17: a clef with a number needs quotes, like \clef ""treble_8""",
    @"\clef bass^15 c4",
    @"1:17: a clef with a number needs quotes, like \clef ""bass^15""",
    @"\clef ""treble_(8)"" c4",
    "1:17: clef \"treble_(8)\"" + UnknownClef,
    @"\clef ""bass_9"" c4",
    "1:17: clef \"bass_9\"" + UnknownClef,
    @"\clef ""bass_8^8"" c4",
    "1:17: clef \"bass_8^8\"" + UnknownClef,
    @"\clef """" c4",
    "1:17: clef \"\"" + UnknownClef,
    @"\clef c4",
    "1:17: clef 'c'" + UnknownClef,
    @"\clef ""treble c4",
    @"1:17: these words never end: close them with "" on the same line");
// The church modes, two of which are major and minor by another name
EachMusic(
    @"\key d \dorian c4 \key e \phrygian d \key f \lydian e \key g \mixolydian f",
    "C3 Quarter in D dorian, D3 Quarter in E phrygian, E3 Quarter in F lydian, F3 Quarter in G"
    + " mixolydian",
    @"\key bes \locrian c4 \key a \aeolian d \key c \ionian e",
    "C3 Quarter in Bb locrian, D3 Quarter in A minor, E3 Quarter in C major",
    @"\transpose c d { \key d \dorian c4 }",
    "D3 Quarter in E dorian",
    @"c4 \key c \major \key c \ionian d",
    "C3 Quarter, D3 Quarter in C major",
    @"c4 \key d \dorian \key d \minor d",
    @"1:29: another \key starts at the same time, on line 1: a staff has one at a time",
    @"\key d \blues c4",
    @"1:18: a \key needs its mode after the d: \major, \minor, \ionian, \dorian, \phrygian,"
    + @" \lydian, \mixolydian, \aeolian or \locrian, not '\blues'",
    @"\key d minor c4",
    @"1:18: a \key needs its mode after the d: \major, \minor, \ionian, \dorian, \phrygian,"
    + @" \lydian, \mixolydian, \aeolian or \locrian, not 'minor'",
    @"\key d c4",
    @"1:18: a \key needs its mode after the d: \major, \minor, \ionian, \dorian, \phrygian,"
    + @" \lydian, \mixolydian, \aeolian or \locrian, not 'c'");

// Changes of the time, at the start of a bar; the bar checks after one count its bars
EachMusic(
    @"c1 | \time 3/4 d2. | e | \time 6/8 f | \time 4/4 g1 |",
    "C3 Whole, D3 Half. in 3/4, E3 Half., F3 Half. in 6/8, G3 Whole in 4/4",
    // A block starts in 4/4 when it does not say otherwise
    @"\time 2/4 c2 | d | \time 3/8 e4. |",
    "C3 Half in 2/4, D3 Half, E3 Quarter. in 3/8",
    @"c1 \key d \major \time 3/4 \clef alto \tempo 4 = 90 d2.",
    "C3 Whole, D3 Half. at 90 Quarter in D major in Alto in 3/4",
    @"\repeat unfold 2 { \time 3/4 c2. | \time 2/4 d2 | }",
    "C3 Half. in 3/4, D3 Half in 2/4, C3 Half. in 3/4, D3 Half in 2/4",
    @"\relative { c1 \time 3/4 b2. }",
    "C3 Whole, B2 Half. in 3/4",
    @"c1~ \time 3/4 c2.",
    "C3 Whole~, C3 Half. in 3/4",
    // The same one again is written again
    @"c1 \time 4/4 \time 4/4 d",
    "C3 Whole, D3 Whole in 4/4",
    @"c1 \time 3/4 d1 | e2.",
    "1:27: bar check failed: this | comes 1/4 into a 3/4 bar",
    @"c2 \time 3/4 d2.",
    @"1:14: a \time must come at the start of a bar: this one comes 2/4 into a 4/4 bar",
    @"c1 \time 3/4 d2 \time 2/4 e2",
    @"1:27: a \time must come at the start of a bar: this one comes 2/4 into a 3/4 bar",
    @"c1 \time 3/4 d2 \tuplet 3/2 { e4 e e }",
    "1:27: this tuplet crosses a barline: it must stay within one 3/4 bar",
    @"\time 5/32 c8 d32 | \time 3/64 e32. |",
    "C3 Eighth in 5/32, D3 ThirtySecond, E3 ThirtySecond. in 3/64",
    @"c1 \time 3/4 \time 2/4 d2",
    @"1:24: another \time starts at the same time, on line 1: all staves of a score share one",
    @"c1 \time 3/4",
    @"1:14: nothing is played after this \time: a note or rest must follow",
    @"c1 \time 3/5 d2.",
    @"1:20: \time 3/5: the beat must be 1, 2, 4, 8, 16, 32 or 64");

// \numericTimeSignature: every time signature from there on is only numbers
EachMusic(
    @"\numericTimeSignature c1 \defaultTimeSignature \time 2/2 d",
    "numbers C3 Whole, signs D3 Whole in 2/2",
    @"c2 \defaultTimeSignature \numericTimeSignature r",
    "C3 Half, numbers - Half",
    @"\repeat unfold 2 { \time 2/2 \numericTimeSignature c1 }",
    "numbers C3 Whole in 2/2, numbers C3 Whole in 2/2",
    @"c1 \numericTimeSignature",
    @"1:14: nothing is played after this \numericTimeSignature: a note or rest must follow",
    @"c4 \numericTimeSignatures d",
    @"1:14: '\numericTimeSignatures'" + NotInMusic);

// \ottava: the notes sound as they are written here, and are only drawn an octave or more away
EachMusic(
    @"\ottava 1 c''4 d'' \ottava 0 e'' f''",
    "(1) C5 Quarter, D5 Quarter, (0) E5 Quarter, F5 Quarter",
    @"\ottava 2 c1 \ottava 3 c \ottava -1 c \ottava -2 r \ottava -3 R",
    "(2) C3 Whole, (3) C3 Whole, (-1) C3 Whole, (-2) - Whole, (-3) - Bar4_Quarter",
    @"c1 \clef alto \time 3/4 \ottava 1 c2.",
    "C3 Whole, (1) C3 Half. in Alto in 3/4",
    // Only the last of two in a row counts; the end of the music ends it too
    @"\ottava 1 \ottava -1 c1 \ottava 0",
    "(-1) C3 Whole",
    @"\repeat unfold 2 { \ottava 1 c4 } \transpose c d { \ottava 0 c }",
    "(1) C3 Quarter, (1) C3 Quarter, (0) D3 Quarter",
    @"\tuplet 3/2 { c8 \ottava 1 d e }",
    "C3 Eighth/3, (1) D3 Eighth/3, E3 Eighth/3!",
    @"c1 \ottava 1",
    @"1:14: nothing is played after this \ottava: a note or rest must follow",
    @"\ottava 4 c1",
    @"1:19: an \ottava is 1, 2 or 3 for octaves up, -1, -2 or -3 for octaves down, or 0 to end it,"
    + " not 4",
    @"\ottava ^1 c1",
    @"1:19: an \ottava is 1, 2 or 3 for octaves up, -1, -2 or -3 for octaves down, or 0 to end it,"
    + " not ^1");

// A length alone: the last note or chord again, but not its marks
EachMusic(
    @"c4-1\p 8. 16\f 2",
    "C3 Quarter p finger 1, C3 Eighth., C3 Sixteenth f, C3 Half",
    "<c e>4 8 d 4~ 4",
    "<C3 E3> Quarter, <C3 E3> Eighth, D3 Quarter~, D3 Quarter",
    // This 4 belongs to the r, as spaces do not matter
    "c8 r 4 4 <d f>8 e q 8 8",
    "C3 Eighth, - Quarter, C3 Quarter, <D3 F3> Eighth, E3 Eighth, <D3 F3> Eighth,"
    + " <D3 F3> Eighth",
    @"\relative { c'4 4 g'4 4 \transpose c d { 4 } a }",
    "C4 Quarter, C4 Quarter, G4 Quarter, G4 Quarter, G4 Quarter, A4 Quarter",
    @"\tuplet 3/2 { c8 8 8 } 8[ 8] \grace 8 4 \grace { 8 8 } d4",
    "C3 Eighth/3, C3 Eighth/3, C3 Eighth/3!, C3 Eighth [, C3 Eighth ], {C3 Eighth} C3 Quarter,"
    + " {C3 Eighth, C3 Eighth} D3 Quarter",
    @"e4 \repeat unfold 2 { 8 d } 4",
    "E3 Quarter, E3 Eighth, D3 Eighth, E3 Eighth, D3 Eighth, D3 Quarter",
    "r4 4 c",
    "1:14: a length alone repeats the last note or chord, as in c4 8, but there is none before it",
    @"c4 \grace { 8 d } c4",
    "1:23: this length could mean the note before these grace notes or the one after it: write"
    + " out its notes",
    @"c4 \tempo ""Allegro"" 4 c",
    @"1:31: a length right after the words of a \tempo is for its speed, as in \tempo ""Allegro"""
    + " 4 = 90: write out the note, like c4",
    "c4 5",
    @"1:14: duration 5 is not supported: use \breve, 1, 2, 4, 8, 16, 32, 64 or 128");

// q: the notes of the last chord again, but not its marks
EachMusic(
    @"<c e-3>4-.\p q q8\f q-1",
    "<C3 E3> Quarter p finger 3 for note 1 Staccato, <C3 E3> Quarter, <C3 E3> Eighth f,"
    + " <C3 E3> Eighth finger 1",
    "<c e>4 d r q",
    "<C3 E3> Quarter, D3 Quarter, - Quarter, <C3 E3> Quarter",
    @"<c e>4~ q \grace q8 <d f>4 \grace <e g>8 q4",
    "<C3 E3> Quarter~, <C3 E3> Quarter, {<C3 E3> Eighth} <D3 F3> Quarter,"
    + " {<E3 G3> Eighth} <E3 G3> Quarter",
    // As high as they were, and \relative goes on from the note before the q
    @"\transpose c d { <c e>4 q } \transpose c g { q } q",
    "<D3 F#3> Quarter, <D3 F#3> Quarter, <D3 F#3> Quarter, <D3 F#3> Quarter",
    @"\relative { <c' e g>4 a' q f }",
    "<C4 E4 G4> Quarter, A4 Quarter, <C4 E4 G4> Quarter, F4 Quarter",
    // The first q is the same in both passes, though another chord is before the second one
    @"<g b>4 \repeat unfold 2 { q8 <c e> } q4",
    "<G3 B3> Quarter, <G3 B3> Eighth, <C3 E3> Eighth, <G3 B3> Eighth, <C3 E3> Eighth,"
    + " <C3 E3> Quarter",
    "c4 q",
    "1:14: a q repeats the last chord, as in <c e g>4 q, but there is none before it",
    @"\grace { <c e>8 q d q } c4",
    "{<C3 E3> Eighth, <C3 E3> Eighth, D3 Eighth, <C3 E3> Eighth} C3 Quarter",
    @"<c e>4 \grace { d8 q q <d f> } c4",
    "1:30: this q could mean the chord before these grace notes or the one after it:"
    + " write out its notes",
    @"<c e>8 q:8",
    "1:19: this :8 must be shorter than its note, like c4:16 or c8:32");

// s: time in which no rest is drawn
EachMusic(
    @"c4 s s8. s16\p s4^""a""\< | s1\! d",
    "C3 Quarter, s Quarter, s Eighth., s Sixteenth p, s Quarter < over 'a', s Whole !, D3 Whole",
    @"s1*3\f c1",
    "s Whole f, s Whole, s Whole, C3 Whole",
    @"\tuplet 3/2 { c8 s d } c8[ s c]",
    "C3 Eighth/3, s Eighth/3, D3 Eighth/3!, C3 Eighth [, s Eighth, C3 Eighth ]",
    @"s1*2 c",
    @"1:16: 'c' needs a length, like c4: the one before it has a *, which is not repeated",
    @"s4~ c",
    @"1:13: a rest cannot have a ~, only a note can",
    @"c4~ s c",
    @"1:13: this ~ ties to a rest: a note of the same pitch must follow",
    @"s1*0 c1",
    @"1:14: a length can be multiplied by 1 to 9999, not 0",
    // As few of them as possible, from the longest to the shortest
    @"s1*3/4\p c4 s4*1/16 s4.*2/3 s1*9/8 c2 s8 s32. s64",
    "s Half p, s Quarter, C3 Quarter, s SixtyFourth, s Quarter, s Whole, s Eighth, C3 Half,"
    + " s Eighth, s ThirtySecond., s SixtyFourth",
    @"s4*2/3 c1",
    @"1:14: this is not as long as some number of 128ths, so it cannot be skipped",
    @"s1*3/0 c1",
    @"1:14: a length can be multiplied by 1 to 9999, not 3/0");

// \skip: the same, but later notes do not repeat its length, and it has no marks
EachMusic(
    @"c4 \skip 2 d \skip 8*2 8 \skip 1*3/8 s",
    "C3 Quarter, s Half, D3 Quarter, s Eighth, s Eighth, D3 Eighth, s Quarter, s Eighth, s Eighth",
    @"\tuplet 3/2 { c8 \skip 8 d }",
    "C3 Eighth/3, s Eighth/3, D3 Eighth/3!",
    @"\skip 4 c",
    @"1:19: 'c' needs a length, like c4: it is the first in its staff or music block, so there is"
    + " no length to repeat",
    @"c4 \skip 4*2/3",
    @"1:22: this is not as long as some number of 128ths, so it cannot be skipped",
    @"c4 \skip 3",
    @"1:20: duration 3 is not supported: use \breve, 1, 2, 4, 8, 16, 32, 64 or 128");

// Two voices on one staff: with { } are the notes of the second one, from the same moment on
EachMusic(
    @"c4 << { d8 e f4 } \\ { <a, c>4 r } >> g4",
    "C3 Quarter, D3 Eighth with {<A2 C3> Quarter, - Quarter}, E3 Eighth, F3 Quarter, G3 Quarter",
    // A length, a q and the notes of \relative go on from the first one to the second one, and on
    // after both
    @"<< { c'2 } \\ { e d } >> c",
    "1:25: all voices must be equally long, but this one is longer than the first: fill the"
    + " shorter one with rests, or with s for silence",
    @"<< { <c e>4 r } \\ { q s } >> q2",
    "<C3 E3> Quarter with {<C3 E3> Quarter, s Quarter}, - Quarter, <C3 E3> Half",
    @"\relative c' { c4 << { d e } \\ { g a } >> b }",
    "C4 Quarter, D4 Quarter with {G4 Quarter, A4 Quarter}, E4 Quarter, B4 Quarter",
    @"<< \relative c' { c4 d } \\ \transpose c d { c4 d } >> r2",
    "C4 Quarter with {D3 Quarter, E3 Quarter}, D4 Quarter, - Half",
    @"<< { c'1 | R1 } \\ { R1 | e1 } >>",
    "C4 Whole with {- Bar4_Quarter, E3 Whole}, - Bar4_Quarter",
    @"<< { cis'!2~ cis' } \\ { a4 \skip 4 g2 } >>",
    "C#4 Half~ shown 0 with {A3 Quarter, s Quarter, G3 Half}, C#4 Half",
    @"<< { \repeat unfold 2 { c'4 } } \\ { e2 } >> r2",
    "C4 Quarter with {E3 Half}, C4 Quarter, - Half",
    // Whatever is around them holds for both, or goes over them
    @"\repeat volta 2 { << { c'1 } \\ { c } >> }",
    "|: C4 Whole :| 2 with {C3 Whole}",
    @"\transpose c d { << { c'1 } \\ { c } >> }",
    "D4 Whole with {D3 Whole}",
    @"c4(\p\< << { d' } \\ { e } >> r4 c\!)",
    "C3 Quarter( p <, D4 Quarter with {E3 Quarter}, - Quarter, C3 Quarter) !");

// There can be a third and a fourth one; a length goes on from each to the next
EachMusic(
    @"<< { c'2 } \\ { c4 d } \\ { e g } >> r2",
    "C4 Half with {C3 Quarter, D3 Quarter} with {E3 Quarter, G3 Quarter}, - Half",
    @"\relative c' { << { e'4 } \\ { c, } \\ { g'-. } \\ { \grace d8 e4 } >> c2 }",
    "E5 Quarter with {C4 Quarter} with {G4 Quarter Staccato}"
    + " with {{D4 Eighth} E4 Quarter}, C4 Half",
    @"<< { c'2 } \\ { c2 } \\ { \stemDown g8 a b4 } >>",
    "C4 Half with {C3 Half} with {G3 Eighth stem (below), A3 Eighth stem (below),"
    + " B3 Quarter stem (below)}",
    // Each is checked, also against the others
    @"<< { c'2 } \\ { c2 } \\ { e4 } >>",
    "1:35: all voices must be equally long, but this one is shorter than the first: fill the"
    + " shorter one with rests, or with s for silence",
    @"<< { c'2 } \\ { c2 } \\ { e4( g } >>",
    "1:39: this slur never ends: a later note needs a ), like d4( e)",
    @"<< { c'2 } \\ { c2 } \\ { c2 } \\ { e4~ g } >>",
    "1:49: this ~ ties E3 to G3: a tie needs the same pitch on both sides",
    @"<< { c'4 d' } \\ { c4 \key g \major d } \\ { e4 \key d \major f } >>",
    "1:59: another \\key starts at the same time, on line 1: a staff has one at a time",
    @"<< { c'4 d' } \\ { c4 \ottava 1 d } \\ { e4 \ottava -1 f } >>",
    "1:55: another \\ottava starts at the same time, on line 1: a staff has one at a time",
    @"<< { c'4 } \\ { c4 \ottava 1 } \\ { e4 \ottava -1 } >> d",
    "1:50: another \\ottava starts at the same time, on line 1: a staff has one at a time",
    @"<< { c'1 d'2. } \\ { c1 \time 3/4 d2. } \\ { e1 \time 2/4 f2. } >>",
    "1:59: another \\time starts at the same time, on line 1: all staves of a score share one",
    @"<< { c'1 d' } \\ { c d } \\ { e \bar ""||"" f } \\ { g \bar ""|."" a } >>",
    "1:64: another \\bar is at the same time, on line 1: all staves of a score share one");

// What is not possible there, or not yet
EachMusic(
    @"<< { c4 } >>",
    @"1:11: a staff can have two, three or four voices here, like"
    + @" << { c'4 } \\ { e4 } >>, no more and no fewer",
    @"<< { c4 } \\ { e4 } \\ { g4 } \\ { b4 } \\ { d4 } >>",
    @"1:11: a staff can have two, three or four voices here, like"
    + @" << { c'4 } \\ { e4 } >>, no more and no fewer",
    @"<< { c2 } \\ { e4 } >>",
    "1:24: all voices must be equally long, but this one is shorter than the first: fill the"
    + " shorter one with rests, or with s for silence",
    @"<< { } \\ { e4 } >>",
    "1:14: nothing is played in this voice: write s1, for example",
    @"<< { c4 } \\ { } >>",
    "1:24: nothing is played in this voice: write s1, for example",
    @"<< { c4 | } \\ { e4 } >>",
    "1:19: bar check failed: this | comes 1/4 into a 4/4 bar",
    @"<< { c'2 } \\ { e4 | g } >>",
    "1:30: bar check failed: this | comes 1/4 into a 4/4 bar",
    @"c4~ << { c4 } \\ { e4 } >>",
    "1:13: a ~ cannot go into or out of the voices of a << >>",
    @"<< { c4~ } \\ { e4 } >> c4",
    "1:18: a ~ cannot go into or out of the voices of a << >>",
    @"c4\glissando << { c4 } \\ { e4 } >>",
    @"1:13: a \glissando cannot go into or out of the voices of a << >>",
    @"<< { c4 } \\ { e4~ } >> e4",
    "1:28: this ~ ties to nothing: a note of the same pitch must follow");
EachMusic(
    @"<< { << { c4 } \\ { e4 } >> } \\ { e4 } >>",
    "1:16: voices inside one of several voices are not supported",
    @"<< { c4 } \\ { \partial 4 e4 } >>",
    @"1:26: a \partial goes before the << of the voices");

// A \tempo, \mark and so on are for the whole score, whichever voice they are in
EachMusic(
    @"<< { c'4 \mark \default d'2. } \\ { \tempo 4 = 90 e2 \tempo ""Lento"" f } >>",
    "C4 Quarter with {E3 Half at 90 Quarter, F3 Half 'Lento'}, D4 Half. mark 1",
    @"<< { c'2 d' } \\ { e4 \mark \default f2. } >> \mark \default c1",
    "C4 Half with {E3 Quarter, F3 Half. mark 1}, D4 Half, C3 Whole mark 2",
    @"<< { c'1 \segnoMark \default d' } \\ { e1 \segnoMark \default f \textEndMark ""Fine"" } >>",
    "C4 Whole Segno(1) with {E3 Whole Segno(1), F3 Whole until 'Fine'}, D4 Whole",
    // At the end of a voice they are for what follows all of them, and signs at the start for what
    // is before
    @"<< { c'1 \mark \default } \\ { e1 \mark \default \tempo 4 = 80 \textMark ""Trio"" } >> c",
    "C4 Whole with {E3 Whole}, C3 Whole at 80 Quarter mark 1 from 'Trio'",
    @"c1 << { d'1 } \\ { \codaMark \default e } >>",
    "C3 Whole Coda(1), D4 Whole with {E3 Whole}",
    @"<< { c'1 } \\ { \numericTimeSignature e1 } >>",
    "C4 Whole with {numbers E3 Whole}",
    @"<< { \tuplet 3/2 { c'8 \mark \default d' e' } } \\ { e4 } >>",
    "C4 Eighth/3 with {E3 Quarter}, D4 Eighth/3 mark 1, E4 Eighth/3!",
    @"<< { c'2 \tempo 4 = 80 d' } \\ { e2 \tempo 4 = 90 e } >>",
    @"1:47: another \tempo starts at the same time, on line 1: all staves of a score share one",
    @"<< { c'2 \mark ""a"" d' } \\ { e2 \mark ""b"" e } >>",
    @"1:20: another \mark is at the same time, on line 1: all staves of a score share one",
    @"<< { c'1 \textEndMark ""a"" } \\ { e1 \textEndMark ""b"" } >>",
    @"1:20: another \textEndMark is at the same time, on line 1: write all words in one of them",
    @"<< { c'2 } \\ { e4 \segnoMark \default e } >>",
    @"1:30: a \segnoMark must be at the end of a bar: this one comes 1/4 into a 4/4 bar");

// A repeat in one voice is for all of them, which are cut where it starts and ends
EachMusic(
    @"<< { \repeat volta 2 { c'1 } } \\ { \repeat volta 2 { e } } >> d",
    "|: C4 Whole :| 2 with {E3 Whole}, D3 Whole",
    @"<< { \repeat volta 2 { c'1 } d' } \\ { e1 f } >> d",
    "|: C4 Whole :| 2 with {E3 Whole}, D4 Whole with {F3 Whole}, D3 Whole",
    @"<< { c'1 d' e' } \\ { \repeat volta 2 { e1 } \alternative { { f } { g } } } >>",
    "|: C4 Whole with {E3 Whole}, [1/2 D4 Whole ] with {F3 Whole}, [2/2 E4 Whole ] with {G3"
    + " Whole}",
    // The s and R are cut too
    @"<< { \repeat volta 2 { c'1 } d' } \\ { s1*7/4 e4 } \\ { R1*2 } >>",
    "|: C4 Whole :| 2 with {s Whole} with {- Bar4_Quarter}, D4 Whole with {s Half, s Quarter,"
    + " E3 Quarter} with {- Bar4_Quarter}",
    // The other voice has its own directions all the time
    @"<< { \repeat volta 2 { c'1 } d' } \\ { \stemUp e2 e e e } >>",
    "|: C4 Whole :| 2 with {E3 Half stem (above), E3 Half stem (above)}, D4 Whole with {E3 Half"
    + " stem (above), E3 Half stem (above)}",
    // Before the repeat, and at its end
    @"<< { \key d \major \repeat volta 2 { c'1 } \key c \major d' } \\ { e1 \clef bass e } >>",
    "|: C4 Whole in D major :| 2 with {E3 Whole}, D4 Whole in C major with {E3 Whole in Bass}",
    @"<< { \repeat volta 2 { c'2. } d'4 } \\ { e2 e } >>",
    @"1:16: a note, rest or tuplet of another voice goes on over a repeat sign of this \repeat:"
    + " it must end there",
    @"<< { \repeat volta 2 { c'2. } d'4 } \\ { e2 \tuplet 3/2 { e4 e e } } >>",
    @"1:16: a note, rest or tuplet of another voice goes on over a repeat sign of this \repeat:"
    + " it must end there",
    @"<< { \repeat volta 2 { c'1 } d' } \\ { e1 \repeat volta 2 { e } } >>",
    @"1:53: another voice has another \repeat volta: write the same ones in every voice, or in"
    + " only one of them, which is enough",
    @"<< { \repeat volta 2 { c'1 } } \\ { \repeat volta 3 { e1 } } >>",
    @"1:47: another voice has another \repeat volta: write the same ones in every voice, or in"
    + " only one of them, which is enough",
    @"\repeat volta 2 { << { \repeat volta 2 { c'1 } } \\ { e1 } >> }",
    "|: |: C4 Whole :| 2 :| 2 with {E3 Whole}",
    @"<< { \repeat volta 2 { c'1 \repeat volta 2 { d' } e' } } \\ { e1 f g } >>",
    "|: C4 Whole with {E3 Whole}, |: D4 Whole :| 2 with {F3 Whole}, E4 Whole :| 2 with {G3 Whole}",
    @"<< { \repeat volta 2 { \repeat volta 2 { c'1 } } } \\ { \repeat volta 2 { e1 } } >>",
    @"1:16: another voice has another \repeat volta: write the same ones in every voice, or in"
    + " only one of them, which is enough",
    @"<< { \repeat volta 2 { e'1 } } \\ { \repeat volta 2 { \repeat volta 2 { c1 } } } >>",
    @"1:47: another voice has another \repeat volta: write the same ones in every voice, or in"
    + " only one of them, which is enough",
    @"<< { \repeat volta 2 { c'1 } \alternative { { \repeat volta 2 { d'1 } e' } { f' } } } \\"
    + @" { e1 f \time 2/4 g2 g f1 } >>",
    @"1:107: among the endings only the last one can have a \time",
    @"\tempo 4 = 60 << { \repeat volta 2 { c'1 } d' } \\ { e2 \tempo 4 = 90 e e1 } >>",
    @"1:11: the tempo changes during the \repeat volta after this \tempo: write this one inside"
    + " its { }, so that every pass starts with it");

// Slurs, ties and so on go on over a repeat sign and into an ending, in every voice
EachMusic(
    @"<< { \repeat volta 2 { c'1~ } \alternative { { c' } { c' } } } \\ { c2 d( e1) d } >>",
    "|: C4 Whole~ with {C3 Half, D3 Half(}, [1/2 C4 Whole ] with {E3 Whole)}, [2/2 C4 Whole ]"
    + " with {D3 Whole}",
    @"<< { \repeat volta 2 { c'1( } d') } \\ { e1\< f\! } \\ { g1\glissando a } >>",
    "|: C4 Whole( :| 2 with {E3 Whole <} with {G3 Whole slides}, D4 Whole) with {F3 Whole !}"
    + " with {A3 Whole}",
    @"<< { \repeat volta 2 { c'1\( } d'\) } \\ { e1\startTrillSpan f\stopTrillSpan } >>",
    @"|: C4 Whole\( :| 2 with {E3 Whole wave}, D4 Whole\) with {F3 Whole wave ends}",
    @"<< { \repeat volta 2 { c'8[ } d'] } \\ { e8[ e] } >>",
    "|: C4 Eighth [ :| 2 with {E3 Eighth [}, D4 Eighth ] with {E3 Eighth ]}",
    // Each voice is still checked as a whole
    @"<< { \repeat volta 2 { c'1 } d' } \\ { e1~ f } >>",
    "1:52: this ~ ties E3 to F3: a tie needs the same pitch on both sides",
    @"<< { \repeat volta 2 { c'1 } d' } \\ { e1 \glissando r } >>",
    @"1:53: this \glissando slides to a rest: a note must follow",
    @"<< { \repeat volta 2 { c'1 } d' } \\ { e1( f } >>",
    "1:52: this slur never ends: a later note needs a ), like d4( e)",
    @"<< { \repeat volta 2 { c'1 } d' } \\ { e1 f\! } >>",
    @"1:54: this \! ends no hairpin: an earlier note or rest needs a \< or \>, like d4\< e\!",
    // Only at its real start and end nothing goes into it or out of it
    @"<< { \repeat volta 2 { c'1 } d'( } \\ { e1 f } >> d)",
    "1:42: a ( cannot go into or out of the voices of a << >>",
    @"<< { \repeat volta 2 { c'1 } d'~ } \\ { e1 f } >> d'",
    "1:42: a ~ cannot go into or out of the voices of a << >>",
    @"<< { \repeat volta 2 { c'1( } } \\ { e1 } >> << { d') } \\ { f1 } >>",
    "1:37: a ( cannot go into or out of the voices of a << >>",
    @"c1( << { \repeat volta 2 { c'1 } d') } \\ { e1 f } >>",
    "1:46: a ) cannot go into or out of the voices of a << >>");

// Tuplets and grace notes
EachMusic(
    @"<< { \tuplet 3/2 { c'8 d' e' } } \\ { e8 f } >> r2.",
    "C4 Eighth/3 with {E3 Eighth, F3 Eighth}, D4 Eighth/3, E4 Eighth/3!, - Half.",
    @"<< { c'4 } \\ { \grace { d16 e } \tuplet 3/2 { e8( f) r } } >> r2.",
    "C4 Quarter with {{D3 Sixteenth, E3 Sixteenth} E3 Eighth/3(, F3 Eighth/3), - Eighth/3!},"
    + " - Half.",
    @"<< { \grace d'8 c'4 } \\ { \appoggiatura f8 e4 } >> r2.",
    "{D4 Eighth} C4 Quarter with {{( F3 Eighth} E3 Quarter}, - Half.",
    @"<< { c'4 } \\ { \tuplet 3/2 { e8 f } } >>",
    @"1:27: a triplet must fill three equal parts, like { c8 d e } or { c4 d8 }",
    // They belong to a note of the same voice
    @"<< { c'4 \grace d'8 } \\ { e4 } >> c'",
    @"1:20: a note or chord must be right after this \grace: write a \clef, for example, before it,"
    + " and all its notes in one { }",
    @"<< { c'4 } \\ { e4 \grace f8 } >> e",
    @"1:30: a note or chord must be right after this \grace: write a \clef, for example, before it,"
    + " and all its notes in one { }");

// Fermatas, ornaments, bow strokes and fingers
EachMusic(
    @"<< { c'4\fermata\trill } \\ { e4\downbow-1 } >> r2.",
    "C4 Quarter fermata Trill with {E3 Quarter Down bow finger 1}, - Half.",
    @"<< { <c'-1 e'>4_\turn } \\ { e4^\fermata } >> r2.",
    "<C4 E4> Quarter finger 1 for note 0 Turn (below) with {E3 Quarter fermata (above)},"
    + " - Half.",
    @"<< { c'4\fermata\fermata } \\ { e4 } >> r2.",
    @"1:27: a note has at most one fermata, and this one has \fermata already",
    @"<< { \grace c'8\trill c'4 } \\ { e4 } >> r2.",
    @"1:26: a grace note cannot have a \trill, only a ( or beams like d16[ e]");

// Words, tremolos and arpeggios
EachMusic(
    @"<< { c'4^""dolce"" } \\ { e4_""arco"" } >> r2.",
    "C4 Quarter over 'dolce' with {E3 Quarter under 'arco'}, - Half.",
    @"<< { c'4:16 } \\ { e8:32 f } >> r2.",
    "C4 Quarter by Sixteenth with {E3 Eighth by ThirtySecond, F3 Eighth}, - Half.",
    @"<< { <c' e'>4\arpeggio } \\ { <e g>4\arpeggio } >> r2.",
    "<C4 E4> Quarter arpeggio with {<E3 G3> Quarter arpeggio}, - Half.");

// Slides and open ties; a slide ends in the voice that it starts in
EachMusic(
    @"<< { c'4\glissando d' } \\ { e\laissezVibrer e\repeatTie } >> r2",
    "C4 Quarter slides with {E3 Quarter rings, E3 Quarter tied from nothing}, D4 Quarter, - Half",
    @"<< { c'4 d' } \\ { e\glissando f } >> r2",
    "C4 Quarter with {E3 Quarter slides, F3 Quarter}, D4 Quarter, - Half",
    @"<< { c'4 } \\ { e\glissando } >> f",
    @"1:28: this \glissando slides to nothing: a note must follow",
    @"<< { c'4\glissando } \\ { e } >> f",
    @"1:19: a \glissando cannot go into or out of the voices of a << >>",
    @"<< { c'4 d' } \\ { e\glissando r } >> r2",
    @"1:31: this \glissando slides to a rest: a note must follow");

// Changes of the clef, which are for both voices and what is after them, and breath marks
EachMusic(
    @"<< { c'4 \clef alto d' } \\ { e \clef alto f } >> r2",
    "C4 Quarter with {E3 Quarter, F3 Quarter in Alto}, D4 Quarter in Alto, - Half",
    @"<< { c'2 } \\ { \clef alto e4 \clef tenor f \clef bass } >> r2",
    "C4 Half with {E3 Quarter in Alto, F3 Quarter in Tenor}, - Half in Bass",
    @"<< { c'4 \clef alto d' } \\ { e \clef tenor f } >> r2",
    @"1:43: another \clef starts at the same time, on line 1: a staff has one at a time",
    @"\clef alto << { c'2 } \\ { \clef tenor e } >> r2",
    @"1:38: another \clef starts at the same time, on line 1: a staff has one at a time",
    @"<< { c'2 \clef alto } \\ { e \clef tenor } >> r2",
    @"1:40: another \clef starts at the same time, on line 1: a staff has one at a time",
    @"<< { c'2 } \\ { e \clef tenor } >>",
    @"1:29: nothing is played after this \clef: a note or rest must follow",
    @"<< { c'4 \breathe d' } \\ { e \breathe f \breathe } >> r2",
    "C4 Quarter breath with {E3 Quarter breath, F3 Quarter breath}, D4 Quarter, - Half",
    @"<< { c'2 } \\ { \breathe e } >> r2",
    @"1:27: a \breathe comes after a note or rest, not at the start",
    @"<< { c'2 } \\ { e \breathe \breathe } >> r2",
    @"1:38: there is a \breathe here already: one is enough");

// Pedals, which either voice may press and the other one lift
EachMusic(
    @"<< { c'4\sustainOn d' } \\ { e f\sustainOff\unaCorda } >> r2\treCorde",
    "C4 Quarter Sustain down with {E3 Quarter, F3 Quarter Sustain up Soft down}, D4 Quarter,"
    + " - Half Soft up",
    @"c4\sustainOn << { c'2 } \\ { e8 f\sustainOff g4 } >> r\sustainOn",
    "C3 Quarter Sustain down, C4 Half with {E3 Eighth, F3 Eighth Sustain up, G3 Quarter},"
    + " - Quarter Sustain down",
    @"<< { c'4\sustainOn d'\sustainOff } \\ { e f\sustainOn } >> r2\sustainOff",
    "C4 Quarter Sustain down with {E3 Quarter, F3 Quarter Sustain down}, D4 Quarter Sustain up,"
    + " - Half Sustain up",
    @"<< { c'4\sustainOff } \\ { e\sustainOn } >> r2.",
    @"1:19: this pedal is not down here: an earlier note or rest needs a \sustainOn, like"
    + @" d4\sustainOn e\sustainOff",
    @"<< { c'4\sustainOn d'\sustainOff e'\sustainOff } \\ { e2. } >> r4",
    @"1:46: this pedal is not down here: an earlier note or rest needs a \sustainOn, like"
    + @" d4\sustainOn e\sustainOff",
    @"<< { c'4 d' } \\ { e\sostenutoOn f\sustainOff } >> r2",
    @"1:45: this pedal is not down here: an earlier note or rest needs a \sustainOn, like"
    + @" d4\sustainOn e\sustainOff");

// Changes of the key, which are for both voices, and of the time, which are for the whole score
EachMusic(
    @"<< { c'4 \key d \major d' } \\ { e \key d \major f } >> r2",
    "C4 Quarter with {E3 Quarter, F3 Quarter in D major}, D4 Quarter in D major, - Half",
    @"<< { c'2 } \\ { e4 \key d \major f \key a \minor } >> r2",
    "C4 Half with {E3 Quarter, F3 Quarter in D major}, - Half in A minor",
    @"<< { c'4 \key d \major d' } \\ { e \key d \minor f } >> r2",
    @"1:46: another \key starts at the same time, on line 1: a staff has one at a time",
    @"\transpose c d { << { c'2 } \\ { \key c \major e } >> } r2",
    "D4 Half with {F#3 Half in D major}, - Half",
    @"<< { c'1 | d'2. } \\ { e1 | \time 3/4 f2. | } >> r2. |",
    "C4 Whole with {E3 Whole, F3 Half. in 3/4}, D4 Half., - Half.",
    @"<< { c'1 } \\ { e1 \time 3/4 } >> r2. |",
    "C4 Whole with {E3 Whole}, - Half. in 3/4",
    @"<< { c'1 | \time 3/4 d'2. } \\ { e1 | \time 6/8 f2. } >>",
    @"1:49: another \time starts at the same time, on line 1: all staves of a score share one",
    @"<< { c'1 } \\ { e1 \time 3/4 } >>",
    @"1:30: nothing is played after this \time: a note or rest must follow",
    @"<< { c'2. } \\ { \time 3/4 e2. } >> | r2. |",
    "C4 Half. with {E3 Half. in 3/4}, - Half.");

// Octave signs, which are for both voices, and barlines and new systems, which are for all staves
EachMusic(
    @"<< { c'4 \ottava 1 d' } \\ { e f } >> r2",
    "C4 Quarter with {E3 Quarter, F3 Quarter}, (1) D4 Quarter, - Half",
    @"<< { c'4 \ottava 1 d' } \\ { e \ottava 1 f } >> \ottava 0 r2",
    "C4 Quarter with {E3 Quarter, (1) F3 Quarter}, (1) D4 Quarter, (0) - Half",
    @"<< { c'2 } \\ { e4 \ottava 1 f \ottava 0 } >> r2",
    "C4 Half with {E3 Quarter, (1) F3 Quarter}, (0) - Half",
    @"<< { c'4 \ottava 1 d' } \\ { e \ottava 0 f } >> r2",
    @"1:42: another \ottava starts at the same time, on line 1: a staff has one at a time",
    @"<< { c'2 \ottava 1 } \\ { e2 \ottava -1 } >> r2",
    @"1:40: another \ottava starts at the same time, on line 1: a staff has one at a time",
    @"<< { c'2 } \\ { e2 \ottava 1 } >>",
    @"1:30: nothing is played after this \ottava: a note or rest must follow",
    @"<< { c'2 \bar ""||"" } \\ { e4 \bar ""!"" f } >> r2",
    "C4 Half then Double with {E3 Quarter then Dashed, F3 Quarter}, - Half",
    @"r2 << { c'2 } \\ { \bar ""||"" e2 } >>",
    "- Half then Double, C4 Half with {E3 Half}",
    @"<< { c'2 } \\ { \bar ""||"" e2 } >>",
    @"1:27: a \bar comes after a note or rest, not at the start",
    @"<< { c'4 \bar ""||"" d' } \\ { e4 \bar ""!"" f } >> r2",
    @"1:43: another \bar is at the same time, on line 1: all staves of a score share one",
    @"\repeat volta 2 { << { c'1 } \\ { e1 \bar ""||"" } >> } c1",
    @"1:48: there is a repeat sign here already, in place of this \bar",
    @"<< { c'1 | d' } \\ { e1 | \break f } >>",
    "C4 Whole with {E3 Whole //, F3 Whole}, D4 Whole",
    @"<< { c'1 \break } \\ { e1 \break } >> r1",
    "C4 Whole // with {E3 Whole //}, - Whole",
    @"c1 << { d'1 } \\ { \break f } >>",
    "C3 Whole //, D4 Whole with {F3 Whole}",
    @"<< { c'1 } \\ { e2 \break f } >>",
    @"1:30: a \break must be at the end of a bar: this one comes 2/4 into a 4/4 bar",
    @"<< { c'1 } \\ { \break e1 } >>",
    @"1:27: a \break comes after a bar of music, not at the start");

// Beams set by hand
EachMusic(
    @"<< { c'8[ d'] } \\ { e8\noBeam f } >> r2.",
    "C4 Eighth [ with {E3 Eighth no beam, F3 Eighth}, D4 Eighth ], - Half.",
    @"<< { c'4 } \\ { \grace { d16[ e] } e8[ f] } >> r2.",
    "C4 Quarter with {{D3 Sixteenth [, E3 Sixteenth ]} E3 Eighth [, F3 Eighth ]}, - Half.",
    @"<< { c'4 } \\ { e8[ f } >> r2.",
    "1:29: this beam never ends: a later note needs a ], like d8[ e]",
    @"<< { c'4 } \\ { e8 f] } >> r2.",
    "1:31: this ] ends no beam: an earlier note needs a [, like d8[ e]",
    @"<< { c'4 } \\ { e8[ f\noBeam] } >> r2.",
    @"1:32: a note under a beam cannot have a \noBeam",
    // They end in the voice that they start in
    @"c'8[ << { d'8] } \\ { e } >> r2.",
    "1:14: a beam cannot go into or out of the voices of a << >>",
    // The second voice goes by the bars of the staff
    @"r2.. << { c'8 d' } \\ { e[ f] } >> r2..",
    "1:36: this beam crosses a barline: it must stay within one 4/4 bar");

// Each voice has its own slurs, dynamics, hairpins and articulations
EachMusic(
    @"<< { c'4\p( d') } \\ { e4\f\> f\! } >> r2",
    "C4 Quarter( p with {E3 Quarter f >, F3 Quarter !}, D4 Quarter), - Half",
    @"<< { c'4-. d'^>-- } \\ { e4_( f)-^ } >> r2",
    "C4 Quarter Staccato with {E3 Quarter( (below), F3 Quarter) Marcato},"
    + " D4 Quarter Accent (above) Tenuto, - Half",
    @"<< { c'4 d' } \\ { e4\cresc f\ff } >> r2",
    "C4 Quarter with {E3 Quarter cresc., F3 Quarter ff}, D4 Quarter, - Half",
    // One that goes on over both of them leaves the second voice free
    @"c'4( << { d'4 e' } \\ { e4( f) } >> c')",
    "C4 Quarter(, D4 Quarter with {E3 Quarter(, F3 Quarter)}, E4 Quarter, C4 Quarter)",
    @"c'4\< << { d'4 e' } \\ { e4\p f } >> c'\!",
    "C4 Quarter <, D4 Quarter with {E3 Quarter p, F3 Quarter}, E4 Quarter, C4 Quarter !",
    // They end in the voice that they start in
    @"c'4( << { d'4( e') } \\ { e4 f } >> c')",
    "1:24: this ( starts a slur inside the one from line 1: that one must end with a ) first",
    @"c'4( << { d'4 e') } \\ { e4 f } >> c'",
    "1:27: a ) cannot go into or out of the voices of a << >>",
    @"<< { d'4( e' } \\ { e4 f } >> c'2)",
    "1:19: a ( cannot go into or out of the voices of a << >>",
    @"<< { d'4 e' } \\ { e4( f } >> c'2",
    "1:32: this slur never ends: a later note needs a ), like d4( e)",
    @"<< { d'4\< e' } \\ { e4 f } >> c'2\!",
    @"1:19: a \< cannot go into or out of the voices of a << >>",
    @"<< { d'4 e' } \\ { e4\> f } >> c'2",
    @"1:32: this \> never ends: a later note or rest needs a \! or a dynamic, like d4\< e\f",
    @"c'4\< << { d'4 e'\! } \\ { e4 f } >> c'",
    @"1:28: this \! is under the \< that starts before the voices, on line 1: end that one"
    + " before them",
    @"c'4\< << { d'4\p e' } \\ { e4 f } >> c'\!",
    @"1:25: this \p is under the \< that starts before the voices, on line 1: end that one"
    + " before them");

// \break: a new line of music after a bar
EachMusic(
    @"c1 \break d | \break e \break | f2 g \break",
    "C3 Whole //, D3 Whole //, E3 Whole //, F3 Half, G3 Half //",
    @"R1*2 \breathe \bar ""||"" \break \break \time 3/4 c2.",
    "- Bar4_Quarter, - Bar4_Quarter // breath then Double, C3 Half. in 3/4",
    @"\repeat unfold 2 { c1 \break }",
    "C3 Whole //, C3 Whole //",
    @"\repeat volta 2 { c1 } \break d",
    "|: C3 Whole // :| 2, D3 Whole",
    @"\break c1",
    @"1:11: a \break comes after a bar of music, not at the start",
    @"c2 \break c",
    @"1:14: a \break must be at the end of a bar: this one comes 2/4 into a 4/4 bar");

// \pageBreak: the new line is on a new page too, also with a \break next to it
EachMusic(
    @"c1 \pageBreak d | \pageBreak e \break \pageBreak f \pageBreak \break",
    "C3 Whole // page, D3 Whole // page, E3 Whole // page, F3 Whole // page",
    @"<< { c'1 } \\ { e1 \pageBreak } >> r1",
    "C4 Whole with {E3 Whole // page}, - Whole",
    @"\pageBreak c1",
    @"1:11: a \pageBreak comes after a bar of music, not at the start",
    @"c2 \pageBreak c",
    @"1:14: a \pageBreak must be at the end of a bar: this one comes 2/4 into a 4/4 bar",
    @"\cadenzaOn c8[ d \pageBreak e]",
    @"1:28: a \pageBreak cannot be under a beam",
    @"\cadenzaOn \tuplet 3/2 { c8 \pageBreak d e }",
    @"1:39: a \pageBreak cannot be inside a tuplet",
    @"c1 \pagebreak",
    @"1:14: '\pagebreak'" + NotInMusic);

// \breathe: a breath mark after a note or rest
EachMusic(
    @"c4 \breathe <d f>\p \breathe r2 \breathe | R1 \breathe \bar ""||"" c1",
    "C3 Quarter breath, <D3 F3> Quarter p breath, - Half breath,"
    + " - Bar4_Quarter breath then Double, C3 Whole",
    // Also behind the bar check, and in between anything
    @"c1 | \breathe \tuplet 3/2 { c8 \breathe d e } \breathe \grace f8 g4",
    "C3 Whole breath, C3 Eighth/3 breath, D3 Eighth/3, E3 Eighth/3! breath,"
    + " {F3 Eighth} G3 Quarter",
    @"\repeat volta 2 { c1 \breathe } d",
    "|: C3 Whole breath :| 2, D3 Whole",
    @"\breathe c1",
    @"1:11: a \breathe comes after a note or rest, not at the start",
    @"c1 \breathe | \breathe d",
    @"1:25: there is a \breathe here already: one is enough");

// \caesura: two strokes after a note or rest, in the same places
EachMusic(
    @"c4\fermata \caesura <d f>\p \caesura r2 \breathe | R1 \caesura \bar ""||"" c1 | \caesura",
    "C3 Quarter fermata caesura, <D3 F3> Quarter p caesura, - Half breath,"
    + " - Bar4_Quarter caesura then Double, C3 Whole caesura",
    @"\repeat unfold 2 { \afterGrace c2 d8 \caesura }",
    "C3 Half caesura ends with {D3 Eighth}, C3 Half caesura ends with {D3 Eighth}",
    @"<< { c'2 \caesura } \\ { e4 \caesura f \breathe } >> r2",
    "C4 Half caesura with {E3 Quarter caesura, F3 Quarter breath}, - Half",
    @"\caesura c1",
    @"1:11: a \caesura comes after a note or rest, not at the start",
    @"c1 \caesura \caesura",
    @"1:23: there is a \caesura here already: one is enough",
    @"c1 \caesura \breathe",
    @"1:23: there is a \caesura here already: one is enough",
    @"c1 \breathe \caesura",
    @"1:23: there is a \breathe here already: one is enough",
    @"c1 \caesura \fermata",
    @"1:23: a \caesura cannot have a \fermata: write it at the note before, like"
    + @" c4\fermata \caesura",
    @"c1 \breathe\p",
    @"1:22: a \breathe cannot have a \p: write it at the note before, like c4\p \breathe",
    @"\grace { c8 \caesura d } e1",
    @"1:11: \grace can only have plain notes and chords in its { }");

// \partial after the start: the bar that it is in ends so much later, and it may start that bar
EachMusic(
    @"c1 | \partial 4 d4 | e1 | R1",
    "C3 Whole, D3 Quarter up to Quarter, E3 Whole, - Bar4_Quarter",
    @"c2 \partial 8. d8. | e1 |",
    "C3 Half, D3 Eighth. up to Eighth., E3 Whole",
    // That may also be later than without it
    @"c2. \partial 2 d2 | e1 |",
    "C3 Half., D3 Half up to Half, E3 Whole",
    @"c1 | \partial 4 \time 3/4 d4 | e2. | \partial 4 f4 \time 2/4 g2 |",
    "C3 Whole, D3 Quarter in 3/4 up to Quarter, E3 Half., F3 Quarter up to Quarter,"
    + " G3 Half in 2/4",
    @"\repeat unfold 2 { \partial 4 c4 | d1 | }",
    "C3 Quarter, D3 Whole, C3 Quarter up to Quarter, D3 Whole",
    @"\repeat volta 2 { \partial 4 c4 | d2. } \partial 4 e4 | f1 |",
    "|: C3 Quarter, D3 Half. :| 2, E3 Quarter up to Quarter, F3 Whole",
    @"c1 | \partial 4 << { c'4 } \\ { e4 } >> | f1",
    "C3 Whole, C4 Quarter up to Quarter with {E3 Quarter}, F3 Whole",
    @"\cadenzaOn c4 \cadenzaOff \partial 4 d4 | e1 |",
    "free: C3 Quarter end, D3 Quarter up to Quarter, E3 Whole",
    @"c1 \partial 4 d4 e |",
    "1:30: bar check failed: this | comes 1/4 into a 4/4 bar",
    @"c2 \partial 4 d8 e \break f1",
    "C3 Half, D3 Eighth up to Quarter, E3 Eighth //, F3 Whole",
    @"c2 \partial 4 \time 3/4 d2.",
    @"1:25: a \time must come at the start of a bar: this one comes 2/4 into a 4/4 bar",
    @"c1 \partial 4 R1",
    "1:25: an R rests for whole bars, like R1 in 4/4: write r for any other rest",
    @"c1 \partial 4 d8 e8[ f]",
    "1:30: this beam crosses a barline: it must stay within one 4/4 bar",
    @"c1 \partial 1 d1",
    @"1:14: a \partial must be shorter than a bar, which is 4/4 here",
    @"c1 | \partial 2. \time 3/4 d2.",
    @"1:16: a \partial must be shorter than a bar, which is 3/4 here",
    @"c1 \partial 4 \partial 2 d2",
    @"1:25: \partial given twice in one staff, first on line 1",
    @"c1 \partial 4",
    @"1:14: nothing is played after this \partial: a note or rest must follow",
    @"c1 << { \partial 4 c'4 } \\ { d4 } >>",
    @"1:19: a \partial goes before the << of the voices");

// \cadenzaOn to \cadenzaOff: free music, whose time is not counted in the bar around it
EachMusic(
    @"c1 | \cadenzaOn d4 e f g a \cadenzaOff b1 | c1",
    "C3 Whole, free: D3 Quarter, E3 Quarter, F3 Quarter, G3 Quarter, A3 Quarter end, B3 Whole,"
    + " C3 Whole",
    @"c2 \cadenzaOn d4 \cadenzaOff e2 | R1",
    "C3 Half, free: D3 Quarter end, E3 Half, - Bar4_Quarter",
    @"\partial 4 c4 | \cadenzaOn d4 \cadenzaOff e1 | f",
    "C3 Quarter, free: D3 Quarter end, E3 Whole, F3 Whole",
    // One may start behind the bar check or before it, and go on until the music ends
    @"c1 \cadenzaOn | d4 e",
    "C3 Whole, free: D3 Quarter, E3 Quarter",
    // The time may change in one that starts with its bar, and after it
    @"\cadenzaOn c4 \time 3/4 d \cadenzaOff e2. | \cadenzaOn f4 \cadenzaOff \time 2/4 g2 | a",
    "free: C3 Quarter, D3 Quarter in 3/4 end, E3 Half., free: F3 Quarter end,"
    + " G3 Half in 2/4, A3 Half",
    // It has the barlines, line breaks, beams and tuplets that are written
    @"\cadenzaOn c8[ d e] \bar ""|"" \break \tuplet 3/2 { f g a } \cadenzaOff \break b1",
    "free: C3 Eighth [, D3 Eighth, E3 Eighth ] // then Single, F3 Eighth/3, G3 Eighth/3,"
    + " A3 Eighth/3! end //, B3 Whole",
    @"\repeat unfold 2 { \cadenzaOn c4 \cadenzaOff }",
    "free: C3 Quarter end, free: C3 Quarter end",
    @"\repeat volta 2 { c1 \cadenzaOn d4 } \cadenzaOff e1",
    "|: C3 Whole, free: D3 Quarter end :| 2, E3 Whole",
    @"\cadenzaOn << { c'4 } \\ { e4 } >> \cadenzaOff",
    "free: C4 Quarter end with {E3 Quarter}");

// No bar starts in a cadenza or right after it
EachMusic(
    @"\cadenzaOn c4 | d \cadenzaOff",
    @"1:25: no bar starts in a cadenza or right after it: leave out this |, or write"
    + @" \bar ""|"" for a barline",
    @"\cadenzaOn c4 \cadenzaOff | d1",
    @"1:37: no bar starts in a cadenza or right after it: leave out this |, or write"
    + @" \bar ""|"" for a barline",
    @"\cadenzaOn c4 \cadenzaOff R1",
    "1:37: an R rests for whole bars, and there are none in a cadenza or right after it: write"
    + " r or s here",
    @"\cadenzaOn R1 \cadenzaOff",
    "1:22: an R rests for whole bars, and there are none in a cadenza or right after it: write"
    + " r or s here",
    @"c2 \cadenzaOn d4 \time 3/4 e \cadenzaOff f2",
    @"1:28: a \time must come at the start of a bar: this one comes 2/4 into a 4/4 bar",
    @"\cadenzaOn c8[ d \break e] \cadenzaOff",
    @"1:28: a \break cannot be under a beam",
    @"\cadenzaOn \tuplet 3/2 { c8 \break d e } \cadenzaOff",
    @"1:39: a \break cannot be inside a tuplet",
    @"\cadenzaOff c1",
    @"1:11: this \cadenzaOff ends nothing: a \cadenzaOn must be before it",
    @"\cadenzaOn c4 \cadenzaOn d \cadenzaOff",
    @"1:25: this \cadenzaOn is inside the cadenza from line 1: that one must end with a"
    + @" \cadenzaOff first",
    @"\cadenzaOn \cadenzaOff c1",
    "1:11: nothing is played in this cadenza: a note or rest must follow",
    @"c1 \cadenzaOn",
    "1:14: nothing is played in this cadenza: a note or rest must follow",
    @"<< { \cadenzaOn c'1 } \\ { e1 } >>",
    @"1:16: a \cadenzaOn goes before or after the << >> of the voices, not inside",
    @"\cadenzaon c1",
    @"1:11: '\cadenzaon'" + NotInMusic);

// \bar: a barline of its own after a note or rest, also inside a bar
EachMusic(
    @"c1 \bar ""||"" d2 \bar ""!"" e4 \bar "";"" f \bar ""'"" | g2 \bar ""|"" a \bar ""|.""",
    "C3 Whole then Double, D3 Half then Dashed, E3 Quarter then Dotted, F3 Quarter then Tick,"
    + " G3 Half then Single, A3 Half then Final",
    @"R1*2 \bar ""||"" c2 r2 \bar ""||""",
    "- Bar4_Quarter, - Bar4_Quarter then Double, C3 Half, - Half then Double",
    @"\tuplet 3/2 { c8 \bar ""||"" d e }",
    "C3 Eighth/3 then Double, D3 Eighth/3, E3 Eighth/3!",
    @"\repeat unfold 2 { c1 \bar ""||"" }",
    "C3 Whole then Double, C3 Whole then Double",
    // The last ending goes nowhere, so it has no repeat sign
    @"\repeat volta 2 { c1 } \alternative { { d1 } { e1 \bar ""||"" } }",
    "|: C3 Whole, [1/2 D3 Whole ], [2/2 E3 Whole ] then Double",
    @"\bar ""||"" c1",
    @"1:11: a \bar comes after a note or rest, not at the start",
    @"c1 \bar ""||"" \bar ""|."" d1",
    @"1:24: another \bar is at the same time, on line 1: all staves of a score share one",
    @"c1 \bar ""||"" \repeat volta 2 { d1 }",
    @"1:14: there is a repeat sign here already, in place of this \bar",
    @"\repeat volta 2 { c1 \bar ""||"" }",
    @"1:32: there is a repeat sign here already, in place of this \bar",
    @"\repeat volta 2 { c1 } \alternative { { d1 \bar ""||"" } { e1 } }",
    @"1:54: there is a repeat sign here already, in place of this \bar",
    @"c1 \bar "".|:"" d1",
    @"1:19: \bar "".|:"" is not supported: use ""|"", ""||"", ""|."", ""!"" for dashes,"
    + @" "";"" for dots or ""'"" for a tick; repeat signs come from \repeat volta 2 { }");

// \repeat volta: what is in it is written once, between two repeat signs
EachMusic(
    @"c1 \repeat volta 2 { d2 e | f1 } g",
    "C3 Whole, |: D3 Half, E3 Half, F3 Whole :| 2, G3 Whole",
    @"\repeat volta 3 { c4\p }",
    "|: C3 Quarter p :| 3",
    @"\repeat volta 2 { c4 d } \repeat volta 2 { e }",
    "|: C3 Quarter, D3 Quarter :| 2, |: E3 Quarter :| 2",
    @"\repeat unfold 2 { \repeat volta 2 { c4 } }",
    "|: C3 Quarter :| 2, |: C3 Quarter :| 2",
    @"\repeat volta 2 { \repeat unfold 2 { c4 } }",
    "|: C3 Quarter, C3 Quarter :| 2",
    @"\relative c' { b4 \repeat volta 2 { c \key d \major \tempo 4 = 90 d } b }",
    "B3 Quarter, |: C4 Quarter, D4 Quarter at 90 Quarter in D major :| 2, B3 Quarter",
    @"\repeat volta 2 { \relative { c4 } } r4",
    "|: C3 Quarter :| 2, - Quarter",
    // Ties and slurs may go over the signs
    @"c4( \repeat volta 2 { d) e~ } e",
    "C3 Quarter(, |: D3 Quarter), E3 Quarter~ :| 2, E3 Quarter",
    // The tempo before a repeat is also the one of every pass when it does not change in there
    @"\tempo 4 = 90 \repeat volta 2 { c4 } \tempo 4 = 60 d",
    "|: C3 Quarter at 90 Quarter :| 2, D3 Quarter at 60 Quarter",
    @"\repeat volta 2 { \tempo 4 = 90 c4 \tempo 4 = 60 d }",
    "|: C3 Quarter at 90 Quarter, D3 Quarter at 60 Quarter :| 2",
    @"\tempo 4 = 90 \repeat volta 2 { c4 \tempo 4 = 60 d }",
    @"1:11: the tempo changes during the \repeat volta after this \tempo: write this one inside"
        + " its { }, so that every pass starts with it",
    @"\repeat volta 2 { c4 \tempo 4 = 90 } d",
    @"1:32: a \tempo at the end of a \repeat volta goes after its }",
    @"\repeat volta 1 { c4 }",
    @"1:25: \repeat volta needs 2 to 9999 passes, not 1",
    @"\repeat volta 2 { c4 \repeat volta 3 { d } }",
    "|: C3 Quarter, |: D3 Quarter :| 3 :| 2",
    @"\repeat volta 2 { \repeat volta 2 { c4 } }",
    "|: |: C3 Quarter :| 2 :| 2",
    @"\repeat volta 2 { c4 \repeat volta 2 { d \repeat volta 2 { e } } f }",
    "|: C3 Quarter, |: D3 Quarter, |: E3 Quarter :| 2 :| 2, F3 Quarter :| 2",
    @"\repeat volta 200 { \repeat volta 200 { c1 } }",
    "1:7: this music is too long: it may last 20000 whole notes, with repeats",
    @"\repeat volta 2 { c4 \repeat volta 2 { d \tempo 4 = 90 } }",
    @"1:52: a \tempo at the end of a \repeat volta goes after its }",
    @"\repeat volta 2 { \repeat volta 2 { d4 } \tempo 4 = 90 }",
    @"1:52: a \tempo at the end of a \repeat volta goes after its }",
    @"\tuplet 3/2 { \repeat volta 2 { c4 } c }",
    @"1:25: \repeat volta inside \tuplet is not supported",
    @"c4 \repeat volta 2 { \key d \major } d",
    @"1:14: this \repeat volta has nothing to repeat: it needs a note or rest",
    @"\repeat volta 2 { c4 } \key d \major",
    @"1:34: nothing is played after this \key: a note or rest must follow");

// \alternative: another end for some of the passes, 1-2/3 is for the first two of three
const string Misplaced =
    @"an \alternative must be right after a \repeat, or the last thing in its { }";
EachMusic(
    @"\repeat volta 2 { c1 } \alternative { { d2 e } { f1 } } g",
    "|: C3 Whole, [1/2 D3 Half, E3 Half ], [2/2 F3 Whole ], G3 Whole",
    // Inside the braces of the repeat it is the same
    @"\repeat volta 2 { c1 \alternative { { d1 } { e } } } f",
    "|: C3 Whole, [1/2 D3 Whole ], [2/2 E3 Whole ], F3 Whole",
    // The first ending is for all passes that the others leave
    @"\repeat volta 4 { c1 } \alternative { { d1 } { e1 } }",
    "|: C3 Whole, [1-3/4 D3 Whole ], [4/4 E3 Whole ]",
    @"\repeat volta 4 { c1 } \alternative { { d1 } { e1 } { f1 } }",
    "|: C3 Whole, [1-2/4 D3 Whole ], [3/4 E3 Whole ], [4/4 F3 Whole ]",
    // An ending may stop before the end of its bar, and the next one starts a bar all the same
    @"\repeat volta 2 { c1 } \alternative { { d2. | } { e1 | } } | f1",
    "|: C3 Whole, [1/2 D3 Half. ], [2/2 E3 Whole ], F3 Whole",
    @"\repeat volta 2 { c1 } \alternative { { d2. } { e2. | } } f4",
    "1:63: bar check failed: this | comes 3/4 into a 4/4 bar",
    @"\repeat volta 2 { c1 } \alternative { { d1 } { \time 3/4 e2. } } f",
    "|: C3 Whole, [1/2 D3 Whole ], [2/2 E3 Half. in 3/4 ], F3 Half.",
    @"\repeat volta 2 { c1 } \alternative { { \time 3/4 d2. } { e1 } }",
    @"1:51: among the endings only the last one can have a \time",
    @"\repeat volta 2 { c2 } \alternative { { d2 } { e2 } }",
    @"1:34: \alternative must come at the start of a bar: this one comes 2/4 into a 4/4 bar",
    // Written out, each pass has its ending
    @"\repeat unfold 3 { c4 } \alternative { { d } { e } }",
    "C3 Quarter, D3 Quarter, C3 Quarter, D3 Quarter, C3 Quarter, E3 Quarter",
    @"\repeat volta 2 { c2 \repeat unfold 2 { d4 } } \alternative { { e1 } { f1 } }",
    "|: C3 Half, D3 Quarter, D3 Quarter, [1/2 E3 Whole ], [2/2 F3 Whole ]",
    // It belongs to the repeat right before it
    @"\repeat volta 2 { c2 \repeat unfold 2 { d4 } \alternative { { e } { f } } }",
    "|: C3 Half, D3 Quarter, E3 Quarter, D3 Quarter, F3 Quarter :| 2",
    @"c1 \alternative { { d1 } { e1 } }",
    "1:14: " + Misplaced,
    @"\repeat volta 2 { c1 } | \alternative { { d1 } { e1 } }",
    "1:36: " + Misplaced,
    @"\repeat volta 2 { c1 \alternative { { d1 } { e1 } } f1 }",
    "1:32: " + Misplaced,
    @"\repeat volta 2 { c1 \alternative { { d1 } { e1 } } } \alternative { { d1 } { e1 } }",
    @"1:65: a \repeat has at most one \alternative",
    @"\repeat volta 2 { c1 } \alternative { d1 e1 }",
    "1:49: mismatched input 'd' expecting {'}', MUSIC_LBRACE, MUSIC_NAME}",
    @"\repeat volta 2 { c1 } \alternative { { d1 } }",
    @"1:34: \alternative needs two endings or more, like { { d4 } { e4 } }",
    @"\repeat volta 2 { c1 } \alternative { { d1 } { e1 } { f1 } }",
    @"1:34: this \alternative has 3 endings, but the \repeat has only 2 passes",
    @"\repeat volta 2 { c1 } \alternative { { d1 } { } }",
    "1:56: this ending has nothing to play: it needs a note or rest",
    @"\repeat volta 2 { c1 } \alternative { { \repeat volta 2 { d1 } } { e1 } }",
    "|: C3 Whole, [1/2 |: D3 Whole ] :| 2, [2/2 E3 Whole ]",
    @"\repeat volta 2 { \repeat volta 2 { c1 } \alternative { { d } { e } } } \alternative { {"
    + @" f } { g } }",
    "|: |: C3 Whole, [1/2 D3 Whole ], [2/2 E3 Whole ], [1/2 F3 Whole ], [2/2 G3 Whole ]",
    @"\repeat volta 2 { c1 } \alternative { { d } { e \repeat volta 2 { f } \alternative { { g"
    + @" } { a } } } }",
    "|: C3 Whole, [1/2 D3 Whole ], [2/2 E3 Whole, |: F3 Whole, [1/2 G3 Whole ], [2/2 A3 Whole ] ]",
    @"\repeat volta 2 { c1 } \alternative { { \repeat volta 2 { d } \alternative { { e } {"
    + @" \time 3/4 f2. } } } { g1 } }",
    @"1:96: among the endings only the last one can have a \time",
    // Tempos
    @"\repeat volta 2 { c1 \tempo 4 = 90 } \alternative { { d1 } { e1 } }",
    @"1:32: a \tempo right before the endings goes into each of them",
    @"\repeat volta 2 { c1 } \alternative { { d1 \tempo 4 = 90 } { e1 } }",
    @"1:54: a \tempo at the end of an ending is only for the last one",
    @"\repeat volta 2 { c1 } \alternative { { d1 } { e1 \tempo 4 = 90 } } f1",
    "|: C3 Whole, [1/2 D3 Whole ], [2/2 E3 Whole ], F3 Whole at 90 Quarter",
    // No pass comes after the last ending, so that one may have another tempo
    @"\tempo 4 = 90 \repeat volta 2 { c1 } \alternative { { d1 } { \tempo 4 = 60 e1 } }",
    "|: C3 Whole at 90 Quarter, [1/2 D3 Whole ], [2/2 E3 Whole at 60 Quarter ]",
    @"\tempo 4 = 90 \repeat volta 2 { c1 } \alternative { { \tempo 4 = 60 d1 } { e1 } }",
    @"1:11: the tempo changes during the \repeat volta after this \tempo: write this one inside"
        + " its { }, so that every pass starts with it");

// Relative octaves
EachMusic(
    // Up or down a fourth at most: a fifth up goes down a fourth instead
    @"\relative c' { c4 f b, g' }",
    "C4 Quarter, F4 Quarter, B3 Quarter, G4 Quarter",
    @"\relative c { g4 }",
    "G2 Quarter",
    @"\relative { d4 b' }",
    "D3 Quarter, B3 Quarter",
    // Only the letters count, not their sharps and flats: from ceses down to bisis is one step
    @"\relative { ceses4 bisis ges, }",
    "Cbb3 Quarter, B##2 Quarter, Gb1 Quarter",
    // The octave marks are absolute again after it
    @"\relative c'' { c4 } c",
    "C5 Quarter, C3 Quarter",
    // One inside another starts anew, and the outer one goes on from its own last note
    @"\relative c'' { c4 \relative { d f } b }",
    "C5 Quarter, D3 Quarter, F3 Quarter, B4 Quarter");

// \fixed: the octave marks count from the octave of its pitch
EachMusic(
    @"\fixed c' { c4 e' g, }",
    "C4 Quarter, E5 Quarter, G3 Quarter",
    // Only the octave of the pitch counts, not its letter
    @"\fixed fis, { c4 b }",
    "C2 Quarter, B2 Quarter",
    @"\fixed c' { <c e>4 \fixed c'' { c } c } c",
    "<C4 E4> Quarter, C5 Quarter, C4 Quarter, C3 Quarter",
    // \relative does not go by it, nor does what is in it count for \relative
    @"\fixed c' { \relative { c4 g' } c }",
    "C3 Quarter, G3 Quarter, C4 Quarter",
    @"\relative c' { c4 \fixed c''' { c } g }",
    "C4 Quarter, C6 Quarter, G3 Quarter",
    @"\fixed c,' { c4 }",
    "1:20: a note goes up with ' or down with , but not both");

// \transpose: as far up or down as from its first pitch to its second one
EachMusic(
    @"\transpose c d { c4 e fis b } c",
    "D3 Quarter, F#3 Quarter, G#3 Quarter, C#4 Quarter, C3 Quarter",
    @"\transpose c' a { c'4 f' }",
    "A3 Quarter, D4 Quarter",
    // Moved as many semitones, but to another letter
    @"\transpose c cis { d4 } \transpose c des { d }",
    "D#3 Quarter, Eb3 Quarter",
    @"\transpose c c' { c4 r <c e>-. }",
    "C4 Quarter, - Quarter, <C4 E4> Quarter Staccato",
    // Octaves are read before the notes move
    @"\transpose c g { \relative { c4 f b } \fixed c' { c } }",
    "G3 Quarter, C4 Quarter, F#4 Quarter, G4 Quarter",
    @"\fixed c' { \transpose c d { c4 } }",
    "D4 Quarter",
    @"\relative c' { c4 \transpose c d { c g' } b }",
    "C4 Quarter, D3 Quarter, A4 Quarter, B3 Quarter",
    // Neither needs braces around the other
    @"\transpose c g \relative c' { c4 f }",
    "G4 Quarter, C5 Quarter",
    @"\relative c' \transpose c d \fixed c'' { c4 }",
    "D5 Quarter",
    // One inside another moves the notes on
    @"\transpose c d { \transpose c d { c4 } c }",
    "E3 Quarter, D3 Quarter",
    // On the way a note may have more than two sharps, as long as it does not end with them
    @"\transpose cis c { \transpose c cisis { cis4 } }",
    "C##3 Quarter",
    // Keys go with the notes
    @"c4 \transpose c ees { \key a \minor a }",
    "C3 Quarter, C4 Quarter in C minor",
    // A tie holds the note on, whether it is written the same or not
    @"\transpose c d { c4~ } d",
    "D3 Quarter~, D3 Quarter",
    @"\transpose c d { c4~ } c",
    "1:30: this ~ ties D3 to C3: a tie needs the same pitch on both sides",
    @"\transpose c cis { cisis4 }",
    @"1:30: \transpose gives this cisis 3 sharps, but a note has at most 2: transpose to the same"
        + " pitch by another name, such as des for cis",
    @"\transpose c ces { \key ceses \major c4 }",
    @"1:35: \transpose gives this ceses 3 flats, but a note has at most 2: transpose to the same"
        + " pitch by another name, such as des for cis");

// Mistakes in music
EachMusic(
    // Only a and e can drop a vowel
    "cs4",
    "1:11: 'cs'" + NotInMusic,
    // Not c and then d: they need a space between them
    "c4 cd",
    "1:14: 'cd'" + NotInMusic,
    @"\relativec' { c4 }",
    @"1:11: '\relativec'" + NotInMusic,
    @"\afterGraces c8 d4",
    @"1:11: '\afterGraces'" + NotInMusic,
    "c4 &d e",
    "1:14: '&'" + NotInMusic,
    "c,'4",
    "1:13: a note goes up with ' or down with , but not both",
    "d3",
    @"1:12: duration 3 is not supported: use \breve, 1, 2, 4, 8, 16, 32, 64 or 128",
    "d4...",
    "1:15: at most 2 dots, like d4..",
    "d4 e f |",
    "1:18: bar check failed: this | comes 3/4 into a 4/4 bar",
    "d8 |",
    "1:14: bar check failed: this | comes 2/16 into a 4/4 bar",
    "d16. |",
    "1:16: bar check failed: this | comes 3/32 into a 4/4 bar",
    "d32 |",
    "1:15: bar check failed: this | comes 1/32 into a 4/4 bar",
    "d64 d32 |",
    "1:19: bar check failed: this | comes 3/64 into a 4/4 bar",
    "d64. |",
    "1:16: bar check failed: this | comes 3/128 into a 4/4 bar",
    "d64.. |",
    "1:17: bar check failed: this | comes 7/256 into a 4/4 bar",
    "d4~",
    "1:13: this ~ ties to nothing: a note of the same pitch must follow",
    "d4~ r",
    "1:13: this ~ ties to a rest: a note of the same pitch must follow",
    "d4~ d'",
    "1:13: this ~ ties D3 to D4: a tie needs the same pitch on both sides",
    @"\repeat unfold 0 { d }",
    "1:26: a repeat needs 1 to 9999 passes, not 0",
    @"\repeat unfold 10000 { d }",
    "1:26: a repeat needs 1 to 9999 passes, not 10000",
    "d4 X",
    "1:14: 'X'" + NotInMusic);

// Staves
const string CMajor =
    "key: Key { letter: Letter::C, accidental: Accidental::Natural, mode: Mode::Major },";
const string FourFour = "time: Time { beats: 4, beat: Duration::Quarter }, pickup: None,";
Translator.Each(
    "luna", new StaffKind(),
    "d4",
    "clef: Clef::TREBLE, " + CMajor + " " + FourFour,
    @"\clef bass \key fis \minor \time 6/8 d4. d |",
    "clef: Clef::BASS, key: Key { letter: Letter::F, accidental: Accidental::Sharp, mode:"
    + " Mode::Minor },"
    + " time: Time { beats: 6, beat: Duration::Eighth }, pickup: None,",
    @"\key bes \major bes4",
    "clef: Clef::TREBLE, key: Key { letter: Letter::B, accidental: Accidental::Flat, mode:"
    + " Mode::Major }, " + FourFour,
    @"\clef alto d4",
    "clef: Clef::ALTO, " + CMajor + " " + FourFour,
    @"\clef tenor d4",
    "clef: Clef::TENOR, " + CMajor + " " + FourFour,
    @"\clef soprano d4",
    "clef: Clef::SOPRANO, " + CMajor + " " + FourFour,
    @"\clef ""treble_8"" \key d \dorian d4",
    "clef: Clef::TREBLE.with_octaves(-1), key: Key { letter: Letter::D, accidental:"
    + " Accidental::Natural, mode: Mode::Dorian }, " + FourFour,
    @"\clef percussion d4",
    "1:31: clef 'percussion'" + UnknownClef,
    @"\clef bass \clef bass d",
    @"1:36: \clef given twice in one staff, first on line 1",
    @"\time 0/4 d",
    "1:31: a time signature needs 1 to 64 beats, not 0",
    @"\time 4/3 d",
    @"1:31: \time 4/3: the beat must be 1, 2, 4, 8, 16, 32 or 64",
    @"\time 3/4 d4 d d d |",
    "1:44: bar check failed: this | comes 1/4 into a 3/4 bar");

// \partial: the first bar check comes after the pickup, wherever the \time is
const string ThreeFour = "time: Time { beats: 3, beat: Duration::Quarter },";
Translator.Each(
    "luna", new StaffKind(),
    @"\partial 8. \time 3/4 d8. | d2. |",
    "clef: Clef::TREBLE, " + CMajor + " " + ThreeFour
    + " pickup: Some(Length::new(Duration::Eighth, 1)),",
    @"\partial 4 d4 d |",
    "1:41: bar check failed: this | comes 1/4 into a 4/4 bar",
    // It is not a length for the notes
    @"\partial 4 d | d1",
    "1:36: 'd' needs a length, like d4" + NoLength,
    @"\time 3/4 \partial 2. d2.",
    @"1:35: a \partial must be shorter than a bar, which is 3/4 here",
    @"\partial 3 d4",
    @"1:34: duration 3 is not supported: use \breve, 1, 2, 4, 8, 16, 32, 64 or 128",
    @"\partial 4 \partial 4 d4",
    @"1:36: \partial given twice in one staff, first on line 1");

// \time and \partial hold for all staves of a score, also for those before them
const string Waltz = "clef: Clef::TREBLE, " + CMajor + " " + ThreeFour
    + " pickup: Some(Length::new(Duration::Quarter, 0)), D3 Quarter, E3 Half.";
Translator.Each(
    "luna", new WholeScoreKind(),
    @"\new Staff { d4 | e2. | } \new Staff { \time 3/4 \partial 4 d4 | e2. | }",
    Waltz + "\n" + Waltz,
    @"\new Staff { \time 3/4 \partial 4 d4 | e2. | }"
    + @" \new Staff { \partial 4 \time 3/4 d4 | e2. | }",
    Waltz + "\n" + Waltz,
    @"\new Staff { \time 3/4 d2. | } \new Staff { d1 | }",
    "1:59: bar check failed: this | comes 1/4 into a 3/4 bar",
    @"\new Staff { \time 3/4 d2. } \new Staff { \time 6/8 d2. }",
    @"1:54: \time 6/8 after \time 3/4 in another staff: all staves of a score share one",
    @"\new Staff { \partial 4 d4 } \new Staff { \partial 8 d8 }",
    "1:54: another staff has another \\partial: all staves of a score share one",
    @"\new Staff { c1 \partial 4 d4 } \new Staff { c1 \partial 8 d8 }",
    "1:60: another staff has another \\partial: all staves of a score share one",
    // One staff is enough
    @"\new Staff { c1 \partial 4 d4 | e1 } \new Staff { c1 d4 | e4 | }",
    "1:73: bar check failed: this | comes 1/4 into a 4/4 bar");

// A \tempo is for all staves of a score, which may agree on it, and it may be among the settings
const string InC = "clef: Clef::TREBLE, " + CMajor + " " + FourFour + " ";
Translator.Each(
    "luna", new WholeScoreKind(),
    @"\new Staff { \tempo 4 = 90 \time 4/4 c2 d } \new Staff { \tempo 4 = 90 c1 }",
    InC + "C3 Half at 90 Quarter, D3 Half\n" + InC + "C3 Whole at 90 Quarter",
    @"\new Staff { \time 4/4 \tempo 4 = 90 \key c \major c2 d }"
    + @" \new Staff { c4 \tempo 4 = 80 r2. }",
    InC + "C3 Half at 90 Quarter, D3 Half\n" + InC + "C3 Quarter, - Half. at 80 Quarter",
    @"\new Staff { \tempo ""a"" 4 = 90 c1 } \new Staff { \tempo ""a"" 4 = 90 d1 }",
    InC + "C3 Whole at 90 Quarter 'a'\n" + InC + "D3 Whole at 90 Quarter 'a'",
    "\\new Staff { c2 \\tempo 4 = 90 d }\n\\new Staff { c4 d \\tempo 4 = 80 e2 }",
    @"2:19: another \tempo starts at the same time, on line 1: all staves of a score share one");

// Every staff may have marks: they are counted together, and one at the same time is the same one
Translator.Each(
    "luna", new WholeScoreKind(),
    @"\new Staff { \mark \default c2 \mark \default d } \new Staff { c4 \mark \default d e2 }",
    InC + "C3 Half mark 1, D3 Half mark 3\n" + InC + "C3 Quarter, D3 Quarter mark 2, E3 Half",
    @"\new Staff { c2 \mark \default d } \new Staff { \mark 4 c2 \mark \default d }",
    InC + "C3 Half, D3 Half mark 5\n" + InC + "C3 Half mark 4, D3 Half mark 5",
    "\\new Staff { c2 \\mark 2 d }\n\\new Staff { c2 \\mark \\default d }",
    @"2:17: another \mark is at the same time, on line 1: all staves of a score share one",
    "\\new Staff { c2 \\mark 2 \\grace d8 d2 }\n\\new Staff { c2 \\mark 2 d }",
    @"2:17: there is another \mark here, and grace notes come after one of them: write it only"
    + " once, in one staff");

// So are segnos and codas, and only one staff has the words at a barline
Translator.Each(
    "luna", new WholeScoreKind(),
    @"\new Staff { c1 \segnoMark \default d e \segnoMark \default }"
    + @" \new Staff { c1 \segnoMark \default d \segnoMark \default e }",
    InC + "C3 Whole Segno(1), D3 Whole, E3 Whole Segno(3)\n"
    + InC + "C3 Whole Segno(1), D3 Whole Segno(2), E3 Whole",
    "\\new Staff { c1 \\segnoMark 1 d }\n\\new Staff { c1 \\codaMark 1 d }",
    @"2:17: another \segnoMark is at the same time, on line 1: there is only one sign at a time",
    "\\new Staff { c1 \\segnoMark 1 \\grace d8 d1 }\n\\new Staff { c1 \\segnoMark 1 d }",
    @"2:17: there is another \segnoMark here, and grace notes come after one of them: write it only"
    + " once, in one staff",
    "\\new Staff { c1 \\textEndMark \"a\" }\n\\new Staff { c1 \\textEndMark \"a\" }",
    @"2:17: another \textEndMark is at the same time, on line 1: write all words in one of them");

Translator.Each(
    "luna", new WholeScoreKind(),
    // Also before the settings
    "\\new Staff { \\textMark \"a\" \\clef treble c1 }",
    InC + "C3 Whole from 'a'",
    "\\new Staff { c1 \\textMark \"a\" d }\n\\new Staff { c1 \\textMark \"a\" d }",
    @"2:17: another \textMark is at the same time, on line 1: write all words in one of them");

// The bars of an R are those of the score, also when another staff has their \time
Translator.Each(
    "luna", new WholeScoreKind(),
    @"\new Staff { R1*7/4 } \new Staff { \time 3/4 c2. \time 4/4 c1 }",
    "clef: Clef::TREBLE, " + CMajor + " " + ThreeFour + " pickup: None,"
    + " - Bar3_Quarter, - Bar4_Quarter\n"
    + "clef: Clef::TREBLE, " + CMajor + " " + ThreeFour + " pickup: None,"
    + " C3 Half., C3 Whole in 4/4",
    @"\new Staff { \partial 4 R4 c1 }",
    "1:36: an R rests for whole bars, like R1 in 4/4: write r for any other rest",
    @"\new Staff { \partial 4 r4 R1 }",
    InC.Replace("pickup: None,", "pickup: Some(Length::new(Duration::Quarter, 0)),")
    + "- Quarter, - Bar4_Quarter");

// The staves of a piano are among the others, which count from 0
Translator.Each(
    "luna", new WholeScoreKind(),
    @"\new PianoStaff << \new Staff { c1 } \new Staff { d1 } >>",
    InC + "C3 Whole\n" + InC + "D3 Whole\npiano from 0 to 1",
    @"\new Staff { c1 } \new PianoStaff << \new Staff { d1 } \new Staff { e1 } >> \new Staff { f1 }"
        + @" \new PianoStaff << \new Staff { g1 } >>",
    InC + "C3 Whole\n" + InC + "D3 Whole\n" + InC + "E3 Whole\n" + InC + "F3 Whole\n" + InC
        + "G3 Whole\npiano from 1 to 2\npiano from 4 to 4",
    // It is for all staves, in a piano or not
    @"\new Staff { c2. } \new PianoStaff << \new Staff { \time 3/4 d2. } >>",
    InC.Replace("beats: 4", "beats: 3") + "C3 Half.\n" + InC.Replace("beats: 4", "beats: 3")
        + "D3 Half.\npiano from 1 to 1",
    @"\new PianoStaff << >>",
    @"1:31: mismatched input '>>' expecting '\new'",
    @"\new PianoStaff { c1 }",
    "1:28: mismatched input '{' expecting {'<<', WITH}",
    @"\new PianoStaff << { c1 } >>",
    @"1:31: mismatched input '{' expecting '\new'",
    @"\new PianoStaff << \new PianoStaff << \new Staff { c1 } >> >>",
    "1:36: mismatched input 'PianoStaff' expecting 'Staff'",
    @"\new StaffGroup << \new Staff { c1 } >>",
    @"1:17: \new StaffGroup is not supported: use \new Staff { }, or \new PianoStaff << >> with the"
        + " staves of a piano");

// The title and composer come before the staves, and names of instruments right before the music
const string OneStaff = @" << \new Staff { c1 } >>";
const string InQuotes = "words are between quotes, like \"Little Waltz\" or \"Violin\"";
Translator.Each(
    "luna", new HeadingKind(),
    @"\header { title = ""Little Waltz"" composer = ""Zoë Żółć"" }" + OneStaff,
    "title 'Little Waltz', composer 'Zoë Żółć', Staff",
    "\\header{composer=\"Anna\" % a\n%{ } %} title=\"} {\"}" + OneStaff,
    "title '} {', composer 'Anna', Staff",
    @"\header { }" + OneStaff,
    "Staff",
    @"<< \new Staff \with { instrumentName = ""Violin"" shortInstrumentName = ""Vln."" } { c1 }"
        + @" \new Staff = ""low"" \with { shortInstrumentName = ""Vc."" } { c1 } >>",
    "Staff, full 'Violin', short 'Vln.', Staff, short 'Vc.'",
    @"<< \new PianoStaff \with { instrumentName = ""Piano"" } << \new Staff \with { } { c1 } >> >>",
    "Staff, PianoStaff, full 'Piano'",
    @"\header { title = ""A"" composer = ""B"" title = ""C"" }" + OneStaff,
    @"1:46: title given twice in one \header, first on line 1",
    @"\header { subtitle = ""A"" }" + OneStaff,
    @"1:19: 'subtitle' is not supported in a \header: only title and composer are",
    @"\header { title }" + OneStaff,
    @"1:19: title needs words between quotes, as in title = ""Little Waltz""",
    @"\header { composer = }" + OneStaff,
    @"1:19: composer needs words between quotes, as in composer = ""Anna Example""",
    @"\header { title = Waltz }" + OneStaff,
    "1:27: " + InQuotes,
    @"\header { title = \markup { Waltz } }" + OneStaff,
    "1:27: " + InQuotes,
    @"\header { title = "" "" }" + OneStaff,
    @"1:27: there are no words between these quotes, as in ""Allegro""",
    @"\header { title = ""A }" + OneStaff,
    @"1:27: these words never end: close them with "" on the same line",
    @"<< \header { title = ""A"" } \new Staff { c1 } >>",
    @"1:12: a \header comes before the << of its score, as in score waltz"
        + @" \header { title = ""Little Waltz"" } << >>",
    @"<< \new Staff \with { instrumentname = ""A"" } { c1 } >>",
    @"1:31: 'instrumentname' is not supported in a \with: only instrumentName and"
        + " shortInstrumentName are",
    @"<< \new Staff \with { instrumentName = Violin } { c1 } >>",
    "1:48: " + InQuotes,
    @"<< \new Staff \with { instrumentName = ""A"" instrumentName = ""B"" } { c1 } >>",
    @"1:52: instrumentName given twice in one \with, first on line 1");

// Notes go to another staff by its name; the second voice starts where the first one does, and
// after the two of them the music goes on there too
string right = @"\new Staff = ""right"" ";
string left = @" \new Staff = ""left"" { s1 }";
string empty = "\n" + InC + "s Whole";
string mine = "write this ";
string theirs = " in the music of the staff that it is for, not after a \\change Staff";
Translator.Each(
    "luna", new WholeScoreKind(),
    right + @"{ c'4 \change Staff = ""left"" c d \change Staff = ""right"" e' }" + left,
    InC + "C4 Quarter, to staff 1 C3 Quarter, D3 Quarter, to staff 0 E4 Quarter" + empty,
    right + @"{ \change Staff = ""left"" << { c2 \change Staff = ""right"" c' } \\ { e4 f g2 } >> }"
        + left,
    InC + "to staff 1 C3 Half with {to staff 1 E3 Quarter, F3 Quarter, G3 Half},"
        + " to staff 0 C4 Half" + empty,
    right + @"{ << { c'4 \change Staff = ""left"" c } \\ { e'2 } >> c'2 }" + left,
    InC + "C4 Quarter with {E4 Half}, to staff 1 C3 Quarter, to staff 0 C4 Half" + empty,
    // Names are for all staves, also without a piano, and also for those that come later
    @"\new PianoStaff << " + right + @"{ \change Staff = ""low"" c1 } >>"
        + @" \new Staff = ""low"" { c1 }",
    InC + "to staff 1 C3 Whole\n" + InC + "C3 Whole\npiano from 0 to 0",
    right + @"{ c'2 \change Staff = ""middle"" c }" + left,
    @"1:55: no staff is called ""middle"": name it in the same score, as in"
        + @" \new Staff = ""middle"" { }",
    right + "{ c1 } " + right + "{ c1 }",
    @"1:53: the staff on line 1 is ""right"" already: each needs a name of its own",
    right + @"{ c'2 \change Staff = left c }" + left,
    @"1:55: the name of a staff is between quotes, as in \change Staff = ""left""",
    right + @"{ c'1 \change Staff = ""left"" }" + left,
    @"1:39: nothing is played after this \change: a note or rest must follow",
    right + @"{ << { c'2 \change Staff = ""left"" } \\ { e'2 } >> c'2 }" + left,
    @"1:44: nothing is played after this \change: a note or rest must follow",
    // What a staff has only one of is written in its own music
    right + @"{ c'2 \change Staff = ""left"" \key d \major c }" + left,
    "1:62: " + mine + @"\key" + theirs,
    right + @"{ c'2 \change Staff = ""left"" \clef alto c }" + left,
    "1:62: " + mine + @"\clef" + theirs,
    right + @"{ c'2 \change Staff = ""left"" \ottava 1 c }" + left,
    "1:62: " + mine + @"\ottava" + theirs,
    right + @"{ c'2 \change Staff = ""left"" c\sustainOn }" + left,
    "1:63: " + mine + @"\sustainOn" + theirs,
    right + @"{ << { c'2 } \\ { \change Staff = ""left"" c2 \clef alto } >> c'2 }" + left,
    @"1:77: write this \clef after the >>: the voice changes staves",
    right + @"{ c'2~ \change Staff = ""left"" c' }" + left,
    "1:38: a ~ cannot go to a note on another staff: use a slur ( )",
    right + @"{ c'2~ \change Staff = ""right"" c' }" + left,
    InC + "C4 Half~, to staff 0 C4 Half" + empty);

// Each staff changes its own key and clef, and the first one may be among the settings only once
Translator.Each(
    "luna", new WholeScoreKind(),
    @"\new Staff { \time 4/4 c2 \key d \major d } \new Staff { c1 }",
    InC + "C3 Half, D3 Half in D major\n" + InC + "C3 Whole",
    @"\new Staff { \key c \major \relative { \key d \major c1 } }",
    @"1:51: another \key starts at the same time, on line 1: a staff has one at a time",
    // Inside \transpose it is another key
    @"\new Staff { \key c \major \transpose c d { \key c \major c1 } }",
    @"1:56: another \key starts at the same time, on line 1: a staff has one at a time",
    @"\new Staff { \time 4/4 c2 \clef bass d } \new Staff { c1 }",
    InC + "C3 Half, D3 Half in Bass\n" + InC + "C3 Whole",
    @"\new Staff { \clef bass \relative { \clef alto c1 } }",
    @"1:48: another \clef starts at the same time, on line 1: a staff has one at a time");

// One in any staff is for all of them, also for the bar checks of the staves before it
Translator.Each(
    "luna", new WholeScoreKind(),
    @"\new Staff { c1 | d2. | e } \new Staff { \time 4/4 c1 \time 3/4 d1. }",
    InC + "C3 Whole, D3 Half., E3 Half.\n" + InC + "C3 Whole, D3 Whole. in 3/4",
    @"\new Staff { c1 \time 3/4 d2. } \new Staff { c1 \time 3/4 d2. }",
    InC + "C3 Whole, D3 Half. in 3/4\n" + InC + "C3 Whole, D3 Half. in 3/4",
    @"\new Staff { c1 | d | } \new Staff { c1 \time 3/4 d2. }",
    "1:32: bar check failed: this | comes 1/4 into a 3/4 bar",
    "\\new Staff { c1 \\time 3/4 d2. }\n\\new Staff { c1 \\time 2/4 d2 }",
    @"2:17: another \time starts at the same time, on line 1: all staves of a score share one",
    // After a pickup the first whole bar may have another time already, but not the pickup itself
    @"\new Staff { \time 4/4 \partial 4 c4 \time 3/4 d2. | }",
    InC.Replace("None", "Some(Length::new(Duration::Quarter, 0))") + "C3 Quarter, D3 Half. in 3/4",
    @"\new Staff { \time 4/4 \partial 4 c8 \time 3/4 d }",
    @"1:49: a \time must come at the start of a bar: this one comes 14/16 into a 4/4 bar",
    // One at the start is what the staves start with
    @"\new Staff { c4 d | e2 } \new Staff { \relative { \time 2/4 c1 } }",
    InC.Replace("beats: 4", "beats: 2") + "C3 Quarter, D3 Quarter, E3 Half\n"
    + InC.Replace("beats: 4", "beats: 2") + "C3 Whole in 2/4",
    @"\new Staff { \time 4/4 \relative { \time 3/4 c2. } }",
    @"1:47: another \time starts at the same time, on line 1: all staves of a score share one",
    // A pickup is a bar of its own
    @"\new Staff { \partial 4 c4 \break d1 }",
    InC.Replace("None", "Some(Length::new(Duration::Quarter, 0))") + "C3 Quarter //, D3 Whole",
    // Also between the settings
    @"\new Staff { \clef treble \numericTimeSignature \key c \major \partial 4 c4 }",
    InC.Replace("None", "Some(Length::new(Duration::Quarter, 0))") + "numbers C3 Quarter",
    // Every staff may ask for the same barline, or only one of them
    @"\new Staff { c1 \bar ""||"" } \new Staff { c1 \bar ""||"" d }",
    InC + "C3 Whole then Double\n" + InC + "C3 Whole then Double, D3 Whole",
    @"\new Staff { c1 \bar ""||"" } \new Staff { c1 \bar ""|."" }",
    @"1:56: another \bar is at the same time, on line 1: all staves of a score share one",
    // The other staff may be at its end, before the repeat
    @"\new Staff { c1 \bar ""||"" } \new Staff { c1 \repeat volta 2 { c1 } }",
    @"1:28: there is a repeat sign here already, in place of this \bar");

// The staves of a score go back together
const string Missing =
    @" has no such \repeat volta at the same time: all staves of a score need the same ones";
Translator.Each(
    "luna", new WholeScoreKind(),
    @"\new Staff { c2 \repeat volta 2 { d } } \new Staff { c4 d \repeat volta 2 { e f } }",
    InC + "C3 Half, |: D3 Half :| 2\n"
    + InC + "C3 Quarter, D3 Quarter, |: E3 Quarter, F3 Quarter :| 2",
    // A staff that has nothing left to play needs none
    @"\new Staff { c2 \repeat volta 2 { d } } \new Staff { c2 }",
    InC + "C3 Half, |: D3 Half :| 2\n" + InC + "C3 Half",
    @"\new Staff { c2 \repeat volta 2 { d } } \new Staff { c2 d }",
    "1:28: staff 2" + Missing,
    @"\new Staff { c2 d } \new Staff { c2 \repeat volta 2 { d } }",
    "1:48: staff 1" + Missing,
    @"\new Staff { c2 \repeat volta 2 { d } } \new Staff { c2 \repeat volta 3 { d } }",
    "1:28: staff 2" + Missing,
    @"\new Staff { c2 \repeat volta 2 { d } } \new Staff { \repeat volta 2 { c2 d } }",
    "1:28: staff 2" + Missing,
    // So must be those inside of others
    @"\new Staff { \repeat volta 2 { \repeat volta 2 { c1 } } }"
        + @" \new Staff { \repeat volta 2 { c1 } }",
    "1:25: staff 2" + Missing,
    // The endings must be the same too
    @"\new Staff { \repeat volta 2 { c1 } \alternative { { d1 } { e1 } } }"
        + @" \new Staff { \repeat volta 2 { c1 d1 } r1 }",
    "1:25: staff 2" + Missing,
    @"\new Staff { \repeat volta 2 { c1 } \alternative { { d1 } { \time 3/4 e2. } } }"
        + @" \new Staff { \repeat volta 2 { c1 } \alternative { { d1 } { e2. } } }",
    @"1:72: a \time at the start of an ending must be in every staff: staff 2 has none there");

// A fraction has no spaces in it
Translator.Each(
    "luna", new StaffKind(),
    @"\time 3 / 4 d4",
    "1:33: '/'" + NotInMusic);

// Whole files
Translator.Each(
    "luna", new WholeFileKind(),
    "music loop { d1 }",
    """
    use diana_music::{Accidental, Duration, Event, Length, Letter, Pitch};

    pub fn _loop() -> Vec<Event> {
        vec![
            Event::note(Pitch::new(Letter::D, Accidental::Natural, 3), Length::new(Duration::Whole, 0)),
        ]
    }

    """,
    // A comment can also be outside of the music
    "% a {\nmusic a %{ b %} { d }\nmusic a { d } %",
    "3:1: 'a' already defined on line 2",
    "%{ music a { d }",
    "1:1: this %{ comment never ends: close it with %}",
    "music a { d }\nmusic a { d }",
    "2:1: 'a' already defined on line 1",
    "main",
    "1:1: extraneous input 'main' expecting {<EOF>, 'music', 'score'}",
    @"score s << \new Staff { d4 r } >>",
    """
    use diana_music::{Accidental, Clef, Duration, Event, InstrumentName, Key, Length, Letter, Mode, Pitch, Score, Staff, Time};

    pub fn s() -> Score {
        Score {
            title: None,
            composer: None,
            staves: vec![
                Staff {
                    name: InstrumentName::default(),
                    clef: Clef::TREBLE,
                    key: Key { letter: Letter::C, accidental: Accidental::Natural, mode: Mode::Major },
                    time: Time { beats: 4, beat: Duration::Quarter },
                    pickup: None,
                    events: vec![
                        Event::note(Pitch::new(Letter::D, Accidental::Natural, 3), Length::new(Duration::Quarter, 0)),
                        Event::rest(Length::new(Duration::Quarter, 0)),
                    ],
                },
            ],
            pianos: Vec::new(),
        }
    }

    """);

// A length is not carried over into the next staff or music block
Translator.Each(
    "luna", new WholeFileKind(),
    @"score s << \new Staff { d2 e } \new Staff { d e } >>",
    "1:45: 'd' needs a length, like d4" + NoLength,
    "music a { d2 e }\nmusic b { d e }",
    "2:11: 'd' needs a length, like d4" + NoLength);

// \mel is read as if its music were written there, but with lengths of its own
Translator.Each(
    "luna", new NamedKind(),
    @"music mel { c4 d } music x { d8 \mel e }",
    "D3 Eighth, C3 Quarter, D3 Quarter, E3 Eighth",
    @"music mel { c4 d } music x { d8 \mel 2 e }",
    "D3 Eighth, C3 Quarter, D3 Quarter, D3 Half, E3 Half",
    @"music slow_part { c4 d } music mel { \slow_part e2 } music x { \mel \slow_part }",
    "C3 Quarter, D3 Quarter, E3 Half, C3 Quarter, D3 Quarter",
    @"music mel { c4 } music x { s1*2 \mel d }",
    "1:38: 'd' needs a length, like d4: the one before it has a *, which is not repeated",
    @"music mel { c4 d } music x { \mel e }",
    "1:35: 'e' needs a length, like e4" + NoLength,
    // Octaves go by what is around it, unless the music has a \relative of its own
    @"music mel { c4 d } music x { \relative c'' { g4 \mel a } }",
    "G4 Quarter, C5 Quarter, D5 Quarter, A4 Quarter",
    @"music mel { \relative c'' { c4 d } } music x { \relative c' { g4 \mel a } }",
    "G3 Quarter, C5 Quarter, D5 Quarter, A3 Quarter",
    @"music mel { c4 g' } music x { \relative c' { \mel \mel } }",
    "C4 Quarter, G4 Quarter, C5 Quarter, G5 Quarter",
    @"music mel { c4 g' } music x { \fixed c' \mel \transpose c d \mel \relative c' \mel }",
    "C4 Quarter, G5 Quarter, D3 Quarter, A4 Quarter, C4 Quarter, G4 Quarter",
    // After it a q or a length alone repeats its last chord or note
    @"music mel { <c e>4 } music x { \mel q2 }",
    "<C3 E3> Quarter, <C3 E3> Half",
    // In place of { ... }
    @"music mel { c8 d e } music x { \tuplet 3/2 \mel \repeat unfold 2 \mel }",
    "C3 Eighth/3, D3 Eighth/3, E3 Eighth/3!, C3 Eighth, D3 Eighth, E3 Eighth,"
    + " C3 Eighth, D3 Eighth, E3 Eighth",
    @"music mel { c1 } music x { \repeat volta 2 \mel \alternative { \mel { d1 } } }",
    "|: C3 Whole, [1/2 C3 Whole ], [2/2 D3 Whole ]",
    @"music mel { c8 d } music x { \grace \mel c4 }",
    "{C3 Eighth, D3 Eighth} C3 Quarter",
    @"music xa { c''4 } music xb { e'4 } music x { << \xa \\ \xb >> }",
    "C5 Quarter with {E4 Quarter}",
    @"music mel { \clef bass \time 3/4 c2. } score s << \new Staff \mel \new Staff { \mel } >>",
    InC.Replace("beats: 4", "beats: 3") + "C3 Half. in Bass in 3/4\n"
    + InC.Replace("beats: 4", "beats: 3") + "C3 Half. in Bass in 3/4");

const string UnusableName =
    " cannot be used by its name, which must be of letters, with single '_' between them, like"
    + @" \slow_part";
// Which names there are, and where they can be used
Translator.Each(
    "luna", new NamedKind(),
    @"music mel { c4 \mel }",
    "1:16: music 'mel' cannot be used inside itself",
    "music x { \\mel }\nmusic mel { c4 }",
    "1:11: music 'mel' is defined only later, on line 2: it must come before what uses it",
    @"music mel { c4 } music x { \melody }",
    @"1:28: '\melody'" + NotInMusic,
    @"score s << \new Staff { c1 } >> music x { \s }",
    "1:43: 's' is a score: only music can be used by its name",
    // \tune2 is \tune and then the length 2
    @"music tune { c4 } music x { \tune2 }",
    "C3 Quarter, C3 Half",
    @"music tune { c4 } music tune2 { d4 } music x { \tune2 }",
    "1:48: music 'tune2'" + UnusableName,
    @"music slow__part { c4 } music x { \slow__part }",
    "1:35: music 'slow__part'" + UnusableName,
    @"music mel { c4 d } music x { \mel\p e4 }",
    @"1:34: a \p belongs to a note: write it inside of \mel",
    @"music mel { c4 d } music x { c4^\mel }",
    @"1:32: a ^ must be right in front of words or a sign, like c4^""dolce"","
    + @" c4^., c4^1, c4^\fermata or c4^(");

// Music that is fine on its own, but not in every place
Translator.Each(
    "luna", new NamedKind(),
    @"music mel { c1 | d } score s << \new Staff { \time 3/4 \mel } >>",
    @"1:16: bar check failed: this | comes 1/4 into a 3/4 bar (where 's' uses \mel)",
    @"music mel { \tuplet 3/2 { c8 d e } } music x { \tuplet 3/2 { \tuplet 3/2 { \mel } } }",
    @"1:13: this \tuplet is inside two others: only one around it is supported (where 'x' uses"
    + @" \mel)",
    @"music mel { << { c1 } \\ { e1 } >> } music x { << \mel \\ { c1 } >> }",
    @"1:13: voices inside one of several voices are not supported (where 'x' uses \mel)",
    "music mel { c1 }\nscore s << \\new Staff { \\mel \\time 3/4 d2 | } >>",
    "2:43: bar check failed: this | comes 2/4 into a 3/4 bar");

// Music may be only for other music to use, such as settings: it is checked where it is used
const string InThree =
    "clef: Clef::TREBLE, key: Key { letter: Letter::C, accidental: Accidental::Natural, mode:"
    + " Mode::Major }, time: Time { beats: 3, beat: Duration::Quarter }, pickup:"
    + " Some(Length::new(Duration::Quarter, 0)), ";
Translator.Each(
    "luna", new NamedKind(),
    "music common { \\key d \\major \\time 3/4 \\partial 4 }\nmusic mel { c4 | d2. | }\n"
    + @"score s << \new Staff { \common \mel } \new Staff { c4 | d2. } >>",
    InThree + "C3 Quarter in D major in 3/4, D3 Half.\n" + InThree + "C3 Quarter, D3 Half.",
    @"music common { \time 3/4 } score s << \new Staff { \common \partial 4 c4 | d2. | } >>",
    InThree + "C3 Quarter in 3/4, D3 Half.",
    @"music mel { \time 3/4 \partial 4 c4 | d2. | } score s << \new Staff \mel >>",
    InThree + "C3 Quarter in 3/4, D3 Half.",
    @"music common { \key c \major } music x { \transpose c d { \common c1 } }",
    "D3 Whole in D major",
    @"music mel { c4( d } music x { \mel e2) }",
    "C3 Quarter(, D3 Quarter, E3 Half)",
    @"music mel { c4~ } music x { \mel c2 }",
    "C3 Quarter~, C3 Half",
    @"music mel { 8 d } music x { c4 \mel }",
    "C3 Quarter, C3 Eighth, D3 Eighth",
    // Then only what uses it has a function
    @"music x { c1 } music common { \key d \major } music mel { \common }",
    @"1:31: nothing is played after this \key: a note or rest must follow (where 'mel' uses"
    + @" \common)",
    @"music x { c1 } music common { \key d \major } music mel { \common d1 }",
    "D3 Whole in D major",
    @"music common { \key d \major }",
    @"1:16: nothing is played after this \key: a note or rest must follow",
    @"music mel { c4( d } music x { \mel e2 }",
    "1:15: this slur never ends: a later note needs a ), like d4( e) (where 'x' uses \\mel)",
    @"music mel { c4 d | } music x { \mel e2 }",
    @"1:18: bar check failed: this | comes 2/4 into a 4/4 bar (where 'x' uses \mel)",
    @"music xa { \repeat unfold 9999 { c1 } } music xb { \xa \xa \xa } music x { \xb \xb }",
    "1:76: this music is too long: it may last 20000 whole notes, with repeats");

// A \partial can be anywhere before the first note or rest
Translator.Each(
    "luna", new NamedKind(),
    @"music x { \partial 4 c4 | d1 | }",
    "C3 Quarter, D3 Whole",
    @"music x { \relative { \key d \major \partial 4 c4 } | d1 | }",
    "C3 Quarter in D major, D3 Whole",
    @"music x { \partial 4 c4 \partial 4 d }",
    "C3 Quarter, D3 Quarter up to Quarter",
    @"music common { \partial 4 } score s << \new Staff { \partial 4 \common c4 } >>",
    @"1:16: \partial given twice in one staff, first on line 1 (where 's' uses \common)",
    @"music x { \partial 1 c1 }",
    @"1:11: a \partial must be shorter than a bar, which is 4/4 here",
    @"music x { \tuplet 3/2 { \partial 4 c8 d e } }",
    @"1:25: a \partial goes before the \tuplet",
    @"music x { << { \partial 4 c4 } \\ { c4 } >> }",
    @"1:16: a \partial goes before the << of the voices");

// The modules in luna/module mean exactly what they should
Translator.Each(
    "luna", new ModuleKind(),
    "d_major",
    "D3 Quarter, E3 Quarter, F#3 Quarter, G3 Quarter, A3 Quarter, B3 Quarter, C#4 Quarter",
    // Dots, a tie across the bar and relative octaves
    "rhythm",
    "D3 Quarter. at 72 Quarter, E3 Eighth, F#3 Half~, F#3 Quarter, G3 Quarter,"
    + " A3 Quarter, B3 Quarter, C#4 Whole");

// A tune of seven bars, played twice, over D3 and D4 in turn
const string DMajor =
    "clef: Clef::BASS, key: Key { letter: Letter::D, accidental: Accidental::Natural, mode:"
    + " Mode::Major }, " + FourFour;
const string Tune =
    "D3 Quarter, F#3 Quarter, A3 Quarter, F#3 Quarter, G3 Quarter, B3 Quarter, A3 Half,"
    + " B3 Eighth, A3 Eighth, G3 Eighth, F#3 Eighth, E3 Half,"
    + " F#3 Quarter, A3 Quarter, D4 Quarter, C#4 Quarter,"
    + " B3 Quarter., A3 Eighth, G3 Quarter, F#3 Quarter,"
    + " E3 Quarter, G3 Quarter, F#3 Quarter, E3 Quarter, D3 Whole";
// The first note also has the tempo
string firstTune = "D3 Quarter at 72 Quarter" + Tune.Substring("D3 Quarter".Length);
string octaves = Text.Repeat("D3 Quarter, D4 Quarter, ", 27) + "D3 Quarter, D4 Quarter";
Translator.Each(
    "luna", new ScoreKind(),
    "practice",
    DMajor + " " + firstTune + ", " + Tune + "\n" + DMajor + " " + octaves);

// Two repeats, with a new page in the middle of the second one, which only the right hand asks for
Translator.Each(
    "luna", new ScoreKind(),
    "minuet",
    "clef: Clef::TREBLE, key: Key { letter: Letter::G, accidental: Accidental::Natural,"
    + " mode: Mode::Major }, time: Time { beats: 3, beat: Duration::Quarter }, pickup: None,"
    + " |: D5 Quarter at 120 Quarter, G4 Eighth, A4 Eighth, B4 Eighth, C5 Eighth, D5 Quarter,"
    + " G4 Quarter, G4 Quarter, E5 Quarter Mordent, C5 Eighth, D5 Eighth, E5 Eighth, F#5"
    + " Eighth, G5 Quarter, G4 Quarter, G4 Quarter, C5 Quarter ShortTrill, D5 Eighth, C5"
    + " Eighth, B4 Eighth, A4 Eighth, B4 Quarter, C5 Eighth, B4 Eighth, A4 Eighth, G4 Eighth,"
    + " F#4 Quarter, G4 Eighth, A4 Eighth, B4 Eighth, G4 Eighth, A4 Half. Mordent //, D5"
    + " Quarter, G4 Eighth, A4 Eighth, B4 Eighth, C5 Eighth, D5 Quarter, G4 Quarter, G4"
    + " Quarter, E5 Quarter Mordent, C5 Eighth, D5 Eighth, E5 Eighth, F#5 Eighth, G5 Quarter,"
    + " G4 Quarter, G4 Quarter, C5 Quarter ShortTrill, D5 Eighth, C5 Eighth, B4 Eighth, A4"
    + " Eighth, B4 Quarter, C5 Eighth, B4 Eighth, A4 Eighth, G4 Eighth, A4 Quarter, B4 Eighth,"
    + " A4 Eighth, G4 Eighth, F#4 Eighth, G4 Half. // :| 2, |: B5 Quarter, G5 Eighth, A5"
    + " Eighth, B5 Eighth, G5 Eighth, A5 Quarter, D5 Eighth, E5 Eighth, F#5 Eighth, D5 Eighth,"
    + " G5 Quarter, E5 Eighth, F#5 Eighth, G5 Eighth, D5 Eighth, C#5 Quarter, B4 Eighth, C#5"
    + " Eighth, A4 Quarter, A4 Eighth, B4 Eighth, C#5 Eighth, D5 Eighth, E5 Eighth, F#5"
    + " Eighth, G5 Quarter, F#5 Quarter, E5 Quarter, F#5 Quarter, A4 Quarter, C#5 Quarter"
    + " Trill, D5 Half. // page, D5 Quarter, G4 Eighth, F#4 Eighth, G4 Quarter, E5 Quarter, G4"
    + " Eighth, F#4 Eighth, G4 Quarter, D5 Quarter, C5 Quarter, B4 Quarter, A4 Eighth, G4"
    + " Eighth, F#4 Eighth, G4 Eighth, A4 Quarter, D4 Eighth, E4 Eighth, F#4 Eighth, G4"
    + " Eighth, A4 Eighth, B4 Eighth, C5 Quarter, B4 Quarter, A4 Quarter, B4 Eighth, D5"
    + " Eighth, G4 Quarter, F#4 Quarter Trill, G4 Half. :| 2\n"
    + "clef: Clef::BASS, key: Key { letter: Letter::G, accidental: Accidental::Natural, mode:"
    + " Mode::Major }, time: Time { beats: 3, beat: Duration::Quarter }, pickup: None, |: <G3"
    + " B3 D4> Half, A3 Quarter, B3 Half., C4 Half., B3 Half., A3 Half., G3 Half., D4 Quarter,"
    + " B3 Quarter, G3 Quarter, D4 Quarter, D3 Eighth, C4 Eighth, B3 Eighth, A3 Eighth, B3"
    + " Half, A3 Quarter, G3 Quarter, B3 Quarter, G3 Quarter, C4 Half., B3 Quarter, C4 Eighth,"
    + " B3 Eighth, A3 Eighth, G3 Eighth, A3 Half, F#3 Quarter, G3 Half, B3 Quarter, C4"
    + " Quarter, D4 Quarter, D3 Quarter, G3 Half, G2 Quarter :| 2, |: G3 Half., F#3 Half., E3"
    + " Quarter, G3 Quarter, E3 Quarter, A3 Half, A2 Quarter, A3 Half., B3 Quarter, D4"
    + " Quarter, C#4 Quarter, D4 Quarter, F#3 Quarter, A3 Quarter, D4 Quarter, D3 Quarter, C4"
    + " Quarter, B3 Half, B3 Quarter, C4 Half, C4 Quarter, B3 Quarter, A3 Quarter, G3 Quarter,"
    + " D4 Half, - Quarter, D3 Half., E3 Quarter, G3 Quarter, F#3 Quarter, G3 Quarter, B2"
    + " Quarter, D3 Quarter, G3 Quarter, D3 Quarter, G2 Quarter :| 2");

return Check.Result();

static string Unsupported(string fraction)
{
    return @"1:19: \tuplet " + fraction + " is not supported: use 2 to 10, 12, 14, 15 or 16 notes"
        + @" in the time of 1 to 16, like \tuplet 3/2 or \tuplet 5/4";
}

string NotBeforeGrace(string direction, string what)
{
    return "write this " + direction + " after the grace notes: before them it is for their " + what
        + " too, which is not supported yet";
}

void EachMusic(params string[] musicAndExpected)
{
    Translator.Each("luna", new MusicKind(), musicAndExpected);
}

/// <summary>What is in a music block, compared by its notes</summary>
class MusicKind : ISourceKind
{
    public string Wrap(string music)
    {
        return "music m { " + music + " }";
    }

    public string Read(string rust)
    {
        return LunaRust.Events(rust);
    }
}

/// <summary>What is in a staff, compared by its clef, key, time and pickup</summary>
class StaffKind : ISourceKind
{
    public string Wrap(string staff)
    {
        return @"score s << \new Staff { " + staff + " } >>";
    }

    public string Read(string rust)
    {
        return LunaRust.Staff(rust);
    }
}

/// <summary>A whole file, compared by its last block: the notes of music, or the staves of a score
/// </summary>
class NamedKind : ISourceKind
{
    public string Wrap(string file)
    {
        return file;
    }

    public string Read(string rust)
    {
        int last = rust.LastIndexOf("pub fn ");
        if (last < 0) return rust;
        string block = rust.Substring(last);
        bool isScore = block.Contains("-> Score");
        return isScore ? new WholeScoreKind().Read(block) : LunaRust.Events(block);
    }
}

/// <summary>The name of a module in luna/module, compared by its notes</summary>
class ModuleKind : ISourceKind
{
    public string Wrap(string name)
    {
        return LunaRust.Module(name);
    }

    public string Read(string rust)
    {
        return LunaRust.Events(rust);
    }
}

/// <summary>The name of a module with a score, compared by the settings and notes of each staff,
/// one staff a line</summary>
class ScoreKind : ISourceKind
{
    public string Wrap(string name)
    {
        return LunaRust.Module(name);
    }

    public string Read(string rust)
    {
        string[] parts = rust.Split(" Staff {");
        List<string> staves = new List<string>();
        // The first part is what comes before the first staff
        for (int i = 1; i < parts.Length; i++)
        {
            staves.Add(LunaRust.Staff(parts[i]) + " " + LunaRust.Notes(parts[i]));
        }
        return string.Join("\n", staves);
    }
}

/// <summary>The staves of a score, compared by the settings and notes of each, one staff a line
/// </summary>
class WholeScoreKind : ISourceKind
{
    static readonly Regex pianoStaff = new Regex(@"PianoStaff \{ first: (\d+), last: (\d+), name");

    public string Wrap(string staves)
    {
        return "score s << " + staves + " >>";
    }

    public string Read(string rust)
    {
        // Without a function it is the mistake in the score
        if (!rust.Contains("pub fn ")) return rust;
        string score = new ScoreKind().Read(rust);
        foreach (Match piano in pianoStaff.Matches(rust))
        {
            score += "\npiano from " + piano.Groups[1].Value + " to " + piano.Groups[2].Value;
        }
        return score;
    }
}

/// <summary>What is written around the music of a score: its title, its composer, and the names of
/// its staves and pianos</summary>
class HeadingKind : ISourceKind
{
    static readonly Regex words = new Regex(
        @"(title|composer|full|short): Some\(""([^""]*)""\.to_string\(\)\)|(\w*Staff) \{");

    public string Wrap(string score)
    {
        return "score s " + score;
    }

    public string Read(string rust)
    {
        if (!rust.Contains("pub fn ")) return rust;
        List<string> found = new List<string>();
        foreach (Match match in words.Matches(rust))
        {
            bool isStaff = match.Groups[3].Success;
            string what = match.Groups[1].Value + " '" + match.Groups[2].Value + "'";
            found.Add(isStaff ? match.Groups[3].Value : what);
        }
        return string.Join(", ", found);
    }
}

/// <summary>Sums up the Rust that Luna becomes in a few words</summary>
static class LunaRust
{
    // What is before the length: a pitch, the pitches of a chord, or nothing for a rest
    static readonly Regex note = new Regex(
        @"Event::(\w+)\((.*?)Length::new\(Duration::(\w+), (\d)\)"
        + @"(?:\.(\w+)\((?<notes>\d+), (?<normal>\d+)\))?"
        + @"(?:\.(?<inner>\w+)\((?<innerNotes>\d+), (?<innerNormal>\d+)\))?\)"
        + @"(?<tempo>\.with_tempo\(Tempo::new\("
        + @"Length::new\(Duration::(?<beat>\w+), (?<dots>\d)\), (?<number>\d+)\)\))?"
        + @"(?:\.with_tempo_words\(""(?<words>[^""]*)""\))?"
        + @"(?<key>\.with_key\(Key \{ letter: Letter::(?<tonic>\w),"
        + @" accidental: Accidental::(?<sign>\w+), mode: Mode::(?<mode>\w+) \}\))?"
        + @"(?<clef>\.with_clef\(Clef::(?<sort>\w+)(?:\.with_octaves\((?<raised>-?\d)\))?\))?"
        + @"(?<time>\.with_time\(Time \{ beats: (?<beats>\d+), beat: Duration::(?<unit>\w+) \}\))?"
        + @"((?:\.\w+\((?:[\w:, -]*|Sign::\w+\([\w:]+\), Side::\w+|JumpSign::\w+\(\d+\)|"
        + @"Pedal::\w+|Length::new\(Duration::\w+, \d\)|""[^""]*"""
        + @"|Ending \{[^}]*\})\))*)");
    static readonly Regex barRest = new Regex(
        @"Event::bar_rest\(Time \{ beats: (\d+), beat: Duration::(\w+) \}\)");
    // Its notes have no marks but those for beams
    static readonly Regex grace = new Regex(
        @"\.with_grace\(Grace \{ notes: vec!\[(.*?)\], is_slashed: (\w+), is_slurred: (\w+) \}\)"
        + @"(?=[.,]|$)", RegexOptions.Multiline);
    static readonly Regex afterGrace = new Regex(
        @"\.with_after_grace\(Grace \{ notes: vec!\[(.*?)\], is_slashed: false,"
        + @" is_slurred: false \}\)");
    // Nothing in it ends with these brackets
    static readonly Regex otherVoice = new Regex(@"\.with_voice\(vec!\[(.*?)\]\)");
    static readonly Regex articulation = new Regex(@"\(Articulation::(\w+)\)");
    static readonly Regex tremolo = new Regex(@"\.with_tremolo\(Duration::(\w+)\)");
    static readonly Regex technique = new Regex(@"\(Technique::(\w+)\)");
    // Its first group is what has a side, such as Fermata, Staccato, Finger(0) or NoteFinger(1)
    static readonly Regex side = new Regex(
        @"\.on_side\(Sign::(?:\w+\(\w+::(\w+)\)|(\w+(?:\(\d+\))?)), Side::(\w+)\)");
    static readonly Regex text = new Regex(@"\.with_text_(\w+)\(""([^""]*)""\)");
    static readonly Regex wordsLine = new Regex(@"\.words_line_start\(""([^""]*)""\)");
    static readonly Regex finger = new Regex(@"\.with_finger\((\d)\)");
    static readonly Regex noteFinger = new Regex(@"\.with_note_finger\((\d), (\d)\)");
    static readonly Regex shown = new Regex(@"\.with_shown_accidental\((\d), (\w+)\)");
    static readonly Regex dynamic = new Regex(@"\.with_dynamic\(Dynamic::(\w+)\)");
    static readonly Regex fermata = new Regex(@"\.with_fermata\(Fermata::(\w+)\)");
    static readonly Regex pedalUp = new Regex(@"\.pedal_up\(Pedal::(\w+)\)");
    static readonly Regex pedalDown = new Regex(@"\.pedal_down\(Pedal::(\w+)\)");
    static readonly Regex jumpSign = new Regex(@"\.with_sign_after\(JumpSign::(\w+\(\d+\))\)");
    static readonly Regex startWords = new Regex(@"\.with_words_before\(""([^""]*)""\)");
    static readonly Regex endWords = new Regex(@"\.with_words_after\(""([^""]*)""\)");
    static readonly Regex rehearsalMark =
        new Regex(@"\.with_mark(?:_words)?\((\d+|""[^""]*"")\)");
    static readonly Regex otherStaff = new Regex(@"\.with_staff\((\d+)\)");
    static readonly Regex ottava = new Regex(@"\.with_ottava\((-?\d)\)");
    static readonly Regex partialBar =
        new Regex(@"\.with_partial\(Length::new\(Duration::(\w+), (\d)\)\)");
    static readonly Regex barline = new Regex(@"\.with_barline_after\(Barline::(\w+)\)");
    static readonly Regex repeatEnd = new Regex(@"\.repeat_end\((\d+)\)");
    static readonly Regex ending = new Regex(
        @"\.ending_start\(Ending \{ first: (\d+), last: (\d+), passes: (\d+) \}\)");
    static readonly Regex pitch = new Regex(
        @"Pitch::new\(Letter::(\w), Accidental::(\w+), (-?\d+)\)");

    // A line with a clef, key, time or pickup, or one that starts with the place of a mistake,
    // as in 1:31:
    static readonly Regex setting = new Regex(@"^((clef|key|time|pickup): |\d+:\d+: )");

    /// <summary>The source of a module in luna/module</summary>
    public static string Module(string name)
    {
        return File.ReadAllText(Path.Combine(Project.Root, "luna", "module", name + ".luna"));
    }

    /// <summary>The events in a music block, or the mistake in it</summary>
    public static string Events(string rust)
    {
        return rust.Contains("pub fn ") ? Notes(rust) : rust;
    }

    /// <summary>The notes: F#3 Quarter. is a dotted quarter, Bb3 is flat, D3 Half~ is tied to the
    /// next note, D3 Half( starts a slur and D3 Half) ends one, <C3 E3> Quarter is a chord,
    /// - Quarter is a rest, - Bar5_Quarter one for a bar of 5/4,
    /// D3 Eighth/3 is in a triplet and D3 Eighth/3! the last one of it, and D3 Eighth/5:4 is one of
    /// five in the time of four,
    /// D3 Eighth [ starts a beam and D3 Eighth ] ends one,
    /// {/( D3 Eighth} in front of a note is a grace note, here with a line through its flag and
    /// with a slur,
    /// ends with {D3 Eighth} are the small notes at the end of a note,
    /// D3 Half mf is that loud, and < and > start a hairpin that ! ends;
    /// fermatas, bow strokes, fingers, techniques and articulations have their names;
    /// over 'pizz.' and under 'dolce' are words;
    /// (above) or (below) after any of these is the side that the music says it is on;
    /// mark 1 and mark 'Solo' are rehearsal marks at its start;
    /// Segno(1) and Coda(1) are signs after it, and until 'Fine' words that end with it;
    /// "at 90 Quarter." is a tempo that starts, 'Allegro' its words,
    /// "in Bb minor" a key, "in Bass" a clef, "in Bass(-1)" one with an 8 under it, and
    /// "in 3/4" a time;
    /// // after a note is a line break after it, and // page one that starts a new page too;
    /// |: before a note and :| 2 after one are repeat signs, for two passes;
    /// with {E3 Half} are the notes of another voice that starts at the same time;
    /// [1-2/3 starts an ending for passes 1 and 2 of three, and ] ends one
    /// </summary>
    public static string Notes(string rust)
    {
        // Then it looks like the other rests
        rust = barRest.Replace(rust, "Event::rest(Length::new(Duration::Bar$1_$2, 0))");
        List<string> notes = new List<string>();
        foreach (string line in rust.Split('\n'))
        {
            string before = "";
            string notesOfFirst = otherVoice.Replace(line, "");
            Match small = grace.Match(notesOfFirst);
            if (small.Success)
            {
                string signs = small.Groups[2].Value == "true" ? "/" : "";
                if (small.Groups[3].Value == "true") signs += "(";
                if (signs != "") signs += " ";
                before = "{" + signs + Notes(small.Groups[1].Value) + "} ";
            }
            string with = "";
            foreach (Match voice in otherVoice.Matches(line))
            {
                with += " with {" + Notes(voice.Groups[1].Value) + "}";
            }
            Match last = afterGrace.Match(notesOfFirst);
            if (last.Success) with = " ends with {" + Notes(last.Groups[1].Value) + "}" + with;
            string own = afterGrace.Replace(grace.Replace(notesOfFirst, ""), "");
            foreach (Match match in note.Matches(own))
            {
                notes.Add(before + Note(match) + with);
                before = "";
                with = "";
            }
        }
        return string.Join(", ", notes);
    }

    // " (above)" or " (below)", or nothing when the music does not say it
    // Such as /3; in the time of how many is only said where it is not two for a triplet
    static string Tuplet(Group notes, Group normal)
    {
        if (!notes.Success) return "";
        string fraction = notes.Value + ":" + normal.Value;
        return "/" + (fraction == "3:2" ? "3" : fraction);
    }

    // ! is at the end of a tuplet, and !part where a voice ends that has only a part of one
    static string TupletEnd(string call)
    {
        if (call.StartsWith("ends_part_of_")) return "!part";
        return call.StartsWith("ends_") ? "!" : "";
    }

    static string Side(Dictionary<string, string> sides, string sign)
    {
        return sides.ContainsKey(sign) ? sides[sign] : "";
    }

    static string Note(Match match)
    {
        string kind = match.Groups[1].Value;
        string pitches = Pitches(match.Groups[2].Value);
        string duration = match.Groups[3].Value;
        int dots = int.Parse(match.Groups[4].Value);
        if (kind == "chord") pitches = "<" + pitches + ">";
        if (kind == "rest") pitches = "-";
        if (kind == "skip") pitches = "s";
        string marks = match.Groups[6].Value;
        Dictionary<string, string> sides = new Dictionary<string, string>();
        foreach (Match one in side.Matches(marks))
        {
            string sign = one.Groups[1].Value + one.Groups[2].Value;
            sides[sign] = " (" + one.Groups[3].Value.ToLowerInvariant() + ")";
        }
        marks = side.Replace(marks, "");
        string tie = marks.Contains(".tied()") ? "~" : "";
        string slur = marks.Contains(".slur_end()") ? ")" : "";
        if (sides.ContainsKey("Stem")) slur += " stem" + sides["Stem"];
        if (sides.ContainsKey("Tie")) slur += " tie" + sides["Tie"];
        if (marks.Contains(".slur_start()")) slur += "(" + Side(sides, "Slur");
        // Longer slurs, trills with a wavy line, and words with a dashed one
        if (marks.Contains(".phrase_end()")) slur += @"\)";
        if (marks.Contains(".phrase_start()")) slur += @"\(" + Side(sides, "Phrase");
        if (marks.Contains(".trill_line_end()")) slur += " wave ends";
        if (marks.Contains(".trill_line_start()")) slur += " wave" + Side(sides, "TrillLine");
        if (marks.Contains(".words_line_end()")) slur += " dashes end";
        Match dashed = wordsLine.Match(marks);
        if (dashed.Success)
        {
            slur += " '" + dashed.Groups[1].Value + "' - - -" + Side(sides, "WordsLine");
        }
        string tuplet = Tuplet(match.Groups["notes"], match.Groups["normal"]);
        string last = TupletEnd(match.Groups[5].Value);
        // The end of an inner one is right after its number
        tuplet += Tuplet(match.Groups["innerNotes"], match.Groups["innerNormal"]);
        tuplet += TupletEnd(match.Groups["inner"].Value);
        Match loud = dynamic.Match(marks);
        string loudness = loud.Success ? " " + loud.Groups[1].Value.ToLowerInvariant() : "";
        if (marks.Contains(".hairpin_end()")) loudness = " !" + loudness;
        foreach (Match up in pedalUp.Matches(marks)) loudness += " " + up.Groups[1].Value + " up";
        foreach (Match down in pedalDown.Matches(marks))
        {
            loudness += " " + down.Groups[1].Value + " down";
        }
        if (marks.Contains("HairpinWord::Crescendo")) loudness += " cresc.";
        if (marks.Contains("HairpinWord::Decrescendo")) loudness += " decresc.";
        if (marks.Contains("HairpinWord::Diminuendo")) loudness += " dim.";
        if (marks.Contains("Hairpin::Crescendo")) loudness += " <";
        if (marks.Contains("Hairpin::Decrescendo")) loudness += " >";
        if (marks.Contains(".with_open_tie_after()")) slur += " rings";
        if (marks.Contains(".with_open_tie_before()")) slur += " tied from nothing";
        if (marks.Contains(".with_arpeggio()")) slur += " arpeggio";
        if (marks.Contains(".with_slide()")) slur += " slides";
        if (marks.Contains(".beam_start()")) slur += " [";
        if (marks.Contains(".beam_end()")) slur += " ]";
        if (marks.Contains(".without_beam()")) slur += " no beam";
        Match held = fermata.Match(marks);
        if (held.Success)
        {
            string time = held.Groups[1].Value.ToLowerInvariant();
            loudness += time == "normal" ? " fermata" : " " + time + " fermata";
            loudness += Side(sides, "Fermata");
        }
        Match repeated = tremolo.Match(marks);
        if (repeated.Success) loudness += " by " + repeated.Groups[1].Value;
        if (marks.Contains("Bow::Down")) loudness += " Down bow" + Side(sides, "Bow");
        if (marks.Contains("Bow::Up")) loudness += " Up bow" + Side(sides, "Bow");
        int fingers = 0;
        foreach (Match one in finger.Matches(marks))
        {
            loudness += " finger " + one.Groups[1].Value + Side(sides, "Finger(" + fingers + ")");
            fingers++;
        }
        foreach (Match one in noteFinger.Matches(marks))
        {
            string number = one.Groups[1].Value;
            loudness += " finger " + one.Groups[2].Value + " for note " + number
                + Side(sides, "NoteFinger(" + number + ")");
        }
        foreach (Match one in shown.Matches(marks))
        {
            loudness += " shown " + one.Groups[1].Value;
            if (one.Groups[2].Value == "true") loudness += " in parentheses";
        }
        foreach (Match one in text.Matches(marks))
        {
            loudness += " " + one.Groups[1].Value + " '" + one.Groups[2].Value + "'";
        }
        foreach (Match one in technique.Matches(marks))
        {
            loudness += " " + one.Groups[1].Value + Side(sides, one.Groups[1].Value);
        }
        foreach (Match one in articulation.Matches(marks))
        {
            loudness += " " + one.Groups[1].Value + Side(sides, one.Groups[1].Value);
        }
        if (match.Groups["tempo"].Success)
        {
            loudness += " at " + match.Groups["number"].Value + " " + match.Groups["beat"].Value
                + Text.Repeat(".", int.Parse(match.Groups["dots"].Value));
        }
        Match marked = rehearsalMark.Match(marks);
        if (marked.Success) loudness += " mark " + marked.Groups[1].Value.Replace('"', '\'');
        if (match.Groups["words"].Success) loudness += " '" + match.Groups["words"].Value + "'";
        if (match.Groups["key"].Success)
        {
            loudness += " in " + match.Groups["tonic"].Value + Sign(match.Groups["sign"].Value)
                + " " + match.Groups["mode"].Value.ToLowerInvariant();
        }
        if (match.Groups["clef"].Success)
        {
            string sort = match.Groups["sort"].Value;
            loudness += " in " + sort[0] + sort.Substring(1).ToLowerInvariant();
            string raised = match.Groups["raised"].Value;
            if (raised != "") loudness += "(" + raised + ")";
        }
        if (match.Groups["time"].Success)
        {
            loudness += " in " + match.Groups["beats"].Value + "/"
                + Number(match.Groups["unit"].Value);
        }
        int starts = Regex.Matches(marks, @"\.repeat_start\(\)").Count;
        pitches = Text.Repeat("|: ", starts) + pitches;
        Match start = ending.Match(marks);
        if (start.Success)
        {
            string first = start.Groups[1].Value;
            string final = start.Groups[2].Value;
            string passes = first == final ? first : first + "-" + final;
            pitches = "[" + passes + "/" + start.Groups[3].Value + " " + pitches;
        }
        loudness += Text.Repeat(" ]", Regex.Matches(marks, @"\.ending_end\(\)").Count);
        Match place = otherStaff.Match(marks);
        if (place.Success) pitches = "to staff " + place.Groups[1].Value + " " + pitches;
        Match octaves = ottava.Match(marks);
        if (octaves.Success) pitches = "(" + octaves.Groups[1].Value + ") " + pitches;
        if (marks.Contains(".with_numeric_times(true)")) pitches = "numbers " + pitches;
        if (marks.Contains(".with_numeric_times(false)")) pitches = "signs " + pitches;
        Match partial = partialBar.Match(marks);
        if (partial.Success)
        {
            loudness += " up to " + partial.Groups[1].Value
                + Text.Repeat(".", int.Parse(partial.Groups[2].Value));
        }
        if (marks.Contains(".cadenza_start()")) pitches = "free: " + pitches;
        if (marks.Contains(".cadenza_end()")) loudness += " end";
        if (marks.Contains(".with_line_break_after()")) loudness += " //";
        if (marks.Contains(".with_page_break_after()")) loudness += " // page";
        if (marks.Contains("(BreathMark::Comma)")) loudness += " breath";
        if (marks.Contains("(BreathMark::Caesura)")) loudness += " caesura";
        Match jump = jumpSign.Match(marks);
        if (jump.Success) loudness += " " + jump.Groups[1].Value;
        Match from = startWords.Match(marks);
        if (from.Success) loudness += " from '" + from.Groups[1].Value + "'";
        Match until = endWords.Match(marks);
        if (until.Success) loudness += " until '" + until.Groups[1].Value + "'";
        Match own = barline.Match(marks);
        if (own.Success) loudness += " then " + own.Groups[1].Value;
        foreach (Match end in repeatEnd.Matches(marks)) loudness += " :| " + end.Groups[1].Value;
        return pitches + " " + duration + Text.Repeat(".", dots) + tuplet + tie + last + slur
            + loudness;
    }

    static string Number(string duration)
    {
        switch (duration)
        {
            case "DoubleWhole": return @"\breve";
            case "Whole": return "1";
            case "Half": return "2";
            case "Quarter": return "4";
            case "Eighth": return "8";
            case "Sixteenth": return "16";
            case "ThirtySecond": return "32";
            case "SixtyFourth": return "64";
            case "HundredTwentyEighth": return "128";
            default: throw new ArgumentException(duration);
        }
    }

    static string Pitches(string rust)
    {
        List<string> pitches = new List<string>();
        foreach (Match match in pitch.Matches(rust))
        {
            string letter = match.Groups[1].Value;
            pitches.Add(letter + Sign(match.Groups[2].Value) + match.Groups[3].Value);
        }
        return string.Join(" ", pitches);
    }

    static string Sign(string accidental)
    {
        switch (accidental)
        {
            case "DoubleFlat": return "bb";
            case "Flat": return "b";
            case "Natural": return "";
            case "Sharp": return "#";
            case "DoubleSharp": return "##";
            default: throw new ArgumentException("no accidental " + accidental);
        }
    }

    /// <summary>The clef, key, time and pickup of a staff, or the mistake in it</summary>
    public static string Staff(string rust)
    {
        List<string> settings = new List<string>();
        foreach (string line in rust.Split('\n'))
        {
            string trimmed = line.Trim();
            if (setting.IsMatch(trimmed)) settings.Add(trimmed);
        }
        return string.Join(" ", settings);
    }
}
