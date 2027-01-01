using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

/// <summary>Sums up the Rust that Luna becomes in a few words</summary>
public static partial class LunaRust
{
    static readonly Regex pianoStaff = new Regex(
        @"PianoStaff \{ first: (\d+), last: (\d+), name.*?, stays_together: (true|false) \}");
    static readonly Regex heading = new Regex(
        @"(\w+): (?:Some\(|vec!\[TextPart::new\()""([^""]*)""|(\w*Staff|StaffGroup) \{");
    static readonly Regex staffGroup = new Regex(
        @"StaffGroup \{ first: (\d+), last: (\d+), name.*?, joins_barlines: (true|false) \}");
    // What is before the length: a pitch, the pitches of a chord, or nothing for a rest
    static readonly Regex note = new Regex(
        @"Event::(\w+)\((.*?)Length::new\(Duration::(\w+), (\d)\)"
        + @"(?:\.multiplied\((?<scale>\d+), (?<scaleBy>\d+)\))?"
        + @"(?:\.(\w+)\((?<notes>\d+), (?<normal>\d+)\))?"
        + @"(?:\.(?<inner>\w+)\((?<innerNotes>\d+), (?<innerNormal>\d+)\))?"
        + @"(?:\.lasting\((?<exact>\d+)\))?\)"
        + @"(?<tempo>\.with_tempo\(Tempo::new\("
        + @"Length::new\(Duration::(?<beat>\w+), (?<dots>\d)\), (?<number>\d+)\)(?:\.up_to\((?<fastest>\d+)\))?\))?"
        + @"(?:\.with_tempo_words\(""(?<words>[^""]*)""\))?"
        + @"(?<key>\.with_key\(Key \{ letter: Letter::(?<tonic>\w),"
        + @" accidental: Accidental::(?<sign>\w+), mode: Mode::(?<mode>\w+) \}\))?"
        + @"(?<clef>\.with_clef\(Clef::(?<sort>\w+)(?:\.with_octaves\((?<raised>-?\d)\))?"
        + @"(?:\.with_number\(ClefNumber::In(?<around>\w+)\))?\))?"
        + @"(?<time>\.with_time\(Time \{ beats: (?<beats>\d+), beat: Duration::(?<unit>\w+),"
        + @" groups: &\[(?<groups>[\d, ]*)\] \}\))?"
        + @"((?:\.\w+\((?:[\w:, -]*|Sign::\w+\([\w:]+\), (?:Head)?Side::\w+|JumpSign::\w+\(\d+\)|"
        + @"&\[[\d, ]*\]|Pedal::\w+|Length::new\(Duration::\w+, \d\)|""[^""]*""|\d+, ""[^""]*""(?:, SyllableEnd::\w+)?"
        + @"|vec!\[TextPart::[^\]]*\]|Pitch::new\([\w:, -]*\)(?:, (?:true|false))?"
        + @"|Sign::Labeled\w+\(\d+\), (?:None|Some\(\d+\)|CurveStyle::\w+)"
        + @"|Ending::new\([\d, ]*\)(?:\.and\([\d, ]*\))*)\))*)");
    static readonly Regex barRest = new Regex(
        @"Event::bar_rest\(Time \{ beats: (\d+), beat: Duration::(\w+), groups: &\[[\d, ]*\] \}\)");
    static readonly Regex trillNote = new Regex(
        @"\.with_trill_note\((Pitch::new\([\w:, -]*\)), (true|false)\)");
    static readonly Regex placedRest = new Regex(@"\.at_pitch\((Pitch::new\([\w:, -]*\))\)");
    static readonly Regex again = new Regex(
        @"Event::again\(Again \{ ticks: (\d+), pass_ticks: (\d+), sign: AgainSign::(\w+)"
        + @"(?:\((\d)\))? \}\)");
    // Its notes have no marks but those for beams
    static readonly Regex grace = new Regex(
        @"\.with_grace\(Grace \{ notes: vec!\[(.*?)\], is_slashed: (\w+), is_slurred: (\w+) \}\)"
        + @"(?=[.,]|$)", RegexOptions.Multiline);
    static readonly Regex afterGrace = new Regex(
        @"\.with_after_grace\(Grace \{ notes: vec!\[(.*?)\], is_slashed: false,"
        + @" is_slurred: false \}\)");
    // What comes while a note goes on: a silence that has its marks
    static readonly Regex later = new Regex(
        @"\.with_later\((Event::skip\(Length::new\(\w+::\w+, \d\)(?:\.multiplied\(\d+, \d+\))?\)"
        + @"(?:\.\w+\((?:[\w:, -]|\(\w*\))*\))*)\)");
    static readonly Regex laterNotes = new Regex(@"\.later\(""([^""]*)""\)");
    // Nothing in it ends with these brackets
    static readonly Regex otherVoice = new Regex(@"\.with_voice\(vec!\[(.*?)\]\)");
    static readonly Regex articulation = new Regex(@"\(Articulation::(\w+)\)");
    static readonly Regex noteArticulation = new Regex(
        @"\.with_note_articulation\((\d), Articulation::(\w+)\)");
    static readonly Regex beamBeats = new Regex(@"\.beamed_by\(&\[([\d, ]*)\]\)");
    static readonly Regex beamBeat = new Regex(@"\.with_beat\(Duration::(\w+)\)");
    static readonly Regex tremolo = new Regex(
        @"\.(with_tremolo|tremolo_start|tremolo_end)\(Duration::(\w+)\)");
    static readonly Regex heads = new Regex(@"\.with_heads\(HeadShape::(\w+)\)");
    static readonly Regex cross = new Regex(@"\.with_cross\((\d)\)");
    static readonly Regex hiddenHead = new Regex(@"\.with_hidden_head\((\d)\)");
    // Words with a size of their own have the same call
    static readonly Regex size = new Regex(
        @"(?<!TextPart::new\(""[^""]*""\)(?:\.\w+\(\))*)\.with_size\((-?\d)\)");
    static readonly Regex omission = new Regex(@"\.without\(Omission::(\w+)\)");
    static readonly Regex hiddenSign = new Regex(@"\.with_hidden_sign\(Omission::(\w+)\)");
    static readonly Regex voiceSide = new Regex(@"\.with_voice_side\(Side::(\w+)\)");
    static readonly Regex shift = new Regex(@"\.with_shift\((\d)\)");
    static readonly Regex harmonic = new Regex(@"\.with_harmonic\((\d)\)");
    static readonly Regex tiedNote = new Regex(@"\.with_tied_note\((\d)\)");
    static readonly Regex arpeggio = new Regex(@"\.with_arpeggio\(Arpeggio::(\w+)\)");
    static readonly Regex technique = new Regex(@"\(Technique::(\w+)\)");
    static readonly Regex ringingNote = new Regex(@"\.with_open_tie_after_note\((\d)\)");
    static readonly Regex noteFromNothing = new Regex(@"\.with_open_tie_before_note\((\d)\)");
    static readonly Regex noteTechnique = new Regex(
        @"\.with_note_technique\((\d), Technique::(\w+)\)");
    // Its first group is what has a side, such as Fermata, Staccato, Finger(0) or NoteFinger(1)
    static readonly Regex side = new Regex(
        @"\.on_side\(Sign::(?:\w+\(\w+::(\w+)\)|(\w+(?:\(\d+\))?)), Side::(\w+)\)");
    static readonly Regex besideHead =
        new Regex(@"\.beside_head\(Sign::(\w+\(\d+\)), HeadSide::(\w+)\)");
    static readonly Regex labeledSlur = new Regex(
        @"\.with_slur_(\w+)\(Sign::(Labeled(\w+)\((\d+)\)), (?:None|Some\((\d+)\))\)");
    static readonly Regex curveStyle = new Regex(
        @"\.with_curve_style\(Sign::(\w+(?:\(\d+\))?), CurveStyle::(\w+)\)");
    static readonly Regex text = new Regex(@"\.with_text_(\w+)\(""([^""]*)""\)");
    static readonly Regex styledText =
        new Regex(@"\.with_styled_text_(\w+)\(vec!\[([^\]]*)\]\)");
    static readonly Regex textPart = new Regex(
        @"TextPart::new\(""([^""]*)""\)((?:\.\w+\(-?\d*\))*)");
    // One with no other group in it
    static readonly Regex textGroup = new Regex(
        @"TextPart::group\(TextKind::(\w+), vec!\[([^\[\]]*)\]\)(?:\.with_size\((-?\d+)\))?");
    static readonly Regex textSign = new Regex(
        @"TextPart::sign\(TextSign::(?:(\w+)|\w+\(\w+::(\w+)\))\)");
    static readonly Regex textNote = new Regex(
        @"TextPart::note\(Duration::(\w+), (\d), (true|false)\)");
    static readonly Regex styledMark =
        new Regex(
            @"\.with_styled_(tempo_words|mark_words|words_before|words_after)"
            + @"\(vec!\[([^\[\]]*)\]\)");
    static readonly Regex wordsLine = new Regex(@"\.words_line_start\(""([^""]*)""\)");
    static readonly Regex finger = new Regex(@"\.with_finger\((\d|THUMB)\)");
    static readonly Regex noteFinger = new Regex(@"\.with_note_finger\((\d), (\d|THUMB)\)");
    static readonly Regex inParentheses = new Regex(@"\.with_note_in_parentheses\((\d+)\)");
    static readonly Regex bend = new Regex(@"\.with_bend_after\((-?\d+)\)");
    static readonly Regex instrument = new Regex(
        @"\.with_instrument\(Instrument::(\w+)\)");
    static readonly Regex staffSign = new Regex(
        @"\.with_staff_sign\(StaffSign::(\w+), SignLook::(\w+), LookSpan::(\w+)\)");
    static readonly Regex accidentalStyle = new Regex(
        @"\.with_accidental_style\(AccidentalStyle::(\w+)\)");
    static readonly Regex notePluck = new Regex(@"\.with_note_pluck\((\d+), (\d+)\)");
    static readonly Regex noteString = new Regex(@"\.with_note_string\((\d+), (\d+)\)");
    static readonly Regex shown = new Regex(@"\.with_shown_accidental\((\d), (\w+)\)");
    static readonly Regex dynamic = new Regex(@"\.with_dynamic\(Dynamic::(\w+)\)");
    static readonly Regex fermata = new Regex(@"\.with_fermata\(Fermata::(\w+)\)");
    static readonly Regex pedalUp = new Regex(@"\.pedal_up\(Pedal::(\w+)\)");
    static readonly Regex pedalDown = new Regex(@"\.pedal_down\(Pedal::(\w+)\)");
    static readonly Regex jumpSign = new Regex(@"\.with_sign_after\(JumpSign::(\w+\(\d+\))\)");
    static readonly Regex startWords = new Regex(@"\.with_words_before\(""([^""]*)""\)");
    static readonly Regex endWords = new Regex(@"\.with_words_after\(""([^""]*)""\)");
    static readonly Regex jumpWords = new Regex(@"\.with_jump_after\(""([^""]*)""\)");
    static readonly Regex syllableMark =
        new Regex(@"\.with_syllable\((\d+), ""([^""]*)"", SyllableEnd::(\w+)\)");
    static readonly Regex styledSyllable =
        new Regex(@"\.with_styled_syllable\((\d+), vec!\[([^\[\]]*)\], ");
    // Syllables that come so many ticks after the start of a note
    static readonly Regex syllablesLater = new Regex(
        @"\.with_syllables_later\((\d+), Event::skip\(Length::new\(Duration::Quarter, 0\)\)"
        + @"((?:\.\w+\(\d+, ""[^""]*""(?:, SyllableEnd::\w+)?\))*)\)");
    static readonly Regex sungLater = new Regex(@"\.sung_later\(""([^""]*)""\)");
    static readonly Regex verseNumber =
        new Regex(@"\.with_verse_number\((\d+), ""([^""]*)""\)");
    static readonly Regex heldMark = new Regex(@"\.held_in_verse\((\d+)\)");
    static readonly Regex chordName = new Regex(
        @"\.with_chord_name\(ChordName::(?:no_chord\(\)|of\(""([^""]*)"", Accidental::(\w+)\)"
        + @"((?:\.\w+\([^()]*(?:\([^()]*\))?[^()]*\))*))\)");
    static readonly Regex chordNamePart = new Regex(@"\.(\w+)\(([^)]*)\)");
    static readonly Regex chordStaff = new Regex(
        @"ChordLine \{\s*staff: (\d+),\s*is_under: (\w+),");
    static readonly Regex rehearsalMark =
        new Regex(@"\.with_mark(?:_words)?\((\d+|""[^""]*"")\)");
    static readonly Regex otherStaff = new Regex(@"\.with_staff\((\d+)\)");
    static readonly Regex ottava = new Regex(@"\.with_ottava\((-?\d)\)");
    static readonly Regex partialBar =
        new Regex(@"\.with_partial\(Length::new\(Duration::(\w+), (\d)\)\)");
    static readonly Regex barline = new Regex(@"\.with_barline_after\(Barline::(\w+)\)");
    static readonly Regex repeatEnd = new Regex(@"\.repeat_end\((\d+)\)");
    static readonly Regex ending = new Regex(
        @"\.ending_start\(Ending::new\((\d+), (\d+), (\d+)\)(?:\.and\((\d+), (\d+)\))*\)");
    static readonly Regex pitch = new Regex(
        @"Pitch::new\(Letter::(\w), Accidental::(\w+), (-?\d+)\)");
    static readonly Regex drum = new Regex(@"Drum::(\w+)");

    // A line with a clef, key, time or pickup, with verses over the staff, with a kind of staff, an
    // instrument or a rule for empty staves that is not the usual one, or one that starts with the
    // place of a mistake, as in 1:31:
    static readonly Regex setting = new Regex(
        @"^((clef|key|time|pickup|verses_over|kind|when_empty|instrument):"
        + @" (?!StaffKind::Usual|WhenEmpty::Kept|Instrument::AcousticGrand|0,$)"
        + @"|\d+:\d+: )");

    /// <summary>The source of a module in luna/module</summary>
    public static string Module(string name)
    {
        return File.ReadAllText(Path.Combine(Project.Root, "luna", "module", name + ".luna"));
    }

    /// <summary>The same with each group of words as words of its own, such as Box 2(a.bold b)
    /// </summary>
    static string WithoutGroups(string rust)
    {
        rust = textSign.Replace(rust, "TextPart::new(\"$1$2\")");
        rust = textNote.Replace(rust, NoteAsWords);
        Match group = textGroup.Match(rust);
        while (group.Success)
        {
            string size = group.Groups[3].Success ? " " + group.Groups[3].Value : "";
            string words = group.Groups[1].Value + size + "(" + Parts(group.Groups[2].Value) + ")";
            rust = rust.Substring(0, group.Index) + "TextPart::new(\"" + words + "\")"
                + rust.Substring(group.Index + group.Length);
            group = textGroup.Match(rust);
        }
        Match mark = styledMark.Match(rust);
        while (mark.Success)
        {
            rust = rust.Substring(0, mark.Index) + ".with_" + mark.Groups[1].Value + "(\""
                + Parts(mark.Groups[2].Value) + "\")" + rust.Substring(mark.Index + mark.Length);
            mark = styledMark.Match(rust);
        }
        return styledSyllable.Replace(rust, SyllableAsWords);
    }

    // A dotted quarter with its stem up is Quarter. up
    static string NoteAsWords(Match note)
    {
        string dots = new string('.', int.Parse(note.Groups[2].Value));
        string stem = note.Groups[3].Value == "true" ? " up" : " down";
        return "TextPart::new(\"" + note.Groups[1].Value + dots + stem + "\")";
    }

    /// <summary>Parts of words with their styles, such as a.bold.size 2 | b</summary>
    static string Parts(string parts)
    {
        List<string> all = new List<string>();
        foreach (Match part in textPart.Matches(parts))
        {
            string style = part.Groups[2].Value.Replace("()", "");
            style = style.Replace(".with_size(", ".size ").Replace(")", "");
            all.Add(part.Groups[1].Value + style);
        }
        return string.Join(" | ", all);
    }

    /// <summary>The events in a music block, or the mistake in it</summary>
    public static string Events(string rust)
    {
        return rust.Contains("pub fn ") ? Notes(WithoutGroups(rust)) : rust;
    }

    /// <summary>Each staff of a score as its settings and notes, one staff a line</summary>
    public static string Staves(string rust)
    {
        string[] parts = rust.Split(" Staff {");
        List<string> staves = new List<string>();
        for (int i = 1; i < parts.Length; i++)
        {
            staves.Add(Staff(parts[i]) + " " + Notes(parts[i]));
        }
        return string.Join("\n", staves);
    }

    /// <summary>The same with the pianos and groups of the score, or the mistake in it</summary>
    public static string Score(string rust)
    {
        // Without a function it is the mistake in the score
        if (!rust.Contains("pub fn ")) return rust;
        string[] parts = WithoutGroups(rust).Split("chord_lines: vec![");
        string score = Staves(parts[0]);
        if (parts.Length > 1) score += ChordLines(parts[1]);
        foreach (Match piano in pianoStaff.Matches(rust))
        {
            string kind = piano.Groups[3].Value == "true" ? "piano" : "grand staff";
            score += "\n" + kind + " from " + piano.Groups[1].Value + " to " + piano.Groups[2].Value;
        }
        foreach (Match group in staffGroup.Matches(rust))
        {
            string kind = group.Groups[3].Value == "true" ? "group" : "choir";
            score += "\n" + kind + " from " + group.Groups[1].Value + " to " + group.Groups[2].Value;
        }
        return score;
    }

    /// <summary>Each line of chord names as the staff that it is over or under and its chords, as
    /// in chords over 0: &lt;c' e' g'&gt;1 C, r1 N.C.</summary>
    static string ChordLines(string rust)
    {
        string all = "";
        string[] lines = rust.Split("ChordLine {");
        for (int i = 1; i < lines.Length; i++)
        {
            Match place = chordStaff.Match("ChordLine {" + lines[i]);
            string side = place.Groups[2].Value == "true" ? "under " : "over ";
            List<string> chords = new List<string>();
            foreach (string line in lines[i].Split('\n'))
            {
                Match name = chordName.Match(line);
                string notes = Notes(chordName.Replace(line, ""));
                if (notes == "") continue;
                chords.Add(name.Success ? notes + " " + NameOf(name) : notes);
            }
            all += "\nchords " + side + place.Groups[1].Value + ": " + string.Join(", ", chords);
        }
        return all;
    }

    // Such as Dm^7, E^°, F#m or C/E
    static string NameOf(Match name)
    {
        if (!name.Groups[1].Success) return "N.C.";
        string text = name.Groups[1].Value + Sign(name.Groups[2].Value);
        List<string> raised = new List<string>();
        string bass = "";
        foreach (Match part in chordNamePart.Matches(name.Groups[3].Value))
        {
            string value = part.Groups[2].Value;
            if (part.Groups[1].Value == "with_quality") text += value.Trim('"');
            if (part.Groups[1].Value == "with_raised_words") raised.Add(value.Trim('"'));
            if (part.Groups[1].Value == "with_raised_step")
            {
                Match step = Regex.Match(value, @"^""(\w*)"", Accidental::(\w+), ""(\d+)""$");
                raised.Add(
                    step.Groups[1].Value + Sign(step.Groups[2].Value) + step.Groups[3].Value);
            }
            if (part.Groups[1].Value == "with_raised")
            {
                if (value == "ChordSign::Diminished") raised.Add("°");
                if (value == "ChordSign::HalfDiminished") raised.Add("ø");
                if (value == "ChordSign::MajorSeventh") raised.Add("Δ");
            }
            if (part.Groups[1].Value == "over")
            {
                Match note = Regex.Match(value, @"""([^""]*)"", Accidental::(\w+)");
                bass = "/" + note.Groups[1].Value + Sign(note.Groups[2].Value);
            }
        }
        if (raised.Count > 0) text += "^" + string.Join(" ", raised);
        return text + bass;
    }

    /// <summary>The last block of a file: the notes of music, or the staves of a score</summary>
    public static string LastBlock(string rust)
    {
        int last = rust.LastIndexOf("pub fn ");
        if (last < 0) return rust;
        string block = rust.Substring(last);
        bool isScore = block.Contains("-> Score");
        return isScore ? Score(block) : Events(block);
    }

    /// <summary>What is written around the music of a score: its title and so on, and the names
    /// of its staves and pianos</summary>
    public static string Headings(string rust)
    {
        if (!rust.Contains("pub fn ")) return rust;
        List<string> found = new List<string>();
        foreach (Match match in heading.Matches(rust))
        {
            bool isStaff = match.Groups[3].Success;
            string what = match.Groups[1].Value + " '" + match.Groups[2].Value + "'";
            found.Add(isStaff ? match.Groups[3].Value : what);
        }
        return string.Join(", ", found);
    }

    /// <summary>
    /// The notes, one after the other, written like this:
    ///
    /// - F#3 Quarter. is a dotted quarter, Bb3 is flat, and <C3 E3> Quarter is a chord
    /// - "- Quarter" is a rest, "- at A3 Quarter" one as high as that note, and "- Bar5_Quarter"
    ///   one for a whole bar of 5/4
    /// - D3 Half~ is tied to the next note, and of <C3~ E3> Half only the C3 is; D3 Half( starts a
    ///   slur and D3 Half) ends one
    /// - D3 Eighth/3 is in a triplet, and D3 Eighth/3! is the last one of it; D3 Eighth/5:4 is one
    ///   of five in the time of four
    /// - D3 Eighth [ starts a beam and D3 Eighth ] ends one
    /// - {/( D3 Eighth} in front of a note is a grace note, here with a line through its flag and
    ///   with a slur; "ends with {D3 Eighth}" are the small notes at the end of a note
    /// - "Omitted Clef FromHere" is for the whole staff, up to an UntilHere, or only Here
    /// - "without Stem" has none, "hidden Stem" has only its room; "voice (above)" is after a
    ///   \voiceOne, "shift 1" after a \shiftOn, and "room" is for the words of the note
    /// - D3 Half mf is that loud; < and > start a hairpin that ! ends
    /// - fermatas, bow strokes, fingers, techniques and articulations have their names, and
    ///   "over 'pizz.'" and "under 'dolce'.italic()" are words; (above) or (below) after any of
    ///   these is the side that the music says it is on
    /// - "mark 1" and "mark 'Solo'" are rehearsal marks at the note's start; Segno(1) and Coda(1)
    ///   are signs after it, and "until 'Fine'" words that end with it
    /// - "at 90 Quarter." is a tempo that starts there, and 'Allegro' its words
    /// - "in Bb minor" is a key, "in Bass" a clef, "in Bass(-1)" one with an 8 under it, and
    ///   "in 3/4" a time
    /// - "- TwoBars_4of8" is a sign that is 4 quarters long and plays 8 of them again
    /// - // after a note is a line break after it, and "// page" one that starts a new page too
    /// - |: before a note and :| 2 after one are repeat signs, for two passes; [1-2/3 starts an
    ///   ending for passes 1 and 2 of three, [1-2,4/5 one for pass 4 too, and ] ends one
    /// - "later {s Eighth f}" is an f that comes an eighth after the start of the note
    /// - +0.5 sings 'la' is a syllable that comes half a quarter after the start of the note
    /// - "with {E3 Half}" are the notes of another voice that starts at the same time
    /// </summary>
    public static string Notes(string rust)
    {
        rust = barRest.Replace(rust, "Event::rest(Length::new(Duration::Bar$1_$2, 0))");
        rust = again.Replace(rust, AgainAsRest);
        // Made into words first, so that the silence inside is not read as a note of its own
        rust = later.Replace(rust, LaterAsWords);
        rust = syllablesLater.Replace(rust, SyllablesLaterAsWords);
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

    // Such as /3; in the time of how many is only said where it is not two for a triplet
    static string Tuplet(Group notes, Group normal)
    {
        if (!notes.Success) return "";
        string fraction = notes.Value + ":" + normal.Value;
        return "/" + (fraction == "3:2" ? "3" : fraction);
    }

    // ! is at the end of a tuplet, and part is for a voice inside of it, which has no number
    static string TupletEnd(string call)
    {
        if (call.StartsWith("ends_part_of_")) return "!part";
        if (call.StartsWith("in_part_of_")) return "part";
        return call.StartsWith("ends_") ? "!" : "";
    }

    /// <summary>" 1" when this slur starts or ends at the second note of its chord</summary>
    static string At(string marks, string slur)
    {
        Match at = Regex.Match(marks, @"\." + slur + @"_at\((\d)\)");
        return at.Success ? " " + at.Groups[1].Value : "";
    }

    // " (above)" or " (below)", or nothing when the music does not say it
    static string Side(Dictionary<string, string> sides, string sign)
    {
        return sides.ContainsKey(sign) ? sides[sign] : "";
    }
}
