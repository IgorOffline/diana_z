using System.Collections.Generic;

/// <summary>What Diana's crates make of some music: what the tests of music share</summary>
public abstract partial class MusicTest : BatchedTest
{
    protected readonly LunaMusic music = new LunaMusic();

    protected string NewTimeAfterPickup()
    {
        return "&[(" + music.Part("d4") + ")[0].clone(), (" + music.Part("e1")
            + ")[0].clone().with_time(" + LunaMusic.Time("3/4") + ")]";
    }

    protected string Fifths(string key)
    {
        return Answer(LunaMusic.Key(key) + ".fifths()");
    }

    protected string Alteration(string key, string letter)
    {
        return Answer(LunaMusic.Key(key) + ".alteration(" + LunaMusic.Letter(letter) + ")");
    }

    protected string Ticks(string length)
    {
        return Answer(LunaMusic.Length(length) + ".ticks()");
    }

    protected string BarTicks(string time)
    {
        return Answer(LunaMusic.Time(time) + ".bar_ticks()");
    }

    protected string Split(string meter, string notes)
    {
        return Answer("split(" + LunaMusic.Meter(meter) + ", " + music.Part(notes) + ")");
    }

    protected string Sides(string notes)
    {
        string part = music.Part(notes);
        string meter = "&whole(" + LunaMusic.Meter("4/4") + ", &[" + part + "])";
        return Answer("sides(" + part + ", " + meter + ")");
    }

    protected string Bars(string meter, params string[] staves)
    {
        List<string> parts = new List<string>();
        foreach (string staff in staves) parts.Add(music.Part(staff));
        return Answer(
            "bars(" + LunaMusic.Meter(meter) + ", &[" + string.Join(", ", parts) + "])");
    }

    /// <summary>The notes as they are played, with every pass of a repeat</summary>
    protected string Unfold(string notes)
    {
        return Answer("unfolded(" + LunaMusic.Meter("4/4") + ", &[" + music.Part(notes) + "])");
    }

    /// <summary>When the pages that start at these bars are turned</summary>
    protected string PageTurns(string pageStarts, string notes)
    {
        return Answer("turns(" + LunaMusic.Meter("4/4") + ", &[" + music.Part(notes) + "], &["
            + pageStarts + "])");
    }

    protected string Beams(string meter, string notes)
    {
        return Answer("beams(" + LunaMusic.Meter(meter) + ", " + music.Part(notes) + ")");
    }

    /// <summary>How many beams go from each note to the next one, for one group after the
    /// other</summary>
    protected string BeamsBetween(string meter, string notes)
    {
        return Answer(
            "beams_between(" + LunaMusic.Meter(meter) + ", " + music.Part(notes) + ")");
    }

    protected string Play(string notes)
    {
        return PlayInTime("4/4", notes);
    }

    protected string PlayInTime(string meter, string notes)
    {
        return Answer("plays(" + LunaMusic.Meter(meter) + ", &[" + music.Part(notes) + "], true)");
    }

    /// <summary>What is played when the musician is stopped at the first wait</summary>
    protected string PlayUntilStopped(string notes)
    {
        return Answer("plays(" + LunaMusic.Meter("4/4") + ", &[" + music.Part(notes) + "], false)");
    }

    /// <summary>What is played of the notes, with another staff that is not played</summary>
    protected string PlayWithOtherStaff(string notes, string otherStaff)
    {
        string staves = music.Part(notes) + ", " + music.Part(otherStaff);
        return Answer("plays(" + LunaMusic.Meter("4/4") + ", &[" + staves + "], true)");
    }

    /// <summary>What the musician of the first line of chord names in the score plays</summary>
    protected string PlayChords(string staves)
    {
        return Answer("plays_chords(" + music.Score(staves) + ")");
    }

    /// <summary>Each channel that notes are struck on, and their numbers</summary>
    protected string PlayedChannels(string notes)
    {
        return Answer(
            "channels(&score(" + LunaMusic.Meter("4/4") + ", &[" + music.Part(notes) + "]))");
    }

    /// <summary>The same for the staves of a score</summary>
    protected string PlayedChannelsOfScore(string staves)
    {
        return Answer("channels(" + music.Score(staves) + ")");
    }

    protected string PlaySecondVoice(string notes)
    {
        return Answer(
            "plays_voice(" + LunaMusic.Meter("4/4") + ", &[" + music.Part(notes) + "], 1, true)");
    }

    /// <summary>Every note that is struck, and when</summary>
    protected string StruckNotes(string notes)
    {
        return Answer("struck_at(" + LunaMusic.Meter("4/4") + ", " + music.Part(notes) + ")");
    }

    /// <summary>The voices one after the other, each as it is played</summary>
    protected string[] Voices(string notes)
    {
        return Answer("all_voices(" + music.Part(notes) + ")").Split(" / ");
    }

    protected string[] VoicesOfScore(string staves)
    {
        return Answer("voices_of_score(" + music.Score(staves) + ")").Split(" / ");
    }

    /// <summary>The same with its repeats written out</summary>
    protected string[] PlayedVoicesOfScore(string staves)
    {
        return Answer("voices_of_score(&(" + music.Score(staves) + ").unfolded())").Split(" / ");
    }

    /// <summary>How hard each of the notes is struck, up to 127</summary>
    protected string Loudness(string notes)
    {
        return LoudnessOfVoice(0, notes);
    }

    protected string LoudnessOfSecondVoice(string notes)
    {
        return LoudnessOfVoice(1, notes);
    }

    /// <summary>The same for the voice at this place, where 0 is the first one</summary>
    protected string LoudnessOfVoice(int voice, string notes)
    {
        return Answer("strikes(" + LunaMusic.Meter("4/4") + ", " + music.Part(notes) + ", " + voice
            + ")");
    }

    protected override string[] AnswerAll(string[] questions)
    {
        string[] crates = { "body/diana_audio", "body/diana_clock_spi", "body/diana_midi_spi" };
        return music.Ask("music", crates, Rust, questions);
    }

    /// <summary>The functions in Rust that the questions call</summary>
    private const string Rust = WrittenRust + "\n\n" + PlayedRust;

    /// <summary>The Rust functions that write music down: its pieces, beams, bars and notes</summary>
    private const string WrittenRust = """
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

        fn beams_between(meter: Meter, part: &[Event]) -> String {
            let meter = whole(meter, &[part]);
            let groups = beam_groups(part, &meter, &[]);
            let mut all: Vec<String> = Vec::new();
            for (group, places) in groups.iter().zip(beam_places(part, 0, &groups, &meter)) {
                let mut counts: Vec<String> = Vec::new();
                for index in group.start..group.end - 1 {
                    let own = part[index].length().duration.beams();
                    let next = part[index + 1].length().duration.beams();
                    let most = places[index - group.start].most_after;
                    counts.push(own.min(next).min(most).to_string());
                }
                all.push(counts.join(" "));
            }
            all.join(", ")
        }

        fn words(parts: &[TextPart]) -> String {
            let mut all: Vec<String> = Vec::new();
            for part in parts {
                all.push(if part.parts.is_empty() {
                    part.words.clone()
                } else {
                    words(&part.parts)
                });
            }
            all.join(" ")
        }

        fn marked(note: &str, mark: char) -> String {
            match note.split_once(" with ") {
                Some((own, second)) => format!("{own}{mark} with {second}"),
                None => format!("{note}{mark}"),
            }
        }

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

        fn all_voices(part: &[Event]) -> String {
            let mut all: Vec<String> = Vec::new();
            for voice in voices(part, 0) {
                all.push(written(&voice.events).join(" "));
            }
            all.join(" / ")
        }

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
                let end = if event.slur_ends().contains(&diana_music::Sign::Slur) {
                    ")"
                } else {
                    ""
                };
                let start = if event.slur_starts().contains(&diana_music::Sign::Slur) {
                    "("
                } else {
                    ""
                };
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
                    Some(Fermata::VeryShort) => "\\veryshortfermata",
                    Some(Fermata::HenzeShort) => "\\henzeshortfermata",
                    Some(Fermata::HenzeLong) => "\\henzelongfermata",
                    None => "",
                };
                let bow = match event.bow() {
                    Some(Bow::Down) => "\\downbow",
                    Some(Bow::Up) => "\\upbow",
                    None => "",
                };
                let marks = format!("{tie}{end}{start}{stop}{loud}{wedge}{accent}{fermata}{bow}");
                let small = match event.after_grace() {
                    Some(grace) => format!("{{{}}}", written(&grace.notes).join(" ")),
                    None => String::new(),
                };
                let marks = small + &marks + &up + &down;
                let mut lines = String::new();
                lines += if event.slur_ends().contains(&diana_music::Sign::Phrase) {
                    "\\)"
                } else {
                    ""
                };
                lines += if event.slur_starts().contains(&diana_music::Sign::Phrase) {
                    "\\("
                } else {
                    ""
                };
                lines += if event.ends_trill_line() { "\\stopTrillSpan" } else { "" };
                lines += if event.starts_trill_line() { "\\startTrillSpan" } else { "" };
                if let Some(second) = event.trill_note() {
                    let number = second.pitch.midi_note().number;
                    lines += &format!("(with {number})");
                }
                lines += if event.ends_words_line() { "\\stopTextSpan" } else { "" };
                if let Some(words) = event.words_with_line() {
                    lines += &format!("'{words}'\\startTextSpan");
                }
                let marks = marks + &lines;
                let fingers: Vec<String> = event.fingers().iter().map(|f| format!("-{f}")).collect();
                let mut marks = marks + &fingers.concat();
                for parts in event.texts_over() {
                    let words = words(parts);
                    marks += &format!("^\"{words}\"");
                }
                for parts in event.texts_under() {
                    let words = words(parts);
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
                let tempo_words = match event.tempo_words() {
                    Some(parts) => format!("\"{}\" ", words(parts)),
                    None => String::new(),
                };
                let speed = match event.tempo() {
                    Some(tempo) => format!("{} = {} ", number(tempo.beat), tempo.per_minute),
                    None => String::new(),
                };
                let mark = match event.mark() {
                    Some(mark) => format!("\\mark {} ", words(&mark.parts())),
                    None => String::new(),
                };
                let has_tempo = event.tempo_words().is_some() || event.tempo().is_some();
                let tempo = if has_tempo {
                    format!("\\tempo {tempo_words}{speed}")
                } else {
                    String::new()
                };
                let from = "|: ".repeat(event.repeat_starts() as usize);
                let mut to = String::new();
                for passes in event.repeat_passes() {
                    to.push_str(&format!(" :| {passes}"));
                }
                let ending = match event.ending() {
                    Some(ending) => {
                        let mut passes: Vec<String> = Vec::new();
                        for &(first, last) in ending.ranges() {
                            passes.push(if first == last {
                                first.to_string()
                            } else {
                                format!("{first}-{last}")
                            });
                        }
                        format!("[{} ", passes.join(","))
                    }
                    None => String::new(),
                };
                let to = " ]".repeat(event.ending_ends() as usize) + &to;
                let to = match event.sign_after() {
                    Some(sign) => format!("{to} {sign:?}"),
                    None => to,
                };
                let to = match event.words_after() {
                    Some(words) => format!("{to} until {}", words[0].words),
                    None => to,
                };
                let to = match event.words_before() {
                    Some(words) => format!("{to} from {}", words[0].words),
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
                Accidental::HalfSharp => "ih",
                Accidental::SharpAndHalf => "isih",
                Accidental::HalfFlat => "eh",
                Accidental::FlatAndHalf => "eseh",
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
                Duration::Longa => String::from("\\longa"),
                Duration::DoubleWhole => String::from("\\breve"),
                duration => duration.number().to_string(),
            };
            format!("{duration}{dots}{tuplet}")
        }
        """;
}
