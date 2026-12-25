#:include common/LunaMusic.cs

// What is in the picture of some music, and where

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

const string CMajor = @"c \major";
const string DMajor = @"d \major";
List<DrawingCase> cases = new List<DrawingCase>();

// A dotted note has its dots and its own glyph
Has(CMajor, "4/4", "2 dot, 1 half stem down, 1 eighth rest", "d2.. r8");

// A tie is drawn once; the bar keeps the first sharp, and the tie carries it into the next bar
Has(CMajor, "4/4", "1 tie, 1 sharp", "fis2 fis2~ fis2");
// The tie leaves the next bar unsure, so what comes after it there has an accidental again
Has(CMajor, "4/4", "1 sharp, 1 natural", "fis1~ fis4 f4 f4 r4");
Has(CMajor, "4/4", "2 sharp", "fis1~ fis4 fis4 fis4 r4");
Has(CMajor, "4/4", "1 double sharp, 1 sharp", "fisis1~ fisis4 fis4 r2");
// Four bars fill a line, so the tie from bar 4 to bar 5 is drawn in two halves
Has(CMajor, "4/4", "2 tie", "d1 d1 d1 d1~ d1");
// A note across the barline is drawn as two tied notes
Has(CMajor, "4/4", "2 half stem down, 0 whole, 1 tie", "r2 f1 r2");

// The key is on every staff of every line: here two lines of two staves
Has(DMajor, "4/4", "8 sharp", "r1 r1 r1 r1 r1", "r1 r1 r1 r1 r1");
Has(@"f \major", "4/4", "1 flat", "d1");
// The time is on every staff of the first line only
Has(CMajor, "4/4", "2 common time", "r1 r1 r1 r1 r1", "r1 r1 r1 r1 r1");
// 4/4 is a C and 2/2 one with a line through it, but no other time is
Has(CMajor, "4/4", "1 common time, 0 cut time, 0 digit 4", "r1");
Has(CMajor, "2/2", "1 cut time, 0 common time, 0 digit 2", "r1");
Has(CMajor, "8/8", "2 digit 8, 0 common time", "r1");
Has(CMajor, "4/2", "1 digit 4, 1 digit 2, 0 cut time", "r1 r1");
Draw("common time and note", new LeftReader("common time", "whole"), CMajor, "4/4",
    "farther left", "d1");
Has(CMajor, "12/8", "1 digit 1, 1 digit 2, 1 digit 8", "r1.");

// A pickup is in front of the four bars of the first line, so these take one line, and then two;
// the music ends with two barlines
Has(DMajor, @"4/4 \partial 4", "2 sharp, 6 barline", "r4 r1 r1 r1 r1");
Has(DMajor, @"4/4 \partial 4", "4 sharp, 7 barline", "r4 r1 r1 r1 r1 r1");
// The barline after the pickup ends its accidentals
Has(CMajor, @"4/4 \partial 4", "2 sharp", "fis4 fis4 r2.");
Has(CMajor, @"4/4 \partial 4", "1 whole, 1 quarter stem down, 0 tie", "d4 d1");

// Each clef on its line, middle C where it belongs, and the sharps and flats of the keys
Clef("Treble", "G clef: 2", "-2", "8 5 9 6 3 7 4", "4 7 3 6 2 5 1");
Clef("Alto", "C clef: 4", "4", "7 4 8 5 2 6 3", "3 6 2 5 1 4 0");
Clef("Tenor", "C clef: 6", "6", "2 6 3 7 4 8 5", "5 8 4 7 3 6 2");
Clef("Bass", "F clef: 6", "10", "6 3 7 4 1 5 2", "2 5 1 4 0 3 -1");
// The same note has its stem up in a high clef and down in a low one
DrawIn(new string[] { "Treble", "Bass" }, "two clefs",
    new CountReader("1 G clef, 1 F clef, 1 quarter stem up, 1 quarter stem down"),
    CMajor, "4/4", "1 G clef, 1 F clef, 1 quarter stem up, 1 quarter stem down",
    "c'4 r r2", "c'4 r r2");

// Bar 1: fis is in the key, f needs a natural once, and then fis its sharp back
// Bar 2: the barline cancels them, so f needs its natural again
Has(DMajor, "4/4", "2 natural, 3 sharp", "fis4 f4 f4 fis4 f4");

Has(@"bes \major", "4/4", "2 flat", "bes4 ees4 bes4 ees4");
// Each accidental holds until the next one, and one octave does not change another
Has(CMajor, "4/4", "2 flat, 1 natural", "bes4 bes4 b4 bes,4");
Has(CMajor, "4/4", "1 double sharp, 1 double flat", "fisis4 fisis4 beses4 beses4");
// Back from two sharps or flats to one: a natural takes the other away
Has(CMajor, "4/4", "1 double sharp, 1 natural sharp, 0 sharp", "fisis4 fis4 fis4 r4");
Has(@"f \major", "4/4", "1 flat, 1 double flat, 1 natural flat", "beses4 bes4 bes4 r4");
// Not from flats to sharps
Has(CMajor, "4/4", "1 double flat, 1 sharp", "feses4 fis4 r2");

// Where the key changes, naturals cancel only what the new one does not have
Has(CMajor, "4/4", "2 sharp, 0 natural", @"r1 \key d \major r1");
Has(DMajor, "4/4", "3 sharp, 1 natural", @"r1 \key g \major r1");
Has(DMajor, "4/4", "2 sharp, 2 natural, 1 flat", @"r1 \key f \major r1");
Has(DMajor, "4/4", "2 sharp, 2 natural", @"r1 \key a \minor r1");
Has(@"cis \major", "4/4", "7 sharp, 7 natural, 7 flat", @"r1 \key ces \major r1");
// The same key is drawn again, but nothing of C major can be
Has(DMajor, "4/4", "4 sharp, 0 natural", @"r1 \key b \minor r1");
Has(CMajor, "4/4", "0 sharp, 0 natural, 0 flat", @"r1 \key a \minor r1");
// The naturals are where the sharps and flats are
DrawIn(new string[] { "Treble" }, "naturals for sharps", new StepReader("natural"), @"a \major",
    "4/4", "natural: 5 9", @"r1 \key g \major r1");
DrawIn(new string[] { "Treble" }, "naturals for flats", new StepReader("natural"), @"ees \major",
    "4/4", "natural: 4 7 3", @"r1 \key c \major r1");
// Only in the staff that it is written in, though both have room for it
Has(CMajor, "4/4", "1 sharp", @"r1 \key g \major r1", "r1 r1");
Draw("columns after a change of key", new ColumnReader(), CMajor, "4/4",
    "1 and 2 notes, first together: False, second: True", @"r2 \key g \major a2", "d4 r d4 r");
// At a line break it is at the end of the line, and then as the key of the next one
Has(CMajor, "4/4", "2 sharp", @"r1 r1 r1 r1 \key g \major r1");
Has(DMajor, "4/4", "2 sharp, 2 natural", @"r1 r1 r1 r1 \key c \major r1");
// What starts the music is not a change
Has(CMajor, "4/4", "2 sharp", @"\key d \major r1");
Has(CMajor, @"4/4 \partial 4", "2 sharp", @"\key d \major r4 r1");
// The accidentals follow the new key: here f has no natural before, and one after
Has(CMajor, "4/4", "1 sharp, 1 natural", @"f2 \key g \major f2");
Has(CMajor, "4/4", "1 sharp", @"f2 \key g \major fis2");
// In the middle of a bar it cancels those before it, unless there is no key to be seen
Has(CMajor, "4/4", "2 sharp, 1 flat", @"fis2 \key f \major fis2");
Has(@"f \major", "4/4", "2 flat, 2 sharp", @"fis2 \key d \minor fis2");
Has(CMajor, "4/4", "1 sharp", @"fis2 \key a \minor fis2");

// Where the clef changes, there is a small one, and the notes after it are where it puts them:
// middle C is far above the staff in the bass clef, and just under it in the treble clef
Has(CMajor, "4/4", "1 F clef, 1 small G clef, 1 quarter stem up, 1 quarter stem down",
    @"c'4 \clef treble c' r2");
Has(CMajor, "4/4", "1 small G clef, 1 small C clef, 1 small F clef, 1 F clef",
    @"r4 \clef treble r \clef alto r \clef bass r");
DrawIn(new string[] { "Treble" }, "small clefs", new StepReader("small F clef", "small C clef"),
    CMajor, "4/4", "small F clef: 6, small C clef: 4 6",
    @"r4 \clef bass r \clef alto r \clef tenor r");
// The same clef again is not drawn, and neither is one that starts the music
Has(CMajor, "4/4", "1 F clef, 0 small F clef", @"r2 \clef bass r2");
Has(CMajor, "4/4", "1 G clef, 0 F clef, 0 small G clef", @"\clef treble r1");
Has(CMajor, @"4/4 \partial 4", "1 G clef, 0 small G clef", @"\clef treble r4 r1");
// It is in front of a barline, and a new key is after it, where the new clef has it
Draw("clef and barline", new BarlineReader("small G clef"), CMajor, "4/4", "barlines after it: 3",
    @"r1 \clef treble r1");
Draw("key and barline", new BarlineReader("sharp"), CMajor, "4/4", "barlines after it: 2",
    @"r1 \clef treble \key g \major r1");
Draw("key in a new clef", new StepReader("sharp"), CMajor, "4/4", "sharp: 8 5",
    @"r1 \key d \major \clef treble r1");
// At a line break it is at the end of the line, and full-sized at the start of the next one
Has(CMajor, "4/4", "1 F clef, 1 small G clef, 1 G clef", @"r1 r1 r1 r1 \clef treble r1");
Has(CMajor, "4/4", "3 F clef, 1 small G clef, 1 G clef", @"r1 r1 r1 r1 \clef treble r1",
    "r1 r1 r1 r1");
Draw("columns after a change of clef", new ColumnReader(), CMajor, "4/4",
    "1 and 2 notes, first together: False, second: True", @"r2 \clef tenor a2", "d4 r d4 r");
// An accidental before it no longer holds for sure, so the next note there has one again
Has(CMajor, "4/4", "2 sharp", @"cis4 \clef tenor cis cis r");
Has(CMajor, "4/4", "1 sharp, 1 natural", @"cis4 \clef tenor d c c");
Has(CMajor, "4/4", "1 double sharp, 1 sharp, 0 natural sharp", @"cisis4 \clef tenor cis r2");
Has(CMajor, "4/4", "2 sharp", @"cis2~ \clef tenor cis4 cis");
// But not when it is only what the key says, or when the clef stays the same
Has(DMajor, "4/4", "2 sharp, 0 natural", @"cis4 \clef tenor cis cis r");
Has(DMajor, "4/4", "3 sharp, 1 natural", @"c4 cis \clef tenor cis cis");
Has(CMajor, "4/4", "1 sharp", @"cis4 \clef bass cis cis r");
// A beam goes on over it, and the stems are right for where the notes are
Has(CMajor, "4/4", "1 beam, 1 small G clef", @"c'8 c' \clef treble c'' c'' r2");
DrawIn(new string[] { "Treble" }, "beam into another clef", new BeamReader(), CMajor, "4/4",
    "below 2 heads", @"c'8 \clef bass c' r4 r2");
Draw("tempo over a clef", new OverReader("tempo quarter"), CMajor, "4/4", "over all",
    @"\tempo 4 = 90 r8 \clef treble r8 r4 r2");

// Where the time changes, every staff has the new one, whichever staff it is written in
Has(CMajor, "4/4", "1 common time, 1 digit 1, 1 digit 2, 1 digit 8", @"r1 \time 12/8 r1.");
Has(CMajor, "4/4", "2 common time, 2 digit 4, 2 digit 2, 0 digit 1", "r1 r2", @"r1 \time 2/4 r2");
// The same one again is drawn again, but the one that starts the music only once
Has(CMajor, "4/4", "2 common time", @"r1 \time 4/4 r1");
Has(CMajor, "4/4", "1 common time, 1 cut time", @"r1 \time 2/2 r1");
Has(CMajor, "4/4", "1 digit 2, 1 digit 4", @"\time 2/4 r2");
// The bars are as long as it says, so the note across the barline is cut there
Has(CMajor, "4/4", "1 tie, 4 barline", @"r1 \time 2/4 r4 d2 r4");
Has(CMajor, "4/4", "1 tie, 5 barline", "r1 r4 d2 r4", @"r1 \time 2/4 r1");
// It is after the barline and the new key
Draw("time and barline", new BarlineReader("digit 2"), CMajor, "4/4", "barlines after it: 2",
    @"r1 \time 2/4 r2");
Draw("time and key", new LeftReader("sharp", "digit 2"), CMajor, "4/4", "farther left",
    @"r1 \time 2/4 \key g \major r2");
// At a line break it is at the end of the line and at the start of the next one; a line has four
// bars, however long they are
Has(CMajor, "4/4", "1 common time, 1 digit 2, 1 digit 4, 1 F clef", @"r1 r1 r1 \time 2/4 r2");
Has(CMajor, "4/4", "1 common time, 2 digit 2, 2 digit 4, 2 F clef",
    @"r1 r1 r1 r1 \time 2/4 r2");
Has(CMajor, "4/4", "1 F clef", @"r1 \time 2/4 r2 r2 r2");
Has(CMajor, "4/4", "2 F clef", @"r1 \time 2/4 r2 r2 r2 r2");
// The new bar has no accidentals yet
Has(CMajor, "4/4", "2 sharp", @"fis1 \time 2/4 fis2");
Draw("tempo and new time", new LeftReader("tempo quarter", "digit 2"), CMajor, "4/4",
    "same place", @"r1 \time 2/4 \tempo 4 = 90 r2");
Draw("tempo after new time", new LeftReader("tempo quarter", "quarter stem down"), CMajor, "4/4",
    "same place", @"r1 \time 2/4 r4 \tempo 4 = 90 d4");

// Repeat signs are in place of barlines: # is a thick line, | a thin one and : the dots
Signs(@"r1 \repeat volta 2 { r1 r1 } r1", "#|: | :|# |#");
// There is none at the start of the music, and the one at the end is the end of the music too
Signs(@"\repeat volta 2 { r1 } r1", ":|# |#");
Signs(@"r1 \repeat volta 2 { r1 }", "#|: :|#");
Signs(@"r1 \repeat volta 2 { r1 } \repeat volta 2 { r1 }", "#|: :##: :|#");
// They may be inside a bar, also where the music ends in one
Signs(@"r2 \repeat volta 2 { r2 r2 } r2", "#|: | :|# |#");
Signs(@"r2 \repeat volta 2 { r2 r2 }", "#|: | :|#");
// A line has four bars: the start of a repeat is only at the start of a line, and the end only at
// the end of one
Has(CMajor, "4/4", "4 repeat dot, 2 F clef", @"r1 r1 r1 r1 \repeat volta 2 { r1 }");
Has(CMajor, "4/4", "2 repeat dot, 2 F clef", @"\repeat volta 2 { r1 r1 r1 r1 } r1");
Has(CMajor, "4/4", "6 repeat dot", @"\repeat volta 2 { r1 r1 r1 r1 } \repeat volta 2 { r1 }");
Draw("repeat at a new line", new LeftReader("digit 2", "repeat dot"), CMajor, "4/4",
    "farther left", @"\time 2/4 r2 r2 r2 r2 \repeat volta 2 { r2 }");
// Every staff has its dots
Has(CMajor, "4/4", "8 repeat dot", @"r1 \repeat volta 2 { r1 }", @"r1 \repeat volta 2 { r1 }");
// Endings have brackets with the passes they are for: [ is a hook on either side
Endings(@"\repeat volta 2 { r1 } \alternative { { r1 } { r1 } } r1", "[1.[ [2.");
Endings(@"\repeat volta 3 { r1 } \alternative { { r1 } { r1 } }", "[1.2.[ [3.");
Endings(@"\repeat volta 4 { r1 } \alternative { { r1 } { r1 } }", "[1.3.[ [4.");
Endings(@"\repeat volta 3 { r1 } \alternative { { r1 } { r1 } { r1 } }", "[1.[ [2.[ [3.");
Endings(@"r1 \repeat volta 2 { r1 } \alternative { { r1 } { r1 } }", "[1.[ [2.");
Signs(@"\repeat volta 2 { r1 } \alternative { { r1 } { r1 } } r1", "| :|# | |#");
Signs(@"\repeat volta 2 { r1 } \alternative { { r1 } { r1 } }", "| :|# |#");
Signs(@"\repeat volta 2 { r1 } \alternative { { r2. } { r2. } } r4 r1", "| :|# | |#");
// Only the first of its lines has the number, and only the last one the other hook
Has(CMajor, "4/4", "3 hook, 1 small 1, 1 small 2, 2 F clef",
    @"r1 r1 \repeat volta 2 { r1 } \alternative { { r1 r1 } { r1 } }");
// One set of brackets is enough for all staves
Has(CMajor, "4/4", "3 hook, 1 small 1, 1 small 2",
    @"\repeat volta 2 { r1 } \alternative { { r1 } { r1 } }",
    @"\repeat volta 2 { r1 } \alternative { { r1 } { r1 } }");
Draw("tempo over an ending", new OverReader("tempo quarter"), CMajor, "4/4", "over all",
    @"\repeat volta 2 { r1 } \alternative { { r1 } { \tempo 4 = 90 r1 } }");

// The clef is before the sign, and the key and time after it
Draw("clef and repeat", new LeftReader("small G clef", "repeat dot"), CMajor, "4/4",
    "farther left", @"r1 \repeat volta 2 { \clef treble r1 }");
Draw("repeat and key", new LeftReader("repeat dot", "sharp"), CMajor, "4/4",
    "farther left", @"r1 \repeat volta 2 { \key g \major r1 }");
Draw("repeat and time", new LeftReader("repeat dot", "digit 2"), CMajor, "4/4",
    "farther left", @"r1 \repeat volta 2 { \time 2/4 r2 }");
// One inside a bar does not make the accidentals of that bar new
Has(CMajor, "4/4", "1 sharp", @"fis2 \repeat volta 2 { fis2 }");

// Stems go up below the middle line, which is d, and down from it; a whole note has none
Has(CMajor, "4/4", "1 quarter stem up, 3 quarter stem down, 1 whole", "c4 d4 e4 f4 c1");

// Eighths in one beat are beamed as bare heads, and a lone one keeps its flag
Has(CMajor, "4/4", "1 beam, 2 head, 1 eighth stem down", "d8 d8 r4 r8 d8 r4");
// Sixteenths get a second beam, and a lone one a short one
Has(CMajor, "4/4", "2 beam", "d16 d16 d16 d16");
Has(CMajor, "4/4", "2 beam", "d8. d16");
// The short one is on the side that its sixteenth belongs to, which is where the beat is stronger
Draw("last sixteenth", new ShortBeamReader(), CMajor, "4/4", "before its stem", "d8. d16");
Draw("first sixteenth", new ShortBeamReader(), CMajor, "4/4", "after its stem", "d16 d8.");
Draw("on the beat", new ShortBeamReader(), CMajor, "6/8", "after its stem", "d8 d16 d8.");
Draw("before the beat", new ShortBeamReader(), CMajor, "6/8", "before its stem", "d8. d16 d8");
// Thirty-seconds have three beams and 64ths four, as far as their neighbors have them too
Has(CMajor, "4/4", "3 beam, 2 head", "d32 d32 r16 r8 r2.");
Has(CMajor, "4/4", "4 beam, 2 head", "d64 d64 r32 r16 r8 r2.");
Has(CMajor, "4/4", "4 beam", "d16 d64 d64 d32 d8 r2.");
// The short ones are on the side of the neighbor with more beams, even off the beat
Draw("before a sixteenth", new ShortBeamReader(), CMajor, "4/4", "after its stem",
    "d8 d32 d16. r2.");
Draw("after a sixteenth", new ShortBeamReader(), CMajor, "4/4", "before its stem",
    "d16. d32 d8 r2.");
// A note that starts and ends in equally weak places belongs with what is before it
Draw("off the beat", new ShortBeamReader(), CMajor, "4/4", "before its stem",
    "d64 d16 d32 d16 d64 r16 r2.");
// Stems are longer for more than two beams or flags, here also by the space inside the chord
Draw("beamed thirty-seconds", new LongestStemReader(), CMajor, "4/4", "4.25 spaces",
    "d32 d32 r16 r8 r2.");
Draw("beamed 64ths", new LongestStemReader(), CMajor, "4/4", "5 spaces", "d64 d64 r32 r16 r8 r2.");
Draw("chord of thirty-seconds", new LongestStemReader(), CMajor, "4/4", "5.25 spaces",
    "<b, d>32 r r16 r8 r2.");
Draw("chord of 64ths", new LongestStemReader(), CMajor, "4/4", "6 spaces",
    "<e g>64 r r32 r16 r8 r2.");
// A lone one has all of its flags in its glyph
Has(CMajor, "4/4", "1 thirty-second stem up, 2 thirty-second rest, 1 64th stem down, 1 64th rest",
    "c32 r r16 r8 e64 r r32 r16 r8 r2");
Has(CMajor, "4/4", "1 thirty-second flag up, 1 64th flag down",
    "<b, d>32 r r16 r8 <e g>64 r r32 r16 r8 r2");
// The flags of a chord are where those of a sixteenth would be, and reach past that by themselves
Draw("flags of thirty-seconds", new FlagReader("thirty-second flag up"), CMajor, "4/4",
    "3.5 spaces over the head", "<b, d>32 r r16 r8 r2.");
Draw("flags of 64ths", new FlagReader("64th flag up"), CMajor, "4/4",
    "3.5 spaces over the head", "<b, d>64 r r32 r16 r8 r2.");
// The dot of a rest is next to its highest hook
Draw("dot of a sixteenth rest", new RestDotReader("sixteenth rest"), CMajor, "4/4",
    "0.5 spaces up", "r16. d32 r8 r2.");
Draw("dot of a 64th rest", new RestDotReader("64th rest"), CMajor, "4/4",
    "1.5 spaces up", "r64. d32 d r2.");
// Four eighths that fill half a bar share a beam, and those that start on beat 2 one for each beat
Has(CMajor, "4/4", "2 beam", "d8 d8 d8 d8 d8 d8 d8 d8");
Has(CMajor, "2/4", "2 beam", "d8 d8 d8 d8");
Has(CMajor, "4/4", "2 beam", "d4 d8 d8 d8 d8 d4");
// Only plain eighths share it: one beam over beat 1, and two over beat 2
Has(CMajor, "4/4", "3 beam", "d8 d8 d16 d16 d8 r2");
Has(CMajor, "3/4", "1 beam", "d8 d8 d8 d8 d8 d8");

// Notes that start together are in one column
Draw("a2 over d4 d4", new ColumnReader(), CMajor, "4/4",
    "1 and 2 notes, first together: True, second: False", "a2", "d4 d4");

// The heads of a chord share one stem, which is a box, like the lines; its flag is a glyph
Has(CMajor, "4/4", "3 head, 0 quarter stem up, 0 quarter stem down", "<c e g>4 r4 r2");
Has(CMajor, "4/4", "2 head, 1 eighth flag up", "<b, d>8 r8 r4 r2");
Has(CMajor, "4/4", "2 head, 1 eighth flag down", "<e g>8 r8 r4 r2");
Has(CMajor, "4/4", "4 head, 1 beam, 0 eighth flag down", "<e g>8 <e g>8 r4 r2");
Has(CMajor, "4/4", "2 half head, 2 dot", "<e g>2. r4");
Has(CMajor, "4/4", "2 whole head", "<e g>1");
// Each note has its own accidental and its own tie
Has(DMajor, "4/4", "1 flat, 1 natural, 2 sharp", "<bes f a>1");
Has(CMajor, "4/4", "2 tie", "<c e>2~ <c e>2");
Has(CMajor, "4/4", "1 tie", "<c e>2~ <c g>2");
Has(CMajor, "4/4", "2 tie, 2 head, 2 half head", "r2. <c e>1 r4");
Draw("ties of a chord", new TieReader(), CMajor, "4/4", "down, up", "<c e>2~ <c e>2");

// Heads a step apart cannot be above each other: one of them is across the stem
Draw("a third", new HeadReader(), CMajor, "4/4", "below, same", "<c e>4 r4 r2");
Draw("a second, stem up", new HeadReader(), CMajor, "4/4", "below, right", "<b, c>4 r4 r2");
Draw("a second, stem down", new HeadReader(), CMajor, "4/4", "below, right", "<f g>4 r4 r2");
Draw("a cluster", new HeadReader(), CMajor, "4/4", "below, right; below, left", "<a, b, c>4 r4 r2");
// Accidentals close together are next to each other, and those far apart above each other
Draw("sharps a third apart", new SharpReader(), CMajor, "4/4", "apart", "<cis eis>4 r4 r2");
Draw("sharps an octave apart", new SharpReader(), CMajor, "4/4", "in line", "<cis cis'>4 r4 r2");

// A triplet has a 3: in a bracket of two lines with a hook each, unless it has its own beam
Has(CMajor, "4/4", "1 triplet, 1 beam", @"\tuplet 3/2 { d8 d d }");
Has(CMajor, "4/4", "1 triplet, 3 quarter stem down", @"\tuplet 3/2 { d4 d d } r2");
Has(CMajor, "4/4", "2 triplet", @"\tuplet 3/2 { d8 d d } \tuplet 3/2 { d8 d d } r2");
Has(CMajor, "4/4", "1 triplet", @"\tuplet 3/2 { d8 d d d d d } r2");
Has(CMajor, "4/4", "2 triplet", @"\tuplet 3/2 { d8 d d } r2.", @"\tuplet 3/2 { r8 r r } r2.");
const string Triplet = @"\tuplet 3/2 { ";
Draw("its own beam", new BracketReader(), CMajor, "4/4", "no bracket", Triplet + "d8 d d } r2.");
Draw("no beam", new BracketReader(), CMajor, "4/4", "bracket", Triplet + "d4 d d } r2");
Draw("a rest in it", new BracketReader(), CMajor, "4/4", "bracket", Triplet + "r8 d d } r2.");
Draw("a beam with another note", new BracketReader(), CMajor, "4/4", "bracket",
    Triplet + "d16 d d } d8 r2.");
// The 3 is where the stems are
Draw("a triplet, stems up", new TripletReader(), CMajor, "4/4", "above",
    Triplet + "a,4 a, a, } r2");
Draw("a triplet, stems down", new TripletReader(), CMajor, "4/4", "below", Triplet + "f4 f f } r2");
Draw("a triplet, beam up", new TripletReader(), CMajor, "4/4", "above",
    Triplet + "a,8 a, a, } r2.");

// A slur is one curve, however many notes it is over, and it is not a tie
Has(CMajor, "4/4", "1 slur, 0 tie", "d4( e f g)");
Has(CMajor, "4/4", "2 slur, 1 tie", "d4( e)( f~ f)");
// It goes on in the next line, here over the whole second one and into the third
Has(CMajor, "4/4", "2 slur", "d1 d1 d1 d1( d1)");
Has(CMajor, "4/4", "3 slur", "d1( d1 d1 d1 d1 d1 d1 d1 d1)");
// Over the notes, unless all of their stems go up; the note in the middle is in the way
Draw("slur, stems up", new SlurReader(), CMajor, "4/4", "below all 3", "b,4( g, b,) r");
Draw("slur, stems down", new SlurReader(), CMajor, "4/4", "above all 3", "f4( b f) r");
Draw("slur, both", new SlurReader(), CMajor, "4/4", "above all 3", "b,4( b b,) r");
Draw("slur over a beam", new SlurReader(), CMajor, "4/4", "above all 4", "f4( a,8 a, f4)");
// The highest place of a slanting one is not in its middle, and it is in the picture too
Draw("slanting slur", new SlurInPictureReader(), CMajor, "4/4", "inside", "f,4( e' d' c')");

// A dynamic is one glyph under its note, also when a stem, a slur or a 3 is there
Has(CMajor, "4/4", "1 p, 1 mf, 1 fff", @"d4\p d d\mf d\fff");
Draw("p under the staff", new UnderReader("p"), CMajor, "4/4", "under all", @"c4\p r r2");
Draw("p under a stem", new UnderReader("p"), CMajor, "4/4", "under all", @"d8\p r r4 r2");
Draw("p under a low note", new UnderReader("p"), CMajor, "4/4", "under all", @"c,4\p r r2");
Draw("p under a slur", new UnderReader("p"), CMajor, "4/4", "under all", @"g,4( a,\p g,) r");
Draw("p under a 3", new UnderReader("p"), CMajor, "4/4", "under all",
    Triplet + @"f4 f\p f } r2");
// A hairpin opens one way and closes the other, also when a dynamic or another one ends it
Draw("louder", new HairpinReader(), CMajor, "4/4", "opens", @"d4\< d d\! r");
Draw("softer", new HairpinReader(), CMajor, "4/4", "closes", @"d4\> d d\! r");
Draw("both", new HairpinReader(), CMajor, "4/4", "opens, closes", @"d4\p\< d d\> d\pp");
// Even between two sixteenths it is long enough to see
Draw("short", new HairpinReader(), CMajor, "4/4", "opens", @"d16\p\< d\f d8 d4 r2");
// It goes on in the next line, partly open, but not when it ends at the first note there
Draw("over a line break", new HairpinReader(), CMajor, "4/4", "opens, stays open, opens",
    @"d1\< d d d d d d d d d\!");
Draw("up to a line break", new HairpinReader(), CMajor, "4/4", "opens", @"d1\< d d d d\!");
// It ends where a rest begins, and letters are under the rest, whether or not it has dots
Draw("up to a rest", new RestReader(), CMajor, "4/4", "a hairpin ends at it", @"d4\< d r8\! d d4");
Draw("p under a rest", new RestReader(), CMajor, "4/4", "p is under it", @"r8\p d d4 d2");
Draw("p under a dotted rest", new RestReader(), CMajor, "4/4", "p is under it",
    @"r8.\p d16 d4 d2");
Draw("up to a p under a rest", new RestReader(), CMajor, "4/4", "p is under it",
    @"d4\< d r8\p d d4");
// Articulations are at the heads, where the stem is not
Draw("staccato, stem up", new NearReader("staccato below"), CMajor, "4/4",
    "3 steps below", "a,4-. r r2");
Draw("staccato, stem down", new NearReader("staccato above"), CMajor, "4/4",
    "2 steps above", "e4-. r r2");
Draw("staccato on a line", new NearReader("staccato above"), CMajor, "4/4",
    "3 steps above", "d4-. r r2");
// The dot is next to the head, whichever is written first
Draw("staccato and accent", new NearReader("staccato above", "accent above"), CMajor, "4/4",
    "2 steps above, outside", "e4->-. r r2");
Has(CMajor, "4/4", "2 accent above, 1 marcato below, 1 portato below", "e4-> f-> a,-^ a,-_");
Has(CMajor, "4/4", "1 tenuto above, 1 wedge below", "e4-- a,-! r2");
Draw("p under an accent", new UnderReader("p"), CMajor, "4/4", "under all", @"g,4\p-> r r2");
// A fermata is over all the others, whichever way the stem goes, also on a rest
Has(CMajor, "4/4", "2 fermata", @"c4\fermata r\fermata d2");
Draw("fermata", new OverReader("fermata"), CMajor, "4/4", "over all", @"c4\fermata r r2");
Draw("fermata on a rest", new OverReader("fermata"), CMajor, "4/4", "over all",
    @"r8\fermata d d4 r2");
Draw("fermata on a high note", new OverReader("fermata"), CMajor, "4/4", "over all",
    @"c'4\fermata r r2");
Draw("fermata and accent", new OverReader("fermata"), CMajor, "4/4", "over all",
    @"g4\fermata-> r r2");
Draw("fermata over a slur", new OverReader("fermata"), CMajor, "4/4", "over all",
    @"g4( a\fermata g) r");
Draw("fermata over a 3", new OverReader("fermata"), CMajor, "4/4", "over all",
    Triplet + @"c4 c\fermata c } r2");
Draw("fermata over a sharp", new OverReader("fermata"), CMajor, "4/4", "over all",
    @"cis'4\fermata r r2");
Draw("two fermatas", new OverReader("fermata"), CMajor, "4/4", "over all",
    @"d16 d\fermata d\fermata d\fermata d4 r2");
// A tempo mark is a note, a = of two lines, and a number, once over all of the staves
Has(CMajor, "4/4", "1 tempo quarter, 1 small 9, 1 small 0", @"\tempo 4 = 90 c4 d e f");
Has(CMajor, "4/4", "1 tempo eighth, 2 tempo dot, 1 small 1, 2 small 0",
    @"c4 \tempo 8.. = 100 d e f");
Has(CMajor, "4/4", "1 tempo thirty-second, 1 small 2, 2 small 0", @"\tempo 32 = 200 c1");
Has(CMajor, "4/4", "2 tempo quarter", @"\tempo 4 = 90 c2 d", @"\tempo 4 = 90 c4 \tempo 4 = 80 r2.");
Draw("tempo", new OverReader("tempo quarter"), CMajor, "4/4", "over all", @"c4 \tempo 4 = 90 d r2");
Draw("tempo over a high note", new OverReader("tempo quarter"), CMajor, "4/4", "over all",
    @"c4 \tempo 4 = 90 c' r2");
Draw("tempo over a fermata", new OverReader("tempo quarter"), CMajor, "4/4", "over all",
    @"c4 \tempo 4 = 90 c'\fermata r2");
Draw("tempos close together", new OverReader("tempo quarter"), CMajor, "4/4", "over all",
    @"c16 \tempo 4 = 90 d \tempo 4 = 80 e \tempo 4 = 70 f r2.");
// The third one starts after the short second one ends, but the long first one is still there
Draw("a long tempo and two short ones", new StackReader(), CMajor, "4/4", "3 heights",
    @"\tempo 16.. = 999 c16 \tempo 1 = 20 d e f \tempo 1 = 30 g4 r2");
Draw("tempo over a change of key", new OverReader("tempo quarter"), CMajor, "4/4", "over all",
    @"\tempo 4 = 90 r8 \key a \major r8 r4 r2");
Draw("tempo at the end of a line", new OverReader("tempo quarter"), CMajor, "4/4", "over all",
    @"r1 r1 r1 r2.. \tempo 4 = 90 r8 \key a \major r1");
// The first one is over the time signature, and the others where their notes start
Draw("first tempo", new LeftReader("tempo quarter", "common time"), CMajor, "4/4",
    "same place",
    @"\tempo 4 = 90 c4 r r2");
Draw("later tempo", new LeftReader("tempo quarter", "quarter stem down"), CMajor, "4/4",
    "same place", @"r2. \tempo 4 = 90 d4");
Draw("tempo of the lower staff", new LeftReader("tempo quarter", "quarter stem down"), CMajor,
    "4/4", "same place", "r1", @"r2. \tempo 4 = 90 d4");
Draw("staves with a tempo", new StaffDistanceReader(), CMajor, "4/4", "9 spaces",
    @"\tempo 4 = 90 d1", @"d2 \tempo 4 = 80 d2");
// Staves move apart to make room for what is between them
Draw("staves", new StaffDistanceReader(), CMajor, "4/4", "9 spaces", "d1", "d1");
Draw("staves with a p", new StaffDistanceReader(), CMajor, "4/4", "9 spaces", @"d1\p", "d1");
Draw("staves far apart", new StaffDistanceReader(), CMajor, "4/4", "more than 9 spaces",
    @"c,1\p", "a'1");

// Ties curve away from the stems
Draw("tie under stems up", new TieReader(), CMajor, "4/4", "down", "b,2~ b,2");
Draw("tie over stems down", new TieReader(), CMajor, "4/4", "up", "f2~ f2");
// Where the clef changes in between, the two stems may differ, and the first one decides
DrawIn(new string[] { "Treble" }, "tie from a stem up", new TieReader(), CMajor, "4/4", "down",
    @"c'2~ \clef bass c'2");
DrawIn(new string[] { "Bass" }, "tie from a stem down", new TieReader(), CMajor, "4/4", "up",
    @"c'2~ \clef treble c'2");

// A beamed group turns its stems by its farthest note: b, is two steps below the middle line,
// e one above it and g three
Draw("beam of b, and e", new BeamReader(), CMajor, "4/4", "above 2 heads", "b,8 e8");
Draw("beam of b, and g", new BeamReader(), CMajor, "4/4", "below 2 heads", "b,8 g8");

string[] crates = { "body/diana_gfx", "body/diana_glyph_spi", "body/diana_rastral_spi" };
const string Rust = """
    use diana_glyph_spi::{Bounds, GlyphSource, Outline};
    use diana_music::*;

    /// Every glyph is a small box whose path names its code point, so the SVG says what was drawn
    struct NamedBoxes;

    impl GlyphSource for NamedBoxes {
        fn outline(&self, character: char) -> Option<Outline> {
            Some(Outline {
                svg_path: format!("M0 0 H300 V250 H0 Z glyph-{:X}", character as u32),
                bounds: Bounds { x_min: 0.0, y_min: 0.0, x_max: 300.0, y_max: 250.0 },
            })
        }

        fn units_per_em(&self) -> f32 {
            1000.0
        }
    }

    /// A staff for each clef and its music
    fn svg(key: Key, meter: Meter, clefs: &[Clef], parts: &[&[Event]]) -> String {
        let staves = clefs.iter().zip(parts).map(|(clef, events)| Staff {
            clef: *clef,
            key,
            time: meter.time,
            pickup: meter.pickup,
            events: events.to_vec(),
        }).collect();
        let rastral = diana_rastral_spi::Rastral {
            staff_height_mm: 7.0,
            line_count: 5,
            line_thickness_mm: 0.15,
        };
        diana_gfx::Engraver::new(Box::new(NamedBoxes))
            .score(&rastral, &Score { staves })
            .expect("the score can be drawn")
            .svg
    }
    """;
string[] questions = new string[cases.Count];
for (int i = 0; i < questions.Length; i++) questions[i] = cases[i].Question;
string[] svgs = LunaMusic.Ask("drawing", crates, Rust, questions);
for (int i = 0; i < svgs.Length; i++)
{
    string actual = cases[i].Reader.Read(new Drawing(svgs[i]));
    Check.Equal(cases[i].Name, cases[i].Expected, actual);
}

return Check.Result();

void Signs(string notes, string expected)
{
    Draw("signs of " + notes, new SignReader(), CMajor, "4/4", expected, notes);
}

void Endings(string notes, string expected)
{
    Draw("endings of " + notes, new EndingReader(), CMajor, "4/4", expected, notes);
}

// How many there are of each thing named in expected
void Has(string key, string meter, string expected, params string[] parts)
{
    string name = key + " " + meter + " " + string.Join(" over ", parts);
    Draw(name, new CountReader(expected), key, meter, expected, parts);
}

// Where a clef puts itself, middle C, and seven sharps or flats
void Clef(string clef, string itself, string middleC, string sharps, string flats)
{
    string[] clefs = { clef };
    DrawIn(clefs, clef + " and c'", new StepReader(itself.Split(':')[0], "whole"), CMajor, "4/4",
        itself + ", whole: " + middleC, "c'1");
    DrawIn(clefs, clef + " sharps", new StepReader("sharp"), @"cis \major", "4/4",
        "sharp: " + sharps, "r1");
    DrawIn(clefs, clef + " flats", new StepReader("flat"), @"ces \major", "4/4",
        "flat: " + flats, "r1");
}

// What the reader sees in the drawing of these parts, each on its own staff;
// they are all drawn together at the end, in one Rust program
void Draw(
    string name, IDrawingReader reader, string key, string meter, string expected,
    params string[] parts)
{
    string[] clefs = new string[parts.Length];
    for (int i = 0; i < clefs.Length; i++) clefs[i] = "Bass";
    DrawIn(clefs, name, reader, key, meter, expected, parts);
}

// The same with a clef for each part, instead of the bass clef for all of them
void DrawIn(
    string[] clefs, string name, IDrawingReader reader, string key, string meter, string expected,
    params string[] parts)
{
    List<string> staves = new List<string>();
    foreach (string part in parts) staves.Add(LunaMusic.Part(part));
    string question = "svg(" + LunaMusic.Key(key) + ", " + LunaMusic.Meter(meter)
        + ", &[Clef::" + string.Join(", Clef::", clefs) + "], &["
        + string.Join(", ", staves) + "])";
    cases.Add(new DrawingCase(name, question, expected, reader));
}

/// <summary>Says in words what is in a drawing</summary>
interface IDrawingReader
{
    string Read(Drawing drawing);
}

/// <summary>Counts the things named in a text such as "1 tie, 2 sharp"</summary>
class CountReader : IDrawingReader
{
    readonly string counts;

    public CountReader(string counts)
    {
        this.counts = counts;
    }

    public string Read(Drawing drawing)
    {
        List<string> counted = new List<string>();
        foreach (string count in counts.Split(", "))
        {
            // What comes after the number, which may be more than one word
            string thing = count.Substring(count.IndexOf(' ') + 1);
            counted.Add(drawing.Count(thing) + " " + thing);
        }
        return string.Join(", ", counted);
    }
}

/// <summary>How many steps above the bottom line of the first staff the named glyphs are</summary>
class StepReader : IDrawingReader
{
    readonly string[] names;

    public StepReader(params string[] names)
    {
        this.names = names;
    }

    public string Read(Drawing drawing)
    {
        List<string> all = new List<string>();
        foreach (string name in names)
        {
            string steps = name + ":";
            foreach (Glyph glyph in drawing.Glyphs(name))
            {
                double step = glyph.Y / (Drawing.StaffSpace / 2);
                steps += " " + step.ToString(CultureInfo.InvariantCulture);
            }
            all.Add(steps);
        }
        return string.Join(", ", all);
    }
}

/// <summary>Whether a half note is right above the first or the second quarter</summary>
class ColumnReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> halves = drawing.Glyphs("half stem down");
        List<Glyph> quarters = drawing.Glyphs("quarter stem down");
        bool first = halves[0].X == quarters[0].X;
        bool second = halves[0].X == quarters[1].X;
        return halves.Count + " and " + quarters.Count + " notes, first together: " + first
            + ", second: " + second;
    }
}

/// <summary>Which way each tie curves</summary>
class TieReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<string> ways = new List<string>();
        foreach (Tie tie in drawing.Ties) ways.Add(Way(tie));
        return string.Join(", ", ways);
    }

    // Up is larger, as in a font
    static string Way(Tie tie)
    {
        if (tie.Control > tie.Start) return "up";
        if (tie.Control < tie.Start) return "down";
        return "straight";
    }
}

/// <summary>Where each head of a chord is from the one below it</summary>
class HeadReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> heads = drawing.Glyphs("head");
        List<string> places = new List<string>();
        for (int i = 1; i < heads.Count; i++) places.Add(Place(heads[i - 1], heads[i]));
        return string.Join("; ", places);
    }

    static string Place(Glyph lower, Glyph upper)
    {
        string height = lower.Y < upper.Y ? "below" : "not below";
        if (upper.X > lower.X) return height + ", right";
        if (upper.X < lower.X) return height + ", left";
        return height + ", same";
    }
}

/// <summary>Whether there is a bracket: its hooks are the only boxes as high as 0.7 staff spaces
/// </summary>
class BracketReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        return drawing.HasBoxOfHeight(0.7 * Drawing.StaffSpace) ? "bracket" : "no bracket";
    }
}

/// <summary>Where the 3 of a triplet is from its notes</summary>
class TripletReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double digit = drawing.Glyphs("triplet")[0].Y;
        foreach (string name in new string[] { "head", "quarter stem up", "quarter stem down" })
        {
            foreach (Glyph note in drawing.Glyphs(name)) return digit > note.Y ? "above" : "below";
        }
        return "no notes";
    }
}

/// <summary>On which side of the notes the slurs are, and how many notes they stay clear of
/// </summary>
class SlurReader : IDrawingReader
{
    static readonly string[] notes = { "head", "quarter stem up", "quarter stem down" };

    public string Read(Drawing drawing)
    {
        int above = 0;
        int below = 0;
        foreach (string name in notes)
        {
            foreach (Glyph note in drawing.Glyphs(name))
            {
                foreach (Slur slur in drawing.Slurs)
                {
                    // The middle of a note, which is 300 wide in the test's font
                    double x = note.X + 150;
                    if (x < slur.FromX - 1 || x > slur.ToX + 1) continue;
                    double distance = slur.HeightAt(x) - note.Y;
                    if (distance > Drawing.StaffSpace / 2) above++;
                    if (distance < -Drawing.StaffSpace / 2) below++;
                }
            }
        }
        if (below == 0) return "above all " + above;
        if (above == 0) return "below all " + below;
        return "above " + above + " and below " + below;
    }
}

/// <summary>Whether all of the first slur is inside the picture</summary>
class SlurInPictureReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        Slur slur = drawing.Slurs[0];
        double highest = 0;
        for (int i = 0; i <= 100; i++)
        {
            double x = slur.FromX + (slur.ToX - slur.FromX) * i / 100;
            highest = Math.Max(highest, slur.HeightAt(x));
        }
        // It is measured in 16 steps, so it may be out by less than the line is thick
        return highest < drawing.Top + 10 ? "inside" : "outside by " + (highest - drawing.Top);
    }
}

/// <summary>Whether a glyph is under everything else that is drawn at the same place, and under
/// the staff</summary>
class UnderReader : IDrawingReader
{
    static readonly string[] others =
    {
        "head", "quarter stem up", "quarter stem down", "eighth stem down", "triplet",
        "accent below"
    };

    readonly string name;

    public UnderReader(string name)
    {
        this.name = name;
    }

    public string Read(Drawing drawing)
    {
        Glyph glyph = drawing.Glyphs(name)[0];
        // Every glyph of the test's font is 300 wide and 250 high
        double top = glyph.Y + 250;
        if (top > 0) return "in the staff";
        foreach (string other in others)
        {
            foreach (Glyph one in drawing.Glyphs(other))
            {
                bool isOver = one.X < glyph.X + 300 && one.X + 300 > glyph.X;
                if (isOver && top > one.Y) return "not under the " + other;
            }
        }
        foreach (Slur slur in drawing.Slurs)
        {
            double x = glyph.X + 150;
            if (x > slur.FromX && x < slur.ToX && top > slur.HeightAt(x)) return "in the slur";
        }
        return "under all";
    }
}

/// <summary>Whether a glyph is over everything else that is drawn at the same place, and over
/// the staff</summary>
class OverReader : IDrawingReader
{
    static readonly string[] others =
    {
        "head", "quarter stem up", "quarter stem down", "triplet", "accent above", "sharp",
        "fermata", "repeat dot"
    };

    readonly string name;

    public OverReader(string name)
    {
        this.name = name;
    }

    public string Read(Drawing drawing)
    {
        foreach (Glyph glyph in drawing.Glyphs(name))
        {
            // Every glyph of the test's font is 300 wide and 250 high
            if (glyph.Y < 4 * Drawing.StaffSpace) return "in the staff";
            foreach (string other in others)
            {
                if (other == name) continue;
                foreach (Glyph one in drawing.Glyphs(other))
                {
                    bool isUnder = one.X < glyph.X + 300 && one.X + 300 > glyph.X;
                    // The Y of a note is the middle of its head, which is a space high
                    bool isNote = other.StartsWith("quarter") || other == "head";
                    double top = one.Y + (isNote ? Drawing.StaffSpace / 2 : 250);
                    if (isUnder && glyph.Y < top) return "not over the " + other;
                }
            }
            foreach (Glyph one in drawing.Glyphs(name))
            {
                bool isAbove = Math.Abs(one.Y - glyph.Y) >= 250;
                if (one != glyph && !isAbove && Math.Abs(one.X - glyph.X) < 300) return "touching";
            }
            foreach (Slur slur in drawing.Slurs)
            {
                double x = glyph.X + 150;
                bool isUnder = x > slur.FromX && x < slur.ToX;
                if (isUnder && glyph.Y < slur.HeightAt(x)) return "in the slur";
            }
        }
        return "over all";
    }
}

/// <summary>Whether each hairpin opens or closes, and that there is enough of it to see</summary>
class HairpinReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<string> all = new List<string>();
        foreach (Hairpin hairpin in drawing.Hairpins)
        {
            string shape = "goes both ways";
            if (hairpin.FromOpen == 0) shape = "opens";
            else if (hairpin.ToOpen == 0) shape = "closes";
            else if (hairpin.ToOpen > hairpin.FromOpen) shape = "stays open";
            // The last part of one that opens starts a third open
            bool isLastPart = hairpin.FromOpen > 0 && hairpin.ToOpen > 2.5 * hairpin.FromOpen;
            if (isLastPart) shape = "opens";
            if (hairpin.ToX - hairpin.FromX < Drawing.StaffSpace) shape += " too soon";
            all.Add(shape);
        }
        return string.Join(", ", all);
    }
}

/// <summary>What is at the first eighth rest: a p, or else the end of a hairpin</summary>
class RestReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        Glyph rest = drawing.Glyphs("eighth rest")[0];
        // Every glyph of the test's font is 300 wide, so equal left sides are equal middles
        foreach (Glyph p in drawing.Glyphs("p"))
            return Math.Abs(p.X - rest.X) < 1 ? "p is under it" : "p is beside it";
        foreach (Hairpin hairpin in drawing.Hairpins)
            if (Math.Abs(hairpin.ToX - rest.X) < 1) return "a hairpin ends at it";
        return "nothing";
    }
}

/// <summary>How far each of some glyphs is from the only note, or that it is outside the staff
/// </summary>
class NearReader : IDrawingReader
{
    readonly string[] names;

    public NearReader(params string[] names)
    {
        this.names = names;
    }

    public string Read(Drawing drawing)
    {
        List<Glyph> notes = drawing.Glyphs("quarter stem up");
        notes.AddRange(drawing.Glyphs("quarter stem down"));
        List<string> all = new List<string>();
        foreach (string name in names)
        {
            // Every glyph of the test's font is 250 high, so this is the middle of it
            double middle = drawing.Glyphs(name)[0].Y + 125;
            double steps = Math.Round((middle - notes[0].Y) / (Drawing.StaffSpace / 2));
            string side = steps > 0 ? "above" : "below";
            bool isOutside = middle < 0 || middle > 4 * Drawing.StaffSpace;
            bool isFar = isOutside && Math.Abs(steps) > 3;
            all.Add(isFar ? "outside" : Math.Abs(steps) + " steps " + side);
        }
        return string.Join(", ", all);
    }
}

/// <summary>How many different heights the whole notes of the tempo marks and the sixteenths have
/// </summary>
class StackReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> notes = drawing.Glyphs("tempo whole");
        notes.AddRange(drawing.Glyphs("tempo sixteenth"));
        HashSet<double> heights = new HashSet<double>();
        foreach (Glyph note in notes) heights.Add(note.Y);
        return heights.Count + " heights";
    }
}

/// <summary>Whether the first two named glyphs start at the same place from left to right</summary>
class LeftReader : IDrawingReader
{
    readonly string name;
    readonly string other;

    public LeftReader(string name, string other)
    {
        this.name = name;
        this.other = other;
    }

    public string Read(Drawing drawing)
    {
        double distance = drawing.Glyphs(name)[0].X - drawing.Glyphs(other)[0].X;
        if (Math.Abs(distance) < 1) return "same place";
        return distance < 0 ? "farther left" : "farther right";
    }
}

/// <summary>How many barlines are to the right of the first glyph with this name</summary>
class BarlineReader : IDrawingReader
{
    readonly string name;

    public BarlineReader(string name)
    {
        this.name = name;
    }

    public string Read(Drawing drawing)
    {
        int after = 0;
        foreach (double x in drawing.Barlines)
        {
            if (x > drawing.Glyphs(name)[0].X) after++;
        }
        return "barlines after it: " + after;
    }
}

/// <summary>The barlines and repeat signs of one line of music, from left to right</summary>
class SignReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        SortedDictionary<double, string> parts = new SortedDictionary<double, string>();
        for (int i = 0; i < drawing.Barlines.Count; i++)
        {
            bool isThick = drawing.BarlineWidths[i] > Drawing.StaffSpace / 3;
            parts[drawing.Barlines[i]] = isThick ? "#" : "|";
        }
        // One of the two dots is above the other
        foreach (Glyph dot in drawing.Glyphs("repeat dot")) parts[dot.X] = ":";
        string signs = "";
        double last = double.NegativeInfinity;
        foreach (KeyValuePair<double, string> part in parts)
        {
            if (signs != "" && part.Key - last > 2 * Drawing.StaffSpace) signs += " ";
            signs += part.Value;
            last = part.Key;
        }
        return signs;
    }
}

/// <summary>The hooks and numbers over the endings of a repeat, from left to right</summary>
class EndingReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        SortedDictionary<double, string> parts = new SortedDictionary<double, string>();
        foreach (double hook in drawing.Hooks) parts[hook] = "[";
        for (int digit = 1; digit <= 4; digit++)
        {
            foreach (Glyph glyph in drawing.Glyphs("small " + digit)) parts[glyph.X] = digit + "";
        }
        foreach (Glyph dot in drawing.Glyphs("tempo dot")) parts[dot.X] = ".";
        string all = string.Join("", parts.Values);
        return all.Replace("[[", "[ [");
    }
}

/// <summary>How far two staves are apart, by their clefs</summary>
class StaffDistanceReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> clefs = drawing.Glyphs("F clef");
        double spaces = (clefs[0].Y - clefs[1].Y) / Drawing.StaffSpace;
        return spaces > 9.01 ? "more than 9 spaces" : Math.Round(spaces) + " spaces";
    }
}

/// <summary>Whether two sharps are above each other</summary>
class SharpReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> sharps = drawing.Glyphs("sharp");
        return sharps[0].X == sharps[1].X ? "in line" : "apart";
    }
}

/// <summary>On which side of the heads the first beam is</summary>
class BeamReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double beam = drawing.Beams[0];
        List<Glyph> heads = drawing.Glyphs("head");
        int over = 0;
        int under = 0;
        foreach (Glyph head in heads)
        {
            if (beam > head.Y) over++;
            if (beam < head.Y) under++;
        }
        string side = "among";
        if (over == heads.Count) side = "above";
        else if (under == heads.Count) side = "below";
        return side + " " + heads.Count + " heads";
    }
}

/// <summary>Where the short second beam is that a lone sixteenth has; it is drawn last</summary>
class ShortBeamReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double from = drawing.BeamStarts[drawing.BeamStarts.Count - 1];
        double to = drawing.BeamEnds[drawing.BeamEnds.Count - 1];
        // Stems are upright boxes as well, and each is where its left edge is
        foreach (double stem in drawing.Barlines)
        {
            if (Math.Abs(from - stem) < 1) return "after its stem";
            if (to > stem && to - stem < Drawing.StaffSpace / 4) return "before its stem";
        }
        return "at no stem";
    }
}

/// <summary>How long the longest upright box is: a stem, when it is longer than a barline</summary>
class LongestStemReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        return Drawing.Spaces(drawing.LongestBox()) + " spaces";
    }
}

/// <summary>How far a flag is over the highest head, counted from where the stem starts beside
/// that head</summary>
class FlagReader : IDrawingReader
{
    const double StemFromHead = 0.17 * Drawing.StaffSpace;

    readonly string flag;

    public FlagReader(string flag)
    {
        this.flag = flag;
    }

    public string Read(Drawing drawing)
    {
        List<Glyph> heads = drawing.Glyphs("head");
        double stem = drawing.Glyphs(flag)[0].Y - heads[heads.Count - 1].Y - StemFromHead;
        return Drawing.Spaces(stem) + " spaces over the head";
    }
}

/// <summary>How far the dot of a rest is over the middle of the staff, where the rest is</summary>
class RestDotReader : IDrawingReader
{
    readonly string rest;

    public RestDotReader(string rest)
    {
        this.rest = rest;
    }

    public string Read(Drawing drawing)
    {
        double up = drawing.Glyphs("dot")[0].Y - drawing.Glyphs(rest)[0].Y;
        return Drawing.Spaces(up) + " spaces up";
    }
}

/// <summary>Some music to draw, and what should be in the drawing</summary>
class DrawingCase
{
    public readonly string Name;
    public readonly string Question;
    public readonly string Expected;
    public readonly IDrawingReader Reader;

    public DrawingCase(string name, string question, string expected, IDrawingReader reader)
    {
        Name = name;
        Question = question;
        Expected = expected;
        Reader = reader;
    }
}

/// <summary>A glyph of the music font, and where it is drawn</summary>
class Glyph
{
    public readonly string Code;
    public readonly double X;
    public readonly double Y;

    public Glyph(string code, double x, double y)
    {
        Code = code;
        X = x;
        Y = y;
    }
}

/// <summary>The height a tie starts at, and the height it is pulled to</summary>
class Tie
{
    public readonly double Start;
    public readonly double Control;

    public Tie(double start, double control)
    {
        Start = start;
        Control = control;
    }
}

/// <summary>The outer edge of a slur: where it starts and ends, and the heights that it is pulled
/// to at one and at two thirds of the way</summary>
class Slur
{
    public readonly double FromX;
    public readonly double ToX;
    readonly double[] heights;

    public Slur(double fromX, double toX, double[] heights)
    {
        FromX = fromX;
        ToX = toX;
        this.heights = heights;
    }

    /// <summary>The usual formula for such a curve (a cubic Bézier curve)</summary>
    public double HeightAt(double x)
    {
        double t = (x - FromX) / (ToX - FromX);
        double s = 1 - t;
        return s * s * s * heights[0] + 3 * s * s * t * heights[1]
            + 3 * s * t * t * heights[2] + t * t * t * heights[3];
    }
}

/// <summary>Where a hairpin starts and ends, and how far its lines are apart there</summary>
class Hairpin
{
    public readonly double FromX;
    public readonly double ToX;
    public readonly double FromOpen;
    public readonly double ToOpen;

    public Hairpin(double fromX, double toX, double fromOpen, double toOpen)
    {
        FromX = fromX;
        ToX = toX;
        FromOpen = fromOpen;
        ToOpen = toOpen;
    }
}

/// <summary>What was drawn, read from the SVG</summary>
class Drawing
{
    static readonly Regex glyphPath =
        new Regex(@"<path transform=""translate\((\S+) (\S+)\)[^""]*"" [^>]*glyph-(\w+)");
    static readonly Regex tiePath = new Regex(@"<path d=""M \S+ (\S+) Q \S+ (\S+) ");
    static readonly Regex viewBox = new Regex(@"viewBox=""\S+ (\S+) ");
    static readonly Regex slurPath =
        new Regex(@"<path d=""M (\S+) (\S+) C \S+ (\S+) \S+ (\S+) (\S+) (\S+) C ");
    static readonly Regex hairpinPath = new Regex(
        @"<path fill=""none"" [^>]*d=""M (\S+) (\S+) L (\S+) (\S+) M \S+ (\S+) L \S+ ([^""]+)""");
    static readonly Regex beamPath = new Regex(@"<path d=""M (\S+) (\S+) L (\S+) ");

    static readonly Regex box = new Regex(@"<rect x=""(\S+)"" [^>]*width=""(\S+)"" height=""(\S+)""");

    readonly List<Glyph> glyphs = new List<Glyph>();
    readonly List<double> boxHeights = new List<double>();

    /// <summary>Between two staff lines, in the 1000 units per em of the test's font</summary>
    public const double StaffSpace = 250;

    public readonly List<Tie> Ties = new List<Tie>();
    public readonly List<Slur> Slurs = new List<Slur>();
    public readonly List<Hairpin> Hairpins = new List<Hairpin>();

    /// <summary>The upper edge of the picture; the SVG measures down, and the glyphs up</summary>
    public readonly double Top;

    /// <summary>Where the upright boxes are; beamed notes and chords have upright stems too, so
    /// these are the barlines only in music without them</summary>
    public readonly List<double> Barlines = new List<double>();
    public readonly List<double> BarlineWidths = new List<double>();

    /// <summary>Where the brackets over the endings of a repeat have a hook</summary>
    public readonly List<double> Hooks = new List<double>();

    /// <summary>The height each beam starts at</summary>
    public readonly List<double> Beams = new List<double>();

    /// <summary>From left to right, where each of them starts and ends</summary>
    public readonly List<double> BeamStarts = new List<double>();
    public readonly List<double> BeamEnds = new List<double>();

    public Drawing(string svg)
    {
        Top = -Number(viewBox.Match(svg), 1);
        foreach (Match match in glyphPath.Matches(svg))
        {
            glyphs.Add(new Glyph(match.Groups[3].Value, Number(match, 1), Number(match, 2)));
        }
        foreach (Match match in tiePath.Matches(svg))
        {
            Ties.Add(new Tie(Number(match, 1), Number(match, 2)));
        }
        foreach (Match match in slurPath.Matches(svg))
        {
            double[] heights =
            {
                Number(match, 2), Number(match, 3), Number(match, 4), Number(match, 6)
            };
            Slurs.Add(new Slur(Number(match, 1), Number(match, 5), heights));
        }
        foreach (Match match in hairpinPath.Matches(svg))
        {
            double fromOpen = Number(match, 2) - Number(match, 5);
            double toOpen = Number(match, 4) - Number(match, 6);
            Hairpins.Add(new Hairpin(Number(match, 1), Number(match, 3), fromOpen, toOpen));
        }
        foreach (Match match in box.Matches(svg))
        {
            boxHeights.Add(Number(match, 3));
            if (Math.Abs(Number(match, 3) - 2 * StaffSpace) < 0.01)
            {
                Hooks.Add(Number(match, 1));
                continue;
            }
            if (Number(match, 3) <= Number(match, 2)) continue;
            Barlines.Add(Number(match, 1));
            BarlineWidths.Add(Number(match, 2));
        }
        foreach (Match match in beamPath.Matches(svg))
        {
            BeamStarts.Add(Number(match, 1));
            Beams.Add(Number(match, 2));
            BeamEnds.Add(Number(match, 3));
        }
    }

    public List<Glyph> Glyphs(string name)
    {
        string code = Code(name);
        List<Glyph> found = new List<Glyph>();
        foreach (Glyph glyph in glyphs)
        {
            if (glyph.Code == code) found.Add(glyph);
        }
        return found;
    }

    public bool HasBoxOfHeight(double wanted)
    {
        foreach (double height in boxHeights)
        {
            if (Math.Abs(height - wanted) < 0.01) return true;
        }
        return false;
    }

    public double LongestBox()
    {
        double longest = 0;
        foreach (double height in boxHeights) longest = Math.Max(longest, height);
        return longest;
    }

    /// <summary>1062.5 -> 4.25, a height in staff spaces</summary>
    public static string Spaces(double height)
    {
        return (height / StaffSpace).ToString("0.##", CultureInfo.InvariantCulture);
    }

    public int Count(string thing)
    {
        if (thing == "tie") return Ties.Count;
        if (thing == "slur") return Slurs.Count;
        if (thing == "beam") return Beams.Count;
        if (thing == "barline") return Barlines.Count;
        if (thing == "hook") return Hooks.Count;
        return Glyphs(thing).Count;
    }

    /// <summary>The code points of the music font</summary>
    static string Code(string name)
    {
        switch (name)
        {
            case "G clef": return "E050";
            case "C clef": return "E05C";
            case "F clef": return "E062";
            case "small G clef": return "E07A";
            case "small C clef": return "E07B";
            case "small F clef": return "E07C";
            case "digit 1": return "E081";
            case "digit 2": return "E082";
            case "digit 4": return "E084";
            case "digit 8": return "E088";
            case "common time": return "E08A";
            case "cut time": return "E08B";
            case "head": return "E0A4";
            case "whole head": return "E0A2";
            case "half head": return "E0A3";
            case "eighth flag up": return "E240";
            case "eighth flag down": return "E241";
            case "thirty-second flag up": return "E244";
            case "64th flag up": return "E246";
            case "64th flag down": return "E247";
            case "whole": return "E1D2";
            case "half stem down": return "E1D4";
            case "quarter stem up": return "E1D5";
            case "quarter stem down": return "E1D6";
            case "eighth stem down": return "E1D8";
            case "thirty-second stem up": return "E1DB";
            case "64th stem down": return "E1DE";
            case "dot": return "E1E7";
            case "flat": return "E260";
            case "natural": return "E261";
            case "sharp": return "E262";
            case "double sharp": return "E263";
            case "double flat": return "E264";
            case "natural flat": return "E267";
            case "natural sharp": return "E268";
            case "eighth rest": return "E4E6";
            case "sixteenth rest": return "E4E7";
            case "thirty-second rest": return "E4E8";
            case "64th rest": return "E4E9";
            case "triplet": return "E883";
            case "small 0": return "E880";
            case "small 1": return "E881";
            case "small 2": return "E882";
            case "small 3": return "E883";
            case "small 4": return "E884";
            case "small 9": return "E889";
            case "tempo quarter": return "ECA5";
            case "tempo whole": return "ECA2";
            case "tempo sixteenth": return "ECA9";
            case "tempo eighth": return "ECA7";
            case "tempo thirty-second": return "ECAB";
            case "tempo dot": return "ECB7";
            case "accent above": return "E4A0";
            case "accent below": return "E4A1";
            case "staccato above": return "E4A2";
            case "staccato below": return "E4A3";
            case "tenuto above": return "E4A4";
            case "wedge below": return "E4A7";
            case "marcato below": return "E4AD";
            case "portato below": return "E4B3";
            case "fermata": return "E4C0";
            case "repeat dot": return "E044";
            case "p": return "E520";
            case "mf": return "E52D";
            case "fff": return "E530";
            default: throw new ArgumentException("no glyph " + name);
        }
    }

    static double Number(Match match, int group)
    {
        // With a decimal point, whatever country the computer is set to
        return double.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture);
    }
}
