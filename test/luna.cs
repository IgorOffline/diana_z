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
    "1:15: this triplet crosses a barline: it must stay within one 4/4 bar",
    @"\tuplet 3/2 { c8 d }",
    "1:11: a triplet must fill three equal parts, like { c8 d e } or { c4 d8 }",
    @"\tuplet 3/2 { }",
    "1:11: a triplet must fill three equal parts, like { c8 d e } or { c4 d8 }",
    @"\tuplet 5/4 { c16 d e f g }",
    @"1:19: \tuplet 5/4: only triplets for now, \tuplet 3/2",
    @"\tuplet 3/2 { \tuplet 3/2 { c8 d e } }",
    @"1:25: \tuplet inside \tuplet is not supported");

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
const string NotInMusic =
    " is not allowed in music: write notes like d4 fis8. bes'2~, slurs like d4( e),"
    + @" dynamics like d4\p or d4\< e\!, articulations like d4-. or d4->,"
    + @" fermatas like d4\fermata, chords like <c e g>4, rests like r4, bar checks |,"
    + @" \tempo 4 = 90, \key d \major, \clef bass, \time 3/4,"
    + @" \repeat unfold 2 { }, \repeat volta 2 { } \alternative { { } { } },"
    + @" \tuplet 3/2 { } or \relative { }, and close with }";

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
    @"c4\sfz",
    @"1:13: '\sfz'" + NotInMusic);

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
    @"1:15: a note has at most one \< or \>, and this one has \< already",
    @"c4\< d\!\!",
    @"1:19: a note has at most one \!",
    // From a rest, to a rest, and in a triplet
    @"r4\p\< c r\!\> r\pp",
    "- Quarter p <, C3 Quarter, - Quarter ! >, - Quarter pp",
    @"\tuplet 3/2 { r8\< c r\! }",
    "- Eighth/3 <, C3 Eighth/3, - Eighth/3! !",
    @"r4\!",
    @"1:13: this \! ends no hairpin: an earlier note or rest needs a \< or \>, like d4\< e\!");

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
    "1:13: '-'" + NotInMusic);

// Fermatas: on notes, chords and rests, with the other marks in any order
EachMusic(
    @"c4\fermata <c e>\fermata r\fermata",
    "C3 Quarter fermata, <C3 E3> Quarter fermata, - Quarter fermata",
    @"c2.-.\fermata\p~ c4 \fermata \tuplet 3/2 { c8 r\ff\fermata e }",
    "C3 Half.~ p fermata Staccato, C3 Quarter fermata,"
    + " C3 Eighth/3, - Eighth/3 ff fermata, E3 Eighth/3!",
    @"c4\fermata\fermata",
    @"1:21: a note has at most one \fermata",
    @"r4\fermata\fermata",
    @"1:21: a rest has at most one \fermata",
    @"c4\shortfermata",
    @"1:13: '\shortfermata'" + NotInMusic);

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
    // The font has no 64th for a tempo mark, see font.cs
    @"\tempo 64 = 90 c4",
    "1:18: a tempo cannot count 64ths: use a beat of 1, 2, 4, 8, 16 or 32",
    @"\tempo 64. = 90 c4",
    "1:18: a tempo cannot count 64ths: use a beat of 1, 2, 4, 8, 16 or 32",
    @"\tempo 3 = 90 c4",
    "1:18: duration 3 is not supported: use 1, 2, 4, 8, 16, 32 or 64",
    // Words are not supported yet
    @"\tempo Allegro c4",
    "1:18: 'Allegro'" + NotInMusic);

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
    @"c4 \clef soprano d",
    "1:20: 'soprano'" + NotInMusic);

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
    "1:27: this triplet crosses a barline: it must stay within one 3/4 bar",
    @"\time 5/32 c8 d32 | \time 3/64 e32. |",
    "C3 Eighth in 5/32, D3 ThirtySecond, E3 ThirtySecond. in 3/64",
    @"c1 \time 3/4 \time 2/4 d2",
    @"1:24: another \time starts at the same time, on line 1: all staves of a score share one",
    @"c1 \time 3/4",
    @"1:14: nothing is played after this \time: a note or rest must follow",
    @"c1 \time 3/5 d2.",
    @"1:20: \time 3/5: the beat must be 1, 2, 4, 8, 16, 32 or 64");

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
    @"\repeat volta 2 { c4 \repeat volta 2 { d } }",
    @"1:32: \repeat volta inside \repeat volta is not supported",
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
    "1:49: mismatched input 'd' expecting {'}', MUSIC_LBRACE}",
    @"\repeat volta 2 { c1 } \alternative { { d1 } }",
    @"1:34: \alternative needs two endings or more, like { { d4 } { e4 } }",
    @"\repeat volta 2 { c1 } \alternative { { d1 } { e1 } { f1 } }",
    @"1:34: this \alternative has 3 endings, but the \repeat has only 2 passes",
    @"\repeat volta 2 { c1 } \alternative { { d1 } { } }",
    "1:56: this ending has nothing to play: it needs a note or rest",
    @"\repeat volta 2 { c1 } \alternative { { \repeat volta 2 { d1 } } { e1 } }",
    @"1:51: \repeat volta inside \repeat volta is not supported",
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
    @"\relative { \relative { d } }",
    @"1:23: \relative inside \relative is not supported");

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
    @"\grace c8 d4",
    @"1:11: '\grace'" + NotInMusic,
    "c4 [d e]",
    "1:14: '['" + NotInMusic,
    "c,'4",
    "1:13: a note goes up with ' or down with , but not both",
    "d3",
    "1:12: duration 3 is not supported: use 1, 2, 4, 8, 16, 32 or 64",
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
    "clef: Clef::Treble, " + CMajor + " " + FourFour,
    @"\clef bass \key fis \minor \time 6/8 d4. d |",
    "clef: Clef::Bass, key: Key { letter: Letter::F, accidental: Accidental::Sharp, mode:"
    + " Mode::Minor },"
    + " time: Time { beats: 6, beat: Duration::Eighth }, pickup: None,",
    @"\key bes \major bes4",
    "clef: Clef::Treble, key: Key { letter: Letter::B, accidental: Accidental::Flat, mode:"
    + " Mode::Major }, " + FourFour,
    @"\clef alto d4",
    "clef: Clef::Alto, " + CMajor + " " + FourFour,
    @"\clef tenor d4",
    "clef: Clef::Tenor, " + CMajor + " " + FourFour,
    @"\clef soprano d4",
    "1:31: 'soprano'" + NotInMusic,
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
    "clef: Clef::Treble, " + CMajor + " " + ThreeFour
    + " pickup: Some(Length::new(Duration::Eighth, 1)),",
    @"\partial 4 d4 d |",
    "1:41: bar check failed: this | comes 1/4 into a 4/4 bar",
    // It is not a length for the notes
    @"\partial 4 d | d1",
    "1:36: 'd' needs a length, like d4" + NoLength,
    @"\time 3/4 \partial 2. d2.",
    @"1:35: a \partial must be shorter than a bar, which is 3/4 here",
    @"\partial 3 d4",
    "1:34: duration 3 is not supported: use 1, 2, 4, 8, 16, 32 or 64",
    @"\partial 4 \partial 4 d4",
    @"1:36: \partial given twice in one staff, first on line 1");

// \time and \partial hold for all staves of a score, also for those before them
const string Waltz = "clef: Clef::Treble, " + CMajor + " " + ThreeFour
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
    "1:54: another staff has another \\partial: all staves of a score share one");

// A \tempo is for all staves of a score, which may agree on it, and it may be among the settings
const string InC = "clef: Clef::Treble, " + CMajor + " " + FourFour + " ";
Translator.Each(
    "luna", new WholeScoreKind(),
    @"\new Staff { \tempo 4 = 90 \time 4/4 c2 d } \new Staff { \tempo 4 = 90 c1 }",
    InC + "C3 Half at 90 Quarter, D3 Half\n" + InC + "C3 Whole at 90 Quarter",
    @"\new Staff { \time 4/4 \tempo 4 = 90 \key c \major c2 d }"
    + @" \new Staff { c4 \tempo 4 = 80 r2. }",
    InC + "C3 Half at 90 Quarter, D3 Half\n" + InC + "C3 Quarter, - Half. at 80 Quarter",
    "\\new Staff { c2 \\tempo 4 = 90 d }\n\\new Staff { c4 d \\tempo 4 = 80 e2 }",
    @"2:19: another \tempo starts at the same time, on line 1: all staves of a score share one");

// Each staff changes its own key and clef, and the first one may be among the settings only once
Translator.Each(
    "luna", new WholeScoreKind(),
    @"\new Staff { \time 4/4 c2 \key d \major d } \new Staff { c1 }",
    InC + "C3 Half, D3 Half in D major\n" + InC + "C3 Whole",
    @"\new Staff { \key c \major \relative { \key d \major c1 } }",
    @"1:51: another \key starts at the same time, on line 1: a staff has one at a time",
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
    @"1:47: another \time starts at the same time, on line 1: all staves of a score share one");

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
    use diana_music::{Accidental, Clef, Duration, Event, Key, Length, Letter, Mode, Pitch, Score, Staff, Time};

    pub fn s() -> Score {
        Score {
            staves: vec![
                Staff {
                    clef: Clef::Treble,
                    key: Key { letter: Letter::C, accidental: Accidental::Natural, mode: Mode::Major },
                    time: Time { beats: 4, beat: Duration::Quarter },
                    pickup: None,
                    events: vec![
                        Event::note(Pitch::new(Letter::D, Accidental::Natural, 3), Length::new(Duration::Quarter, 0)),
                        Event::rest(Length::new(Duration::Quarter, 0)),
                    ],
                },
            ],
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
    "clef: Clef::Bass, key: Key { letter: Letter::D, accidental: Accidental::Natural, mode:"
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

return Check.Result();

static void EachMusic(params string[] musicAndExpected)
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
    public string Wrap(string staves)
    {
        return "score s << " + staves + " >>";
    }

    public string Read(string rust)
    {
        // Without a function it is the mistake in the score
        return rust.Contains("pub fn ") ? new ScoreKind().Read(rust) : rust;
    }
}

/// <summary>Sums up the Rust that Luna becomes in a few words</summary>
static class LunaRust
{
    // What is before the length: a pitch, the pitches of a chord, or nothing for a rest
    static readonly Regex note = new Regex(
        @"Event::(\w+)\((.*?)Length::new\(Duration::(\w+), (\d)\)(?:\.(\w+)\(\))?\)"
        + @"(?<tempo>\.with_tempo\(Tempo::new\("
        + @"Length::new\(Duration::(?<beat>\w+), (?<dots>\d)\), (?<number>\d+)\)\))?"
        + @"(?<key>\.with_key\(Key \{ letter: Letter::(?<tonic>\w),"
        + @" accidental: Accidental::(?<sign>\w+), mode: Mode::(?<mode>\w+) \}\))?"
        + @"(?<clef>\.with_clef\(Clef::(?<sort>\w+)\))?"
        + @"(?<time>\.with_time\(Time \{ beats: (?<beats>\d+), beat: Duration::(?<unit>\w+) \}\))?"
        + @"((?:\.\w+\((?:[\w:]*|Ending \{[^}]*\})\))*)");
    static readonly Regex articulation = new Regex(@"\(Articulation::(\w+)\)");
    static readonly Regex dynamic = new Regex(@"\.with_dynamic\(Dynamic::(\w+)\)");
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
    /// - Quarter is a rest, D3 Eighth/3 is in a triplet and D3 Eighth/3! the last one of it,
    /// D3 Half mf is that loud, and < and > start a hairpin that ! ends;
    /// fermatas and articulations have their names, "at 90 Quarter." is a tempo that starts,
    /// "in Bb minor" a key, "in Bass" a clef and "in 3/4" a time;
    /// |: before a note and :| 2 after one are repeat signs, for two passes;
    /// [1-2/3 starts an ending for passes 1 and 2 of three, and ] ends one
    /// </summary>
    public static string Notes(string rust)
    {
        List<string> notes = new List<string>();
        foreach (Match match in note.Matches(rust)) notes.Add(Note(match));
        return string.Join(", ", notes);
    }

    static string Note(Match match)
    {
        string kind = match.Groups[1].Value;
        string pitches = Pitches(match.Groups[2].Value);
        string duration = match.Groups[3].Value;
        int dots = int.Parse(match.Groups[4].Value);
        if (kind == "chord") pitches = "<" + pitches + ">";
        if (kind == "rest") pitches = "-";
        string marks = match.Groups[6].Value;
        string tie = marks.Contains(".tied()") ? "~" : "";
        string slur = marks.Contains(".slur_end()") ? ")" : "";
        if (marks.Contains(".slur_start()")) slur += "(";
        string triplet = "";
        if (match.Groups[5].Success) triplet = "/3";
        string last = match.Groups[5].Value == "ends_triplet" ? "!" : "";
        Match loud = dynamic.Match(marks);
        string loudness = loud.Success ? " " + loud.Groups[1].Value.ToLowerInvariant() : "";
        if (marks.Contains(".hairpin_end()")) loudness = " !" + loudness;
        if (marks.Contains("Hairpin::Crescendo")) loudness += " <";
        if (marks.Contains("Hairpin::Decrescendo")) loudness += " >";
        if (marks.Contains(".with_fermata()")) loudness += " fermata";
        foreach (Match one in articulation.Matches(marks)) loudness += " " + one.Groups[1].Value;
        if (match.Groups["tempo"].Success)
        {
            loudness += " at " + match.Groups["number"].Value + " " + match.Groups["beat"].Value
                + Text.Repeat(".", int.Parse(match.Groups["dots"].Value));
        }
        if (match.Groups["key"].Success)
        {
            loudness += " in " + match.Groups["tonic"].Value + Sign(match.Groups["sign"].Value)
                + " " + match.Groups["mode"].Value.ToLowerInvariant();
        }
        if (match.Groups["clef"].Success) loudness += " in " + match.Groups["sort"].Value;
        if (match.Groups["time"].Success)
        {
            loudness += " in " + match.Groups["beats"].Value + "/"
                + Number(match.Groups["unit"].Value);
        }
        if (marks.Contains(".repeat_start()")) pitches = "|: " + pitches;
        Match start = ending.Match(marks);
        if (start.Success)
        {
            string first = start.Groups[1].Value;
            string final = start.Groups[2].Value;
            string passes = first == final ? first : first + "-" + final;
            pitches = "[" + passes + "/" + start.Groups[3].Value + " " + pitches;
        }
        if (marks.Contains(".ending_end()")) loudness += " ]";
        Match end = repeatEnd.Match(marks);
        if (end.Success) loudness += " :| " + end.Groups[1].Value;
        return pitches + " " + duration + Text.Repeat(".", dots) + triplet + tie + last + slur
            + loudness;
    }

    static string Number(string duration)
    {
        switch (duration)
        {
            case "Whole": return "1";
            case "Half": return "2";
            case "Quarter": return "4";
            case "Eighth": return "8";
            case "Sixteenth": return "16";
            case "ThirtySecond": return "32";
            case "SixtyFourth": return "64";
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
