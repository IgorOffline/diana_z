#:include common/LunaMusic.cs

// What is in the picture of some music, and where

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

const string CMajor = @"c \major";
const string DMajor = @"d \major";
List<DrawingCase> cases = new List<DrawingCase>();
List<WindowCase> windows = new List<WindowCase>();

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
// The second half starts a line, so its accidental is written again, and so is the next one, as
// it is after any tie from the bar before; one that is in the key needs none
Has(CMajor, "4/4", "2 sharp", @"fis1~ \break fis1");
Has(CMajor, "4/4", "4 sharp, 1 natural", @"fis1~ \break fis4 fis f fis");
Has(CMajor, "4/4", "2 sharp", "d1 d1 d1 fis1~ fis1");
Has(DMajor, "4/4", "4 sharp", @"fis1~ \break fis1");
Has(DMajor, "4/4", "4 sharp, 2 natural", @"f1~ \break f1");
Has(CMajor, "4/4", "1 sharp", @"fis1~ fis \break d");
Has(CMajor, "4/4", "2 sharp", @"fis1~ \break fis2~ fis");
Has(CMajor, "4/4", "2 sharp, 2 flat", @"<cis e bes>1~ \break q");
Draw("a sharp at a line start", new LeftReader("sharp", "whole"), CMajor, "4/4",
    "farther left", @"fis1~ \break fis1");
// The second half of the tie ends in front of that accidental
Draw("broken tie before a sharp", new OpenTieReader(), CMajor, "4/4", "after 0 up, after 0 up",
    @"r2 r4 fis4~ \break fis1");
Draw("broken ties before sharps", new OpenTieReader(), CMajor, "4/4",
    "after 2 down, after 0 down, after 2 up, after 0 up", @"r2 r4 <fis ais>4~ \break q1");
// The pedal is under everything else, and all of its signs in a line are equally low
Has(CMajor, "4/4", "2 pedal, 2 star", @"c4\sustainOn d e\sustainOff\sustainOn f\sustainOff");
Draw("pedal under a stem", new UnderReader("pedal"), CMajor, "4/4", "under all",
    @"d8\sustainOn r r4 r2");
Draw("pedal under a p", new HeightReader("pedal", "p"), CMajor, "4/4", "under",
    @"c4\p\sustainOn r r2");
Draw("pedal under words", new HeightReader("pedal", "letter a"), CMajor, "4/4", "under",
    @"c4_""a""\sustainOn r r2");
Draw("pedal and star", new HeightReader("pedal", "star"), CMajor, "4/4", "same height",
    @"c,,4\sustainOn r r c'\sustainOff");
Draw("star before a pedal", new LeftReader("star", "pedal"), CMajor, "4/4", "farther right",
    @"c4\sustainOn r c\sustainOff\sustainOn r");
// The words for the left pedal; where it goes up and down again it stays soft
Has(CMajor, "4/4", "1 letter u, 0 letter t", @"c4\unaCorda d e\treCorde\unaCorda f");
Has(CMajor, "4/4", "1 letter u, 1 letter t", @"c4\unaCorda d e f\treCorde");
Has(CMajor, "4/4", "2 letter u, 0 letter t", @"c4\unaCorda d e f\unaCorda");
Draw("una corda under a low note", new UnderReader("letter u"), CMajor, "4/4", "under all",
    @"d8\unaCorda r r4 r2");
Draw("una corda under a pedal", new HeightReader("letter u", "pedal"), CMajor, "4/4", "under",
    @"c4\sustainOn\unaCorda r r2");
Draw("una corda and tre corde", new HeightReader("letter t", "letter u"), CMajor, "4/4", "under",
    @"c4\unaCorda c\treCorde r2");
Draw("una corda and a later tre corde", new HeightReader("letter t", "letter u"), CMajor, "4/4",
    "same height", @"c1\unaCorda c c\treCorde");
// They do not move the notes
Draw("notes over una corda", new DistanceReader(), CMajor, "4/4", "2.7 spaces",
    @"d4\unaCorda d\treCorde r2");
Draw("tre corde at the end", new BarlineReader("letter e"), CMajor, "4/4",
    "barlines after it: 2", @"c4\unaCorda r r d\treCorde");
// The bracket for the middle pedal ends where the note starts at which the pedal goes up, and has a
// peak where it goes down again
Draw("Sost. Ped.", new PedalReader(), CMajor, "4/4", "S note line hook note note",
    @"d4\sostenutoOn d\sostenutoOff d r");
Draw("Sost. Ped. again", new PedalReader(), CMajor, "4/4",
    "S note note line peak note line hook note",
    @"d4\sostenutoOn d d\sostenutoOff\sostenutoOn d\sostenutoOff");
Draw("two Sost. Ped.", new PedalReader(), CMajor, "4/4",
    "S note line hook note S note line hook note",
    @"d4\sostenutoOn d\sostenutoOff d\sostenutoOn d\sostenutoOff");
Draw("Sost. Ped. without an end", new PedalReader(), CMajor, "4/4", "note S note note line hook",
    @"d4 d d\sostenutoOn r");
Draw("Sost. Ped. twice", new PedalReader(), CMajor, "4/4", "S note S note line hook",
    @"d4\sostenutoOn r d\sostenutoOn r");
Draw("Sost. Ped. under a pedal", new HeightReader("letter S", "pedal"), CMajor, "4/4", "under",
    @"c4\sustainOn\sostenutoOn r r2");
Draw("Sost. Ped. under una corda", new HeightReader("letter S", "letter u"), CMajor, "4/4",
    "under", @"c4\unaCorda\sostenutoOn r r2");
// It goes on in the next line, but has its words only once
Has(CMajor, "4/4", "1 letter S, 2 pedal line, 1 octave hook",
    @"c1\sostenutoOn \break c\sostenutoOff c");
Has(CMajor, "4/4", "1 letter S, 3 pedal line, 1 octave hook",
    @"c1\sostenutoOn \break c \break c\sostenutoOff");
// A note across the barline is drawn as two tied notes
Has(CMajor, "4/4", "2 half stem down, 0 whole, 1 tie", "r2 f1 r2");

// With a ! or ? an accidental is drawn in any case, and it holds for the rest of the bar
Has(CMajor, "4/4", "3 sharp, 1 natural, 1 left parenthesis, 1 right parenthesis",
    "fis4 fis! fis? f!");
Has(DMajor, "4/4", "4 sharp, 1 natural, 0 left parenthesis", "fis!4 f fis r");
// Also on a tied note, and then what comes after it needs none
Has(CMajor, "4/4", "2 sharp", "fis1~ fis!4 fis r2");
Has(CMajor, "4/4", "2 natural, 0 sharp", "<c e! g>4 q <c? e> r");
Has(CMajor, "4/4", "1 natural sharp, 1 left parenthesis", "fisis4 fis? r2");
Has(CMajor, "4/4", "2 sharp, 2 left parenthesis", @"\grace fis?8 fis?4 fis r2");
Draw("a parenthesis before", new LeftReader("left parenthesis", "natural"), CMajor, "4/4",
    "farther left", "c?1");
Draw("a parenthesis after", new LeftReader("right parenthesis", "natural"), CMajor, "4/4",
    "farther right", "c?1");
Draw("a parenthesis and its note", new LeftReader("right parenthesis", "whole"), CMajor, "4/4",
    "farther left", "c?1");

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
Clef("French", "G clef: 0", "-4", "6 3 7 4 1 5 2", "2 5 1 4 0 3 -1");
Clef("Soprano", "C clef: 0", "0", "3 0 4 1 5 2 6", "6 2 5 1 4 0 3");
Clef("Mezzo_Soprano", "C clef: 2", "2", "5 2 6 3 0 4 1", "1 4 0 3 6 2 5");
Clef("Alto", "C clef: 4", "4", "7 4 8 5 2 6 3", "3 6 2 5 1 4 0");
Clef("Tenor", "C clef: 6", "6", "2 6 3 7 4 8 5", "5 8 4 7 3 6 2");
Clef("Baritone", "C clef: 8", "8", "4 1 5 2 6 3 7", "0 3 -1 2 5 1 4");
Clef("F_Baritone", "F clef: 4", "8", "4 1 5 2 6 3 7", "0 3 -1 2 5 1 4");
Clef("Subbass", "F clef: 8", "12", "8 5 9 6 3 7 4", "4 7 3 6 2 5 1");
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
// Past seven the first ones become double, and they are after the plain ones
DrawIn(new string[] { "Treble" }, "a key with a double sharp",
    new StepReader("sharp", "double sharp"), @"gis \major", "4/4",
    "sharp: 5 9 6 3 7 4, double sharp: 8", "r1");
DrawIn(new string[] { "Treble" }, "a key with a double flat",
    new StepReader("flat", "double flat"), @"fes \major", "4/4",
    "flat: 7 3 6 2 5 1, double flat: 4", "r1");
Draw("a double sharp and the plain ones", new LeftReader("sharp", "double sharp"),
    @"gis \major", "4/4", "farther left", "r1");
Has(@"cisis \major", "4/4", "14 double sharp, 0 sharp", "r1 r1 r1 r1 r1");
// A sharp that becomes double needs no natural before it, but a double one that becomes plain does
Has(@"cis \major", "4/4", "13 sharp, 1 double sharp, 0 natural", @"r1 \key gis \major r1");
Has(@"gis \major", "4/4", "13 sharp, 1 double sharp, 1 natural", @"r1 \key cis \major r1");
Has(@"gis \major", "4/4", "6 sharp, 1 double sharp, 1 double flat, 6 flat, 7 natural",
    @"r1 \key fes \major r1");
// Its notes have no accidentals, and those that are only sharp have a natural in front
Has(@"gis \major", "4/4", "1 double sharp, 1 natural sharp, 1 natural",
    "fisis4 fis f r");
// After a tie from the bar before it is not sure that f is double, so its sharp has no natural
Has(@"gis \major", "4/4", "7 sharp, 1 double sharp, 1 flat, 0 natural sharp",
    "fes1~ fes4 fis r2");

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
// A small number says how many octaves the notes are lower or higher than they look
Draw("clef with an 8", new StepReader("quarter stem down"), CMajor, "4/4",
    "quarter stem down: 5 5 5 5",
    @"\clef ""treble_8"" c'4 \clef ""treble^8"" c''' \clef ""treble_15"" c"
    + @" \clef ""treble^15"" c''''");
Has(CMajor, "4/4", "1 G clef, 1 clef 8, 1 small G clef, 1 clef 15",
    @"\clef ""treble_8"" r2 \clef ""treble^15"" r2");
Draw("8 under a clef", new HeightReader("clef 8", "G clef"), CMajor, "4/4", "under",
    @"\clef ""treble_8"" r1");
Draw("15 over a clef", new HeightReader("clef 15", "C clef"), CMajor, "4/4", "over",
    @"\clef ""alto^15"" r1");
Has(CMajor, "4/4", "1 small G clef, 1 clef 8", @"\clef treble r2 \clef ""treble_8"" r");
Has(CMajor, "4/4", "0 small G clef, 1 clef 8", @"\clef ""treble_8"" r2 \clef ""G_8"" r");
// The next line keeps away from it
Draw("mark under an 8", new HeightReader("clef 8", "letter A"), CMajor, "4/4", "over",
    @"\clef ""alto_8"" r1 \break \clef alto \mark \default r1");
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
// In several voices too only a beam that the music asks for goes on over a repeat sign
Has(CMajor, "4/4", "2 beam, 1 eighth stem up, 1 eighth stem down",
    @"<< { \repeat volta 2 { d'8 } d' d' d' r2 } \\ { d8 d d d r2 } >>");
Has(CMajor, "4/4", "2 beam, 0 eighth stem down",
    @"<< { \repeat volta 2 { d'8[ } d'] r4 r2 } \\ { d8[ d] r4 r2 } >>");
Has(CMajor, "4/4", "2 tie",
    @"<< { \repeat volta 2 { d'1~ } d' } \\ { d1~ d } >>",
    @"\repeat volta 2 { d1 } d");
Has(CMajor, "4/4", "1 sharp",
    @"<< { \repeat volta 2 { d'1 } d' } \\ { cis1~ cis } >>");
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
// Only numbers from where the music asks for them, in every staff, and signs again
Has(CMajor, "4/4", "0 common time, 2 digit 4", @"\numericTimeSignature r1");
Has(CMajor, "4/4", "1 common time, 0 digit 4", @"r1 \numericTimeSignature r1");
Has(CMajor, "4/4", "1 common time, 0 cut time, 2 digit 2",
    @"r2 \numericTimeSignature r2 \time 2/2 r1");
Has(CMajor, "4/4", "2 common time, 0 cut time, 4 digit 2",
    @"r1 \numericTimeSignature r1", @"r1 \time 2/2 r1");
Has(CMajor, "4/4", "0 common time, 4 digit 4, 2 cut time",
    @"\numericTimeSignature r1 \defaultTimeSignature r1", @"r1 \time 2/2 r1");
// The lower staff decides
Has(CMajor, "4/4", "0 common time", @"\defaultTimeSignature r1", @"\numericTimeSignature r1");
// Also at the end of a line, and at the start of the next one
Has(CMajor, "4/4", "1 common time, 0 cut time, 4 digit 2",
    @"r1 \break \numericTimeSignature \time 2/2 r1");
Has(CMajor, "4/4", "1 digit 2, 1 digit 4", @"\time 2/4 r2");
// The bars are as long as it says, so the note across the barline is cut there
Has(CMajor, "4/4", "1 tie, 4 barline", @"r1 \time 2/4 r4 d2 r4");
Has(CMajor, "4/4", "1 tie, 9 barline", "r1 r4 d2 r4", @"r1 \time 2/4 r1");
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
// Repeats that start or end together share one sign
Signs(@"r1 \repeat volta 2 { r1 \repeat volta 2 { r1 } r1 }", "#|: #|: :|# :|#");
Signs(@"r1 \repeat volta 2 { \repeat volta 2 { r1 } r1 } r1", "#|: :|# :|# |#");
Signs(@"r1 \repeat volta 2 { r1 \repeat volta 2 { r1 } } r1", "#|: #|: :|# |#");
Signs(@"\repeat volta 2 { \repeat volta 2 { r1 } } r1", ":|# |#");
Signs(@"\repeat volta 2 { \repeat volta 2 { r1 } \alternative { { r1 } { r1 } } } r1",
    "| :|# :|# |#");
Signs(@"\repeat volta 2 { r1 } \alternative { { r1 \repeat volta 2 { r1 } } { r1 } }",
    "| #|: :|# |#");
// A line has four bars: the start of a repeat is only at the start of a line, and the end only at
// the end of one
Has(CMajor, "4/4", "4 repeat dot, 2 F clef", @"r1 r1 r1 r1 \repeat volta 2 { r1 }");
Has(CMajor, "4/4", "2 repeat dot, 2 F clef", @"\repeat volta 2 { r1 r1 r1 r1 } r1");
Has(CMajor, "4/4", "6 repeat dot", @"\repeat volta 2 { r1 r1 r1 r1 } \repeat volta 2 { r1 }");
Draw("repeat at a new line", new LeftReader("digit 2", "repeat dot"), CMajor, "4/4",
    "farther left", @"\time 2/4 r2 r2 r2 r2 \repeat volta 2 { r2 }");
// Every staff has its dots
Has(CMajor, "4/4", "8 repeat dot", @"r1 \repeat volta 2 { r1 }", @"r1 \repeat volta 2 { r1 }");
// Barlines that the music asks for are in place of the usual ones, or inside a bar
Signs(@"r1 \bar ""||"" r2 \bar ""||"" r2 r1", "|| || | |#");
Signs(@"r1 \bar ""|."" r2 \bar ""|"" r2 r1 \bar ""||""", "|# | | ||");
Signs(@"r1 \bar "";"" r1", ": |#");
Signs(@"r2 \bar ""||""", "||");
// The first of two staves ends there, and the other one goes on
Has(CMajor, "4/4", "11 barline", @"r2 \bar ""||""", "r1 r1");
// Five dashes on one staff, four dots or one tick; with the usual two lines at the end
Has(CMajor, "4/4", "7 barline", @"r1 \bar ""!"" r1");
Has(CMajor, "4/4", "4 repeat dot, 2 barline", @"r1 \bar "";"" r1");
Has(CMajor, "4/4", "3 barline", @"r1 \bar ""'"" r1");
Has(CMajor, "4/4", "8 repeat dot", @"r1 \bar "";"" r1", "r1 r1");
// At the end of a line it is there and not at the start of the next one
Has(CMajor, "4/4", "7 barline, 2 F clef", @"r1 r1 r1 r1 \bar ""||"" r1");
// A beam stops there, in every staff, but not one set by hand
Has(CMajor, "4/4", "1 beam", "d8 d d d r2");
Has(CMajor, "4/4", "2 beam", @"d8 d \bar ""||"" d d r2");
Has(CMajor, "4/4", "2 beam", "d8 d d d r2", @"r4 \bar ""!"" r4 r2");
Has(CMajor, "4/4", "1 beam", @"d8[ d \bar ""||"" d d] r2");
// Accidentals hold until the end of the bar
Has(CMajor, "4/4", "1 sharp", @"fis2 \bar ""||"" fis2");
Draw("clef and own barline", new BarlineReader("small G clef"), CMajor, "4/4",
    "barlines after it: 4", @"r2 \bar ""||"" \clef treble r2");

// Endings have brackets with the passes they are for: [ is a hook on either side
Endings(@"\repeat volta 2 { r1 } \alternative { { r1 } { r1 } } r1", "[1.[ [2.");
Endings(@"\repeat volta 3 { r1 } \alternative { { r1 } { r1 } }", "[1.2.[ [3.");
Endings(@"\repeat volta 4 { r1 } \alternative { { r1 } { r1 } }", "[1.3.[ [4.");
Endings(@"\repeat volta 3 { r1 } \alternative { { r1 } { r1 } { r1 } }", "[1.[ [2.[ [3.");
Endings(@"r1 \repeat volta 2 { r1 } \alternative { { r1 } { r1 } }", "[1.[ [2.");
// The last one has a second hook only where a repeat around it goes back
Endings(@"\repeat volta 2 { \repeat volta 2 { r1 } \alternative { { r1 } { r1 } } } r1",
    "[1.[ [2.[");
Endings(@"\repeat volta 2 { \repeat volta 2 { r1 } \alternative { { r1 } { r1 } } r1 }",
    "[1.[ [2.");
// Endings inside an ending are under its bracket
Draw("endings in an ending", new HeightReader("small 3", "small 2"), CMajor, "4/4", "over",
    @"\repeat volta 4 { r1 } \alternative { { \repeat volta 2 { r1 } \alternative "
    + "{ { r1 } { r1 } } } { r1 } }");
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
// A beam set by hand goes over the rests under it, and so do the inner ones where a rest is as
// short as its neighbors
Has(CMajor, "4/4", "1 beam, 3 head, 1 eighth rest", "d8[ r d d] r2");
Has(CMajor, "4/4", "2 beam, 3 head, 1 sixteenth rest", "d16[ r d d] r4 r2");
Has(CMajor, "4/4", "3 beam, 2 head, 1 eighth rest", "d16[ r8 d16] r4 r2");
Has(CMajor, "4/4", "0 beam, 2 eighth stem down", @"d8\noBeam d r4 r2");
// A note that is cut stays under its beam
Has(CMajor, "4/4", "2 beam, 4 head", "r4. d16[ d8 d16] r4.");
Draw("after a rest", new ShortBeamReader(), CMajor, "4/4", "before its stem", "d8[ r16 d] r4 r2");
Draw("beam over a rest", new BeamReader(), CMajor, "4/4", "below 2 heads", "g8[ r g] r r2");
Draw("beam under a rest", new RestBeamReader(), CMajor, "4/4", "clear of the rest",
    "e'16[ r e' e'] r4 r2");
Draw("beam over a rest between low notes", new RestBeamReader(), CMajor, "4/4",
    "clear of the rest", "e,16[ r e, e,] r4 r2");
// Grace notes: a line through a flag, but not where there is a beam or neither of the two
Has(CMajor, "4/4", "1 head, 1 eighth flag up, 0 grace slash, 0 slur", @"\grace d8 e1");
Has(CMajor, "4/4", "1 head, 1 eighth flag up, 1 grace slash, 1 slur", @"\acciaccatura d8 e1");
Has(CMajor, "4/4", "2 head, 2 beam, 0 grace slash, 1 slur", @"\acciaccatura { d16 e } e1");
Has(CMajor, "4/4", "1 head, 0 eighth flag up, 0 grace slash", @"\slashedGrace d4 e1");
// Those that are short enough share a beam, up to a longer one or one with a \noBeam
Has(CMajor, "4/4", "5 head, 2 beam", @"\grace { d8 e d4 d8 e } e1");
Has(CMajor, "4/4", "3 head, 1 beam, 1 eighth flag up", @"\grace { d8 e d\noBeam } e1");
Has(CMajor, "4/4", "4 head, 2 beam", @"\grace { d8[ e] d[ e] } e1");
Has(CMajor, "4/4", "3 head, 1 dot", @"\grace { d8. e16 f8 } e1");
// Those at the end of a note are in front of what comes next, whatever other staves have there
Has(CMajor, "4/4", "2 head, 2 beam, 0 slur", @"\afterGrace d1 { e16 f }", "r4 r r r");
Has(CMajor, "4/4", "2 head, 1 sixteenth flag up, 1 eighth flag up",
    @"\afterGrace d2 { e16 } \grace f8 e2");
// Its own stem is one of the four
Draw("small notes and a barline", new BarlineReader("head"), CMajor, "4/4",
    "barlines after it: 4", @"\afterGrace d1 d8 r1");
Draw("small notes and a breath mark", new LeftReader("head", "breath"), CMajor, "4/4",
    "farther left", @"\afterGrace d2 e8 \breathe r2");
Draw("small notes and later ones of another staff", new LeftReader("head", "quarter stem down"),
    CMajor, "4/4", "farther left", @"\afterGrace d2 e8 r2", "r2 d4 d");
Draw("small notes and earlier ones of another staff", new LeftReader("head", "quarter stem down"),
    CMajor, "4/4", "farther right", @"\afterGrace d1 e8", "r2. d4");
Draw("small notes where nothing starts", new LeftReader("head", "half stem down"),
    CMajor, "4/4", "farther right", @"\afterGrace d2 e8", "r1");
// Slurs that start or end at them: one that starts there is below, or on the side of its voice, and
// the one to the next note goes to its head, also where the stem is
Has(CMajor, "4/4", "1 slur", @"\afterGrace d2( { e16 f) } g2");
Has(CMajor, "4/4", "2 slur", @"\afterGrace d2( { e16) f( } g2)");
Has(CMajor, "4/4", "2 slur", @"d4( \afterGrace d) { e16( f) } g2");
// The reader leaves out a small note that a slur ends at, as its middle is farther to the left
Draw("slur to small notes", new SlurReader("head"), CMajor, "4/4", "below all 1",
    @"\afterGrace b,2( { b,16 c) } d2");
Draw("slur up to small notes", new SlurReader("head"), CMajor, "4/4", "above all 1",
    @"\afterGrace f2( { b,16 c) } b,2");
Draw("slur from small notes", new SlurReader("head"), CMajor, "4/4", "below all 2",
    @"\slurUp \afterGrace f2 { e16( f } b,2)");
Draw("slur among small notes", new SlurReader("head"), CMajor, "4/4", "below all 1",
    @"\afterGrace f2 { e16( f) } f2");
Draw("slur from small notes of a voice", new SlurReader("head"), CMajor, "4/4", "above all 2",
    @"<< { \afterGrace f2 { e16( f } f2) } \\ { b,2 b, } >>");
Draw("slur to a stem that goes down", new SmallSlurReader("half stem down"), CMajor, "4/4",
    "ends beside the head", @"\afterGrace f2 { e16( f } f2)");
Draw("slur over a line break", new CountReader("2 slur"), CMajor, "4/4", "2 slur",
    @"\afterGrace f1 { e16( f } \break f1)");
// A beam goes on over them
Has(CMajor, "4/4", "1 beam, 5 head", @"d8 \afterGrace d { e8 } d d r2");
Has(CMajor, "4/4", "1 sharp, 0 natural", @"\afterGrace d2 fis8 fis2");
Has(CMajor, "4/4", "1 tie, 1 head", @"r2. \afterGrace d2 e8 r2.");
// Two voices share their columns
Has(CMajor, "4/4", "1 eighth flag up, 1 eighth flag down",
    @"<< { \afterGrace f2 g8 } \\ { \afterGrace d2 c8 } >> r2");
// An accidental of theirs holds for the notes after them
Has(CMajor, "4/4", "1 sharp, 0 natural", @"\grace fis8 fis1");
Has(CMajor, "4/4", "1 sharp, 1 natural", @"\grace fis8 f1");
Draw("grace note", new GraceReader(), CMajor, "4/4", "sharp, head, sharp, half stem down",
    @"\grace cis8 fis2 r");
// In two staves the notes after them still stand in one column
Draw("grace note in one staff", new GraceReader(), CMajor, "4/4",
    "head, half stem down and half stem down", @"\grace d8 f2 r", "f2 r");
Draw("slur over grace notes", new GraceSlurReader(), CMajor, "4/4", "over all",
    @"d2( \grace { d''16 e'' } d2)");
// Thirty-seconds have three beams, 64ths four and 128ths five, as far as their neighbors have them
// too
Has(CMajor, "4/4", "3 beam, 2 head", "d32 d32 r16 r8 r2.");
Has(CMajor, "4/4", "4 beam, 2 head", "d64 d64 r32 r16 r8 r2.");
Has(CMajor, "4/4", "4 beam", "d16 d64 d64 d32 d8 r2.");
Has(CMajor, "4/4", "5 beam, 2 head", "d128 d128 r64 r32 r16 r8 r2.");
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
Draw("beamed 128ths", new LongestStemReader(), CMajor, "4/4", "5.75 spaces",
    "d128 d128 r64 r32 r16 r8 r2.");
Draw("chord of thirty-seconds", new LongestStemReader(), CMajor, "4/4", "5.25 spaces",
    "<b, d>32 r r16 r8 r2.");
Draw("chord of 64ths", new LongestStemReader(), CMajor, "4/4", "6 spaces",
    "<e g>64 r r32 r16 r8 r2.");
// A lone one has all of its flags in its glyph
Has(CMajor, "4/4", "1 thirty-second stem up, 2 thirty-second rest, 1 64th stem down, 1 64th rest",
    "c32 r r16 r8 e64 r r32 r16 r8 r2");
Has(CMajor, "4/4", "1 thirty-second flag up, 1 64th flag down",
    "<b, d>32 r r16 r8 <e g>64 r r32 r16 r8 r2");
Has(CMajor, "4/4", "1 128th stem up, 1 128th stem down, 2 128th rest",
    "c128 r e128 r r32 r16 r8 r2.");
Has(CMajor, "4/4", "1 128th flag up, 1 128th flag down, 2 128th rest",
    "<b, d>128 r <e g>128 r r32 r16 r8 r2.");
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
Draw("dot of a 128th rest", new RestDotReader("128th rest"), CMajor, "4/4",
    "2.5 spaces up", "r128. d128. d128 r32 r16 r8 r2.");
// A double whole note has no stem, and one that is longer than its bar is cut like others
Has(CMajor, "4/2", "1 double whole, 1 double whole rest", @"d\breve r\breve");
Has(CMajor, "4/2", "2 double whole head", @"<d f>\breve");
Has(CMajor, "4/4", "2 whole, 0 double whole, 0 double whole rest, 2 whole rest",
    @"d\breve r\breve");
Draw("a double whole tremolo", new TremoloReader(), CMajor, "4/2", "above", @"a,\breve:16");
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
Has(CMajor, "4/4", "2 triplet", @"\tuplet 3/2 4 { d8 d d d d d } r2");
// One inside another has its own number and bracket, nearer to the notes; two equal ones with the
// same notes show it once
Has(CMajor, "4/4", "2 triplet, 1 beam", @"\tuplet 3/2 { d4 \tuplet 3/2 { d8 d d } d4 } r2");
Has(CMajor, "4/4", "1 triplet", @"\tuplet 3/2 { \tuplet 3/2 { d8 d d d d d d d d } } r2");
Has(CMajor, "4/4", "4 triplet",
    @"\tuplet 3/2 { \tuplet 3/2 { d4 d d } \tuplet 3/2 { d4 d d } \tuplet 3/2 { d4 d d } }");
Draw("quintuplet in a triplet", new HeightReader("tuplet 5", "triplet"), CMajor, "4/4", "over",
    @"\tuplet 3/2 { \tuplet 5/4 { d16 d d d d } d4 d } r2");
Draw("quintuplet in a triplet, stems up", new HeightReader("tuplet 5", "triplet"), CMajor, "4/4",
    "under", @"\tuplet 3/2 { \tuplet 5/4 { c,16 c, c, c, c, } c,4 c, } r2");
Draw("triplet in one beam with others", new BracketReader(), CMajor, "4/4", "bracket",
    @"\tuplet 3/2 { d8 d \tuplet 3/2 { d16 d d } } r2.");
Draw("bracket without room", new BracketReader(), CMajor, "4/4", "no bracket",
    @"\tuplet 3/2 { d4. } r2.");
const string Triplet = @"\tuplet 3/2 { ";
Draw("its own beam", new BracketReader(), CMajor, "4/4", "no bracket", Triplet + "d8 d d } r2.");
Draw("no beam", new BracketReader(), CMajor, "4/4", "bracket", Triplet + "d4 d d } r2");
Draw("a rest in it", new BracketReader(), CMajor, "4/4", "bracket", Triplet + "r8 d d } r2.");
Draw("a beam with another note", new BracketReader(), CMajor, "4/4", "bracket",
    Triplet + "d16 d d } d8 r2.");
// Other tuplets have their own number, of one digit or two, above or below the notes as well
Has(CMajor, "4/4", "1 tuplet 5, 0 triplet, 1 beam", @"\tuplet 5/4 { d8 d d d d } r2");
Has(CMajor, "4/4", "1 tuplet 7, 2 beam", @"\tuplet 7/4 { d16 d d d d d d } r2.");
Has(CMajor, "4/4", "1 tuplet 1, 1 tuplet 0, 4 beam",
    @"\tuplet 10/8 { d16 d d d d d d d d d } r2");
Draw("a quintuplet, its own beam", new BracketReader(), CMajor, "4/4", "no bracket",
    @"\tuplet 5/4 { d8 d d d d } r2");
Draw("a quintuplet, no beam", new BracketReader(), CMajor, "4/4", "bracket",
    @"\tuplet 5/4 { d4 d d d d }");
Draw("two digits", new TwoDigitReader(), CMajor, "4/4", "1 before 0, in line",
    @"\tuplet 10/8 { d16 d d d d d d d d d } r2");
// A tremolo has a line through the stem for each flag that its strokes would have and its note has
// not; a whole note has them where its stem would be
Has(CMajor, "4/4", "1 tremolo 2, 0 tremolo 1, 1 head", "d4:16 r r2");
Has(CMajor, "4/4", "1 tremolo 1, 2 head, 1 beam", "d8:16 d r4 r2");
Has(CMajor, "4/4", "1 tremolo 1, 0 tremolo 2", "<d f>8:16 r r4 r2");
Has(CMajor, "4/4", "1 tremolo 3", "d1:32");
Has(CMajor, "4/4", "1 tremolo 4", "d4:64 r r2");
// Both pieces of a note that is cut have theirs
Has(CMajor, "4/4", "2 tremolo 1", "d4. d4:16 d4.");
Draw("a tremolo, stem up", new TremoloReader(), CMajor, "4/4", "above", "a,4:16 r r2");
Draw("a tremolo, stem down", new TremoloReader(), CMajor, "4/4", "below", "f4:16 r r2");
Draw("a tremolo, beam up", new TremoloReader(), CMajor, "4/4", "above", "a,8:32 a, r4 r2");
Draw("a whole tremolo", new TremoloReader(), CMajor, "4/4", "above", "a,1:16");
Draw("a high whole tremolo", new TremoloReader(), CMajor, "4/4", "below", "f1:16");
// Where an s is there is no rest, only what else is at it; a cut one has none either
Has(CMajor, "4/4", "0 whole rest, 0 eighth rest, 2 quarter stem down", "d'4 s8 s8 d'4 s4 s1");
Has(CMajor, "4/4", "0 whole rest, 2 barline", @"s1\p");
Has(CMajor, "4/4", "1 fermata, 1 letter a, 0 quarter rest", @"s4\fermata s4^""a"" s2");
Has(CMajor, "4/4", "0 quarter rest, 0 whole rest", "s4 s1 s2.");
Has(CMajor, "4/4", "1 beam", "d8[ s d] s8 s2");
Has(CMajor, "4/4", "1 triplet", @"\tuplet 3/2 { d8 s d } s2.");
// A beam that the time signature makes ends there
Has(CMajor, "4/4", "1 beam", "d8 d s d s2");

// Each line starts with a clef: \break makes one shorter, and the next one has up to four bars
Has(CMajor, "4/4", "2 F clef", @"r1 \break r1 r1 r1 r1");
Has(CMajor, "4/4", "3 F clef", @"r1 \break r1 r1 r1 r1 r1");
Has(CMajor, "4/4", "3 F clef", @"r1 \break r1 r1 \break r1");
Has(CMajor, "4/4", "2 F clef", @"r1 r1 r1 r1 \break r1");
// At the end of the music it changes nothing
Has(CMajor, "4/4", "1 F clef", @"r1 r1 \break");
// It is for all staves, also for one that has ended or holds a note
Has(CMajor, "4/4", "4 F clef", @"r1 \break", "r1 r1");
Has(CMajor, "4/4", "4 F clef", @"r1 \break r1", "r2 d1 r2");

// \ottava 1 writes d' where d is without it; the bracket has a number at its left end and a hook
// at its right one
Has(CMajor, "4/4", "1 8, 1 octave hook", @"\ottava 1 c''4 d'' e'' f''");
Has(CMajor, "4/4", "1 8, 1 15, 1 22, 3 octave hook",
    @"\ottava 1 c''4 \ottava 2 d''' \ottava 0 e \ottava -3 f,,");
Has(CMajor, "4/4", "2 8, 2 octave hook", @"\ottava 1 c''4 d'' \ottava 1 e'' f''");
Has(CMajor, "4/4", "0 8, 0 octave hook", @"\ottava 0 c''4 d'' e'' f''");
Draw("8 over notes", new OttavaReader(), CMajor, "4/4", "over all, from note 1 to 2",
    @"\ottava 1 d''4 e'' \ottava 0 f g");
Draw("8 over other notes", new OttavaReader(), CMajor, "4/4", "over all, from note 2 to 4",
    @"d4 \ottava 1 e''4\fermata f''\trill g''");
Draw("8 under notes", new OttavaReader(), CMajor, "4/4", "under all, from note 2 to 3",
    @"d4 \ottava -1 e,\f d, \ottava 0 g");
foreach (string moved in new string[] { @"\ottava 1 d'4", @"\ottava 2 d''4", @"\ottava 3 d'''4",
    @"\ottava -1 d,4", @"\ottava -2 d,,4", "d4" })
{
    Draw("height of " + moved, new HighReader(), CMajor, "4/4", "4 steps up", moved + " r2.");
}
// Grace notes are under it too
Draw("8 over a grace note", new LeftReader("8", "head"), CMajor, "4/4",
    "same place", @"d2 \ottava 1 \grace c''4 d''2");
// At a new line the number is there again, and the hook only at the end
Has(CMajor, "4/4", "2 8, 1 octave hook", @"\ottava 1 d'1 d' d' d' d'");
Has(CMajor, "4/4", "1 8, 1 octave hook", @"\ottava 1 d'1 d' d' d' \ottava 0 d");
// Each staff has its own
Has(CMajor, "4/4", "1 8, 1 octave hook", @"\ottava 1 d'1", "d1");

// A breath mark is between its note and what comes next, such as a barline or a small clef
Has(CMajor, "4/4", "3 breath", @"d4 \breathe e2. \breathe d1 \breathe");
Draw("breath and note", new LeftReader("breath", "sharp"), CMajor, "4/4", "farther left",
    @"d4 \breathe fis r2");
Draw("note and breath", new LeftReader("quarter stem down", "breath"), CMajor, "4/4",
    "farther left", @"d4 \breathe r4 r2");
Draw("breath and barline", new BarlineReader("breath"), CMajor, "4/4", "barlines after it: 3",
    @"r1 \breathe r1");
Draw("breath at the end", new BarlineReader("breath"), CMajor, "4/4", "barlines after it: 2",
    @"r1 r2 \breathe");
Draw("breath and clef", new LeftReader("breath", "small G clef"), CMajor, "4/4", "farther left",
    @"r1 \breathe \clef treble r1");
Draw("breath and clef in a bar", new LeftReader("breath", "small G clef"), CMajor, "4/4",
    "farther left", @"r2 \breathe \clef treble r2");
// Only its own staff has it, also where that one ends first
Has(CMajor, "4/4", "1 breath", @"r2 \breathe", "r1 r1");
Has(CMajor, "4/4", "2 breath", @"r4 \breathe r4 r2", @"r2 \breathe r2");
// A note that is cut has one, after its last piece, and one at the end of a line stays there
Has(CMajor, "4/4", "1 breath, 1 tie", @"r2 d1 \breathe r2");
Has(CMajor, "4/4", "1 breath, 2 F clef", @"r1 r1 r1 r1 \breathe r1");
// It ends a beam of its own staff, but not one set by hand
Has(CMajor, "4/4", "3 beam", @"d8 d \breathe d d r2", "d8 d d d r2");
Has(CMajor, "4/4", "1 beam", @"d8[ d \breathe d d] r2");
// A partial bar ends early, where accidentals end too, and notes are cut as in a pickup
Has(CMajor, "4/4", "5 barline", @"r1 \partial 4 r4 r1 r1");
Has(CMajor, "4/4", "2 sharp", @"r2 \partial 4 fis4 fis1");
Has(CMajor, "4/4", "1 half stem down, 0 tie",
    @"r1 \partial 2. d2. r1");
Has(CMajor, "4/4", "1 tie", @"r1 \partial 4 r4 r1", "r1 d1 r4");
// A cadenza is in no bars and has no beams, but for those that it asks for
Has(CMajor, "4/4", "3 barline", @"\cadenzaOn r1 r1 \cadenzaOff r1 r1");
Has(CMajor, "4/4", "4 barline", @"\cadenzaOn r1 \bar ""|"" r1 \cadenzaOff r1 r1");
Has(CMajor, "4/4", "1 beam", @"\cadenzaOn d8 d d[ d] \cadenzaOff r1");
// An accidental holds until its end, also after a barline of its own and in the next line
Has(CMajor, "4/4", "1 sharp, 1 natural", @"\cadenzaOn fis4 fis \bar ""|"" fis \cadenzaOff f1");
Has(CMajor, "4/4", "1 sharp, 2 F clef", @"\cadenzaOn fis4 \bar ""|"" \break fis \cadenzaOff r1");
// A long one goes on in the next line, after four of its barlines or where the music asks for it
Has(CMajor, "4/4", "2 F clef",
    @"\cadenzaOn r1 \bar ""|"" r1 \bar ""|"" r1 \bar ""|"" r1 \bar ""|"" r1");
Has(CMajor, "4/4", "2 F clef, 2 barline", @"\cadenzaOn r1 r1 \break r1 r1");
Has(CMajor, "4/4", "2 F clef", @"\cadenzaOn r1 \cadenzaOff \break r1");
// But not in the middle of a beam of another staff
Has(CMajor, "4/4", "2 F clef, 1 beam", @"\cadenzaOn r8 \break r8 \cadenzaOff r1", "d8[ d] r1");

// The two strokes of a caesura are in the same places, but do not end a beam
Has(CMajor, "4/4", "1 beam, 1 caesura, 0 breath", @"d8 d \caesura d d r2");
Draw("caesura and note", new LeftReader("caesura", "sharp"), CMajor, "4/4", "farther left",
    @"d4 \caesura fis r2");
Draw("caesura and barline", new BarlineReader("caesura"), CMajor, "4/4", "barlines after it: 3",
    @"r1 \caesura r1");
Has(CMajor, "4/4", "1 caesura, 1 tie", @"r2 d1 \caesura r2");
Has(CMajor, "4/4", "2 caesura", @"r2 \caesura r2", @"r1 \caesura");
// Two voices share it, but one of each kind are side by side
Has(CMajor, "4/4", "1 caesura", @"<< { f2 \caesura } \\ { d2 \caesura } >> r2");
Draw("caesura and breath", new LeftReader("breath", "caesura"), CMajor, "4/4", "farther left",
    @"<< { f2 \caesura } \\ { d2 \breathe } >> r2");

// An arpeggio goes from the lowest head to the highest one, and half a space past both
Has(CMajor, "4/4", "1 arpeggio", @"<c e g>4\arpeggio <c e g> r2");
Draw("arpeggio", new ArpeggioReader(), CMajor, "4/4", "3 high, 3 waves, clear",
    @"<c e g>4\arpeggio r2.");
Draw("wide arpeggio", new ArpeggioReader(), CMajor, "4/4", "8 high, 8 waves, clear",
    @"<c c''>4\arpeggio r2.");
// It is never shorter than a set length, also in front of a single note
Draw("arpeggio of one note", new ArpeggioReader(), CMajor, "4/4", "2 high, 2 waves, clear",
    @"c4\arpeggio r2.");
Draw("arpeggio and signs", new ArpeggioReader(), CMajor, "4/4", "4 high, 4 waves, clear",
    @"<cis eis gis b>4\arpeggio r2.");
// A head on the other side of the stem has no arpeggio through it
Draw("arpeggio of a step", new ArpeggioReader(), CMajor, "4/4", "2 high, 2 waves, clear",
    @"r2. <d' e'>4\arpeggio");
// A slide ends before it, and a cut chord has it once
Draw("arpeggio and slide", new ArpeggioReader(), CMajor, "4/4", "2 high, 2 waves, clear",
    @"r2. c16 d e\glissando <d f>\arpeggio");
Has(CMajor, "4/4", "1 arpeggio, 1 tie", @"r2 c1\arpeggio r2");

// Of two voices on one staff the first one has stems up, and the second one stems down, however
// high the notes are; rests make room for the other voice
Has(CMajor, "4/4", "2 quarter stem up, 2 quarter stem down", @"<< { f4 g } \\ { c, d, } >> r2");
Has(CMajor, "4/4", "1 eighth stem up, 1 eighth stem down", @"<< { f8 r r4 } \\ { c,8 r r4 } >> r2");
Steps("quarter rest", @"<< { r4 } \\ { c, } >> r4 r2", "8 4");
Steps("quarter rest", @"<< { f4 } \\ { r } >> r4 r2", "0 4");
Steps("quarter rest", @"<< { r4 } \\ { r } >> r4 r2", "8 0 4");
Draw("beams of two voices", new BeamsReader(), CMajor, "4/4", "2 beams, 1 over all heads",
    @"<< { b8 a } \\ { d c } >> r4 r2");
// Those set by hand are only for their own voice
Has(CMajor, "4/4", "3 beam", @"<< { f8[ f] f[ f] } \\ { d8 d d d } >> r2");
Has(CMajor, "4/4", "2 beam, 2 eighth stem down",
    @"<< { f8 f f f } \\ { d8\noBeam d[ d] d\noBeam } >> r2");
Draw("beam set by hand in the second voice", new BeamsReader(), CMajor, "4/4",
    "2 beams, 1 over all heads", @"<< { f8 f f f } \\ { d8[ r d d] } >> r2");
Draw("ties of two voices", new TieReader(), CMajor, "4/4", "up, down",
    @"<< { f2~ f } \\ { c~ c } >>");
// Notes that would touch are side by side, and those that are the same share a head;
// the first voice makes room when it is the lower one
Beside(@"<< { b4 } \\ { d } >> r r2", "same");
Beside(@"<< { d4 } \\ { d } >> r r2", "same");
Beside(@"<< { e4 } \\ { d } >> r r2", "second right");
Beside(@"<< { d4 } \\ { e } >> r r2", "second left");
Beside(@"<< { d4 } \\ { b } >> r r2", "second left");
// They share an accidental too, and what one voice says holds for the other one from then on
Has(CMajor, "4/4", "1 sharp", @"<< { fis4 } \\ { fis } >> r r2");
Has(CMajor, "4/4", "2 sharp", @"<< { fis4 } \\ { cis } >> r r2");
Has(CMajor, "4/4", "1 sharp, 1 natural", @"<< { fis4 f } \\ { c fis } >> r2");
Has(CMajor, "4/4", "1 sharp", @"<< { fis4 d } \\ { c fis } >> r2");
// The dots of the second voice are under its lines
Steps("dot", @"<< { a4. } \\ { d } >> r8 r2", "9 3");
Steps("dot", @"<< { g4. } \\ { c } >> r8 r2", "7 3");
// Dynamics are under both, and so is a pedal
Draw("p under two voices", new UnderReader("p"), CMajor, "4/4", "under all",
    @"d4\p << { a4 } \\ { c,, } >> r2");
Draw("slur over two voices", new CountReader("1 slur"), CMajor, "4/4", "1 slur",
    @"d4( << { a4 b } \\ { c,, d, } >> d)");
// A bar of two voices is cut, and a whole one can be a rest
Has(CMajor, "4/4", "2 tie", @"r2 << { a1 } \\ { c } >> r2");
Steps("whole rest", @"<< { a1 } \\ { R1 } >>", "0");
Has(CMajor, "4/4", "4 quarter stem up, 2 half stem down", @"<< { a4 a a a } \\ { c2 c } >>", "d1");
// Slurs and articulations are on the side of the stems of their voice, a slur around the others;
// a staccato is at the stem, so one of three is beside the end of the slur
Draw("slur of the first voice", new SlurReader("quarter stem up"), CMajor, "4/4", "above all 3",
    @"<< { f4( g a) } \\ { c, d, c, } >> r");
Draw("slur of the second voice", new SlurReader("quarter stem down"), CMajor, "4/4",
    "below all 3", @"<< { f4 g a } \\ { c,( d, c,) } >> r");
Draw("slurs of two voices", new SlurReader(), CMajor, "4/4", "above 4 and below 4",
    @"<< { f4( g) } \\ { c,( d,) } >> r2");
Draw("staccatos under a slur", new SlurReader("staccato above"), CMajor, "4/4", "above all 2",
    @"<< { f4-.( g-. a-.) } \\ { c, d, c, } >> r");
Draw("staccatos over a slur", new SlurReader("staccato below"), CMajor, "4/4", "below all 2",
    @"<< { f4 g a } \\ { c,-.( d,-. c,-.) } >> r");
Has(CMajor, "4/4", "1 accent above, 1 staccato above, 1 accent below, 1 marcato below",
    @"<< { f4-> g-. } \\ { c,-> d,-^ } >> r2");
Has(CMajor, "4/4", "1 accent below, 1 staccato above", @"<< { f4_> } \\ { c,^. } >> r r2");
Draw("slur of a voice over a line break", new CountReader("2 slur"), CMajor, "4/4", "2 slur",
    @"<< { f1 f f f f } \\ { c1 c c c( c) } >>");
// So are fermatas, ornaments and bow strokes, unless the music says otherwise
Has(CMajor, "4/4", "1 fermata, 1 fermata below, 1 up bow, 1 down bow below",
    @"<< { f4\fermata a\upbow } \\ { d4\fermata e\downbow } >> r2");
Has(CMajor, "4/4", "2 fermata, 0 fermata below",
    @"<< { f4\fermata a } \\ { d4 e^\fermata } >> r2");
Draw("trills of two voices", new AroundReader("trill"), CMajor, "4/4", "under all, over all",
    @"<< { f4\trill } \\ { d4\trill } >> r2.");
Draw("trills on one side", new AroundReader("trill"), CMajor, "4/4", "over all, over all",
    @"<< { f4\trill } \\ { d4^\trill } >> r2.");
// All fingers of a chord are on the side of its voice, from the lowest to the highest note
Draw("fingers of the first voice", new HeightReader("finger 2", "finger 1"), CMajor, "4/4",
    "over", @"<< { <f-1 a-2>4 } \\ { d4 } >> r2.");
Draw("fingers of the second voice", new HeightReader("finger 2", "finger 1"), CMajor, "4/4",
    "over", @"<< { f4 } \\ { <b,-1 d-2>4 } >> r2.");
Draw("low finger of the first voice", new AroundReader("finger 1"), CMajor, "4/4", "over all",
    @"<< { <f-1 a-2>4 } \\ { d4 } >> r2.");
Draw("high finger of the second voice", new AroundReader("finger 2"), CMajor, "4/4",
    "under all", @"<< { f4 } \\ { <b,-1 d-2>4 } >> r2.");

// The third voice has its stems up too, and stands to the right of the first two; the fourth one
// has them down, and stands to the left of all: half a head away, or more where they would touch
Has(CMajor, "4/4", "2 quarter stem up, 2 quarter stem down",
    @"<< { a4 } \\ { c, } \\ { f } \\ { e } >> r r2");
Heads(@"<< { a4 } \\ { c, } \\ { e } >> r r2", "0: -4 8, 0.5: 5");
Heads(@"<< { a4 } \\ { c, } \\ { g } >> r r2", "0: -4 8, 1: 7");
Heads(@"<< { a4 } \\ { c, } \\ { c' } >> r r2", "0: -4 8, 1: 10");
Heads(@"<< { a4 } \\ { c, } \\ { d, } >> r r2", "0: -4 8, 1: -3");
Heads(@"<< { a4 } \\ { c, } \\ { f } \\ { e } >> r r2", "0: 5, 0.5: -4 8, 1: 6");
Heads(@"<< { a4 } \\ { c, } \\ { f } \\ { d, } >> r r2", "0: -3, 1: -4 8, 1.5: 6");
Heads(@"<< { a4 } \\ { c, } \\ { s } \\ { e } >> r r2", "0: 5, 0.5: -4 8");
Heads(@"<< { <a c'>4 } \\ { <c, e,> } \\ { <e g> } \\ { <a, c> } >> r r2",
    "0: 1 3, 0.5: -4 -2 8 10, 1.5: 5 7");
// Without a note in the first voice, there is nothing that the third one makes room for
Heads(@"<< { s4 } \\ { c, } \\ { e } >> r r2", "0: -4 5");
Heads(@"<< { r4 } \\ { c, } \\ { e } >> r r2", "0: -4 5");
Heads(@"<< { s4 } \\ { s } \\ { a } \\ { c, } >> r r2", "0: -4 8");
// It can have its stems down
Heads(@"<< { a4 } \\ { c, } \\ { \stemDown e } >> r r2", "0: 5, 0.5: -4 8");
// Rests are beyond the stems that point to them, and over each other where all voices rest
Steps("quarter rest", @"<< { r4 } \\ { c, } \\ { f } >> r4 r2", "14 4");
Steps("quarter rest", @"<< { a4 } \\ { r } \\ { f } \\ { c } >> r4 r2", "-7 4");
Steps("quarter rest", @"<< { r4 } \\ { r } \\ { r } >> r4 r2", "10 0 8 4");
Steps("quarter rest", @"<< { r4 } \\ { r } \\ { r } \\ { r } >> r4 r2", "10 -2 8 0 4");
Steps("whole rest", @"<< { a1 } \\ { R1 } \\ { f1 } >>", "0");
// All voices share accidentals and have their dots one under the other
Has(CMajor, "4/4", "2 sharp", @"<< { cis'4 } \\ { fis, } \\ { fis, } \\ { fis, } >> r r2");
Has(CMajor, "4/4", "3 sharp, 1 natural",
    @"<< { cis'4 f } \\ { fis,, d, } \\ { fis a } >> r2");
Steps("dot", @"<< { a4. } \\ { c, } \\ { e } \\ { c } >> r8 r2", "9 -5 5 3");
Draw("beams of four voices", new BeamsReader(), CMajor, "4/4", "4 beams, 2 over all heads",
    @"<< { c'8 b } \\ { c, d, } \\ { c'8 b } \\ { c, d, } >> r4 r2");
Has(CMajor, "4/4", "1 accent above, 1 accent below, 1 staccato above, 1 staccato below",
    @"<< { a4-> } \\ { c,-> } \\ { f-. } \\ { c-. } >> r r2");
Draw("p under four voices", new UnderReader("p"), CMajor, "4/4", "under all",
    @"<< { a4 } \\ { c } \\ { f\p } \\ { c, } >> r r2");
Draw("trill of the third voice", new AroundReader("trill"), CMajor, "4/4", "over all",
    @"<< { a4 } \\ { c } \\ { f\trill } >> r r2");
Has(CMajor, "4/4", "2 tie", @"<< { a1 } \\ { c, } \\ { f2~ f } \\ { c~ c } >>");
Has(CMajor, "4/4", "4 slur",
    @"<< { a4( b) } \\ { c,( d,) } \\ { f( g) } \\ { c( d) } >> r2");
Has(CMajor, "4/4", "1 natural",
    @"<< { a1 } \\ { c, } \\ { f2 \key g \major g } >> \key c \major a1");
Graces(@"<< { \grace c'8 a4 } \\ { \grace e,8 c,4 } \\ { \grace a8 f4 } >> r r2", "-2 8 10");
Graces(@"<< { \grace c'8 a4 } \\ { \grace e,8 c,4 } \\ { \grace b8 f4 } >> r r2", "-2 10, 9");
Graces(@"<< { \grace b8 a4 } \\ { \grace e,8 c,4 } \\ { \grace c'8 f4 } >> r r2", "-2 9, 10");
Graces(@"<< { \grace g'8 a4 } \\ { \grace b8 c,4 } \\ { s } \\ { \grace c'8 e4 } >> r r2",
    "10, 9 14");

// The words of the second voice are beyond those of the first one
Draw("words over two voices", new HeightReader("letter b", "letter A"), CMajor, "4/4", "over",
    @"<< { f4^""A"" } \\ { d4^""b"" } >> r2.");
Draw("words under two voices", new HeightReader("letter b", "letter A"), CMajor, "4/4", "under",
    @"<< { f4_""A"" } \\ { d4_""b"" } >> r2.");
Draw("words under the second voice", new UnderReader("letter A"), CMajor, "4/4", "under all",
    @"<< { f4 } \\ { d4_""A"" } >> r2.");
Draw("tremolo of the first voice", new TremoloReader(), CMajor, "4/4", "above",
    @"<< { f4:16 } \\ { s4 } >> s2.");
Draw("tremolo of the second voice", new TremoloReader(), CMajor, "4/4", "below",
    @"<< { s4 } \\ { d4:16 } >> s2.");
// Arpeggios are one under the other in front of the accidentals of both voices, but side by side
// where they would touch
Draw("arpeggio of the first voice", new ArpeggioReader(), CMajor, "4/4",
    "2 high, 2 waves, clear", @"<< { <a cis'>4\arpeggio } \\ { <dis f> } >> r2.");
Arpeggios(@"<< { <a c'>4\arpeggio } \\ { <d f>\arpeggio } >> r2.", "same place");
Arpeggios(@"<< { <a cis'>4\arpeggio } \\ { <d f>\arpeggio } >> r2.", "same place");
Arpeggios(@"<< { <a c'>4\arpeggio } \\ { <d a>\arpeggio } >> r2.", "second left");
Arpeggios(@"<< { <d f>4\arpeggio } \\ { <e g>\arpeggio } >> r2.", "second left");

// All open ties of a voice curve to its side
Draw("open ties of the first voice", new OpenTieReader(), CMajor, "4/4", "after 2 up, after 2 up",
    @"<< { <f a>4\laissezVibrer } \\ { d4 } >> r2.");
Draw("open ties of the second voice", new OpenTieReader(), CMajor, "4/4",
    "after 2 down, after 2 down", @"<< { f4 } \\ { <b, d>4\laissezVibrer } >> r2.");
Draw("open tie to a voice", new OpenTieReader(), CMajor, "4/4", "after 0 down",
    @"r2. << { f4 } \\ { d4\repeatTie } >>");
Draw("slide of the first voice", new SlideReader(), CMajor, "4/4", "2 steps up, clear",
    @"<< { f4\glissando a } \\ { d d } >> r2");
Draw("slide of the second voice", new SlideReader(), CMajor, "4/4", "1 steps down, clear",
    @"<< { f4 f } \\ { d\glissando c } >> r2");
// They start and end clear of the other voice's heads
Draw("slide of a crossed first voice", new SlideReader(), CMajor, "4/4", "0 steps up, clear",
    @"<< { d4\glissando d } \\ { e e } >> r2");
Draw("slide of a crossed second voice", new SlideReader(), CMajor, "4/4", "0 steps up, clear",
    @"<< { d4 d } \\ { e\glissando e } >> r2");
Has(CMajor, "4/4", "2 slide", @"<< { f4\glissando g } \\ { d\glissando c } >> r2");

// A clef that one voice changes to is for both of them, and for what comes after them
Draw("clef of the second voice", new StepReader("quarter stem up", "quarter stem down"), CMajor,
    "4/4", "quarter stem up: 10 5, quarter stem down: 5 0",
    @"<< { c'4 c'' } \\ { e4 \clef treble e' } >> r2");
Draw("clef of the first voice", new StepReader("quarter stem up", "quarter stem down"), CMajor,
    "4/4", "quarter stem up: 10 5, quarter stem down: 5 0",
    @"<< { c'4 \clef treble c'' } \\ { e4 e' } >> r2");
Draw("clef at the end of the second voice", new StepReader("quarter stem down"), CMajor, "4/4",
    "quarter stem down: 5", @"<< { s2 } \\ { s2 \clef treble } >> c''4 r");
Draw("clef under a held note", new StepReader("half stem up", "quarter stem down"), CMajor, "4/4",
    "half stem up: 10, quarter stem down: 5 0",
    @"<< { c'2 } \\ { e4 \clef treble e' } >> r2");
Draw("clef of a voice in a pickup", new StepReader("quarter stem up"), CMajor,
    @"4/4 \partial 4", "quarter stem up: 5", @"<< { c''4 } \\ { \clef treble s4 } >> r1");
Has(CMajor, "4/4", "1 small G clef",
    @"<< { c'4 \clef treble c'' } \\ { e4 \clef treble e' } >> r2");

// Two voices share a breath mark, which ends only the beam of its own voice
Has(CMajor, "4/4", "1 breath", @"<< { f4 g } \\ { d4 \breathe c } >> r2");
Has(CMajor, "4/4", "1 breath", @"<< { f4 \breathe g } \\ { d4 \breathe c } >> r2");
Has(CMajor, "4/4", "1 breath", @"<< { f2 } \\ { d2 \breathe } >>", "r1 r1");
Has(CMajor, "4/4", "1 breath, 3 beam", @"<< { f8 f \breathe f f } \\ { c8 c c c } >> r2");

// The pedals are for both voices, and what the two do with one at the same time is one sign
Has(CMajor, "4/4", "1 pedal, 1 star",
    @"<< { f4\sustainOn g\sustainOff } \\ { d\sustainOn c\sustainOff } >> r2");
Has(CMajor, "4/4", "2 pedal, 2 star",
    @"<< { f4\sustainOn g\sustainOff } \\ { d c\sustainOn } >> r2\sustainOff");
Draw("pedal up and down between voices", new PedalSignsReader(), CMajor, "4/4",
    "pedal star pedal, clear", @"<< { f4 g\sustainOn } \\ { d\sustainOn c\sustainOff } >> r2");
Draw("pedal of the second voice", new UnderReader("pedal"), CMajor, "4/4", "under all",
    @"<< { f4 g } \\ { c,\sustainOn d } >> r2");
Has(CMajor, "4/4", "1 letter u, 1 letter t",
    @"<< { f2 } \\ { d4\unaCorda c } >> << { f2 } \\ { d4 c\treCorde } >>");
Has(CMajor, "4/4", "1 letter S", @"<< { f2 } \\ { d4 c\sostenutoOn } >> r2\sostenutoOff");

// A key or time that one voice changes to is for both of them, and for what comes after them
Has(CMajor, "4/4", "2 sharp", @"<< { fis'4 fis' } \\ { c \key g \major c } >> fis'4 r");
Has(CMajor, "4/4", "2 sharp", @"<< { fis'4 \key g \major fis' } \\ { c c } >> fis'4 r");
// One that is there twice is drawn twice
Has(CMajor, "4/4", "2 sharp",
    @"<< { fis'2 } \\ { \key g \major c4 c \key g \major } >> fis' r");
Has(CMajor, "4/4", "1 common time, 1 digit 3, 1 digit 4",
    @"<< { f1 f2. } \\ { d1 \time 3/4 d2. } >> d2.");
Has(CMajor, "4/4", "0 common time, 1 digit 3, 1 digit 4",
    @"<< { f2. } \\ { \time 3/4 d2. } >> d2.");

// An octave sign in one voice is one for both of them, and for what comes after them
Has(CMajor, "4/4", "1 8, 1 octave hook", @"<< { f'4 g' } \\ { c \ottava 1 d } >> e' f'");
Has(CMajor, "4/4", "1 8, 1 octave hook",
    @"<< { \ottava 1 f'4 g' } \\ { \ottava 1 c d } >> \ottava 0 e' f'");
Has(CMajor, "4/4", "1 8, 1 octave hook", @"<< { f'2 } \\ { c4 \ottava 1 d } >> \ottava 0 e'2");
Has(CMajor, "4/4", "2 8, 2 octave hook",
    @"<< { \ottava 1 f'4 g' } \\ { c \ottava 1 d } >> \ottava 0 e'2");
Has(CMajor, "4/4", "2 8, 1 octave hook", @"<< { f'1 f' f' f' f' } \\ { \ottava 1 d1 d d d d } >>");
Has(CMajor, "4/4", "1 8, 1 octave hook", @"<< { f'2 } \\ { d2 \ottava 1 } >> f'2");

// A barline or a new system in one voice is for both of them
Signs(@"<< { f'2 f' } \\ { d4 d \bar ""||"" d2 } >> r1", "|| | |#");
Signs(@"<< { f'2 } \\ { d4 \bar ""||"" d } >> r2 r1", "|| | |#");
Signs(@"<< { f'2 } \\ { d2 \bar ""||"" } >> r2 r1", "|| | |#");
Has(CMajor, "4/4", "2 F clef", @"<< { f'1 f' } \\ { d1 \break d } >>");
Has(CMajor, "4/4", "2 F clef", @"<< { f'1 } \\ { d1 \break } >> d1");
Has(CMajor, "4/4", "1 F clef", @"<< { f'1 } \\ { d1 } >> d1");

// The number and bracket of a tuplet are there too
Draw("triplet of the first voice", new TripletReader(), CMajor, "4/4", "above",
    @"<< { \tuplet 3/2 { f'4 f' f' } } \\ { s2 } >> r2");
Draw("triplet of the second voice", new TripletReader(), CMajor, "4/4", "below",
    @"<< { s2 } \\ { \tuplet 3/2 { a,4 a, a, } } >> r2");
Draw("triplet of rests", new HeightReader("quarter rest", "triplet"), CMajor, "4/4", "over",
    @"<< { s2 } \\ { \tuplet 3/2 { r4 r r } } >> d2");
Has(CMajor, "4/4", "2 triplet",
    @"<< { \tuplet 3/2 { f4 f f } } \\ { \tuplet 3/2 { d8 d d } d4 } >> r2");
// Voices inside a tuplet each show its number, but not a voice that has only a part of it; the
// numbers of all staves are counted together
Has(CMajor, "4/4", "6 triplet",
    @"\tuplet 3/2 { << { f'4 f' f' } \\ { a,4 a, a, } >> } r2",
    @"\tuplet 3/2 { << { f'4 f' f' } \\ { a,2. } >> } r2",
    @"\tuplet 3/2 { << { \tuplet 3/2 { f'8 f' f' } } \\ { a,4 } >> f' f' } r2");
Has(CMajor, "4/4", "2 triplet",
    @"\tuplet 3/2 { << { f'4 f' } \\ { a,4 a, } >> f' } r2",
    @"\tuplet 3/2 { f'4 << { f'4 } \\ { a,4 } \\ { d4 } >> f' } r2");
Has(CMajor, "4/4", "3 triplet",
    @"\tuplet 3/2 4 { f'8 << { f'8 f' f' f' f' } \\ { a,8 a, a, a, a, } >> } r2");
// It is on the side of the first voice, also when that starts later
Draw("triplet with two voices at its end", new TripletReader(), CMajor, "4/4", "above",
    @"\tuplet 3/2 { f'4 << { f'4 f' } \\ { a,4 a, } >> } r2");
// The stems of grace notes go the way of their voice
Has(CMajor, "4/4", "1 eighth flag up, 1 eighth flag down, 1 grace slash, 1 grace slash below",
    @"<< { \slashedGrace f8 e4 } \\ { \slashedGrace d8 c4 } >> r2.");
Draw("slur to a note of the first voice", new SlurReader(), CMajor, "4/4", "above all 2",
    @"<< { \appoggiatura f8 e4 } \\ { s4 } >> s2.");
Draw("slur to a note of the second voice", new SlurReader("head"), CMajor, "4/4", "below all 1",
    @"<< { s4 } \\ { \appoggiatura f8 e4 } >> s2.");
// Those that are as long before the notes they belong to stand in one column, unless their heads
// would touch; two at the same height share a head
Graces(@"<< { \grace a8 a4 } \\ { \grace { d16 e } d4 } >> r2.", "4 8, 5");
Graces(@"<< { \grace a16 a4 } \\ { \grace { d16 e } d4 } >> r2.", "4, 5 8");
Graces(@"<< { \grace d8 a4 } \\ { \grace d8 d4 } >> r2.", "4 4");
Graces(@"<< { \grace d8 a4 } \\ { \grace e8 d4 } >> r2.", "5, 4");
Graces(@"<< { \grace e8 a4 } \\ { \grace d8 d4 } >> r2.", "5, 4");
// They share an accidental too, which holds for the notes of both voices
Has(CMajor, "4/4", "1 sharp, 0 natural",
    @"<< { \grace cis'8 a4 } \\ { \grace cis'8 d4 } >> cis' r2");
Has(CMajor, "4/4", "1 sharp, 1 natural", @"<< { a4 } \\ { \grace cis8 d4 } >> c4 r2");

// The dynamics of the first voice are over those of the second one
Draw("dynamics of two voices", new HeightReader("p", "mf"), CMajor, "4/4", "over",
    @"<< { f4\p } \\ { c,\mf } >> r r2");
Draw("dynamic of the second voice", new UnderReader("mf"), CMajor, "4/4", "under all",
    @"<< { f4\p } \\ { c,\mf } >> r r2");
Draw("pedal under two voices", new UnderReader("pedal"), CMajor, "4/4", "under all",
    @"d4\sustainOn << { f4 } \\ { c,\mf } >> r2");
Draw("hairpins of two voices", new HairpinReader(), CMajor, "4/4", "opens, closes",
    @"<< { f4\< g a\! } \\ { c,\> d, c,\! } >> r");
Draw("hairpin of a voice over a line break", new HairpinReader(), CMajor, "4/4",
    "opens, opens", @"<< { f1 f f f f f f f f } \\ { c1\< c c c c c c c c\! } >>");

// A slide is a line from one head to the next, one for each note that both chords have
Has(CMajor, "4/4", "1 slide", @"d4\glissando e r2");
Has(CMajor, "4/4", "2 slide", @"<d f>4\glissando <e g b> r2");
Has(CMajor, "4/4", "1 slide", @"<d f>4\glissando e r2");
// A note that is cut slides from its last piece
Has(CMajor, "4/4", "1 slide", @"d2 d1\glissando e2");
Draw("a slide up", new SlideReader(), CMajor, "4/4", "2 steps up, clear", @"d4\glissando f r2");
Draw("a slide down", new SlideReader(), CMajor, "4/4", "7 steps down, clear",
    @"d'4\glissando d r2");
Draw("a level slide", new SlideReader(), CMajor, "4/4", "0 steps up, clear", @"d4\glissando d r2");
Draw("a slide in fast notes", new SlideReader(), CMajor, "4/4", "2 steps up, clear",
    @"d64\glissando f r32 r16 r8 r2.");
Draw("a slide to a sharp", new SlideReader(), CMajor, "4/4", "2 steps up, clear",
    @"d4..\glissando fis16 r2");
// The notes of chords go together as they are written, not by their heights
Draw("a crossing slide", new SlideReader(), CMajor, "4/4", "2 steps up, clear",
    @"<d g>4\glissando <f e> r2");
// At the end of a system it only starts
Draw("a slide to the next system", new SlideReader(), CMajor, "4/4", "1.5 steps up, clear",
    @"d1 d d d\glissando d'");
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
// One that ends right after a barline or repeat sign ends in front of it, whatever is there, but
// not when there are grace notes in between, and a barline during its last note does not matter
foreach (string notes in new[]
    {
        @"d2 d\< d1\!", @"d2 d\< d1\f", @"d2 d\< d1\> d\!", @"d2 d\< R1\!", @"d2 d\< r\! d",
        @"d2 d\< \key d \major d1\!", @"d2\< \bar ""||"" d\! d1", @"d1 d2 d\< \break d1\!",
        @"<< { d'1\< d'\! } \\ { e'1 e' } >>",
    })
    Draw("hairpin in " + notes, new HairpinEndReader(), CMajor, "4/4", "at a barline", notes);
Draw("hairpin up to a repeat sign", new HairpinEndReader(), CMajor, "4/4", "at a barline",
    @"d1 \repeat volta 2 { d2 d\< } \repeat volta 2 { d1\! }");
foreach (string notes in new[]
    {
        @"d2\< d\! d1", @"d2 d\< \grace e8 d1\!", @"<< { d'2.\< d'4\! } \\ { d2 \bar ""||"" d } >>",
    })
    Draw("hairpin in " + notes, new HairpinEndReader(), CMajor, "4/4", "at a note", notes);
// It goes on in the next line, partly open, but not when it ends at the first note there
Draw("over a line break", new HairpinReader(), CMajor, "4/4", "opens, stays open, opens",
    @"d1\< d d d d d d d d d\!");
Draw("up to a line break", new HairpinReader(), CMajor, "4/4", "opens", @"d1\< d d d d\!");
// A word in its place has dashes after it, up to its end, also in the next line; without room for
// one there is only the word
Draw("cresc.", new DashReader("letter c"), CMajor, "4/4", "2 words, dashes after them",
    @"c4\cresc d d d\!");
Draw("dim. and p", new DashReader("letter d", "p"), CMajor, "4/4",
    "1 words, dashes after them, up to p", @"d4\dim d d d\p");
Draw("short cresc.", new DashReader("letter c"), CMajor, "4/4", "2 words, no dashes",
    @"d16\cresc d\f d8 d4 r2");
// Only what ends it is moved away from it, so the notes over it are as far apart as without it
foreach (string notes in new[] { "d4 d d d", @"d4\decresc d d d\!" })
    Draw("distance in " + notes, new DistanceReader(), CMajor, "4/4", "2.7 spaces", notes);
Draw("p after dim.", new LeftReader("p", "letter ."), CMajor, "4/4", "farther right",
    @"d16\dim d\p d8 d4 r2");
Draw("cresc. before a barline", new BarlineReader("letter ."), CMajor, "4/4",
    "barlines after it: 1", @"d1 d d d2.. d8\decresc d1\!");
Draw("cresc. over a line break", new DashReader("letter d"), CMajor, "4/4",
    "1 words, dashes after them, dashes in front of them", @"d1\dim d d d d d d d d d\!");
Draw("cresc. up to a line break", new DashReader("letter d"), CMajor, "4/4",
    "1 words, dashes after them", @"d1\dim d d d d\!");
Draw("p and cresc.", new HeightReader("p", "letter m"), CMajor, "4/4", "same height",
    @"d4\p\dim d a,, d\!");
Draw("p before cresc.", new LeftReader("p", "letter d"), CMajor, "4/4", "farther left",
    @"d4\p\dim d d d\!");
Draw("cresc. under a low note", new HeightReader("letter m", "pedal"), CMajor, "4/4", "over",
    @"d4\dim\sustainOn d d d\!");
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
Draw("long fermatas", new OverReader("long fermata"), CMajor, "4/4", "over all",
    @"d16 d\verylongfermata d\verylongfermata d\verylongfermata d4 r2");
Draw("long fermata over a slur", new OverReader("long fermata"), CMajor, "4/4", "over all",
    @"g4( a\verylongfermata g) r");
// A bow stroke is over all of that, and over a fermata too
Has(CMajor, "4/4", "2 down bow, 1 up bow", @"c4\downbow g\upbow <c e>2\downbow");
string[] bows = { @"c4\downbow r r2", @"c'4\downbow r r2", @"g4\downbow-> r r2",
    @"g4\downbow( a g\downbow) r", @"g4( a\downbow g) r", @"c4\downbow\fermata r r2",
    @"c4 c16\fermata d\downbow e\fermata\downbow f\downbow r2", @"cis'4\downbow r r2",
    @"\repeat volta 2 { c'2\downbow d\downbow }", @"b,8 e\downbow r4 r2",
    Triplet + @"c4 c\downbow c } r2" };
foreach (string notes in bows)
{
    Draw("bow over " + notes, new OverReader("down bow"), CMajor, "4/4", "over all", notes);
}
Draw("tempo over a bow", new OverReader("tempo quarter"), CMajor, "4/4", "over all",
    @"c4 \tempo 4 = 90 c'\downbow r2");
// Most ornaments are under the fingers, as they are written, and a trill is over them
Fingers(@"c4\trill-1\turn\downbow\fermata r r2", "turn 1 trill fermata bow over");
Fingers(@"g4\turn\open-1 r r2", "turn open 1 over");
Fingers(@"g4\open\turn-1 r r2", "open turn 1 over");
Fingers(@"g4\flageolet\open-1 r r2", "open harmonic 1 over");
Fingers(@"<c-1 e-2>4\trill r r2", "2 trill over, 1 under");
// Those of fast notes have room side by side
Draw("mordents of sixteenths", new MordentReader(), CMajor, "4/4", "equally high",
    @"g16\mordent g\mordent g\mordent g\mordent r4 r2");
Draw("trill over a slur", new OverReader("trill"), CMajor, "4/4", "over all", @"g4( a\trill g) r");
// A longer slur is around the others, also when they start and end together, and the music may say
// its side
Draw("phrase over a slur", new SlurAroundReader(), CMajor, "4/4", "over 1", @"d4\( e( f) g\)");
Draw("phrase over two slurs", new SlurAroundReader(), CMajor, "4/4", "over 2",
    @"d4\(( e) f( g)\)");
Draw("phrase over a slur just as long", new SlurAroundReader(), CMajor, "4/4", "over 1",
    @"d4\(( e f g)\)");
Draw("side of a phrase", new SlurReader(), CMajor, "4/4", "above all 4", @"d4\( e f g\)");
Draw("phrase under notes", new SlurReader(), CMajor, "4/4", "below all 4", @"d4_\( e f g\)");
Draw("side of a phrase in a voice", new SlurReader("quarter stem down"), CMajor, "4/4",
    "below all 4", @"<< { d'4 e f g } \\ { d,4\( e f g\) } >>");
Draw("a slur of its own side", new SlurReader(), CMajor, "4/4", "above all 4",
    @"\slurDown d4\( e f g\)");
Draw("phrase over a line break", new CountReader("2 slur"), CMajor, "4/4", "2 slur",
    @"d1\( d d d d d d\)");
// A trill over several notes has a wavy line up to the last one, or to the barline before it; it
// starts again in the next line, but not when it ends at the first note there
Draw("trill line", new TrillLineReader(), CMajor, "4/4", "over 1 to 2",
    @"d4\startTrillSpan e f\stopTrillSpan g");
Draw("trill line under notes", new TrillLineReader(), CMajor, "4/4", "under 1 to 2",
    @"d4_\startTrillSpan e f\stopTrillSpan g");
Draw("two trill lines", new TrillLineReader(), CMajor, "4/4", "over 1 to 2, over 3 to 4",
    @"d4\startTrillSpan e f\stopTrillSpan\startTrillSpan g d1\stopTrillSpan");
Draw("trill line up to a barline", new BarlineReader("trill wave"), CMajor, "4/4",
    "barlines after it: 3", @"d1\startTrillSpan d\stopTrillSpan");
Draw("trill line up to a barline in a bar", new BarlineReader("trill wave"), CMajor, "4/4",
    "barlines after it: 4", @"d2\startTrillSpan \bar ""||"" d\stopTrillSpan");
Draw("trill lines of two voices", new TrillLineReader(), CMajor, "4/4", "under 2 to 6, over 2 to 6",
    @"<< { d'4\startTrillSpan e f g\stopTrillSpan }"
    + @" \\ { d,4\startTrillSpan e f g\stopTrillSpan } >>");
Draw("trill line over a line break", new CountReader("2 trill"), CMajor, "4/4", "2 trill",
    @"d1\startTrillSpan d d d d d d\stopTrillSpan");
Draw("trill line up to a line break", new CountReader("1 trill"), CMajor, "4/4", "1 trill",
    @"d1\startTrillSpan d d d d\stopTrillSpan");
Draw("fermata over a trill line", new HeightReader("fermata", "trill"), CMajor, "4/4", "over",
    @"d4\fermata\startTrillSpan e f\stopTrillSpan g");
Draw("trill line over a slur", new OverReader("trill"), CMajor, "4/4", "over all",
    @"g4( a\startTrillSpan g)\stopTrillSpan r");
// The title is over the middle of the music and the composer over its right end, over all else
const string BothWords = @"\header { title = ""Waltz"" composer = ""Anna"" }";
DrawScore("title and composer", new WordsReader(),
    "Waltz over the middle, Anna up to the right end", @"\new Staff { c'1 d' }", BothWords);
DrawScore("title and composer over words", new WordsReader(),
    "Waltz over the middle, Anna up to the right end, a somewhere",
    @"\new Staff { c'1^""a"" d' }", BothWords);
DrawScore("title", new WordsReader(), "Waltz over the middle", @"\new Staff { c'1 d' }",
    @"\header { title = ""Waltz"" }");
DrawScore("composer", new WordsReader(), "Anna up to the right end", @"\new Staff { c'1 d' }",
    @"\header { composer = ""Anna"" }");
DrawScore("composer wider than the music", new WordsReader(),
    "Annabellavonunduzubeispielhausen from the left end", @"\new Staff { c'1 }",
    @"\header { composer = ""Annabellavonunduzubeispielhausen"" }");
// Names are in front of the middle of their staves, the short ones from the second line on
const string Violin = @"\with { instrumentName = ""Violin"" shortInstrumentName = ""Vln"" } ";
const string Piano = @"\with { instrumentName = ""Piano"" shortInstrumentName = ""Pno"" } ";
DrawScore("name", new WordsReader(), "Violin at 2, 2 at -5.78, Vln at -9",
    @"\new Staff " + Violin + @"{ c'1 \break d' }");
DrawScore("name of a piano", new WordsReader(), "Piano at -2.5",
    @"\new PianoStaff " + Piano + @"<< \new Staff { c'1 } \new Staff { c'1 } >>");
DrawScore("names of all", new WordsReader(), "Violin at 2, Piano at -2.5",
    @"\new PianoStaff " + Piano + @"<< \new Staff " + Violin + @"{ c'1 } \new Staff { c'1 } >>");
// With three staves its name would be on that of the middle one
DrawScore("names next to each other", new WordsReader(), "Piano at -7, Violin at -7",
    @"\new PianoStaff " + Piano + @"<< \new Staff { c'1 } \new Staff " + Violin
    + @"{ c'1 } \new Staff { c'1 } >>");
// Every line but the first has the number of its first bar: a pickup does not count, and neither
// does a bar that the next ending cuts off
DrawScore("bar numbers", new WordsReader(), "5 at -5.78, 9 at -16.78",
    @"\new Staff { \repeat unfold 9 { c'1 } }");
DrawScore("bar numbers after a pickup", new WordsReader(), "5 at -5.78",
    @"\new Staff { \partial 4 c'4 \repeat unfold 5 { c'1 } }");
DrawScore("no bar number for the first bar", new WordsReader(), "",
    @"\new Staff { \partial 4 c'4 \break c'1 }");
DrawScore("bar numbers after endings", new WordsReader(), "3 at -5.78",
    @"\new Staff { \repeat volta 2 { c'1 } \alternative { { c'2 } { c'1 \break } } c'1 }");
// Unlike a pickup, a partial bar later on has a number
DrawScore("bar numbers after a partial bar", new WordsReader(), "3 at -5.78",
    @"\new Staff { c'1 \partial 4 c'4 \break c'1 }");
DrawScore("bar numbers after a \\partial in a bar", new WordsReader(), "2 at -5.78",
    @"\new Staff { c'2 \partial 4 c'4 \break c'1 }");
DrawScore("bar numbers after a cadenza", new WordsReader(), "3 at -5.78",
    @"\new Staff { c'1 \cadenzaOn c' \cadenzaOff c' \break c' }");
DrawScore("no bar number where a bar goes on", new WordsReader(), "",
    @"\new Staff { c'1 \cadenzaOn c' \break c' \cadenzaOff c' }");
DrawScore("bar numbers of two digits", new WordsReader(), "5 at -5.78, 9 at -16.78, 10 at -27.78",
    @"\new Staff { \repeat unfold 9 { c'1 } \break c'1 }");
DrawScore("one bar number for all staves", new WordsReader(), "2 at -14.78",
    @"\new Staff { c'1 \break c' } \new Staff { c'1 c' }");
// Words may have a dashed line up to a note; unlike with cresc., they are written again in the next
// line
const string Rit = @"\tweak bound-details.left.text ""rit."" \startTextSpan";
Draw("rit.", new DashReader("letter r"), CMajor, "4/4", "1 words, dashes after them",
    "d4" + Rit + @" d d d\stopTextSpan");
Draw("short rit.", new DashReader("letter r"), CMajor, "4/4", "1 words, no dashes",
    "d16" + Rit + @" d\stopTextSpan d8 d4 r2");
Draw("rit. over a line break", new DashReader("letter r"), CMajor, "4/4",
    "3 words, dashes after them", "d1" + Rit + @" d d d d d d d d d\stopTextSpan");
Draw("rit. over a trill line", new HeightReader("letter r", "trill"), CMajor, "4/4", "over",
    "d4" + Rit + @"\startTrillSpan d d d\stopTrillSpan\stopTextSpan");
Draw("words over rit.", new HeightReader("letter a", "letter r"), CMajor, "4/4", "over",
    "d4^\"a\"" + Rit + @" d d d\stopTextSpan");
Draw("rit. under p", new HeightReader("letter r", "p"), CMajor, "4/4", "under",
    @"d4\p_" + Rit + @" d d d\stopTextSpan");
Draw("rit. of the lower voice", new HeightReader("letter r", "quarter stem up"), CMajor, "4/4",
    "over", "<< { d'4 e f g } \\\\ { d,4" + Rit + @" d d d\stopTextSpan } >> r1");
// A rest for a whole bar is in the middle of it, and any other one is where it starts
const string InTheMiddle = "in the middle of bar 2";
Draw("R1", new BarRestReader(), CMajor, "4/4", InTheMiddle, "c1 R1 c1");
Draw("r1", new BarRestReader(), CMajor, "4/4", "left of the middle", "c1 r1 c1", "c1 c4 c c c c1");
Draw("R1 over half notes", new BarRestReader(), CMajor, "4/4", InTheMiddle,
    "c1 R1 c1", "c1 c2 c c1");
Draw("R1 before a clef", new BarRestReader(), CMajor, "4/4", "left of the middle",
    @"c1 R1 \clef treble c1", "c1 c4 c c c c1");
// What starts with its bar is at the start of it
Draw("p at R1", new LeftReader("p", "quarter stem up"), CMajor, "4/4", "same place",
    @"R1\p", "c4 c c c");
Draw("p at R1 over a sharp", new LeftReader("p", "quarter stem up"), CMajor, "4/4", "same place",
    @"R1\p", "cis4 c c c");
Draw("tempo at R1", new LeftReader("tempo quarter", "quarter stem up"), CMajor, "4/4",
    "same place", @"c1 \tempo 4 = 90 R1", "c1 c4 c c c");
Draw("fermata at R1", new LeftReader("fermata", "whole rest"), CMajor, "4/4", "same place",
    @"R1\fermata", "c4 c c c");
Draw("fermata over R1", new OverReader("fermata"), CMajor, "4/4", "over all", @"R1\fermata");
// Fingers are over the note, the first one nearest to it, whichever way the stem goes
Fingers("c4-1 r r2", "1 over");
Fingers("g4-3-1 r r2", "3 1 over");
Fingers("e'4-0 r r2", "0 over");
// In a chord the lower half of them is under it, and the lowest one is the farthest away
Fingers("<c-1 e-2>4 r r2", "2 over, 1 under");
Fingers("<c-1 e-2 g-3>4 r r2", "2 3 over, 1 under");
Fingers("<c-1 e-2 g-3 c'-4>4 r r2", "3 4 over, 2 1 under");
Fingers("<c'-4 e-2 g-3 c-1>4 r r2", "3 4 over, 2 1 under");
Fingers("<c e-2>4 r r2", "2 over");
// Those after a chord are over it, and nearer than those of its notes
Fingers("<c-1 e-2>4-3-4 r r2", "3 4 2 over, 1 under");
// They are under a fermata and a bow stroke, which are in this order, and over an articulation
Fingers(@"<c e-2>4\downbow-1\fermata r r2", "1 2 fermata bow over");
Draw("finger over an accent", new OverReader("finger 1"), CMajor, "4/4", "over all",
    "g4-1-> r r2");
Draw("finger over a slur", new OverReader("finger 1"), CMajor, "4/4", "over all",
    "g4( a-1 g) r");
Draw("finger over a stem", new OverReader("finger 1"), CMajor, "4/4", "over all", "c'8 b,-1 r4 r2");
Draw("p under a finger", new UnderReader("p"), CMajor, "4/4", "under all",
    @"<c-1 e-2>4\p r r2");
// With a ^ or _ a sign is on that side, whichever way the stem goes; some are upside down there
Has(CMajor, "4/4", "1 staccato above, 1 staccato below, 1 accent above, 1 accent below",
    "c4^. g_. c^> g_>");
Has(CMajor, "4/4", "0 fermata, 2 fermata below, 1 down bow below, 1 up bow below",
    @"c4_\fermata r_\fermata c_\downbow c_\upbow");
Fingers(@"c4_1_2 r r2", "1 2 under");
Fingers(@"c4_\trill_1_\turn^2 r r2", "2 over, turn 1 trill under");
Fingers("<c^1 e_2>4 r r2", "1 over, 2 under");
Fingers("<c_1 e_3>4 r r2", "3 1 under");
Fingers("<c^1 e^3>4 r r2", "1 3 over");
// The others are shared out as if these were not there
Fingers("<c-1 e^2 g-3>4 r r2", "2 3 over, 1 under");
foreach (string notes in new string[]
{
    "c4^> r r2", "c8^> c r4 r2", "<c e>4^> r r2", "c4^>( e g) r", "c'4^> r r2", "c'1^>"
})
{
    Draw("over " + notes, new OverReader("accent above"), CMajor, "4/4", "over all", notes);
}
foreach (string notes in new string[]
{
    "g4_> r r2", "g8_> g r4 r2", "<g b>4_> r r2", "c,4_> r r2", "c,1_>"
})
{
    Draw("under " + notes, new UnderReader("accent below"), CMajor, "4/4", "under all", notes);
}
Draw("fermata under", new UnderReader("fermata below"), CMajor, "4/4", "under all",
    @"c,4_\fermata r r2");
Draw("p under a fermata", new HeightReader("p", "fermata below"), CMajor, "4/4", "under",
    @"c4_\fermata\p r r2");
// A whole note has no stem, so a small dot fits into the staff on both sides of it
Draw("staccato over a whole note", new StepReader("staccato above", "whole"), CMajor, "4/4",
    "staccato above: 6, whole: 5", "e1^.");
Draw("staccato under a whole note", new StepReader("staccato below", "whole"), CMajor, "4/4",
    "staccato below: 0, whole: 4", "d1_.");
Draw("slur over stems up", new SlurReader(), CMajor, "4/4", "above all 3", "b,4^( g, b,) r");
Draw("slur under stems down", new SlurReader(), CMajor, "4/4", "below all 3", "f4_( b f) r");
// Its first note becomes two, and the slur starts at the first of them
Draw("slur over a cut note", new SlurReader(), CMajor, "4/4", "above all 3",
    "b,2. b,2^( b,2.)");
// Words are over or under everything at their notes, and start where those do
Has(CMajor, "4/4", "1 letter A, 1 letter b", @"c4^""A"" d_""b"" r2");
foreach (string notes in new string[]
{
    @"c4^""A"" r r2", @"c'4^""A"" r r2", @"c'4^""A""\fermata r r2",
    @"c'4^""A""\downbow-1\trill r r2",
    @"g4^""A""( a' g) r", @"cis'4^""A"" r r2", @"r4^""A"" r r2", @"\tuplet 3/2 { c8 c^""A"" c } r2."
})
{
    Draw("words over " + notes, new OverReader("letter A"), CMajor, "4/4", "over all", notes);
}
foreach (string notes in new string[]
{
    @"c4_""b"" r r2", @"c,4_""b"" r r2", @"c,4_""b""\ff r r2", @"c,4\<_""b"" d\! r2",
    @"<c,-1 e-2>4-""b"" r r2"
})
{
    Draw("words under " + notes, new UnderReader("letter b"), CMajor, "4/4", "under all", notes);
}
Draw("start of words", new LeftReader("letter A", "head"), CMajor, "4/4", "same place",
    @"r2. <c e>4^""A""");
// The first ones are the nearest, and those that would touch are at different heights
Draw("two words over a note", new HeightReader("letter A", "letter b"), CMajor, "4/4", "under",
    @"c4^""A""^""b"" r r2");
Draw("two words under a note", new HeightReader("letter A", "letter b"), CMajor, "4/4", "over",
    @"c4_""A""_""b"" r r2");
Draw("long words", new HeightReader("letter A", "letter b"), CMajor, "4/4", "under",
    @"c4^""A long one"" c^""b"" r2");
Draw("short words", new HeightReader("letter A", "letter b"), CMajor, "4/4", "same height",
    @"c4^""A"" c^""b"" r2");
// There is room under long words that start over a high note
Draw("words under long ones", new HeightReader("letter A", "letter b"), CMajor, "4/4", "over",
    @"c''4^""A long one"" c,^""b"" r2");
Draw("tempo over words", new HeightReader("letter A", "tempo quarter"), CMajor, "4/4", "under",
    @"r4 \tempo 4 = 90 c^""A"" r2");
Draw("staves apart for words", new StaffDistanceReader(), CMajor, "4/4", "more than 9 spaces",
    @"c,1_""b""_""b""", @"a'1^""b""");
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
// A rehearsal mark is over everything, once for all staves, and in the middle of its barline
Has(CMajor, "4/4", "1 letter A, 1 letter B", @"\mark \default d1 \mark \default d",
    @"d1 \mark 2 d");
DrawIn(new string[] { "Treble" }, "mark over a key", new OverReader("letter A"), @"a \major",
    "4/4", "over all", @"\mark \default r1");
foreach (string notes in new[]
    {
        @"c4 \mark \default d r2", @"c4 \mark \default c' r2", @"c4 \mark \default c'\fermata r2",
        @"c4 \mark \default \tempo 4 = 90 d r2", @"c4 \mark \default d^""b"" r2",
        @"\repeat volta 2 { r1 } \alternative { { \mark \default r1 } { r1 } }",
    })
    Draw("mark over " + notes, new OverReader("letter A"), CMajor, "4/4", "over all", notes);
Draw("mark at a barline", new MarkReader("letter A", 0.4 * 2.2 * 1.25 * Drawing.StaffSpace),
    CMajor, "4/4", "at barline 1", @"d1 \mark \default d d");
Draw("mark at a repeat sign", new LeftReader("letter A", "quarter stem down"), CMajor, "4/4",
    "farther left", @"r1 \repeat volta 2 { \mark \default d4 r2. }");
Draw("mark inside a bar", new LeftReader("letter A", "eighth rest"), CMajor, "4/4",
    "farther right", @"r8 \mark \default d4 r8 r2");
// Not over the end of the line before
Draw("mark at the start of a line", new LeftReader("letter A", "common time"), CMajor, "4/4",
    "farther left", @"r1 \break \mark \default r1");
Draw("marks close together", new HeightReader("letter A", "letter B"), CMajor, "4/4", "under",
    @"c16 \mark ""AAA"" d \mark 2 e f r2.");
Draw("marks at two bars", new HeightReader("letter A", "letter B"), CMajor, "4/4", "same height",
    @"d1 \mark \default d \mark \default d");
// Those of every voice count, but the same one only once
Has(CMajor, "4/4", "1 letter A, 1 letter B",
    @"<< { d'2 \mark \default d' } \\ { d4 \mark ""B"" d \mark \default d2 } >>");
Has(CMajor, "4/4", "2 tempo quarter, 1 letter L",
    @"<< { d'2 \tempo 4 = 90 d' } \\ { d4 \tempo ""L"" 4 = 80 d \tempo 4 = 90 d2 } >>");
// Here the second voice stands aside
Has(CMajor, "4/4", "1 tempo quarter", @"<< { c1 } \\ { \tempo 4 = 90 d1 } >>",
    @"\tempo 4 = 90 c1");
Has(CMajor, "4/4", "1 segno, 2 coda, 1 letter T, 1 letter F",
    @"<< { d'1 d' d' } \\ { \textMark ""T"" d1 \segnoMark 1 d \codaMark 2 d"
    + @" \textEndMark ""F"" } >>");
Has(CMajor, "4/4", "0 common time", @"<< { d'1 } \\ { \numericTimeSignature d1 } >>");
Has(CMajor, "4/4", "4 repeat dot", @"<< { d'1 d' } \\ { d1 \repeat volta 2 { d } } >> d");
// The first segno is one sign, the second is two, and the third has its number between two
Has(CMajor, "4/4", "1 segno, 2 coda", @"d1 \segnoMark 1 d \codaMark 2 d",
    @"d1 \segnoMark 1 d d");
Draw("third segno", new CountReader("2 segno, 1 letter 3"), CMajor, "4/4", "2 segno, 1 letter 3",
    @"d1 \segnoMark 3 d");
Draw("segno at a barline", new MarkReader("segno", 0.65 * 300), CMajor, "4/4", "at barline 1",
    @"d1 \segnoMark 1 d d");
Draw("two codas at a barline", new BarlineReader("coda"), CMajor, "4/4", "barlines after it: 3",
    @"d1 \codaMark 2 d");
// Between two lines a coda is at the end of the first one, and a segno at the start of the second
Draw("coda at a line break", new MarkReader("coda", 0.65 * 300), CMajor, "4/4", "at barline 2",
    @"d1 d \codaMark 1 \break d");
Draw("segno at a line break", new LeftReader("segno", "F clef"), CMajor, "4/4", "farther left",
    @"d1 d \segnoMark 1 \break d");
Has(CMajor, "4/4", "1 segno, 1 coda", @"d1 \segnoMark 1 \break d \codaMark 1 \break d");
Has(CMajor, "4/4", "1 segno", @"d1 d \segnoMark 1");
// From the staff up: words, a tempo, a sign and a mark
Draw("mark over a segno", new HeightReader("letter A", "segno"), CMajor, "4/4", "over",
    @"d1 \segnoMark 1 \mark \default d");
Draw("segno over a tempo", new HeightReader("segno", "tempo quarter"), CMajor, "4/4", "over",
    @"d1 \segnoMark 3 \tempo 4 = 90 d");
Draw("segno over words", new HeightReader("segno", "letter e"), CMajor, "4/4", "over",
    @"d1 \segnoMark 1 \textEndMark ""Fine"" d");
Draw("coda over a high note", new OverReader("coda"), CMajor, "4/4", "over all",
    @"r2. a'4 \codaMark 1 r1");
// Words start where their barline or note does, and at the start of a line where the staff does
Draw("words at a barline", new BarlineReader("letter A"), CMajor, "4/4", "barlines after it: 2",
    @"d1 \textMark ""A"" d");
Draw("words inside a bar", new LeftReader("letter A", "quarter stem down"), CMajor, "4/4",
    "same place", @"r2 \textMark ""A"" d4 r");
Draw("words at the start of a line", new LeftReader("letter A", "F clef"), CMajor, "4/4",
    "farther left", @"\textMark ""A"" d1", @"d1 \break \textMark ""A"" d");
Draw("words over a high note", new OverReader("letter A"), CMajor, "4/4", "over all",
    @"r2. \textMark ""A"" a'4 r1");
Draw("words at both sides of a barline", new LeftReader("letter A", "letter B"), CMajor, "4/4",
    "farther right", @"d1 \textMark ""A"" \textEndMark ""B"" d");
Draw("long words at a barline", new HeightReader("letter A", "letter B"), CMajor, "4/4", "under",
    @"d16 \textMark ""AAAAAA"" d \textMark ""B"" d8 d4 d2");
// Words end where their barline does
Draw("end words", new LeftReader("letter F", "quarter stem down"), CMajor, "4/4", "farther left",
    @"r2. r8 \textEndMark ""Fine"" d8 r1", @"r2. d4 r1");
Draw("end words before a barline", new BarlineReader("letter e"), CMajor, "4/4",
    "barlines after it: 3", @"d1 \textEndMark ""Fine"" d");
Draw("end words over a high note", new OverReader("letter e"), CMajor, "4/4", "over all",
    @"r2. a'4 \textEndMark ""e"" r1");
// Its words are letters, and what is after them is in parentheses, a letter each too
Has(CMajor, "4/4", "1 letter A, 2 letter l, 1 letter (, 1 letter ), 1 tempo quarter, 1 small 9",
    @"\tempo ""All"" 4 = 90 c4 d e f");
Has(CMajor, "4/4", "2 letter a, 0 letter (, 0 letter ), 0 tempo quarter",
    @"c4 \tempo ""a a"" d e f");
Has(CMajor, "4/4", "1 letter a", @"\tempo ""a"" d1", @"\tempo ""a"" d1");
Draw("words, then a tempo", new OrderReader("letter A", "letter (", "tempo quarter", "small 9",
    "letter )"), CMajor, "4/4", "in order", @"\tempo ""A"" 4 = 90 c1");
Draw("a space between words", new OrderReader("letter a", "letter b"), CMajor, "4/4",
    "in order, 2 letters apart", @"\tempo ""a b"" c1");
Draw("words over a high note", new OverReader("letter A"), CMajor, "4/4", "over all",
    @"c4 \tempo ""A"" c' r2");
Draw("words over a fermata", new OverReader("letter A"), CMajor, "4/4", "over all",
    @"c4 \tempo ""A"" c'\fermata r2");
Draw("words over a tempo", new OverReader("letter A"), CMajor, "4/4", "over all",
    @"c16 \tempo 4 = 90 d \tempo ""A"" e f r2.");
Draw("a tempo over words", new OverReader("tempo quarter"), CMajor, "4/4", "over all",
    @"c16 \tempo ""Allegro"" d \tempo 4 = 90 e f r2.");
Draw("first words", new LeftReader("letter A", "common time"), CMajor, "4/4", "same place",
    @"\tempo ""A"" 4 = 90 c4 r r2");
Draw("later words", new LeftReader("letter A", "quarter stem down"), CMajor, "4/4", "same place",
    @"r2. \tempo ""A"" d4");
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
// Only the line at the start joins all staves; a piano has a brace, unless it is a single staff,
// and barlines through all of its staves, and is a bit away from the next one
Joined("", 2, "start 13; brace ; end 4 4; apart 9");
Joined("(0, 1)", 2, "start 13; brace 13; end 13; apart 9");
Joined("(1, 2)", 3, "start 22; brace 13; end 4 13; apart 9 9");
Joined("(0, 1)", 3, "start 23.5; brace 13; end 13 4; apart 9 10.5");
Joined("(0, 1), (2, 4)", 5, "start 41.5; brace 13 22; end 13 22; apart 9 10.5 9 9");
Joined("(0, 0)", 2, "start 14.5; brace ; end 4 4; apart 10.5");
// Notes on the other staff go by its clef, 18 steps down, and so do rests, also after a barline and
// after a new system starts
StepReader quarterSteps = new StepReader("quarter stem up", "quarter stem down");
Crosses("notes", quarterSteps, "quarter stem up: -15 0, quarter stem down: 5 -14",
    @"c''4 \left c d \right e'", "s1");
Crosses("over a barline", new StepReader("half stem up", "half stem down"),
    "half stem up:, half stem down: 5 -8",
    @"c''2. \left c2 c'2.", "s1 s1");
Crosses("over a new system", quarterSteps, "quarter stem up: -15 -55, quarter stem down:",
    @"c''2. \left c4 | \break c4 r2.", "s1 s1");
Crosses("two voices", quarterSteps, "quarter stem up: 5 -17.6, quarter stem down: -2 -2",
    @"<< { c''4 \left e } \\ { c'4 c' } >> r2", "s1");
// Every staff has accidentals of its own
Crosses("the same note twice", new CountReader("2 sharp"), "2 sharp",
    @"fis'4 \left fis' fis' \right fis'", "s1");
Crosses("after the other hand", new CountReader("1 sharp, 1 natural"), "1 sharp, 1 natural",
    @"r2 \left f4 f4", "fis2 s2");
Crosses("beside the other hand", new CrossingSignReader(), "two columns", @"\left gis1", "eis1");
Crosses("far from the other hand", new CrossingSignReader(), "one column", @"\left gis'1", "eis1");
// Beams go between the staves when there is room for them, and else on one side
CrossingBeamReader stems = new CrossingBeamReader();
Crosses("far apart", stems, "down up down up with 1 of 1 beams between",
    @"c''8 \left c \right c'' \left c r2", "s1");
Crosses("sixteenths", stems, "down up up up with 2 of 2 beams between",
    @"c''16 \left c c c r2.", "s1");
Crosses("just far enough", stems, "down up down up with 1 of 1 beams between",
    @"e'8 \left d \right e' \left d r2", "s1");
Crosses("too near", stems, "up up up up with 0 of 1 beams between",
    @"e'8 \left e \right e' \left e r2", "s1");
Crosses("too near, but higher", stems, "down down down down with 0 of 1 beams between",
    @"b'8 \left b \right b' \left b r2", "s1");
Crosses("one of two voices", stems, "down down down down with 0 of 1 beams between",
    @"<< { c'''4 c''' } \\ { c''8 \left c \right c'' \left c } >> r2", "s1");
// Staves do not move apart for them, but for the notes themselves
StaffDistanceReader apart = new StaffDistanceReader();
Crosses("room for a beam", apart, "9 spaces", @"c''8 \left c \right c'' \left c r2", "s1");
Crosses("room for a slur", apart, "9 spaces", @"c''2( \left c)", "s1");
Crosses("room for a high note", apart, "more than 9 spaces", @"\left c'''1", "s1");
// Marks are around the staff that their note is on, and a hairpin under the lower one of two
CrossingMarkReader marks = new CrossingMarkReader();
Crosses("marks", marks, "fermata between, p under", @"c''2 \left c\fermata\p", "s1");
Crosses("marks on the right staff", marks, "fermata over, p between",
    @"c''2\fermata\p \left c", "s1");
Crosses("a hairpin", marks, "p under", @"c''2\p\< \left c\!", "s1");
Crosses("a triplet", marks, "triplet between", @"\tuplet 3/2 { c''8 \left c c } r2.", "s1");
// A score has to have the staff that a note goes to
OnStaff(1, "start 13; brace ; end 4 4; apart 9");
OnStaff(2, "nothing is drawn");
// Stems by hand: a note, a beam where they all go one way, one where most of them decide for the
// others, and beams between high and low notes; from the bass clef, d is on the middle line
StepReader stemSteps = new StepReader("quarter stem up", "quarter stem down");
Draw("stems by hand", stemSteps, CMajor, "4/4", "quarter stem up: 6 2, quarter stem down: 2 6",
    @"\stemUp f4 \stemDown b, \stemNeutral f b,");
HandStemReader hand = new HandStemReader();
Draw("beam up", hand, CMajor, "4/4", "up up up up", @"\stemUp f8 g a b r2");
Draw("beam down for the most", hand, CMajor, "4/4", "down down down down",
    @"g,8 \stemDown a, b, c r2");
Draw("beam both ways", hand, CMajor, "4/4", "up down up down",
    @"\stemUp g,8 \stemDown b \stemUp g, \stemDown b r2");
Draw("only one other", hand, CMajor, "4/4", "down up down down",
    @"f8 \stemUp g \stemNeutral a b r2");
Draw("as many of both", hand, CMajor, "4/4", "up down down up",
    @"c,8 \stemDown d f \stemNeutral c, r2");
Draw("as many of both, but higher", hand, CMajor, "4/4", "down down down down",
    @"g,8 \stemDown b d' \stemNeutral a, r2");
Draw("rests count too", hand, CMajor, "4/4", "up down up",
    @"\stemUp f16[ r r r \stemDown g, \stemNeutral a] r8 r2");
Draw("fewer rests", hand, CMajor, "4/4", "up down down",
    @"\stemUp f16[ r \stemDown g, \stemNeutral a] r4 r2");
Draw("after two voices", hand, CMajor, "4/4", "down down down down up up",
    @"\stemUp << { \stemDown f8 g } \\ { c8 b, } >> f8 g r2");
// A stem that points away from the other staff keeps the whole beam on one side
Crosses("stem into the gap", stems, "down up down up with 1 of 1 beams between",
    @"c''8 \left \stemUp c \right \stemNeutral c'' \left c r2", "s1");
Crosses("stem away from the gap", stems, "down down down down with 0 of 1 beams between",
    @"c''8 \left \stemDown c \right \stemNeutral c'' \left c r2", "s1");
// Slurs and ties by hand; a ^( or _( is stronger
Draw("slur up", new SlurReader(), CMajor, "4/4", "above all 3", @"\slurUp b,4( g, b,) r");
Draw("slur down", new SlurReader(), CMajor, "4/4", "below all 3", @"\slurDown f4( b f) r");
Draw("slur by hand", new SlurReader(), CMajor, "4/4", "above all 3", @"\slurDown b,4^( g, b,) r");
Draw("changed under the slur", new SlurReader(), CMajor, "4/4", "below all 3",
    @"b,4( \slurUp g, b,) r");
Draw("slur at a set stem", new SlurReader(), CMajor, "4/4", "below all 3", @"\stemUp f4( b f) r");
Draw("tie up", new TieReader(), CMajor, "4/4", "up", @"\tieUp b,2~ b,");
Draw("ties up", new TieReader(), CMajor, "4/4", "up, up", @"\tieUp <c e>2~ q");
Draw("tie neutral", new TieReader(), CMajor, "4/4", "up, down",
    @"\tieUp b,4~ b, \tieNeutral b,~ b,");
Draw("tie changed too late", new TieReader(), CMajor, "4/4", "down", @"b,2~ \tieUp b,");
Draw("open tie", new OpenTieReader(), CMajor, "4/4", "after 0 down", @"\tieUp b,1\laissezVibrer");
Draw("ties of voices", new TieReader(), CMajor, "4/4", "down, up",
    @"<< { \tieDown b2~ b } \\ { \tieUp c2~ c } >>");
// Between the two voices, not around the other one
Draw("slur to the other voice", new SlurReader("quarter stem down"), CMajor, "4/4", "above all 3",
    @"<< { \slurDown b4( a b) r } \\ { c4 c c r } >>");
// Whose stems go the other way, or the same one
Beside(@"<< { \stemDown f4 } \\ { \stemUp f4 } >> r2.", "same");
Draw("swapped stems", new BothStemsReader(), CMajor, "4/4", "up at 34, down at 0",
    @"<< { \stemDown f4 } \\ { \stemUp c4 } >> r2.");
Draw("swapped stems far apart", new BothStemsReader(), CMajor, "4/4", "up at 34, down at 0",
    @"<< { \stemDown a4 } \\ { \stemUp g,4 } >> r2.");
Draw("both stems up", new BothStemsReader(), CMajor, "4/4", "up at 0, up at 0",
    @"<< { f4 } \\ { \stemUp c4 } >> r2.");
// These are not in order, or have staves that are not there
Joined("(2, 3), (0, 1)", 4, "nothing is drawn");
Joined("(0, 1), (1, 2)", 3, "nothing is drawn");
Joined("(1, 0)", 2, "nothing is drawn");
Joined("(1, 2)", 2, "nothing is drawn");
Draw("staves far apart", new StaffDistanceReader(), CMajor, "4/4", "more than 9 spaces",
    @"c,1\p", "a'1");

// Ties curve away from the stems
Draw("tie under stems up", new TieReader(), CMajor, "4/4", "down", "b,2~ b,2");
Draw("tie over stems down", new TieReader(), CMajor, "4/4", "up", "f2~ f2");
// So do those to nothing and from nothing
Draw("open ties", new TieReader(), CMajor, "4/4", "down, down, up, up",
    @"b,4\laissezVibrer b,\repeatTie f\laissezVibrer f\repeatTie");
// They have room of their own; in a chord the lower half curves down
Draw("open ties of fast chords", new OpenTieReader(), CMajor, "4/4",
    "after 2 down, after 2 up, after 6 down, after 6 up",
    @"<f a>16\laissezVibrer <f a> <f a> <fis ais>\repeatTie r2.");
Draw("an open tie after a beamed note", new OpenTieReader(), CMajor, "4/4", "after 1 up",
    @"f8[\laissezVibrer fis] r2.");
Draw("open ties before sharps", new OpenTieReader(), CMajor, "4/4", "after 0 down, after 0 up",
    @"r2. <fis ais>4\repeatTie");
Draw("open ties before a rest", new OpenTieReader(), CMajor, "4/4",
    "after 3 down, after 3 down, after 3 up", @"<b, d f>8.\laissezVibrer r8 r16 r8 r2");
// A note that is cut has them at its ends
Has(CMajor, "4/4", "3 tie", @"r2. d2\repeatTie\laissezVibrer r2.");
// Where the clef changes in between, the two stems may differ, and the first one decides
DrawIn(new string[] { "Treble" }, "tie from a stem up", new TieReader(), CMajor, "4/4", "down",
    @"c'2~ \clef bass c'2");
DrawIn(new string[] { "Bass" }, "tie from a stem down", new TieReader(), CMajor, "4/4", "up",
    @"c'2~ \clef treble c'2");

// A beamed group turns its stems by its farthest note: b, is two steps below the middle line,
// e one above it and g three
Draw("beam of b, and e", new BeamReader(), CMajor, "4/4", "above 2 heads", "b,8 e8");
Draw("beam of b, and g", new BeamReader(), CMajor, "4/4", "below 2 heads", "b,8 g8");
// When b, is as far from it as f, most stems go where they would without a beam
Draw("beam of two b, and an f", new BeamReader(), CMajor, "4/4", "above 3 heads",
    "b,8[ b, f] r r2");
Draw("beam of a b, and two f", new BeamReader(), CMajor, "4/4", "below 3 heads",
    "b,8[ f f] r r2");
// With as many up as down, the notes farther away in all decide
Draw("beam of low notes", new BeamReader(), CMajor, "4/4", "above 4 heads", "b,8[ b, f e] r2");
Draw("beam of high notes", new BeamReader(), CMajor, "4/4", "below 4 heads", "b,8[ c f f] r2");
Draw("beam of b, and f", new BeamReader(), CMajor, "4/4", "below 2 heads", "b,8[ f] r4 r2");
// A rest counts as a stem down, but an s does not
Draw("beam without a rest", new BeamReader(), CMajor, "4/4", "above 4 heads",
    "c8[ <b, f> c] r r2");
Draw("beam with a rest", new BeamReader(), CMajor, "4/4", "below 4 heads",
    "c8[ r <b, f> c] r2");
Draw("beam with an s", new BeamReader(), CMajor, "4/4", "above 4 heads", "c8[ s <b, f> c] r2");

// On pages every line but the last one goes from margin to margin, with as many bars as fit; the
// paper of these tests has room for two systems of one staff
const string TwelveBars = @"\new Staff { \clef bass \repeat unfold 12 { d4 d d d } }";
DrawPage("the first page", new PageReader(), "2 lines, 0 from the margin", 0, TwelveBars);
DrawPage("the last page", new PageReader(), "1 lines, -8 from the margin", 1, TwelveBars);
DrawPage("no more pages", new PageReader(), "no page", 9, TwelveBars);
DrawPage("a \\pageBreak", new PageReader(), "1 lines, 0 from the margin", 0,
    @"\new Staff { d1 d \pageBreak d d }");
DrawPage("after a \\pageBreak", new CountReader("2 whole"), "2 whole", 1,
    @"\new Staff { d1 d \pageBreak d d }");
// Without pages it is only a new line
DrawScore("a \\pageBreak without pages", new CountReader("2 F clef"), "2 F clef",
    @"\new Staff { \clef bass d1 d \pageBreak d d }");
// Lines are as long with a name in front of them, and one that a \break ends after one bar is
// spread out too
DrawPage("a page with a name", new PageReader(), "2 lines, 0 from the margin", 0,
    @"\new Staff " + Violin + @"{ d1 \break \repeat unfold 30 { d1 } }");
// A bar that is too wide is squeezed
DrawPage("a wide bar", new PageReader(), "2 lines, -49 and 0 from the margin", 0,
    @"\new Staff { \repeat unfold 32 { d32 } d1 }");
// The title is on the first page, and the others have a number, on the outer side of a book
const string Header = @"\header { title = ""Sonata"" composer = ""Nobody"" }";
DrawPage("words on the first page", new WordsReader(),
    "Sonata over the middle, Nobody up to the right end, 5 at -5.78", 0, TwelveBars, Header);
DrawPage("the number of the second page", new PageNumberReader(), "2 at the left", 1, TwelveBars,
    Header);
DrawPage("the number of the third page", new PageNumberReader(), "3 at the right", 2,
    @"\new Staff { d1 \pageBreak d1 \pageBreak d1 }");
// A system that is taller than the page still gets a page of its own
DrawPage("a high system", new PageReader(), "4 lines, -49 from the margin", 1,
    @"\new Staff { d1 \break d1 } \new Staff { d1 d1 }"
    + @" \new Staff { d1 d1 } \new Staff { d1 d1 }");

// In a window, music that fits is one drawing of its own size, and any other has pages that are as
// large as the window; this one is 600 by 300 pixels
Window("short music", "1, smaller", @"\new Staff { d1 d d d d }");
Window("long music", "5, as large", @"\new Staff { \repeat unfold 80 { d4 d d d } }");
Window("a \\pageBreak in short music", "2, as large", @"\new Staff { d1 \pageBreak d }");
Window("a \\pageBreak in a second voice", "2, as large",
    @"\new Staff { << { d1 } \\ { b,1 \pageBreak } >> d1 }");

// Where each page starts, in quarters after the first note, also when that is in a pickup
PageStarts("0, 8, 12", @"\new Staff { d1 d \pageBreak d \pageBreak d }");
PageStarts("0, 5", @"\new Staff { \partial 4 d4 d1 \pageBreak d }");
PageStarts("0, 4", @"\new Staff { d1 \pageBreak d } \new Staff { R1*2 }");
PageStarts("0", @"\new Staff { \partial 4 d4 d1 }");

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

        fn advance(&self, _: char) -> Option<f32> {
            Some(400.0)
        }

        fn units_per_em(&self) -> f32 {
            1000.0
        }
    }

    /// A staff for each clef and its music; each piano is the places of its top and bottom staff
    fn svg(
        key: Key,
        meter: Meter,
        clefs: &[Clef],
        parts: &[&[Event]],
        pianos: &[(usize, usize)],
    ) -> String {
        let staves = clefs.iter().zip(parts).map(|(clef, events)| Staff {
            name: InstrumentName::default(),
            clef: *clef,
            key,
            time: meter.time,
            pickup: meter.pickup,
            events: events.to_vec(),
        }).collect();
        let pianos = pianos.iter().map(|&(first, last)| PianoStaff {
            first,
            last,
            name: InstrumentName::default(),
        }).collect();
        svg_of(&Score { title: None, composer: None, staves, pianos })
    }

    /// The score with the only note of its first staff on this one
    fn svg_on_staff(score: &Score, staff: usize) -> String {
        let mut score = score.clone();
        let note = score.staves[0].events[0].clone();
        score.staves[0].events = vec![note.with_staff(staff)];
        svg_of(&score)
    }

    const RASTRAL: diana_rastral_spi::Rastral = diana_rastral_spi::Rastral {
        staff_height_mm: 7.0,
        line_count: 5,
        line_thickness_mm: 0.15,
    };

    fn engraver() -> diana_gfx::Engraver {
        diana_gfx::Engraver::new(diana_gfx::Fonts {
            music: Box::new(NamedBoxes),
            text: Box::new(NamedBoxes),
            bold_text: Box::new(NamedBoxes),
            italic_text: Box::new(NamedBoxes),
        })
    }

    fn svg_of(score: &Score) -> String {
        engraver().score(&RASTRAL, score).map(|drawing| drawing.svg).unwrap_or_default()
    }

    /// Where its pages in a window start, in quarters after its first note
    fn page_starts(score: &Score) -> String {
        let pages = engraver().window_pages(&RASTRAL, score, 600.0, 300.0).unwrap_or_default();
        let mut starts: Vec<String> = Vec::new();
        for page in &pages {
            starts.push((page.start / Duration::Quarter.ticks()).to_string());
        }
        starts.join(", ")
    }

    /// How many drawings the score has in a window, and whether they are as large as it
    fn in_window(score: &Score) -> String {
        let pages = engraver().window_pages(&RASTRAL, score, 600.0, 300.0).unwrap_or_default();
        let mut size = "as large";
        for page in &pages {
            if (page.width_px - 600.0).abs() > 0.1 || (page.height_px - 300.0).abs() > 0.1 {
                size = if page.width_px <= 600.0 && page.height_px <= 300.0 {
                    "smaller"
                } else {
                    "larger"
                };
            }
        }
        format!("{}, {size}", pages.len())
    }

    /// The page at this place, from 0, on paper that is small enough for short music
    fn page_of(score: &Score, page: usize) -> String {
        let paper = diana_gfx::Paper {
            width_mm: 120.0,
            height_mm: 50.0,
            side_margin_mm: 10.0,
            end_margin_mm: 5.0,
        };
        let pages = engraver().pages(&RASTRAL, score, paper).unwrap_or_default();
        pages.get(page).map(|page| page.svg.clone()).unwrap_or_default()
    }
    """;
List<string> questions = new List<string>();
foreach (DrawingCase drawingCase in cases) questions.Add(drawingCase.Question);
foreach (WindowCase window in windows) questions.Add(window.Question);
string[] svgs = LunaMusic.Ask("drawing", crates, Rust, questions.ToArray());
for (int i = 0; i < cases.Count; i++)
{
    string actual = cases[i].Reader.Read(new Drawing(svgs[i]));
    Check.Equal(cases[i].Name, cases[i].Expected, actual);
}
for (int i = 0; i < windows.Count; i++)
{
    Check.Equal(windows[i].Name, windows[i].Expected, svgs[cases.Count + i]);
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

// How many steps above the bottom line of the staff these are
void Steps(string name, string notes, string expected)
{
    Draw(name + " in " + notes, new StepReader(name), CMajor, "4/4", name + ": " + expected, notes);
}

// Where the arpeggio of the second voice is from that of the first one
void Arpeggios(string notes, string expected)
{
    Draw("arpeggios of " + notes, new ArpeggiosReader(), CMajor, "4/4", expected, notes);
}

// The steps of the grace notes above the bottom line of the staff, column by column; the notes they
// belong to must be quarters
void Graces(string notes, string expected)
{
    Draw("grace notes of " + notes, new GraceColumnReader(), CMajor, "4/4", expected, notes);
}

// Where the only quarter of the second voice is from that of the first one
void Beside(string notes, string expected)
{
    Draw("heads of " + notes, new BesideReader(), CMajor, "4/4", expected, notes);
}

// Where the heads are, from left to right, each column with the steps of its heads
void Heads(string notes, string expected)
{
    Draw("columns of " + notes, new HeadColumnReader(), CMajor, "4/4", expected, notes);
}

void Fingers(string notes, string expected)
{
    Draw("fingers of " + notes, new FingerReader(), CMajor, "4/4", expected, notes);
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
    DrawPianos("", clefs, name, reader, key, meter, expected, parts);
}

// What the reader sees in a whole score
void DrawScore(
    string name, IDrawingReader reader, string expected, string staves, string header = "")
{
    string question = "svg_of(" + LunaMusic.Score(staves, header) + ")";
    cases.Add(new DrawingCase(name, question, expected, reader));
}

// The same for one of its pages, counted from 0
void DrawPage(
    string name, IDrawingReader reader, string expected, int page, string staves,
    string header = "")
{
    string question = "page_of(" + LunaMusic.Score(staves, header) + ", " + page + ")";
    cases.Add(new DrawingCase(name, question, expected, reader));
}

void PageStarts(string expected, string staves)
{
    string question = "page_starts(" + LunaMusic.Score(staves) + ")";
    windows.Add(new WindowCase("where the pages of " + staves + " start", question, expected));
}

// How many drawings a window has for the music, and how large they are
void Window(string name, string expected, string staves)
{
    string question = "in_window(" + LunaMusic.Score(staves) + ")";
    windows.Add(new WindowCase("in a window: " + name, question, expected));
}

// Two staves, where the note of the first one is on the staff at this place
void OnStaff(int staff, string expected)
{
    string score = LunaMusic.Score(
        @"\new Staff { \clef bass c1 } \new Staff { \clef bass c1 }");
    cases.Add(new DrawingCase(
        "a note on staff " + staff, "svg_on_staff(" + score + ", " + staff + ")", expected,
        new JoinReader()));
}

// A piano: the music of its right hand, which can go to the "left" staff, and that of its left
// hand, both in C major
void Crosses(string name, IDrawingReader reader, string expected, string right, string left)
{
    string staves = @"\new PianoStaff << \new Staff = ""right"" { \clef treble " + right
        + @" } \new Staff = ""left"" { \clef bass " + left + " } >>";
    staves = staves.Replace(@"\left", @"\change Staff = ""left""");
    staves = staves.Replace(@"\right", @"\change Staff = ""right""");
    string question = "svg_of(" + LunaMusic.Score(staves) + ")";
    cases.Add(new DrawingCase(name + ": " + right, question, expected, reader));
}

// How the staves are joined, when each of them is a whole rest; "(0, 1)" is a piano of the top two
void Joined(string pianos, int staves, string expected)
{
    string[] clefs = new string[staves];
    string[] parts = new string[staves];
    for (int i = 0; i < staves; i++)
    {
        clefs[i] = "Bass";
        parts[i] = "r1";
    }
    DrawPianos(pianos, clefs, staves + " staves with pianos " + pianos, new JoinReader(), CMajor,
        "4/4", expected, parts);
}

// The same with pianos such as "(0, 1), (2, 3)"
void DrawPianos(
    string pianos, string[] clefs, string name, IDrawingReader reader, string key, string meter,
    string expected, params string[] parts)
{
    List<string> staves = new List<string>();
    foreach (string part in parts) staves.Add(LunaMusic.Part(part));
    // Treble -> TREBLE
    string[] constants = Array.ConvertAll(clefs, clef => clef.ToUpperInvariant());
    string question = "svg(" + LunaMusic.Key(key) + ", " + LunaMusic.Meter(meter)
        + ", &[Clef::" + string.Join(", Clef::", constants) + "], &["
        + string.Join(", ", staves) + "], &[" + pianos + "])";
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

/// <summary>From left to right, which way the stem of each beamed note goes, and how many beams are
/// between the staves</summary>
class CrossingBeamReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> heads = drawing.Glyphs("head");
        heads.Sort((one, other) => one.X.CompareTo(other.X));
        string stems = "";
        foreach (Glyph head in heads)
        {
            // A stem that goes up is at the right edge of its head, which is 300 wide
            bool isUp = false;
            foreach (double x in drawing.Barlines)
            {
                if (Math.Abs(x - (head.X + 270)) < 0.1) isUp = true;
            }
            stems += isUp ? "up " : "down ";
        }
        int between = 0;
        foreach (double beam in drawing.Beams)
        {
            // The lower staff is nine spaces under the upper one
            if (beam < 0 && beam > -5 * Drawing.StaffSpace) between++;
        }
        return stems + "with " + between + " of " + drawing.Beams.Count + " beams between";
    }
}

/// <summary>From left to right, which way the stems of the beamed notes go</summary>
class HandStemReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        string all = new CrossingBeamReader().Read(drawing);
        return all.Substring(0, all.IndexOf(" with"));
    }
}

/// <summary>From the highest quarter to the lowest, its stem, and how far it is to the right of the
/// leftmost one, in hundredths of a head</summary>
class BothStemsReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> notes = drawing.Glyphs("quarter stem up");
        int upCount = notes.Count;
        notes.AddRange(drawing.Glyphs("quarter stem down"));
        double left = double.MaxValue;
        foreach (Glyph note in notes) left = Math.Min(left, note.X);
        List<string> all = new List<string>();
        for (int i = 0; i < notes.Count; i++)
        {
            double right = Math.Round((notes[i].X - left) / 3);
            all.Add((i < upCount ? "up" : "down") + " at " + right);
        }
        return string.Join(", ", all);
    }
}

/// <summary>Whether marks are over both staves of a piano, between them, or under both</summary>
class CrossingMarkReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<string> all = new List<string>();
        foreach (string name in new string[] { "fermata", "p", "triplet" })
        {
            foreach (Glyph glyph in drawing.Glyphs(name))
            {
                string where = "between";
                if (glyph.Y > 4 * Drawing.StaffSpace) where = "over";
                else if (glyph.Y < -9 * Drawing.StaffSpace) where = "under";
                all.Add(name + " " + where);
            }
        }
        return string.Join(", ", all);
    }
}

/// <summary>Where the first of two sharps is from the second one</summary>
class CrossingSignReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> sharps = drawing.Glyphs("sharp");
        return Math.Abs(sharps[0].X - sharps[1].X) < 0.1 ? "one column" : "two columns";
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

/// <summary>Where a quarter with its stem down is from one with its stem up</summary>
class BesideReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double up = drawing.Glyphs("quarter stem up")[0].X;
        double down = drawing.Glyphs("quarter stem down")[0].X;
        if (Math.Abs(up - down) < 0.01) return "same";
        return down > up ? "second right" : "second left";
    }
}

/// <summary>Where the heads are from the leftmost one, in heads: 0.5 for half a head to the right
/// of it; with the steps of those that are there</summary>
class HeadColumnReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        const double HeadWidth = 300;
        SortedDictionary<double, List<int>> columns = new SortedDictionary<double, List<int>>();
        List<Glyph> heads = new List<Glyph>();
        foreach (string name in new[] { "head", "quarter stem up", "quarter stem down" })
        {
            heads.AddRange(drawing.Glyphs(name));
        }
        double left = double.MaxValue;
        foreach (Glyph head in heads)
        {
            left = Math.Min(left, head.X);
        }
        foreach (Glyph head in heads)
        {
            double x = Math.Round((head.X - left) / HeadWidth, 1);
            if (!columns.ContainsKey(x)) columns[x] = new List<int>();
            columns[x].Add((int)Math.Round(head.Y / (Drawing.StaffSpace / 2)));
        }
        List<string> parts = new List<string>();
        foreach (KeyValuePair<double, List<int>> column in columns)
        {
            column.Value.Sort();
            parts.Add(column.Key.ToString(CultureInfo.InvariantCulture) + ": "
                + string.Join(" ", column.Value));
        }
        return string.Join(", ", parts);
    }
}

/// <summary>How many beams there are, and how many of them are over all heads</summary>
class BeamsReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        int over = 0;
        foreach (double beam in drawing.Beams)
        {
            bool isOver = true;
            foreach (Glyph head in drawing.Glyphs("head"))
            {
                if (beam < head.Y) isOver = false;
            }
            if (isOver) over++;
        }
        return drawing.Beams.Count + " beams, " + over + " over all heads";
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
    public static string Way(Tie tie)
    {
        if (tie.Control > tie.Start) return "up";
        if (tie.Control < tie.Start) return "down";
        return "straight";
    }
}

/// <summary>How many heads each open tie is to the right of, which way it curves, and whether all
/// glyphs start clear of it</summary>
class OpenTieReader : IDrawingReader
{
    static readonly string[] things = { "head", "sharp", "eighth rest" };

    public string Read(Drawing drawing)
    {
        List<string> ties = new List<string>();
        foreach (Tie tie in drawing.Ties)
        {
            int heads = 0;
            bool isClear = true;
            foreach (string thing in things)
            {
                foreach (Glyph glyph in drawing.Glyphs(thing))
                {
                    if (glyph.X > tie.FromX && glyph.X < tie.ToX) isClear = false;
                    if (thing == "head" && glyph.X < tie.FromX) heads++;
                }
            }
            ties.Add("after " + heads + " " + TieReader.Way(tie) + (isClear ? "" : " not clear"));
        }
        return string.Join(", ", ties);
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

/// <summary>Where the first octave bracket is: over or under every note under it, or not, and which
/// notes it starts at and ends after, counted from 1</summary>
class OttavaReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        Glyph number = drawing.Glyphs("8")[0];
        double end = drawing.OctaveHooks[0];
        List<Glyph> notes = new List<Glyph>();
        notes.AddRange(drawing.Glyphs("quarter stem up"));
        notes.AddRange(drawing.Glyphs("quarter stem down"));
        notes.Sort((a, b) => a.X.CompareTo(b.X));
        int first = 0;
        int last = 0;
        bool isOver = true;
        bool isUnder = true;
        for (int i = 0; i < notes.Count; i++)
        {
            if (notes[i].X < number.X - 0.01 || notes[i].X > end) continue;
            if (first == 0) first = i + 1;
            last = i + 1;
            if (number.Y <= notes[i].Y) isOver = false;
            if (number.Y >= notes[i].Y) isUnder = false;
        }
        string side = isOver ? "over all" : isUnder ? "under all" : "in between";
        return side + ", from note " + first + " to " + last;
    }
}

/// <summary>How far the first quarter note is above the bottom line</summary>
class HighReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> notes = new List<Glyph>();
        notes.AddRange(drawing.Glyphs("quarter stem up"));
        notes.AddRange(drawing.Glyphs("quarter stem down"));
        return Math.Round(notes[0].Y / (Drawing.StaffSpace / 2)) + " steps up";
    }
}

/// <summary>How high the first arpeggio is, in staff spaces, how many waves it has, and whether it
/// is to the left of the heads and accidentals nearest to it, and to the right of the slide
/// </summary>
class ArpeggioReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        Arpeggio arpeggio = drawing.Arpeggios[0];
        double height = Math.Round((arpeggio.High - arpeggio.Low) / Drawing.StaffSpace, 2);
        bool isClear = true;
        foreach (string name in new string[] { "head", "sharp" })
        {
            foreach (Glyph glyph in drawing.Glyphs(name))
            {
                if (Math.Abs(glyph.X - arpeggio.X) < Drawing.StaffSpace / 2) isClear = false;
            }
        }
        foreach (Slide slide in drawing.Slides)
        {
            if (slide.ToX > arpeggio.X - Drawing.StaffSpace / 4) isClear = false;
        }
        return height + " high, " + arpeggio.Waves + " waves"
            + (isClear ? ", clear" : ", not clear");
    }
}

/// <summary>How far the first slide goes up or down, and whether it is long enough to see and stays
/// clear of the accidentals after it</summary>
class SlideReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        Slide slide = drawing.Slides[0];
        double steps = Math.Round((slide.ToY - slide.FromY) / (Drawing.StaffSpace / 2), 2);
        bool isClear = slide.ToX - slide.FromX > Drawing.StaffSpace;
        foreach (Glyph sharp in drawing.Glyphs("sharp"))
        {
            if (slide.ToX > sharp.X) isClear = false;
        }
        foreach (string name in new string[] { "head", "quarter stem up", "quarter stem down" })
        {
            foreach (Glyph note in drawing.Glyphs(name))
            {
                // Every glyph of the test's font is 300 wide
                if (slide.ToX > note.X && slide.FromX < note.X + 300) isClear = false;
            }
        }
        return Math.Abs(steps) + " steps " + (steps < 0 ? "down" : "up")
            + (isClear ? ", clear" : ", not clear");
    }
}

/// <summary>Where the second arpeggio is from the first one</summary>
class ArpeggiosReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double distance = drawing.Arpeggios[1].X - drawing.Arpeggios[0].X;
        if (Math.Abs(distance) < 0.01) return "same place";
        return distance < 0 ? "second left" : "second right";
    }
}

/// <summary>The signs of the right pedal from left to right, and whether each one ends before the
/// next one</summary>
class PedalSignsReader : IDrawingReader
{
    // Of every glyph in the test's font
    const double Width = 300;

    public string Read(Drawing drawing)
    {
        SortedDictionary<double, string> signs = new SortedDictionary<double, string>();
        foreach (string name in new string[] { "pedal", "star" })
        {
            foreach (Glyph sign in drawing.Glyphs(name)) signs[sign.X] = name;
        }
        bool isClear = true;
        double end = double.MinValue;
        foreach (double x in signs.Keys)
        {
            if (x < end) isClear = false;
            end = x + Width;
        }
        return string.Join(" ", signs.Values) + (isClear ? ", clear" : ", not clear");
    }
}

/// <summary>Whether the lines of a tremolo are above or below the head of their note</summary>
class TremoloReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double head = 0;
        foreach (string name in new string[] { "head", "whole head" })
        {
            foreach (Glyph note in drawing.Glyphs(name)) head = note.Y;
        }
        double lines = drawing.Glyphs("tremolo 2")[0].Y;
        return lines > head ? "above" : "below";
    }
}

/// <summary>Whether the 1 and the 0 of a 10 are next to each other, in this order</summary>
class TwoDigitReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        Glyph one = drawing.Glyphs("tuplet 1")[0];
        Glyph zero = drawing.Glyphs("tuplet 0")[0];
        string order = one.X < zero.X ? "1 before 0" : "0 before 1";
        return order + (Math.Abs(one.Y - zero.Y) < 1 ? ", in line" : ", not in line");
    }
}

/// <summary>On which side of the notes the slurs are, and how many notes they stay clear of
/// </summary>
class SlurReader : IDrawingReader
{
    readonly string[] notes = { "head", "quarter stem up", "quarter stem down" };

    public SlurReader()
    {
    }

    // Looks at these instead of all notes
    public SlurReader(params string[] names)
    {
        notes = names;
    }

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

/// <summary>
/// Whether each of these signs is over the heads of all quarters or under them, from the lowest
/// sign up
/// </summary>
class AroundReader : IDrawingReader
{
    readonly string name;

    public AroundReader(string name)
    {
        this.name = name;
    }

    public string Read(Drawing drawing)
    {
        List<Glyph> heads = drawing.Glyphs("quarter stem up");
        heads.AddRange(drawing.Glyphs("quarter stem down"));
        SortedDictionary<double, string> places = new SortedDictionary<double, string>();
        foreach (Glyph sign in drawing.Glyphs(name))
        {
            int under = 0;
            foreach (Glyph head in heads)
            {
                if (sign.Y < head.Y) under++;
            }
            string place = under == 0 ? "over all" : under == heads.Count ? "under all" : "between";
            places[sign.Y] = place;
        }
        return string.Join(", ", places.Values);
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
            if (other == name) continue;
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
        "tempo quarter", "letter A", "letter l",
        "fermata", "down bow", "repeat dot"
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

/// <summary>How many of a word's first letter there are, and where the dashes are: after it, in the
/// line after it, and whether they end soon before what ends them</summary>
class DashReader : IDrawingReader
{
    readonly string letter;
    readonly string end;

    public DashReader(string letter, string end = "")
    {
        this.letter = letter;
        this.end = end;
    }

    public string Read(Drawing drawing)
    {
        List<Glyph> letters = drawing.Glyphs(letter);
        double word = letters[0].X;
        bool isAfter = false;
        bool isBefore = false;
        double last = 0;
        foreach (double dash in drawing.Dashes)
        {
            if (dash > word) isAfter = true;
            else isBefore = true;
            last = Math.Max(last, dash + Drawing.DashLength);
        }
        string found = letters.Count + " words";
        if (!isAfter && !isBefore) return found + ", no dashes";
        if (isAfter) found += ", dashes after them";
        if (isBefore) found += ", dashes in front of them";
        if (end == "") return found;
        double gap = drawing.Glyphs(end)[0].X - last;
        // One dash and the two gaps around it are 2.6 spaces, and 0.4 are always free
        bool isUpToEnd = gap > 0 && gap < 3 * Drawing.StaffSpace;
        return found + (isUpToEnd ? ", up to " : ", not up to ") + end;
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

/// <summary>Whether the first hairpin ends in front of a barline, or at a note</summary>
class HairpinEndReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        double end = drawing.Hairpins[0].ToX;
        foreach (double x in drawing.Barlines)
            if (Math.Abs(x - end - 0.75 * Drawing.StaffSpace) < 1) return "at a barline";
        foreach (Glyph dot in drawing.Glyphs("repeat dot"))
            if (Math.Abs(dot.X - end - 0.75 * Drawing.StaffSpace) < 1) return "at a barline";
        return "at a note";
    }
}

/// <summary>Where the first whole rest is in the second bar</summary>
class BarRestReader : IDrawingReader
{
    // Every glyph of the test's font is that wide
    const double Width = 300;

    public string Read(Drawing drawing)
    {
        // Every staff has the same ones
        List<double> barlines = drawing.Barlines.FindAll(x => x > 0);
        double first = barlines[0];
        double second = barlines.Find(x => x > first);
        double middle = (first + second) / 2;
        double distance = drawing.Glyphs("whole rest")[0].X + Width / 2 - middle;
        // The barline has a thickness too
        if (Math.Abs(distance) < 25) return "in the middle of bar 2";
        return distance < 0 ? "left of the middle" : "right of the middle";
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

/// <summary>What is drawn for the middle pedal, and the quarters, from left to right</summary>
class PedalReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        SortedDictionary<double, string> parts = new SortedDictionary<double, string>();
        foreach (Glyph glyph in drawing.Glyphs("letter S")) parts[glyph.X] = "S";
        foreach (Glyph glyph in drawing.Glyphs("quarter stem down")) parts[glyph.X] = "note";
        foreach (double line in drawing.PedalLines) parts[line] = "line";
        foreach (double hook in drawing.OctaveHooks) parts[hook] = "hook";
        // Each peak is two lines, of which the first one goes up
        foreach (Slide slide in drawing.Slides)
        {
            if (slide.ToY > slide.FromY) parts[slide.FromX] = "peak";
        }
        return string.Join(" ", parts.Values);
    }
}

/// <summary>The barline that the middle of a glyph is at, which is as wide as this</summary>
class MarkReader : IDrawingReader
{
    readonly string name;
    readonly double width;

    // Each letter is 400 of the 1000 units of its font, which are 2.2 staff spaces, and those of a
    // mark are 1.25 times as large
    public MarkReader(string name, double width)
    {
        this.name = name;
        this.width = width;
    }

    public string Read(Drawing drawing)
    {
        double middle = drawing.Glyphs(name)[0].X + width / 2;
        for (int i = 0; i < drawing.Barlines.Count; i++)
        {
            double barline = drawing.Barlines[i] + drawing.BarlineWidths[i] / 2;
            if (Math.Abs(barline - middle) < 1) return "at barline " + (i + 1);
        }
        return "at no barline";
    }
}

/// <summary>From the first quarter to the second one</summary>
class DistanceReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> notes = drawing.Glyphs("quarter stem down");
        return Math.Round((notes[1].X - notes[0].X) / Drawing.StaffSpace, 2) + " spaces";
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

/// <summary>What to ask about music in a window, whose answer is no drawing</summary>
class WindowCase
{
    public readonly string Name;
    public readonly string Question;
    public readonly string Expected;

    public WindowCase(string name, string question, string expected)
    {
        Name = name;
        Question = question;
        Expected = expected;
    }
}

/// <summary>How many staves a page has, which it calls lines, and how far in front of its right
/// margin or behind it, in staff spaces, they end</summary>
class PageReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        if (drawing.LineEnds.Count == 0) return "no page";
        SortedSet<double> ends = new SortedSet<double>();
        foreach (double end in drawing.LineEnds)
        {
            double fromMargin = (end - drawing.RightMargin) / Drawing.StaffSpace;
            // A line that ends within a tenth of a space is at the margin
            ends.Add(Math.Abs(fromMargin) < 0.1 ? 0 : Math.Round(fromMargin));
        }
        // Each staff has five lines
        return drawing.LineEnds.Count / 5 + " lines, " + string.Join(" and ", ends)
            + " from the margin";
    }
}

/// <summary>The number of a page, which is the highest letter on it, and which side of the page
/// it is on</summary>
class PageNumberReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> letters = drawing.Letters();
        if (letters.Count == 0) return "no number";
        Glyph highest = letters[0];
        foreach (Glyph letter in letters)
        {
            if (letter.Y > highest.Y) highest = letter;
        }
        string number = ((char)Convert.ToInt32(highest.Code, 16)).ToString();
        return number + " at the " + (highest.X < drawing.RightMargin / 2 ? "left" : "right");
    }
}

/// <summary>All words made of letters and digits, from the top down: in front of the staves, with
/// the height of their middle over the bottom line of the first staff in staff spaces, or over the
/// music, and whether they are over its middle or up to its right end</summary>
class WordsReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> letters = drawing.Letters();
        letters.Sort((a, b) =>
        {
            bool isSameLine = Math.Abs(a.Y - b.Y) < 1;
            return isSameLine ? a.X.CompareTo(b.X) : b.Y.CompareTo(a.Y);
        });
        double musicEnd = 0;
        for (int i = 0; i < drawing.Barlines.Count; i++)
        {
            musicEnd = Math.Max(musicEnd, drawing.Barlines[i] + drawing.BarlineWidths[i]);
        }
        List<string> found = new List<string>();
        int first = 0;
        for (int i = 1; i <= letters.Count; i++)
        {
            Glyph last = letters[i - 1];
            // Each letter is 400 wide with the room after it, in its own size
            bool goesOn = i < letters.Count && Math.Abs(letters[i].Y - last.Y) < 1
                && Math.Abs(letters[i].X - last.X - 400 * last.Scale) < 1;
            if (goesOn) continue;
            string word = "";
            for (int j = first; j < i; j++)
            {
                word += (char)Convert.ToInt32(letters[j].Code, 16);
            }
            double start = letters[first].X;
            double end = last.X + 400 * last.Scale;
            string place = "somewhere";
            if (end <= 0) place = "at " + Drawing.Spaces(last.Y + 125 * last.Scale);
            else if (Math.Abs((start + end) / 2 - musicEnd / 2) < 1) place = "over the middle";
            else if (Math.Abs(end - musicEnd) < 1) place = "up to the right end";
            else if (Math.Abs(start) < 1) place = "from the left end";
            found.Add(word + " " + place);
            first = i;
        }
        return string.Join(", ", found);
    }
}

/// <summary>Whether the longest slur is above all others; of two that are just as long, the higher
/// one counts as longer</summary>
class SlurAroundReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Slur> slurs = new List<Slur>(drawing.Slurs);
        slurs.Sort((a, b) =>
        {
            double difference = (b.ToX - b.FromX) - (a.ToX - a.FromX);
            if (Math.Abs(difference) > 1) return Math.Sign(difference);
            double middle = (a.FromX + a.ToX) / 2;
            return b.HeightAt(middle).CompareTo(a.HeightAt(middle));
        });
        Slur outer = slurs[0];
        for (int i = 1; i < slurs.Count; i++)
        {
            for (int step = 0; step <= 10; step++)
            {
                double x = slurs[i].FromX + (slurs[i].ToX - slurs[i].FromX) * step / 10;
                if (x < outer.FromX || x > outer.ToX) return "starts or ends outside";
                bool isAround = outer.HeightAt(x) > slurs[i].HeightAt(x);
                if (!isAround) return "not over slur " + (i + 1);
            }
        }
        return "over " + (slurs.Count - 1);
    }
}

/// <summary>Of every tr from left to right: whether it is over or under the staff, the note it
/// starts at, and the last note that its wavy line goes over</summary>
class TrillLineReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> notes = new List<Glyph>();
        foreach (string name in new[] { "quarter stem up", "quarter stem down", "whole", "head" })
        {
            notes.AddRange(drawing.Glyphs(name));
        }
        notes.Sort((a, b) => a.X.CompareTo(b.X));
        List<string> found = new List<string>();
        foreach (Glyph trill in drawing.Glyphs("trill"))
        {
            // The waves are in one row with it, each 400 of the test's font after the one before
            double end = trill.X + 300;
            foreach (Glyph wave in drawing.Glyphs("trill wave"))
            {
                bool isNext = Math.Abs(wave.X - end) < 0.1 && Math.Abs(wave.Y - trill.Y) < 0.1;
                if (isNext) end = wave.X + 400;
            }
            int first = 0;
            int last = 0;
            for (int i = 0; i < notes.Count; i++)
            {
                if (Math.Abs(notes[i].X - trill.X) < 1) first = i + 1;
                if (notes[i].X < end) last = i + 1;
            }
            string side = trill.Y > 4 * Drawing.StaffSpace ? "over"
                : trill.Y + 250 < 0 ? "under" : "in";
            found.Add(side + " " + first + " to " + last);
        }
        return string.Join(", ", found);
    }
}

/// <summary>Whether all mordents are equally high</summary>
class MordentReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> mordents = drawing.Glyphs("mordent");
        foreach (Glyph mordent in mordents)
        {
            if (Math.Abs(mordent.Y - mordents[0].Y) > 1) return "at different heights";
        }
        return "equally high";
    }
}

/// <summary>The fingers, ornaments, fermatas and bow strokes, first those over the staff
/// and then those under it, each time from the nearest to the farthest</summary>
class FingerReader : IDrawingReader
{
    static readonly string[] names =
    {
        "finger 0", "finger 1", "finger 2", "finger 3", "finger 4", "fermata", "down bow",
        "trill", "turn", "open", "harmonic"
    };

    public string Read(Drawing drawing)
    {
        SortedDictionary<double, string> over = new SortedDictionary<double, string>();
        SortedDictionary<double, string> under = new SortedDictionary<double, string>();
        foreach (string name in names)
        {
            string last = name.Substring(name.IndexOf(' ') + 1);
            foreach (Glyph glyph in drawing.Glyphs(name))
            {
                bool isOver = glyph.Y >= 4 * Drawing.StaffSpace;
                if (isOver) over[glyph.Y] = last;
                else if (glyph.Y <= -250) under[-glyph.Y] = last;
                else return name + " in the staff";
            }
        }
        List<string> all = new List<string>();
        if (over.Count > 0) all.Add(string.Join(" ", over.Values) + " over");
        if (under.Count > 0) all.Add(string.Join(" ", under.Values) + " under");
        return string.Join(", ", all);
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

/// <summary>How high the first line, every brace and every thin line at the end is, in staff
/// spaces, and how far the staves are apart</summary>
class JoinReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> clefs = drawing.Glyphs("F clef");
        if (clefs.Count == 0) return "nothing is drawn";
        List<string> starts = new List<string>();
        List<string> ends = new List<string>();
        for (int i = 0; i < drawing.Barlines.Count; i++)
        {
            string height = Rounded(drawing.BarlineHeights[i]);
            if (drawing.Barlines[i] == 0) starts.Add(height);
            else if (drawing.BarlineWidths[i] < Drawing.StaffSpace / 3) ends.Add(height);
        }
        List<string> braces = new List<string>();
        foreach (Glyph brace in drawing.Glyphs("brace"))
        {
            // The glyph is one staff space high before it is stretched
            braces.Add(Rounded(brace.Scale * Drawing.StaffSpace) + (brace.X < 0 ? "" : " inside"));
        }
        List<string> distances = new List<string>();
        for (int i = 1; i < clefs.Count; i++) distances.Add(Rounded(clefs[i - 1].Y - clefs[i].Y));
        return "start " + string.Join(" ", starts) + "; brace " + string.Join(" ", braces)
            + "; end " + string.Join(" ", ends) + "; apart " + string.Join(" ", distances);
    }

    static string Rounded(double height)
    {
        return Drawing.Spaces(Math.Round(height / Drawing.StaffSpace * 2) / 2 * Drawing.StaffSpace);
    }
}

/// <summary>How far two staves are apart, by their clefs</summary>
class StaffDistanceReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        List<Glyph> clefs = drawing.Glyphs("F clef");
        double distance;
        // The G clef of a piano is on the second line, and an F clef on the fourth
        if (clefs.Count > 1) distance = clefs[0].Y - clefs[1].Y;
        else distance = drawing.Glyphs("G clef")[0].Y - clefs[0].Y + 2 * Drawing.StaffSpace;
        double spaces = distance / Drawing.StaffSpace;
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

/// <summary>From left to right, what notes and their grace notes are drawn with</summary>
class GraceReader : IDrawingReader
{
    static readonly string[] things = { "sharp", "head", "half stem down" };

    public string Read(Drawing drawing)
    {
        SortedDictionary<double, string> parts = new SortedDictionary<double, string>();
        foreach (string thing in things)
        {
            foreach (Glyph glyph in drawing.Glyphs(thing))
            {
                bool isShared = parts.ContainsKey(glyph.X);
                parts[glyph.X] = isShared ? parts[glyph.X] + " and " + thing : thing;
            }
        }
        return string.Join(", ", parts.Values);
    }
}

/// <summary>The steps of the noteheads that are at each place, from left to right</summary>
class GraceColumnReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        SortedDictionary<double, List<int>> columns = new SortedDictionary<double, List<int>>();
        foreach (Glyph head in drawing.Glyphs("head"))
        {
            if (!columns.ContainsKey(head.X)) columns[head.X] = new List<int>();
            columns[head.X].Add((int)Math.Round(head.Y / (Drawing.StaffSpace / 2)));
        }
        List<string> parts = new List<string>();
        foreach (List<int> steps in columns.Values)
        {
            steps.Sort();
            parts.Add(string.Join(" ", steps));
        }
        return string.Join(", ", parts);
    }
}
/// <summary>Whether the slur is over all of the beams of the grace notes under it</summary>
class GraceSlurReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        Slur slur = drawing.Slurs[0];
        for (int i = 0; i < drawing.Beams.Count; i++)
        {
            if (slur.HeightAt(drawing.BeamStarts[i]) < drawing.Beams[i]) return "through a beam";
        }
        return "over all";
    }
}

/// <summary>Whether the first slur ends next to the head of the last such note, and not at the end
/// of its stem</summary>
class SmallSlurReader : IDrawingReader
{
    readonly string name;

    public SmallSlurReader(string name)
    {
        this.name = name;
    }

    public string Read(Drawing drawing)
    {
        List<Glyph> notes = drawing.Glyphs(name);
        Glyph note = notes[notes.Count - 1];
        Slur slur = drawing.Slurs[0];
        bool isBefore = slur.ToX < note.X;
        bool isNear = Math.Abs(slur.HeightAt(slur.ToX) - note.Y) < 2 * Drawing.StaffSpace;
        return isBefore && isNear ? "ends beside the head" : "ends elsewhere";
    }
}

/// <summary>Whether two beams on one side of the first sixteenth rest leave room for it</summary>
class RestBeamReader : IDrawingReader
{
    // Every glyph of the test's font reaches this far up from its place
    const double Height = 250;

    public string Read(Drawing drawing)
    {
        Glyph rest = drawing.Glyphs("sixteenth rest")[0];
        double inner = drawing.Beams[1];
        bool isClear = inner > rest.Y + Height || inner < rest.Y;
        return isClear ? "clear of the rest" : "over the rest";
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

/// <summary>Whether one thing is over or under another one; both are there once</summary>
class HeightReader : IDrawingReader
{
    readonly string name;
    readonly string other;

    public HeightReader(string name, string other)
    {
        this.name = name;
        this.other = other;
    }

    public string Read(Drawing drawing)
    {
        double height = drawing.Glyphs(name)[0].Y;
        double otherHeight = drawing.Glyphs(other)[0].Y;
        if (Math.Abs(height - otherHeight) < 0.01) return "same height";
        return height < otherHeight ? "under" : "over";
    }
}

/// <summary>Whether things that are there once are next to each other, from left to right, and
/// how far apart two letters are</summary>
class OrderReader : IDrawingReader
{
    // Each is 400 of the 1000 units of its font, which are 2.2 staff spaces
    const double LetterWidth = 0.4 * 2.2 * Drawing.StaffSpace;

    readonly string[] names;

    public OrderReader(params string[] names)
    {
        this.names = names;
    }

    public string Read(Drawing drawing)
    {
        double last = double.NegativeInfinity;
        double distance = 0;
        foreach (string name in names)
        {
            List<Glyph> glyphs = drawing.Glyphs(name);
            if (glyphs.Count != 1) return glyphs.Count + " " + name;
            if (glyphs[0].X <= last) return name + " is too far left";
            distance = glyphs[0].X - last;
            last = glyphs[0].X;
        }
        if (names.Length > 2) return "in order";
        return "in order, " + Math.Round(distance / LetterWidth, 2) + " letters apart";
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
    /// <summary>1 for its own size, and 2 for twice as large</summary>
    public readonly double Scale;

    public Glyph(string code, double x, double y, double scale)
    {
        Code = code;
        X = x;
        Y = y;
        Scale = scale;
    }
}

/// <summary>Where a tie starts and ends, the height it starts at, and the height it is pulled to
/// </summary>
class Tie
{
    public readonly double FromX;
    public readonly double ToX;
    public readonly double Start;
    public readonly double Control;

    public Tie(double fromX, double toX, double start, double control)
    {
        FromX = fromX;
        ToX = toX;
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

/// <summary>The wavy line in front of a chord, around X</summary>
class Arpeggio
{
    public readonly double X;
    public readonly double Low;
    public readonly double High;
    public readonly int Waves;

    public Arpeggio(double x, double low, double high, int waves)
    {
        X = x;
        Low = low;
        High = high;
        Waves = waves;
    }
}

/// <summary>A straight line from one note to the next</summary>
class Slide
{
    public readonly double FromX;
    public readonly double FromY;
    public readonly double ToX;
    public readonly double ToY;

    public Slide(double fromX, double fromY, double toX, double toY)
    {
        FromX = fromX;
        FromY = fromY;
        ToX = toX;
        ToY = toY;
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
        new Regex(@"<path transform=""translate\((\S+) (\S+)\)(?: scale\((\S+)\))?[^""]*"""
            + @" [^>]*glyph-(\w+)");
    static readonly Regex tiePath = new Regex(@"<path d=""M (\S+) (\S+) Q \S+ (\S+) (\S+) ");
    static readonly Regex viewBoxSides = new Regex(@"viewBox=""(\S+) \S+ (\S+) ");
    // The first group is how far a system on a page is moved to the right
    const string SystemStart = @"<g transform=""(?:translate\((\S+) 0\)|scale)";
    static readonly Regex viewBox = new Regex(@"viewBox=""\S+ (\S+) ");
    static readonly Regex slurPath =
        new Regex(@"<path d=""M (\S+) (\S+) C \S+ (\S+) \S+ (\S+) (\S+) (\S+) C ");
    static readonly Regex hairpinPath = new Regex(
        @"<path fill=""none"" [^>]*d=""M (\S+) (\S+) L (\S+) (\S+) M \S+ (\S+) L \S+ ([^""]+)""");
    // Each wave has two curves
    static readonly Regex wavePath = new Regex(
        @"<path fill=""none"" [^>]*d=""M (\S+) (\S+)(?: Q \S+ \S+ \S+ ([^"" ]+))+""");
    static readonly Regex slidePath = new Regex(
        @"<path fill=""none"" [^>]*d=""M (\S+) (\S+) L (\S+) ([^"" ]+)""");
    static readonly Regex beamPath = new Regex(@"<path d=""M (\S+) (\S+) L (\S+) ");

    static readonly Regex box = new Regex(@"<rect x=""(\S+)"" [^>]*width=""(\S+)"" height=""(\S+)""");

    // 0.12 staff spaces thick
    static readonly Regex pedalLine =
        new Regex(@"<rect x=""(\S+)"" y=""-[^>]*height=""(?:30|29\.99\d*|30\.00\d*)""");

    readonly List<Glyph> glyphs = new List<Glyph>();
    readonly List<double> boxHeights = new List<double>();

    /// <summary>Between two staff lines, in the 1000 units per em of the test's font</summary>
    public const double StaffSpace = 250;

    public readonly List<Tie> Ties = new List<Tie>();
    public readonly List<Slur> Slurs = new List<Slur>();
    /// <summary>The right ends of the brackets with an 8, 15 or 22</summary>
    public readonly List<double> OctaveHooks = new List<double>();
    public readonly List<Arpeggio> Arpeggios = new List<Arpeggio>();
    public readonly List<Slide> Slides = new List<Slide>();
    public readonly List<Hairpin> Hairpins = new List<Hairpin>();

    /// <summary>How long each dash after a word such as cresc. is, and where they start</summary>
    public const double DashLength = 0.6 * StaffSpace;
    public readonly List<double> Dashes = new List<double>();

    /// <summary>Where the brackets for the middle pedal start, which are under the staff</summary>
    public readonly List<double> PedalLines = new List<double>();

    /// <summary>The upper edge of the picture; the SVG measures down, and the glyphs up</summary>
    public readonly double Top;

    /// <summary>Where the music of a page ends when it fills its line: as far from the edge as
    /// where it starts</summary>
    public readonly double RightMargin;

    /// <summary>Where each line of the staves ends</summary>
    public readonly List<double> LineEnds = new List<double>();

    /// <summary>Where the upright boxes are; beamed notes and chords have upright stems too, so
    /// these are the barlines only in music without them</summary>
    public readonly List<double> Barlines = new List<double>();
    public readonly List<double> BarlineWidths = new List<double>();
    public readonly List<double> BarlineHeights = new List<double>();

    /// <summary>Where the brackets over the endings of a repeat have a hook</summary>
    public readonly List<double> Hooks = new List<double>();

    /// <summary>The height each beam starts at</summary>
    public readonly List<double> Beams = new List<double>();

    /// <summary>From left to right, where each of them starts and ends</summary>
    public readonly List<double> BeamStarts = new List<double>();
    public readonly List<double> BeamEnds = new List<double>();

    public Drawing(string svg)
    {
        // There is none when the score cannot be drawn
        if (svg == "") return;
        Top = -Number(viewBox.Match(svg), 1);
        Match sides = viewBoxSides.Match(svg);
        RightMargin = Number(sides, 2) + 2 * Number(sides, 1);
        foreach (Match system in Regex.Matches(svg, SystemStart + @"(?:(?!<g ).)*"))
        {
            double right = system.Groups[1].Success ? Number(system, 1) : 0;
            foreach (Match line in box.Matches(system.Value))
            {
                // Nothing else is so wide and so low
                bool isLine = Number(line, 2) > 5 * StaffSpace && Number(line, 3) < 40;
                if (isLine) LineEnds.Add(right + Number(line, 1) + Number(line, 2));
            }
        }
        foreach (Match match in glyphPath.Matches(svg))
        {
            double scale = match.Groups[3].Success ? Number(match, 3) : 1;
            glyphs.Add(new Glyph(match.Groups[4].Value, Number(match, 1), Number(match, 2),
                scale));
        }
        foreach (Match match in tiePath.Matches(svg))
        {
            Ties.Add(new Tie(Number(match, 1), Number(match, 4), Number(match, 2),
                Number(match, 3)));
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
        foreach (Match match in wavePath.Matches(svg))
        {
            // The last curve ends at the top
            Arpeggios.Add(new Arpeggio(Number(match, 1), Number(match, 2), Number(match, 3),
                match.Groups[3].Captures.Count / 2));
        }
        foreach (Match match in slidePath.Matches(svg))
        {
            Slides.Add(new Slide(
                Number(match, 1), Number(match, 2), Number(match, 3), Number(match, 4)));
        }
        foreach (Match match in pedalLine.Matches(svg)) PedalLines.Add(Number(match, 1));
        foreach (Match match in box.Matches(svg))
        {
            boxHeights.Add(Number(match, 3));
            if (Math.Abs(Number(match, 3) - 2 * StaffSpace) < 0.01)
            {
                Hooks.Add(Number(match, 1));
                continue;
            }
            if (Math.Abs(Number(match, 3) - 0.8 * StaffSpace) < 0.01)
            {
                OctaveHooks.Add(Number(match, 1));
                continue;
            }
            bool isDash = Math.Abs(Number(match, 2) - DashLength) < 0.01
                && Math.Abs(Number(match, 3) - 0.11 * StaffSpace) < 0.01;
            if (isDash) Dashes.Add(Number(match, 1));
            if (Number(match, 3) <= Number(match, 2)) continue;
            Barlines.Add(Number(match, 1));
            BarlineWidths.Add(Number(match, 2));
            BarlineHeights.Add(Number(match, 3));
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

    /// <summary>The glyphs of the text fonts</summary>
    public List<Glyph> Letters()
    {
        List<Glyph> found = new List<Glyph>();
        foreach (Glyph glyph in glyphs)
        {
            // Those of the music font come later
            if (Convert.ToInt32(glyph.Code, 16) < 0xE000) found.Add(glyph);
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
        if (thing == "octave hook") return OctaveHooks.Count;
        if (thing == "pedal line") return PedalLines.Count;
        if (thing == "arpeggio") return Arpeggios.Count;
        if (thing == "slide") return Slides.Count;
        if (thing == "slur") return Slurs.Count;
        if (thing == "beam") return Beams.Count;
        if (thing == "barline") return Barlines.Count;
        if (thing == "hook") return Hooks.Count;
        return Glyphs(thing).Count;
    }

    /// <summary>The code points of the music font</summary>
    static string Code(string name)
    {
        // A letter of the text font
        if (name.StartsWith("letter ")) return ((int)name[7]).ToString("X");
        switch (name)
        {
            case "brace": return "E000";
            case "G clef": return "E050";
            case "C clef": return "E05C";
            case "F clef": return "E062";
            case "small G clef": return "E07A";
            case "small C clef": return "E07B";
            case "small F clef": return "E07C";
            case "clef 8": return "E07D";
            case "clef 15": return "E07E";
            case "digit 1": return "E081";
            case "digit 2": return "E082";
            case "digit 3": return "E083";
            case "digit 4": return "E084";
            case "digit 8": return "E088";
            case "common time": return "E08A";
            case "cut time": return "E08B";
            case "head": return "E0A4";
            case "double whole head": return "E0A0";
            case "whole head": return "E0A2";
            case "half head": return "E0A3";
            case "eighth flag up": return "E240";
            case "eighth flag down": return "E241";
            case "sixteenth flag up": return "E242";
            case "thirty-second flag up": return "E244";
            case "64th flag up": return "E246";
            case "64th flag down": return "E247";
            case "128th flag up": return "E248";
            case "128th flag down": return "E249";
            case "double whole": return "E1D0";
            case "whole": return "E1D2";
            case "half stem up": return "E1D3";
            case "half stem down": return "E1D4";
            case "quarter stem up": return "E1D5";
            case "quarter stem down": return "E1D6";
            case "eighth stem up": return "E1D7";
            case "eighth stem down": return "E1D8";
            case "thirty-second stem up": return "E1DB";
            case "64th stem down": return "E1DE";
            case "128th stem up": return "E1DF";
            case "128th stem down": return "E1E0";
            case "dot": return "E1E7";
            case "flat": return "E260";
            case "natural": return "E261";
            case "sharp": return "E262";
            case "left parenthesis": return "E26A";
            case "right parenthesis": return "E26B";
            case "double sharp": return "E263";
            case "double flat": return "E264";
            case "natural flat": return "E267";
            case "natural sharp": return "E268";
            case "whole rest": return "E4E3";
            case "quarter rest": return "E4E5";
            case "eighth rest": return "E4E6";
            case "sixteenth rest": return "E4E7";
            case "thirty-second rest": return "E4E8";
            case "64th rest": return "E4E9";
            case "128th rest": return "E4EA";
            case "double whole rest": return "E4E2";
            case "triplet": return "E883";
            case "tremolo 1": return "E220";
            case "tremolo 2": return "E221";
            case "tremolo 3": return "E222";
            case "tremolo 4": return "E223";
            case "tuplet 0": return "E880";
            case "tuplet 1": return "E881";
            case "tuplet 5": return "E885";
            case "tuplet 7": return "E887";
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
            case "marcato above": return "E4AC";
            case "marcato below": return "E4AD";
            case "portato below": return "E4B3";
            case "fermata": return "E4C0";
            case "fermata below": return "E4C1";
            case "pedal": return "E650";
            case "segno": return "E047";
            case "coda": return "E048";
            case "star": return "E655";
            case "long fermata": return "E4C8";
            case "down bow": return "E610";
            case "down bow below": return "E611";
            case "up bow below": return "E613";
            case "grace slash": return "E564";
            case "grace slash below": return "E565";
            case "trill": return "E566";
            case "trill wave": return "EAA4";
            case "mordent": return "E56D";
            case "turn": return "E567";
            case "open": return "E5E7";
            case "harmonic": return "E614";
            case "finger 0": return "ED10";
            case "finger 1": return "ED11";
            case "finger 2": return "ED12";
            case "finger 3": return "ED13";
            case "finger 4": return "ED14";
            case "up bow": return "E612";
            case "8": return "E510";
            case "15": return "E514";
            case "22": return "E517";
            case "breath": return "E4CE";
            case "caesura": return "E4D1";
            case "repeat dot": return "E044";
            case "p": return "E520";
            case "mf": return "E52D";
            case "sfz": return "E539";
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
