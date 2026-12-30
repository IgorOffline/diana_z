using System.Collections.Generic;

/// <summary>What Diana's crates make of some music: what the tests of music share</summary>
public abstract class MusicTest : BatchedTest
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
    private const string Rust = """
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

        /// Keeps what is sent on MIDI channel 1
        #[derive(Clone, Default)]
        struct Recorder(Arc<Mutex<Vec<String>>>);

        impl diana_midi_spi::MidiSink for Recorder {
            fn send(&mut self, message: &[u8]) -> Result<(), String> {
                match message[0] {
                    0x90 => self.0.lock().unwrap().push(format!("on {}", message[1])),
                    0x80 => self.0.lock().unwrap().push(format!("off {}", message[1])),
                    0xC0 => {
                        // What a staff starts with goes without saying when it is a grand piano
                        let mut sent = self.0.lock().unwrap();
                        if !sent.is_empty() || message[1] != 0 {
                            sent.push(format!("instrument {}", message[1]));
                        }
                    }
                    0xB0 => {
                        let name = match message[1] {
                            64 => "pedal",
                            66 => "sostenuto",
                            67 => "soft",
                            _ => "other",
                        };
                        self.0.lock().unwrap().push(format!("{name} {}", message[2]))
                    }
                    other if other & 0x0F == 0 => {
                        self.0.lock().unwrap().push(format!("message {other:X}"))
                    }
                    _ => {}
                }
                Ok(())
            }
        }

        /// Keeps how hard each note on MIDI channel 1 is struck
        #[derive(Clone, Default)]
        struct StrikeLog(Arc<Mutex<Vec<String>>>);

        impl diana_midi_spi::MidiSink for StrikeLog {
            fn send(&mut self, message: &[u8]) -> Result<(), String> {
                if message[0] == 0x90 {
                    self.0.lock().unwrap().push(message[2].to_string());
                }
                Ok(())
            }
        }

        /// Keeps the notes that are struck on each of the 16 channels, and the instruments there
        #[derive(Clone, Default)]
        struct ChannelLog(Arc<Mutex<[Vec<String>; 16]>>);

        impl diana_midi_spi::MidiSink for ChannelLog {
            fn send(&mut self, message: &[u8]) -> Result<(), String> {
                let channel = (message[0] & 0x0F) as usize;
                match message[0] & 0xF0 {
                    0x90 => self.0.lock().unwrap()[channel].push(message[1].to_string()),
                    0xC0 if message[1] != 0 => {
                        self.0.lock().unwrap()[channel].push(format!("(instrument {})", message[1]))
                    }
                    _ => {}
                }
                Ok(())
            }
        }

        /// Keeps what is sent to the first channel, and to the last one, which has the raised notes
        #[derive(Clone, Default)]
        struct PairLog(Arc<Mutex<Vec<String>>>);

        impl diana_midi_spi::MidiSink for PairLog {
            fn send(&mut self, message: &[u8]) -> Result<(), String> {
                let raised = match message[0] & 0x0F {
                    0 => "",
                    15 => "+",
                    _ => return Ok(()),
                };
                let sent = match message[0] & 0xF0 {
                    0x90 => format!("on {}{raised}", message[1]),
                    0x80 => format!("off {}{raised}", message[1]),
                    0xE0 => format!("bend{raised} {}", message[2]),
                    _ => return Ok(()),
                };
                self.0.lock().unwrap().push(sent);
                Ok(())
            }
        }

        /// What music with quarter tones sends to one usual channel and to one that is bent
        fn quarter_tones(meter: Meter, part: &[Event]) -> String {
            let log = PairLog::default();
            let played = score(meter, &[part]).unfolded();
            let channels = diana_audio::channels(&played)[0];
            let mut last = diana_audio::MidiPlayer::new(Some(Box::new(log.clone())), channels);
            let player = diana_audio::MidiPlayer::new(Some(Box::new(log.clone())), channels);
            let mut clock = Clock { moments: Vec::new(), goes_on: true };
            let events = voices(&played.staves[0].events, 0)[0].events.clone();
            let meter = played.meter().expect("one staff agrees with itself");
            let changes = diana_audio::StaffChanges::of(&played.staves[0]);
            diana_audio::Musician::new("test", events, meter, Vec::new(), changes, player)
                .play(&mut clock);
            last.straighten();
            log.0.lock().unwrap().join(", ")
        }

        /// The notes on each channel that has any, counted from 1, of all voices and chord names
        fn channels(score: &Score) -> String {
            let log = ChannelLog::default();
            let all = diana_audio::channels(score);
            let played = score.unfolded();
            let meter = played.meter().expect("the staves agree");
            let mut parts: Vec<(Vec<Event>, usize, diana_audio::StaffChanges)> = Vec::new();
            for (index, staff) in played.staves.iter().enumerate() {
                for voice in voices(&staff.events, index) {
                    let changes = diana_audio::StaffChanges::of(&played.staves[voice.staff]);
                    parts.push((voice.events, voice.staff, changes));
                }
            }
            for (index, line) in played.chord_lines.iter().enumerate() {
                let changes = diana_audio::StaffChanges::of_chords(&played.staves[line.staff]);
                parts.push((line.events.clone(), played.staves.len() + index, changes));
            }
            for (events, part, changes) in parts {
                let player = diana_audio::MidiPlayer::new(Some(Box::new(log.clone())), all[part]);
                let mut clock = Clock { moments: Vec::new(), goes_on: true };
                diana_audio::Musician::new("test", events, meter.clone(), Vec::new(), changes, player)
                    .play(&mut clock);
            }
            let mut channels: Vec<String> = Vec::new();
            for (index, notes) in log.0.lock().unwrap().iter().enumerate() {
                if !notes.is_empty() {
                    channels.push(format!("{}: {}", index + 1, notes.join(" ")));
                }
            }
            channels.join(", ")
        }

        /// Those of the only staff of a score
        fn first_channels() -> diana_audio::Channels {
            let meter = Meter {
                time: Time { beats: 4, beat: Duration::Quarter, groups: &[] },
                pickup: None,
                changes: Vec::new(),
                partials: Vec::new(),
                cadenzas: Vec::new(),
            };
            diana_audio::channels(&score(meter, &[&[]]))[0]
        }

        fn score(meter: Meter, staves: &[&[Event]]) -> Score {
            let key = Key { letter: Letter::C, accidental: Accidental::Natural, mode: Mode::Major };
            let staves = staves.iter().map(|events| Staff {
                name: InstrumentName::default(),
                kind: StaffKind::Usual,
                when_empty: WhenEmpty::Kept,
                instrument: Instrument::AcousticGrand,
                clef: Clef::BASS,
                key,
                time: meter.time,
                pickup: meter.pickup,
                verses_over: 0,
                events: events.to_vec(),
            }).collect();
            Score { heading: Heading::default(), staves, pianos: Vec::new(), groups: Vec::new(), chord_lines: Vec::new() }
        }

        /// The meter that music starts with, together with the changes in these staves
        fn whole(meter: Meter, staves: &[&[Event]]) -> Meter {
            score(meter, staves).meter().expect("the staves agree")
        }

        fn bars(meter: Meter, staves: &[&[Event]]) -> String {
            let end = meter.start() + staves[0].iter().map(|event| event.length().ticks()).sum::<u32>();
            let Some(whole) = score(meter, staves).meter() else {
                return "no meter".to_string();
            };
            let bars: Vec<String> = whole.bars(end).iter().map(|bar| {
                format!("{}: {} to {}", bar.index, bar.start, bar.end)
            }).collect();
            bars.join(", ")
        }

        fn unfolded(meter: Meter, staves: &[&[Event]]) -> String {
            written(&score(meter, staves).unfolded().staves[0].events).join(" ")
        }

        /// When the pages that start at these bars of 4/4 are turned
        fn turns(meter: Meter, staves: &[&[Event]], bars: &[u32]) -> String {
            let mut starts: Vec<u32> = Vec::new();
            for bar in bars {
                starts.push(bar * 4 * Duration::Quarter.ticks());
            }
            let mut turns: Vec<String> = Vec::new();
            for time in diana_audio::page_times(&score(meter, staves), &starts) {
                turns.push(format!("{} at {}", time.page, seconds(time.after)));
            }
            turns.join(", ")
        }

        /// How hard the notes of one voice of this staff are struck
        fn strikes(meter: Meter, part: &[Event], voice: usize) -> String {
            let strikes = StrikeLog::default();
            let player = diana_audio::MidiPlayer::new(Some(Box::new(strikes.clone())), first_channels());
            let mut clock = Clock { moments: Vec::new(), goes_on: true };
            let changes = diana_audio::StaffChanges::of(&score(meter.clone(), &[part]).staves[0]);
            let part = voices(part, 0)[voice].events.clone();
            diana_audio::Musician::new("test", part, meter, Vec::new(), changes, player)
                .play(&mut clock);
            strikes.0.lock().unwrap().join(" ")
        }

        /// Never sleeps, and keeps every moment it should wait for
        struct Clock {
            moments: Vec<String>,
            goes_on: bool,
        }

        impl diana_clock_spi::Waiter for Clock {
            fn wait_until(&mut self, since_start: std::time::Duration) -> bool {
                self.moments.push(seconds(since_start));
                self.goes_on
            }
        }

        /// The moment that the music has reached, in seconds
        #[derive(Clone)]
        struct Now(Arc<Mutex<String>>);

        impl diana_clock_spi::Waiter for Now {
            fn wait_until(&mut self, since_start: std::time::Duration) -> bool {
                *self.0.lock().unwrap() = seconds(since_start);
                true
            }
        }

        /// Keeps which notes are struck, and when
        struct NoteLog {
            now: Now,
            notes: Arc<Mutex<Vec<String>>>,
        }

        impl diana_midi_spi::MidiSink for NoteLog {
            fn send(&mut self, message: &[u8]) -> Result<(), String> {
                if message[0] == 0x90 {
                    let now = self.now.0.lock().unwrap();
                    self.notes.lock().unwrap().push(format!("{} at {now}", message[1]));
                }
                Ok(())
            }
        }

        fn struck_at(meter: Meter, part: &[Event]) -> String {
            let played = score(meter, &[part]);
            let meter = played.meter().expect("one staff agrees with itself");
            let mut now = Now(Arc::new(Mutex::new("0".to_string())));
            let notes = Arc::new(Mutex::new(Vec::new()));
            let timed = NoteLog { now: now.clone(), notes: notes.clone() };
            let player = diana_audio::MidiPlayer::new(Some(Box::new(timed)), first_channels());
            let tempos = played.tempo_changes();
            let changes = diana_audio::StaffChanges::of(&played.staves[0]);
            diana_audio::Musician::new("test", part.to_vec(), meter, tempos, changes, player)
                .play(&mut now);
            notes.lock().unwrap().join(", ")
        }

        fn seconds(time: std::time::Duration) -> String {
            ((time.as_secs_f64() * 100_000.0).round() / 100_000.0).to_string()
        }

        /// The first voice of the first of the staves, at the tempos of all of them
        fn plays(meter: Meter, staves: &[&[Event]], goes_on: bool) -> String {
            plays_voice(meter, staves, 0, goes_on)
        }

        fn plays_chords(score: &Score) -> String {
            let recorder = Recorder::default();
            let player = diana_audio::MidiPlayer::new(Some(Box::new(recorder.clone())), first_channels());
            let played = score.unfolded();
            let meter = played.meter().expect("the staves agree");
            let line = &played.chord_lines[0];
            let changes = diana_audio::StaffChanges::of_chords(&played.staves[line.staff]);
            let mut musician = diana_audio::Musician::new(
                "test",
                line.events.clone(),
                meter,
                played.tempo_changes(),
                changes,
                player,
            );
            let lasts = seconds(musician.duration());
            let mut clock = Clock { moments: Vec::new(), goes_on: true };
            musician.play(&mut clock);
            let sent = recorder.0.lock().unwrap().join(", ");
            format!("{lasts} seconds: {sent}; waits for {}", clock.moments.join(", "))
        }

        fn plays_voice(meter: Meter, staves: &[&[Event]], voice: usize, goes_on: bool) -> String {
            let recorder = Recorder::default();
            let player = diana_audio::MidiPlayer::new(Some(Box::new(recorder.clone())), first_channels());
            let played = score(meter, staves).unfolded();
            let meter = played.meter().expect("the staves agree");
            let tempos = played.tempo_changes();
            let part = voices(&played.staves[0].events, 0)[voice].events.clone();
            let changes = diana_audio::StaffChanges::of(&played.staves[0]);
            let mut musician =
                diana_audio::Musician::new("test", part, meter, tempos, changes, player);
            let lasts = seconds(musician.duration());
            let mut clock = Clock { moments: Vec::new(), goes_on };
            musician.play(&mut clock);
            let sent = recorder.0.lock().unwrap().join(", ");
            format!("{lasts} seconds: {sent}; waits for {}", clock.moments.join(", "))
        }
        """;
}
