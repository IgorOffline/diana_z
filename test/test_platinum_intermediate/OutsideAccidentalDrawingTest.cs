using System;
using System.Collections.Generic;
using NUnit.Framework;

/// <summary>Small accidentals over the staff, and stems in several voices that go by their notes
/// </summary>
[TestFixture]
public class OutsideAccidentalDrawingTest : DrawingTest
{
    const string On = @"\set suggestAccidentals = ##t ";

    [TestCase("cis''4 dis' r2", "front front")]
    [TestCase(On + "cis''4 dis' r2", "over over")]
    [TestCase(@"\once " + On + "cis''4 dis' r2", "over front")]
    // As usual, only where one is needed
    [TestCase(On + "cis''4 cis''~ cis'' cis''", "over")]
    [TestCase(On + "<cis'' eis''>4 r r2", "over over higher")]
    [TestCase(On + @"\grace dis''8 cis''4 r r2", "over over")]
    [TestCase(On + @"\voiceTwo cis''4 r r2", "under")]
    [TestCase(@"<< { " + On + "gis''2 a'' } \\\\ { " + On + "cis'2 d' } >>", "under over higher")]
    public void PlacesOfSharps(string music, string expected)
    {
        string staff = @"\new Staff { " + music + " }";
        Assert.That(DrawScore(new SharpPlaceReader(), staff), Is.EqualTo(expected));
    }

    [TestCase(@"<< { e''4 e'' e'' e'' } \\ { s1 } >>", "up up up up")]
    [TestCase(@"<< { e''4 \stemNeutral e'' e' \stemUp e'' } \\ { s1 } >>", "up down up up")]
    [TestCase(@"<< { s1 } \\ { e'4 \stemNeutral e' e'' \stemDown e' } >>", "down up down down")]
    [TestCase(@"\voiceOne e''4 \stemNeutral e'' e' \oneVoice e''", "up down up down")]
    // A number turns its voice, from its place up to the next one
    [TestCase(@"<< { e''4 \voiceTwo e'' \voiceOne e'' e'' } \\ { s1 } >>", "up down up up")]
    [TestCase(@"<< { s1 } \\ { e'4 \voiceOne e' \oneVoice e' e'' } >>", "down up up down")]
    [TestCase(
        @"<< \new Voice { \voiceTwo e''4 e'' \voiceThree e'' e'' } \new Voice { \voiceOne s1 } >>",
        "down down up up")]
    public void StemsInSeveralVoices(string music, string expected)
    {
        string staff = @"\new Staff { " + music + " }";
        Assert.That(DrawScore(new StemWayReader(), staff), Is.EqualTo(expected));
    }

    // Ties go to the side of the stems, also from one << >> into the next
    [TestCase(@"<< { e''4~ e'' \voiceTwo e''~ e'' } \\ { s1 } >>", "up, down")]
    [TestCase(@"<< { c''2~ } \\ { e'2~ } >> << { c''2 } \\ { e'2 } >>", "up, down")]
    public void TiesInSeveralVoices(string music, string expected)
    {
        string staff = @"\new Staff { " + music + " }";
        Assert.That(DrawScore(new TieReader(), staff), Is.EqualTo(expected));
    }
}

/// <summary>For each sharp from left to right whether it is in front of a note, or small and over
/// or under the staff; higher when it is right over the one before it</summary>
class SharpPlaceReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        // It is around the second line of the staff
        double middle = drawing.Glyphs("G clef")[0].Y + Drawing.StaffSpace;
        List<string> places = new List<string>();
        double lastX = double.MinValue;
        double lastY = double.MinValue;
        List<Glyph> sharps = drawing.Glyphs("sharp");
        sharps.Sort(ComparePlaces);
        foreach (Glyph sharp in sharps)
        {
            string place = "front";
            if (sharp.Scale < 0.9) place = sharp.Y > middle ? "over" : "under";
            bool isHigher = sharp.Y > lastY + Drawing.StaffSpace;
            if (Math.Abs(lastX - sharp.X) < 1 && isHigher) place += " higher";
            places.Add(place);
            lastX = sharp.X;
            lastY = sharp.Y;
        }
        return string.Join(" ", places);
    }

    static int ComparePlaces(Glyph one, Glyph other)
    {
        bool isStacked = Math.Abs(one.X - other.X) < 1;
        return isStacked ? one.Y.CompareTo(other.Y) : one.X.CompareTo(other.X);
    }
}

/// <summary>Where the stem of each quarter goes, from left to right</summary>
class StemWayReader : IDrawingReader
{
    public string Read(Drawing drawing)
    {
        SortedDictionary<double, string> ways = new SortedDictionary<double, string>();
        foreach (Glyph note in drawing.Glyphs("quarter stem up")) ways.Add(note.X, "up");
        foreach (Glyph note in drawing.Glyphs("quarter stem down")) ways.Add(note.X, "down");
        return string.Join(" ", ways.Values);
    }
}
