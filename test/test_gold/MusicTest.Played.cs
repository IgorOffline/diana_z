/// <summary>What the tests of music share: the Rust that plays the music</summary>
public abstract partial class MusicTest
{
    /// <summary>The Rust functions that play music, and keep what is sent to MIDI</summary>
    private const string PlayedRust = """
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
                starts_at: None,
                size: 0,
                events: events.to_vec(),
            }).collect();
            Score {
                heading: Heading::default(),
                staves,
                pianos: Vec::new(),
                groups: Vec::new(),
                chord_lines: Vec::new(),
                figure_lines: Vec::new(),
                staff_distances: Vec::new(),
                lyrics_places: Vec::new(),
                spacing: NoteSpacing::USUAL,
            }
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
