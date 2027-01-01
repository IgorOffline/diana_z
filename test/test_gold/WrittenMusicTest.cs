using NUnit.Framework;

/// <summary>How music is written: keys, lengths, notes that barlines cut, and beams</summary>
[TestFixture]
public partial class WrittenMusicTest : MusicTest
{
    // How many sharps a key has, or flats when below zero, around the circle of fifths
    [TestCase(@"c \lydian", "1")]
    [TestCase(@"g \mixolydian", "0")]
    [TestCase(@"d \dorian", "0")]
    [TestCase(@"e \phrygian", "0")]
    [TestCase(@"b \locrian", "0")]
    [TestCase(@"bes \dorian", "-4")]
    [TestCase(@"cis \locrian", "2")]
    [TestCase(@"fis \lydian", "7")]
    [TestCase(@"c \major", "0")]
    [TestCase(@"d \major", "2")]
    [TestCase(@"f \major", "-1")]
    [TestCase(@"cis \major", "7")]
    [TestCase(@"a \minor", "0")]
    [TestCase(@"d \minor", "-1")]
    [TestCase(@"fis \minor", "3")]
    [TestCase(@"gis \minor", "5")]
    [TestCase(@"bes \major", "-2")]
    [TestCase(@"ces \major", "-7")]
    [TestCase(@"ees \minor", "-6")]
    [TestCase(@"dis \major", "9")]
    [TestCase(@"bes \minor", "-5")]
    [TestCase(@"feses \major", "-15")]
    public void HowManySharpsAKeyHas(string key, string expected)
    {
        Assert.That(Fifths(key), Is.EqualTo(expected));
    }

    // What the key does to a letter: 1 for a sharp, -1 for a flat, and twice as much for double
    // ones
    [TestCase(@"d \major", "f", "1")]
    [TestCase(@"d \major", "c", "1")]
    [TestCase(@"d \major", "g", "0")]
    [TestCase(@"f \major", "b", "-1")]
    [TestCase(@"f \major", "e", "0")]
    [TestCase(@"ees \major", "b", "-1")]
    [TestCase(@"ees \major", "e", "-1")]
    [TestCase(@"ees \major", "a", "-1")]
    [TestCase(@"ees \major", "d", "0")]
    [TestCase(@"cis \major", "f", "1")]
    [TestCase(@"cis \major", "b", "1")]
    [TestCase(@"dis \major", "f", "2")]
    [TestCase(@"dis \major", "c", "2")]
    [TestCase(@"dis \major", "g", "1")]
    [TestCase(@"dis \major", "b", "1")]
    [TestCase(@"fes \major", "b", "-2")]
    [TestCase(@"fes \major", "e", "-1")]
    [TestCase(@"fes \major", "f", "-1")]
    [TestCase(@"g \dorian", "b", "-1")]
    [TestCase(@"g \dorian", "e", "0")]
    [TestCase(@"cisis \major", "f", "2")]
    [TestCase(@"cisis \major", "b", "2")]
    public void WhatTheKeyDoesToALetter(string key, string letter, string expected)
    {
        Assert.That(Alteration(key, letter), Is.EqualTo(expected));
    }

    // In ticks, 20160 to a quarter: a dot adds half, and a second one a quarter more
    [TestCase("4", "20160")]
    [TestCase("4.", "30240")]
    [TestCase("4..", "35280")]
    [TestCase("16..", "8820")]
    [TestCase("32", "2520")]
    [TestCase("64..", "2205")]
    [TestCase("256", "315")]
    [TestCase(@"\longa.", "483840")]
    [TestCase("4*2/3", "13440")]
    [TestCase("4.*1/9", "3360")]
    public void LengthsInTicks_Ticks(string length, string expected)
    {
        Assert.That(Ticks(length), Is.EqualTo(expected));
    }

    [TestCase("7/4", "141120")]
    [TestCase("6/8", "60480")]
    [TestCase("3/64", "3780")]
    public void LengthsInTicks_BarTicks(string time, string expected)
    {
        Assert.That(BarTicks(time), Is.EqualTo(expected));
    }

    [TestCase("R1*2 r1", "rbar4 rbar4 r1")]
    [TestCase(@"\time 5/4 R1*5/4 d1", @"\time 5/4 rbar5 d1")]
    [TestCase(@"R1\p\fermata d1", @"rbar4\p\fermata d1")]
    public void RestForEachBar(string notes, string expected)
    {
        Assert.That(Written(notes), Is.EqualTo(expected));
    }

    // The letters have no I, and go on with two after the Z
    [TestCase(@"r2. \mark \default d2 \mark 26 e2", @"r2. \mark A d2 \mark AA e2")]
    [TestCase(
        @"\mark 8 d4 \mark 9 d \mark 25 d \mark 26 d",
        @"\mark H d4 \mark J d4 \mark Z d4 \mark AA d4")]
    [TestCase(
        @"\mark 50 d4 \mark 51 d \mark 650 d \mark 651 d",
        @"\mark AZ d4 \mark BA d4 \mark ZZ d4 \mark AAA d4")]
    [TestCase(@"\mark ""Solo"" d1", @"\mark Solo d1")]
    public void LettersOfMarks(string notes, string expected)
    {
        Assert.That(Written(notes), Is.EqualTo(expected));
    }

    [Test]
    public void NewTimeRightAfterAPickup()
    {
        string bars = Answer("bars(" + LunaMusic.Meter(@"4/4 \partial 4") + ", &["
            + NewTimeAfterPickup() + "])");

        Assert.That(
            bars, Is.EqualTo("0: 0 to 80640, 1: 80640 to 141120, 2: 141120 to 201600"));
    }

    [TestCase(@"\repeat volta 2 { d2. e2 } d2.", "|: d2. e2 :| 2 d2.")]
    [TestCase(
        @"\repeat volta 2 { d1 } \alternative { { d2. } { e2. } } e2",
        "|: d1 [1 d2. ] [2 e2. ] e2")]
    [TestCase(
        @"\repeat volta 3 { d1 } \alternative { { d1. } { e1 } } e2",
        "|: d1 [1-2 d1. ] [3 e1 ] e2")]
    [TestCase(
        @"\repeat volta 3 { \repeat volta 2 { d1. } } d2", "|: |: d1. :| 2 :| 3 d2")]
    public void RepeatSignsAndEndings(string notes, string expected)
    {
        Assert.That(Written(notes), Is.EqualTo(expected));
    }

    [TestCase("d4 e4 r2", "d4 e4 r2")]
    [TestCase(@"\repeat volta 2 { d4 e4 } r2", "d4 e4 d4 e4 r2")]
    [TestCase(@"d4 \repeat volta 3 { e4 } \repeat volta 2 { fis4 } r4", "d4 e4 e4 e4 fis4 fis4 r4")]
    [TestCase(@"\repeat volta 2 { \tempo ""a"" d4 e4 }", @"\tempo ""a"" d4 e4 \tempo ""a"" d4 e4")]
    [TestCase(
        @"\repeat volta 2 { \tempo 4 = 90 d4\p e4( } d4)",
        @"\tempo 4 = 90 d4\p e4( \tempo 4 = 90 d4\p e4( d4)")]
    public void WhatIsBetweenRepeatSignsIsPlayedAsOftenAsTheSecondOneSays(
        string notes, string expected)
    {
        Assert.That(Unfold(notes), Is.EqualTo(expected));
    }

    [TestCase(@"\repeat volta 2 { d1 } \alternative { { e4 } { fis4 } } r4", "d1 e4 d1 fis4 r4")]
    [TestCase(
        @"e1 \repeat volta 4 { d1 } \alternative { { e4 } { fis4 } { g4 } } r4",
        "e1 d1 e4 d1 e4 d1 fis4 d1 g4 r4")]
    [TestCase(
        @"\repeat volta 2 { d1 } \alternative { { e4 } { fis1 } } \repeat volta 2 { g1 }",
        "d1 e4 d1 fis1 g1 g1")]
    [TestCase(
        @"\repeat volta 3 { d1 } \alternative { \volta 1,3 { e4 } \volta 2 { fis4 } } r4",
        "d1 e4 d1 fis4 d1 e4 r4")]
    [TestCase(
        @"\repeat volta 4 { d1 } \alternative { \volta 1,2 { e4 } \volta 3,4 { fis4 } } r4",
        "d1 e4 d1 e4 d1 fis4 d1 fis4 r4")]
    [TestCase(
        @"\repeat volta 3 { d1 } \alternative { \volta 1 { e4 } \volta 3 { fis4 } \volta 2 {"
            + " g4 } }",
        "d1 e4 d1 g4 d1 fis4")]
    [TestCase(
        @"\repeat volta 2 { d4 \repeat volta 3 { r2. } \alternative { \volta 1,3 { e1 } \volta 2 {"
            + " g1 } } }",
        "d4 r2. e1 r2. g1 r2. e1 d4 r2. e1 r2. g1 r2. e1")]
    public void EveryPassHasItsOwnEnding(string notes, string expected)
    {
        Assert.That(Unfold(notes), Is.EqualTo(expected));
    }

    [TestCase(
        @"\repeat volta 2 { d4 \repeat volta 2 { e4 } fis4 } r4",
        "d4 e4 e4 fis4 d4 e4 e4 fis4 r4")]
    [TestCase(@"\repeat volta 2 { \repeat volta 2 { d4 } e4 }", "d4 d4 e4 d4 d4 e4")]
    [TestCase(@"\repeat volta 2 { d4 \repeat volta 3 { e4 } } r4", "d4 e4 e4 e4 d4 e4 e4 e4 r4")]
    [TestCase(@"\repeat volta 2 { \repeat volta 2 { d4 } } r4", "d4 d4 d4 d4 r4")]
    [TestCase(
        @"\repeat volta 2 { d4 \repeat volta 2 { e4 \repeat volta 2 { fis4 } } } r4",
        "d4 e4 fis4 fis4 e4 fis4 fis4 d4 e4 fis4 fis4 e4 fis4 fis4 r4")]
    [TestCase(
        @"\repeat volta 2 { d4 \repeat volta 2 { e4 } \repeat volta 2 { fis4 } } r4",
        "d4 e4 e4 fis4 fis4 d4 e4 e4 fis4 fis4 r4")]
    public void RepeatInsideAnotherOneIsPlayedAsOftenInEachPass(string notes, string expected)
    {
        Assert.That(Unfold(notes), Is.EqualTo(expected));
    }

    [TestCase(
        @"\repeat volta 2 { \repeat volta 2 { d1 } \alternative { { e1 } { fis1 } } } r1",
        "d1 e1 d1 fis1 d1 e1 d1 fis1 r1")]
    [TestCase(
        @"\repeat volta 2 { d1 \repeat volta 2 { e1 } } \alternative { { fis1 } { g1 } } r1",
        "d1 e1 e1 fis1 d1 e1 e1 g1 r1")]
    [TestCase(
        @"\repeat volta 2 { d1 } \alternative { { \repeat volta 2 { e1 } } { fis1 } } r1",
        "d1 e1 e1 d1 fis1 r1")]
    [TestCase(
        @"\repeat volta 2 { d1 } \alternative { { e1 } { \repeat volta 2 { fis1 } } } r1",
        "d1 e1 d1 fis1 fis1 r1")]
    [TestCase(
        @"\repeat volta 3 { d1 } \alternative { { \repeat volta 2 { e1 } \alternative { { fis1 }"
            + @" { g1 } } } { a1 } } r1",
        "d1 e1 fis1 e1 g1 d1 e1 fis1 e1 g1 d1 a1 r1")]
    public void RepeatsInsideAnotherOneMayHaveEndings(string notes, string expected)
    {
        Assert.That(Unfold(notes), Is.EqualTo(expected));
    }
}
