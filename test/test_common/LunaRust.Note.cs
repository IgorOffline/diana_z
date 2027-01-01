using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

/// <summary>The words for single notes, pitches, signs, verses, syllables and repeats</summary>
public static partial class LunaRust
{
    static string Note(Match match)
    {
        string kind = match.Groups[1].Value;
        List<string> notes = PitchList(match.Groups[2].Value);
        foreach (Match one in tiedNote.Matches(match.Groups[6].Value))
        {
            notes[int.Parse(one.Groups[1].Value)] += "~";
        }
        string pitches = string.Join(" ", notes);
        string duration = match.Groups[3].Value;
        int dots = int.Parse(match.Groups[4].Value);
        if (kind == "chord" || kind.StartsWith("drums")) pitches = "<" + pitches + ">";
        if (kind == "rest") pitches = "-";
        if (kind == "skip") pitches = "s";
        string marks = match.Groups[6].Value;
        Match height = placedRest.Match(marks);
        if (height.Success) pitches += " at " + Pitches(height.Groups[1].Value);
        Dictionary<string, string> sides = new Dictionary<string, string>();
        foreach (Match one in side.Matches(marks))
        {
            string sign = one.Groups[1].Value + one.Groups[2].Value;
            sides[sign] = " (" + one.Groups[3].Value.ToLowerInvariant() + ")";
        }
        marks = side.Replace(marks, "");
        foreach (Match one in besideHead.Matches(marks))
        {
            sides[one.Groups[1].Value] = " (" + one.Groups[2].Value.ToLowerInvariant() + ")";
        }
        marks = besideHead.Replace(marks, "");
        Dictionary<string, string> styles = new Dictionary<string, string>();
        foreach (Match one in curveStyle.Matches(marks))
        {
            styles[one.Groups[1].Value] = " " + one.Groups[2].Value;
        }
        marks = curveStyle.Replace(marks, "");
        string tie = marks.Contains(".tied()") ? "~" : "";
        string slur = marks.Contains(".slur_end") ? ")" + At(marks, "slur_end") : "";
        if (sides.ContainsKey("Stem")) slur += " stem" + sides["Stem"];
        if (sides.ContainsKey("Tie")) slur += " tie" + sides["Tie"];
        if (styles.ContainsKey("Tie")) slur += " tie" + styles["Tie"];
        if (marks.Contains(".slur_start"))
        {
            slur += "(" + At(marks, "slur_start") + Side(sides, "Slur") + Side(styles, "Slur");
        }
        // The ( of grace notes is in front of all of them
        else if (sides.ContainsKey("Slur") || styles.ContainsKey("Slur"))
        {
            slur += " slur" + Side(sides, "Slur") + Side(styles, "Slur");
        }
        // Longer slurs, trills with a wavy line, and words with a dashed one
        if (marks.Contains(".going_on(true)")) slur += " goes on";
        if (marks.Contains(".phrase_end")) slur += @"\)" + At(marks, "phrase_end");
        if (marks.Contains(".phrase_start"))
        {
            slur += @"\(" + At(marks, "phrase_start") + Side(sides, "Phrase");
            slur += Side(styles, "Phrase");
        }
        foreach (Match one in labeledSlur.Matches(marks))
        {
            bool isStart = one.Groups[1].Value == "start";
            string sign = one.Groups[2].Value;
            slur += @" \=" + one.Groups[4].Value + (one.Groups[3].Value == "Phrase" ? @"\" : "");
            slur += isStart ? "(" : ")";
            if (one.Groups[5].Success) slur += " " + one.Groups[5].Value;
            if (isStart) slur += Side(sides, sign) + Side(styles, sign);
        }
        if (marks.Contains(".trill_line_end()")) slur += " wave ends";
        if (marks.Contains(".trill_line_start()")) slur += " wave" + Side(sides, "TrillLine");
        Match second = trillNote.Match(marks);
        if (second.Success)
        {
            slur += " with " + Pitches(second.Groups[1].Value);
            if (second.Groups[2].Value == "true") slur += "!";
        }
        if (marks.Contains(".words_line_end()")) slur += " dashes end";
        Match dashed = wordsLine.Match(marks);
        if (dashed.Success)
        {
            slur += " '" + dashed.Groups[1].Value + "' - - -" + Side(sides, "WordsLine");
        }
        string tuplet = Tuplet(match.Groups["notes"], match.Groups["normal"]);
        if (match.Groups["scale"].Success)
        {
            string scale = match.Groups["scale"].Value + "/" + match.Groups["scaleBy"].Value;
            tuplet = "*" + scale + tuplet;
        }
        string last = TupletEnd(match.Groups[5].Value);
        if (match.Groups["exact"].Success) last += " (" + match.Groups["exact"].Value + ")";
        // The end of an inner one is right after its number
        tuplet += Tuplet(match.Groups["innerNotes"], match.Groups["innerNormal"]);
        tuplet += TupletEnd(match.Groups["inner"].Value);
        last += Side(sides, "Tuplet");
        Match loud = dynamic.Match(marks);
        string loudness = loud.Success ? " " + loud.Groups[1].Value.ToLowerInvariant() : "";
        loudness += Side(sides, "Dynamic");
        if (marks.Contains(".hairpin_end()")) loudness = " !" + loudness;
        foreach (Match up in pedalUp.Matches(marks)) loudness += " " + up.Groups[1].Value + " up";
        foreach (Match down in pedalDown.Matches(marks))
        {
            loudness += " " + down.Groups[1].Value + " down";
        }
        if (marks.Contains("HairpinWord::Crescendo")) loudness += " cresc.";
        if (marks.Contains("HairpinWord::Decrescendo")) loudness += " decresc.";
        if (marks.Contains("HairpinWord::ShortDecrescendo")) loudness += " decr.";
        if (marks.Contains("HairpinWord::Diminuendo")) loudness += " dim.";
        if (marks.Contains("Hairpin::Crescendo")) loudness += " <";
        if (marks.Contains("Hairpin::Decrescendo")) loudness += " >";
        loudness += Side(sides, "Hairpin");
        Match bent = bend.Match(marks);
        if (bent.Success) slur += " bends " + bent.Groups[1].Value;
        if (marks.Contains(".with_open_tie_after()")) slur += " rings";
        if (marks.Contains(".with_open_tie_before()")) slur += " tied from nothing";
        foreach (Match one in ringingNote.Matches(marks)) slur += " rings " + one.Groups[1].Value;
        foreach (Match one in noteFromNothing.Matches(marks))
        {
            slur += " tied from nothing " + one.Groups[1].Value;
        }
        foreach (Match one in heads.Matches(marks)) slur += " " + one.Groups[1].Value;
        if (marks.Contains(".hidden()")) slur += " hidden";
        foreach (Match one in hiddenHead.Matches(marks)) slur += " no head " + one.Groups[1].Value;
        if (marks.Contains(".with_hidden_rest()")) slur += " only dots";
        foreach (Match one in size.Matches(marks)) slur += " size " + one.Groups[1].Value;
        foreach (Match one in omission.Matches(marks)) slur += " without " + one.Groups[1].Value;
        foreach (Match one in hiddenSign.Matches(marks))
        {
            slur += " hidden " + one.Groups[1].Value;
        }
        Match voice = voiceSide.Match(marks);
        if (voice.Success) slur += " voice (" + voice.Groups[1].Value.ToLowerInvariant() + ")";
        Match shifted = shift.Match(marks);
        if (shifted.Success) slur += " shift " + shifted.Groups[1].Value;
        slur += sides.ContainsKey("Dots") ? " dots" + sides["Dots"] : "";
        if (marks.Contains(".with_room_for_words()")) slur += " room";
        foreach (Match one in harmonic.Matches(marks)) slur += " harmonic " + one.Groups[1].Value;
        foreach (Match one in cross.Matches(marks)) slur += " cross " + one.Groups[1].Value;
        Match shape = arpeggio.Match(marks);
        if (shape.Success)
        {
            string line = shape.Groups[1].Value;
            slur += " arpeggio" + (line == "Wave" ? "" : " " + line);
        }
        if (marks.Contains(".with_joined_arpeggio()")) slur += " joined";
        if (marks.Contains(".with_double_slurs()")) slur += " doubled";
        if (marks.Contains(".with_accidentals_outside()")) slur += " accidentals outside";
        if (marks.Contains(".with_free_stem()")) slur += " free stem";
        if (marks.Contains(".with_free_ties()")) slur += " free ties";
        if (marks.Contains(".with_slide()")) slur += " slides";
        if (marks.Contains(".beam_start()")) slur += " [";
        if (marks.Contains(".beam_end()")) slur += " ]";
        if (marks.Contains(".without_beam()")) slur += " no beam";
        Match beats = beamBeats.Match(marks);
        if (beats.Success) slur += " beamed by " + beats.Groups[1].Value;
        Match beat = beamBeat.Match(marks);
        if (beat.Success) slur += " of " + beat.Groups[1].Value;
        if (marks.Contains(".beamed_by_beat()")) slur += " by the beat";
        if (marks.Contains(".with_divided_beam()")) slur += " divided";
        Match held = fermata.Match(marks);
        if (held.Success)
        {
            string time = held.Groups[1].Value.ToLowerInvariant();
            loudness += time == "normal" ? " fermata" : " " + time + " fermata";
            loudness += Side(sides, "Fermata");
        }
        Match repeated = tremolo.Match(marks);
        if (repeated.Success) loudness += " by " + repeated.Groups[2].Value;
        if (repeated.Groups[1].Value == "tremolo_start") loudness += " to";
        if (repeated.Groups[1].Value == "tremolo_end") loudness += " and fro";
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
        foreach (Match one in noteString.Matches(marks))
        {
            string number = one.Groups[1].Value;
            loudness += " string " + one.Groups[2].Value + " for note " + number
                + Side(sides, "NoteString(" + number + ")");
        }
        foreach (Match one in notePluck.Matches(marks))
        {
            string number = one.Groups[1].Value;
            loudness += " plucked by " + one.Groups[2].Value + " for note " + number
                + Side(sides, "NotePluck(" + number + ")");
        }
        if (marks.Contains(".in_parentheses()")) loudness += " in parentheses";
        foreach (Match one in inParentheses.Matches(marks))
        {
            loudness += " note " + one.Groups[1].Value + " in parentheses";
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
        foreach (Match one in styledText.Matches(marks))
        {
            loudness += " " + one.Groups[1].Value;
            foreach (Match part in textPart.Matches(one.Groups[2].Value))
            {
                loudness += " '" + part.Groups[1].Value + "'" + part.Groups[2].Value;
            }
        }
        foreach (Match one in technique.Matches(marks))
        {
            loudness += " " + one.Groups[1].Value + Side(sides, one.Groups[1].Value);
        }
        foreach (Match one in noteTechnique.Matches(marks))
        {
            loudness += " " + one.Groups[2].Value + " for note " + one.Groups[1].Value
                + Side(sides, one.Groups[2].Value);
        }
        foreach (Match one in articulation.Matches(marks))
        {
            loudness += " " + one.Groups[1].Value + Side(sides, one.Groups[1].Value);
        }
        int articulated = 0;
        foreach (Match one in noteArticulation.Matches(marks))
        {
            loudness += " " + one.Groups[2].Value + " for note " + one.Groups[1].Value
                + Side(sides, "NoteArticulation(" + articulated + ")");
            articulated++;
        }
        if (match.Groups["tempo"].Success)
        {
            loudness += " at " + match.Groups["number"].Value
                + (match.Groups["fastest"].Success ? "-" + match.Groups["fastest"].Value : "")
                + " " + match.Groups["beat"].Value
                + Repeat(".", int.Parse(match.Groups["dots"].Value));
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
            string around = match.Groups["around"].Value;
            if (around != "") loudness += " in " + around.ToLowerInvariant();
        }
        if (match.Groups["time"].Success)
        {
            string groups = match.Groups["groups"].Value.Replace(", ", ",");
            loudness += " in " + groups + (groups == "" ? "" : " ")
                + match.Groups["beats"].Value + "/" + Number(match.Groups["unit"].Value);
        }
        int starts = Regex.Matches(marks, @"\.repeat_start\(\)").Count;
        pitches = Repeat("|: ", starts) + pitches;
        Match start = ending.Match(marks);
        if (start.Success)
        {
            string passes = PassRange(start.Groups[1].Value, start.Groups[2].Value);
            for (int i = 0; i < start.Groups[4].Captures.Count; i++)
            {
                string firstPass = start.Groups[4].Captures[i].Value;
                passes += "," + PassRange(firstPass, start.Groups[5].Captures[i].Value);
            }
            pitches = "[" + passes + "/" + start.Groups[3].Value + " " + pitches;
        }
        loudness += Repeat(" ]", Regex.Matches(marks, @"\.ending_end\(\)").Count);
        if (marks.Contains(".by_segno()")) loudness += " by segno";
        if (marks.Contains(".fine()")) loudness += " fine";
        Match place = otherStaff.Match(marks);
        if (place.Success) pitches = "to staff " + place.Groups[1].Value + " " + pitches;
        Match octaves = ottava.Match(marks);
        if (octaves.Success) pitches = "(" + octaves.Groups[1].Value + ") " + pitches;
        string looks = "";
        foreach (Match one in staffSign.Matches(marks))
        {
            looks += one.Groups[2].Value + " " + one.Groups[1].Value;
            looks += " " + one.Groups[3].Value + " ";
        }
        pitches = looks + pitches;
        Match style = accidentalStyle.Match(marks);
        if (style.Success) pitches = "accidentals " + style.Groups[1].Value + " " + pitches;
        Match sound = instrument.Match(marks);
        if (sound.Success) pitches = "as " + sound.Groups[1].Value + " " + pitches;
        if (marks.Contains(".with_numeric_times(true)")) pitches = "numbers " + pitches;
        if (marks.Contains(".with_numeric_times(false)")) pitches = "signs " + pitches;
        Match partial = partialBar.Match(marks);
        if (partial.Success)
        {
            loudness += " up to " + partial.Groups[1].Value
                + Repeat(".", int.Parse(partial.Groups[2].Value));
        }
        if (marks.Contains(".cadenza_start()")) pitches = "free: " + pitches;
        if (marks.Contains(".cadenza_end()")) loudness += " end";
        if (marks.Contains(".with_line_break_after()")) loudness += " //";
        if (marks.Contains(".with_page_break_after()")) loudness += " // page";
        // The line or page goes on there
        if (marks.Contains(".with_no_break_after()")) loudness += " no //";
        if (marks.Contains(".with_no_page_break_after()")) loudness += " no // page";
        if (marks.Contains("(BreathMark::Comma)")) loudness += " breath";
        if (marks.Contains("(BreathMark::Caesura)")) loudness += " caesura";
        Match jump = jumpSign.Match(marks);
        if (jump.Success) loudness += " " + jump.Groups[1].Value;
        Match from = startWords.Match(marks);
        if (from.Success) loudness += " from '" + from.Groups[1].Value + "'";
        Match until = endWords.Match(marks);
        if (until.Success) loudness += " until '" + until.Groups[1].Value + "'";
        Match jumpAfter = jumpWords.Match(marks);
        if (jumpAfter.Success) loudness += " jump '" + jumpAfter.Groups[1].Value + "'";
        loudness += Sung(marks);
        foreach (Match on in heldMark.Matches(marks))
        {
            loudness += " holds" + Verse(on.Groups[1].Value).TrimEnd().Insert(0, " ").TrimEnd();
        }
        foreach (Match one in sungLater.Matches(marks)) loudness += " " + one.Groups[1].Value;
        foreach (Match one in laterNotes.Matches(marks))
        {
            loudness += " later {" + one.Groups[1].Value + "}";
        }
        Match own = barline.Match(marks);
        if (own.Success) loudness += " then " + own.Groups[1].Value;
        foreach (Match end in repeatEnd.Matches(marks)) loudness += " :| " + end.Groups[1].Value;
        return pitches + " " + duration + Repeat(".", dots) + tuplet + tie + last + slur
            + loudness;
    }

    static string Number(string duration)
    {
        switch (duration)
        {
            case "Longa": return @"\longa";
            case "DoubleWhole": return @"\breve";
            case "Whole": return "1";
            case "Half": return "2";
            case "Quarter": return "4";
            case "Eighth": return "8";
            case "Sixteenth": return "16";
            case "ThirtySecond": return "32";
            case "SixtyFourth": return "64";
            case "HundredTwentyEighth": return "128";
            case "TwoHundredFiftySixth": return "256";
            default: throw new ArgumentException(duration);
        }
    }

    static string Pitches(string rust)
    {
        return string.Join(" ", PitchList(rust));
    }

    // Each pitch on its own, such as C#3, or each drum
    static List<string> PitchList(string rust)
    {
        List<string> pitches = new List<string>();
        foreach (Match match in pitch.Matches(rust))
        {
            string letter = match.Groups[1].Value;
            pitches.Add(letter + Sign(match.Groups[2].Value) + match.Groups[3].Value);
        }
        foreach (Match match in drum.Matches(rust)) pitches.Add(match.Groups[1].Value);
        return pitches;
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
            // Quarter tones: + and - for a half, so #+ is one and a half
            case "HalfSharp": return "+";
            case "SharpAndHalf": return "#+";
            case "HalfFlat": return "-";
            case "FlatAndHalf": return "b-";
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

    /// <summary>What is written in front of a syllable of this verse, counted from 0: "" for the
    /// first verse, "2 " for the second one</summary>
    private static string Verse(string verse)
    {
        int number = int.Parse(verse) + 1;
        return number == 1 ? "" : number + " ";
    }

    /// <summary>The syllables of a note and the numbers in front of them: number '1.' and sings
    /// 'Twin' -- in the first verse, sings 2 'la' in the second one</summary>
    private static string Sung(string marks)
    {
        string all = "";
        foreach (Match number in verseNumber.Matches(marks))
        {
            all += " number " + Verse(number.Groups[1].Value) + "'" + number.Groups[2].Value + "'";
        }
        foreach (Match sung in syllableMark.Matches(marks))
        {
            all += " sings " + Verse(sung.Groups[1].Value) + "'" + sung.Groups[2].Value + "'";
            if (sung.Groups[3].Value == "Hyphen") all += " --";
            if (sung.Groups[3].Value == "Extender") all += " __";
        }
        return all;
    }

    /// <summary>1-2 for the passes from the first to the second, and 3 for only one</summary>
    private static string PassRange(string first, string last)
    {
        return first == last ? first : first + "-" + last;
    }

    private static string Repeat(string text, int times)
    {
        string all = "";
        for (int i = 0; i < times; i++) all += text;
        return all;
    }

    static string SyllableAsWords(Match styled)
    {
        return ".with_syllable(" + styled.Groups[1].Value + ", \"" + Parts(styled.Groups[2].Value)
            + "\", ";
    }

    static string SyllablesLaterAsWords(Match sung)
    {
        double quarters = int.Parse(sung.Groups[1].Value) / 20160.0;
        return ".sung_later(\"+" + quarters.ToString(CultureInfo.InvariantCulture)
            + Sung(sung.Groups[2].Value) + "\")";
    }

    static string LaterAsWords(Match marks)
    {
        return ".later(\"" + Notes(marks.Groups[1].Value) + "\")";
    }

    static string AgainAsRest(Match sign)
    {
        const int Quarter = 20160;
        string name = sign.Groups[3].Value + sign.Groups[4].Value;
        int length = int.Parse(sign.Groups[1].Value) / Quarter;
        int passLength = int.Parse(sign.Groups[2].Value) / Quarter;
        return "Event::rest(Length::new(Duration::" + name + "_" + length + "of" + passLength
            + ", 0))";
    }
}
