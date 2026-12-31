using System;
using System.Collections.Generic;
using NUnit.Framework;

/// <summary>Music turned around: \retrograde, \inversion, \modalTranspose and \modalInversion
/// </summary>
[TestFixture]
public class LunaTurnTest : LunaTranslatorTest
{
    private const string InScale = @"\modalTranspose c d { c d e f g a b } ";
    private const string OnlyNotes =
        @" a \retrograde can have only notes, chords, rests, tuplets and bar checks in it: write"
        + @" anything else, such as a \clef, a \stemUp, grace notes or a \repeat, before or"
        + " after it";

    // As far as a note is over the first pitch, it is under the second one then
    [TestCase(@"\inversion c' c' { c'4 d' e' g }", "C4 Bb3 Ab3 F4")]
    [TestCase(@"\inversion c' d' { c'4 e' <c' g'> }", "D4 Bb3 <D4 G3>")]
    [TestCase(@"\inversion c' c' { d'4 8 } 8", "Bb3 Bb3 Bb3")]
    // Each one goes by what is in it, and a \fixed only by what has no octaves of its own
    [TestCase(@"\transpose c d \inversion c' c' { c'4 e' }", "D4 Bb3")]
    [TestCase(@"\inversion c' c' \transpose c d { c'4 e' }", "Bb3 Gb3")]
    [TestCase(@"\fixed c'' { \inversion c d { c4 e \relative c { e } } }", "D5 Bb4 Bb2")]
    [TestCase(@"\inversion c' c' \relative { c'4 e g }", "C4 Ab3 F3")]
    // By the places in the scale, which is in every octave
    [TestCase(InScale + "{ c'4 e' b' c, }", "D4 F4 C5 D2")]
    [TestCase(@"\modalTranspose e c { c d e f g a b } { c'4 e' }", "A3 C4")]
    [TestCase(@"\modalTranspose c d { c d e g a } { e'4 a' }", "G4 C5")]
    [TestCase(@"\modalInversion c' e' { c d e f g a b } { c'4 d' e' b'' }", "E4 D4 C4 F2")]
    [TestCase(@"\retrograde { c4 d8 e f2 }", "F3 E3 D3 C3")]
    [TestCase(@"\retrograde \relative { c'4 e g | }", "G4 E4 C4")]
    [TestCase(@"\retrograde \inversion c' c' { c'4 d' e' }", "Ab3 Bb3 C4")]
    [TestCase(@"\retrograde { c4 \retrograde { d e } f }", "F3 D3 E3 C3")]
    // A length alone has its note before the music is turned around
    [TestCase(@"\retrograde { c4 8 <d f>4 q8 }", "<D3 F3> <D3 F3> C3 C3")]
    [TestCase(@"\retrograde { c4 d } 4", "D3 C3 C3")]
    public void PitchesTurnAround(string music, string expected)
    {
        Assert.That(PitchesOf(TranslateMusic(music)), Is.EqualTo(expected));
    }

    // What goes from note to note starts where it ended; the other signs stay at their notes
    [TestCase(@"\retrograde { c'4( d'8) e'-. }", "e'8-. d'8( c'4)")]
    [TestCase(@"\retrograde { c'4\( d'8( e'\)) }", @"e'8\(( d'8) c'4\)")]
    [TestCase(@"\retrograde { c'4~ 8 d'\glissando e' }", @"e'8\glissando d'8 c'8~ c'4")]
    [TestCase(@"\retrograde { c'8[ d' e'] f' }", "f'8 e'8[ d'8 c'8]")]
    [TestCase(
        @"\retrograde { c'4\sustainOn d'\sustainOff e'\startTrillSpan f'\stopTrillSpan }",
        @"f'4\startTrillSpan e'4\stopTrillSpan d'4\sustainOn c'4\sustainOff")]
    // Each hairpin gets softer
    [TestCase(@"\retrograde { c'4\< d'\!\> e'\!\p }", @"e'4\>\p d'4\!\> c'4\!")]
    [TestCase(
        @"\retrograde { \tuplet 3/2 { c'8 d' e' } \tuplet 3/2 { f'4 g'8 } }",
        @"\tuplet 3/2 { g'8 f'4 } \tuplet 3/2 { e'8 d'8 c'8 }")]
    [TestCase(@"\repeat unfold 2 \m \retrograde \m", "c'4( d'4) c'4( d'4) d'4( c'4)")]
    public void SignsTurnAround(string music, string same)
    {
        string rust = TranslateFile(
            "music m { c'4( d') } music a { " + music + " } music b { " + same + " }");
        string[] blocks = rust.Split("pub fn ");
        Assert.That(blocks, Has.Length.EqualTo(4), rust);
        Assert.That(blocks[2].Trim().Substring(1), Is.EqualTo(blocks[3].Trim().Substring(1)));
    }

    // An \inversion moves the notes but not the key
    [TestCase(@"\inversion c' c' { \key g \major c'4 }", "G")]
    [TestCase(@"\transpose c d \inversion c' c' { \key g \major c'4 }", "A")]
    [TestCase(@"\inversion c' c' \transpose c d { \key g \major c'4 }", "A")]
    public void OnlyATransposeMovesAKey(string music, string expected)
    {
        Assert.That(
            TranslateFile("music m { " + music + " }"),
            Does.Contain(".with_key(Key { letter: Letter::" + expected + ","));
    }

    [TestCase(@"\retrograde { c4 \clef bass d }", "1:28:" + OnlyNotes)]
    [TestCase(@"\retrograde { \grace d8 c4 }", "1:25:" + OnlyNotes)]
    [TestCase(@"\retrograde { << { c'4 } \\ { e4 } >> }", "1:25:" + OnlyNotes)]
    [TestCase(
        @"\retrograde { \repeat unfold 2 { c4 } }",
        @"1:11: a \repeat unfold inside \retrograde is not supported: write it around the"
            + @" \retrograde, or write out its notes")]
    [TestCase(@"\retrograde { c4( d }", "1:27: this slur never ends: a later note needs a ), like"
        + " d4( e)")]
    [TestCase(
        @"\retrograde { c4\< d\f }",
        @"1:27: a \< in a \retrograde needs a \! at its end, also where a dynamic such as \f comes"
            + " there: that is where it starts when it is turned around")]
    [TestCase(
        @"\retrograde { c4\! }",
        @"1:27: this \! in a \retrograde ends no hairpin of the same \retrograde")]
    [TestCase(
        @"\retrograde { c4\sustainOn d }",
        @"1:27: a \sustainOn in a \retrograde needs its \sustainOff in it too")]
    [TestCase(
        @"\retrograde { c4 d~ } d",
        @"1:29: this ~ goes to no note in the \retrograde that it is in, so it cannot be turned"
            + " around")]
    [TestCase(
        @"\retrograde { <c~ e>4 c }",
        @"1:27: a ~ for one note of a chord is not supported in a \retrograde: write it after the"
            + " chord, as in <c e>4~")]
    [TestCase(
        @"c4 \retrograde { 8 d }",
        "1:28: a length alone repeats the last note or chord, as in c4 8, but there is none before"
            + @" it in this \retrograde")]
    [TestCase(
        @"\retrograde { \after 8 \f c4 }",
        @"1:37: an \after in a \retrograde is not supported")]
    [TestCase(
        @"\relative { c'4 \retrograde { d e } }",
        @"1:27: a \retrograde inside \relative is not supported: write the \relative inside of it,"
            + @" as in \retrograde \relative { c'4 d }")]
    [TestCase(
        @"\relative { c'4 \inversion c c { d e } }",
        @"1:27: a \inversion inside \relative is not supported: write the \relative inside of it,"
            + @" as in \inversion ... \relative { c'4 d }")]
    [TestCase(
        @"\fixed c' \retrograde \relative { c'4 }",
        @"1:33: a \relative inside both \fixed and \retrograde is not supported: write the notes in"
            + @" it with the octaves of the \fixed")]
    [TestCase(
        @"\inversion c c \chordmode { c1 }",
        @"1:39: a \chordmode inside \inversion is not supported: write out the notes of this chord,"
            + " as in <c e g>4")]
    [TestCase(
        InScale + "{ cis'4 }",
        "1:51: this C#4 is not in the scale { C3 D3 E3 F3 G3 A3 B3 } of the \\modalTranspose around"
            + " it, so it has no place to go to")]
    [TestCase(
        @"\modalTranspose c fis { c d e } { c4 }",
        "1:29: this F#3 is not in the scale { C3 D3 E3 }")]
    [TestCase(
        @"\modalTranspose c d { c4 d e } { c4 }",
        "1:34: the notes of a scale have no lengths, as in { c d e f g a b }")]
    [TestCase(
        @"\modalTranspose c d { c d c } { c4 }",
        "1:37: the notes of a scale go up, and all are within one octave, as in { c d e f g a b }:"
            + " C3 is not over the one before it")]
    [TestCase(
        @"\modalTranspose c d { c d c' } { c4 }",
        "1:37: the notes of a scale go up, and all are within one octave, as in { c d e f g a b }:"
            + " C4 is too high")]
    [TestCase(
        @"\inversion cisis' c' { ceses'4 }",
        @"1:34: \inversion gives this ceses 4 sharps, but a note has at most 2: transpose to the"
            + " same pitch by another name, such as des for cis")]
    public void WhatCannotBeTurnedAround(string music, string expected)
    {
        Assert.That(TranslateMusic(music), Is.EqualTo(expected));
    }

    /// <summary>"C3 Quarter, [C3 E3] Half" -> "C3 [C3 E3]", with other brackets; an error stays as
    /// it is</summary>
    internal static string PitchesOf(string notes)
    {
        List<string> pitches = new List<string>();
        foreach (string note in notes.Split(", "))
        {
            int end = note.StartsWith('<') ? note.IndexOf('>') + 1 : note.IndexOf(' ');
            if (end <= 0 || char.IsDigit(notes[0]))
            {
                return notes;
            }
            pitches.Add(note.Substring(0, end));
        }
        return string.Join(" ", pitches);
    }
}
