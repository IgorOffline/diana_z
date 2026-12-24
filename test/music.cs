#:include common/LunaMusic.cs

// How music is counted, cut at the barlines, grouped under beams and played over MIDI

using System;
using System.Collections.Generic;
using System.Linq;

var questions = new List<(string Name, string Question, string Expected)>();

// How many sharps a key has, or flats when below zero, around the circle of fifths
Fifths(
    @"c \major", "0",
    @"d \major", "2",
    @"f \major", "-1",
    @"cis \major", "7",
    @"a \minor", "0",
    @"d \minor", "-1",
    @"fis \minor", "3",
    @"gis \minor", "5");

// What the key does to a letter: 1 for a sharp, -1 for a flat
Alteration(@"d \major", "f", "1", "c", "1", "g", "0");
Alteration(@"f \major", "b", "-1", "e", "0");

// In 64th notes: a dot adds half, and a second one a quarter more
Lasts("4", "16", "4.", "24", "4..", "28", "16..", "7");
BarLasts("7/4", "112", "6/8", "48");

// Notes inside their bar are left alone
Split("4/4", "d4 d4 d4 d4 d4 d4 d4 d4", "d4 d4 d4 d4 d4 d4 d4 d4");
// A note across the barline becomes tied notes, in the fewest written lengths
Split("4/4", "d2 d1", "d2 d2~ d2");
Split("4/4", "r2 d2. r4 r2", "r2 d2~ d4 r4 r2");
// A note longer than a bar is cut at every barline
Split("2/4", "d1.", "d2~ d2~ d2");
// A tied note stays tied on, and rests are cut without ties
Split("4/4", "r2 d1~ d4 r1", "r2 d2~ d2~ d4 r4 r2.");
// The tenth note would need a piece of 1/64, which cannot be written, so it stays whole
Split("4/4",
    @"\repeat unfold 10 { d16.. } r1",
    "d16.. d16.. d16.. d16.. d16.. d16.. d16.. d16.. d16.. d16.. r1");
// A note across the middle of an even bar is cut there, unless it starts the bar
Split("4/4", "d4 d2 d4", "d4 d4~ d4 d4");
Split("4/4", "d2. r4 d1", "d2. r4 d1");
Split("2/4", "d8 d4 d8", "d8 d8~ d8 d8");
Split("6/8", "d8 d8 d4 d8 d8", "d8 d8 d8~ d8 d8 d8");
// A bar with an odd number of beats has no middle
Split("3/4", "d4 d2", "d4 d2");
Split("7/4", "d4 d4 d1 d4", "d4 d4 d1 d4");

// Eighths in one beat are grouped, and a rest or a lone one is not
Beams("4/4", "d8 d8 d4 r8 d8 d4", "d8[ d8] d4 r8 d8 d4");
// Four plain eighths fill half a bar of 4/4, or a bar of 2/4
Beams("4/4", "d8 d8 d8 d8 d8 d8 d8 d8", "d8[ d8 d8 d8] d8[ d8 d8 d8]");
Beams("2/4", "d8 d8 d8 d8", "d8[ d8 d8 d8]");
Beams("4/4", "d4 d8 d8 d8 d8", "d4 d8[ d8] d8[ d8]");
// Sixteenths and dotted notes stay within their beat
Beams("4/4", "d8. d16 d16 d16 d8", "d8.[ d16] d16[ d16 d8]");
// 6/8 goes a dotted quarter at a time, and 3/4 a quarter
Beams("6/8", "d8 d8 d8 d8 d8 d8", "d8[ d8 d8] d8[ d8 d8]");
Beams("3/4", "d8 d8 d8 d8 d8 d8", "d8[ d8] d8[ d8] d8[ d8]");
// The dotted eighth runs into beat 2, so it and the one before it stand alone
Beams("2/4", "d8 d8. d16 d8", "d8 d8. d16[ d8]");

// Dots last longer, ties are held and rests are silent: fis is struck once, and the rest ends it
// Each moment waited for is counted in quarters from the start
Plays("d4. e8 fis2~ fis4 r4", goesOn: true,
    "6 quarters: on 50, off 50, on 52, off 52, on 54, off 54; waits for 1.5, 2, 4, 5, 6");
// A musician stopped in the middle of a note still ends it
Plays("d4 e4", goesOn: false, "2 quarters: on 50, off 50; waits for 1");

var answers = LunaMusic.Ask("music",
    new[] { "body/diana_audio", "body/diana_clock_spi", "body/diana_midi_spi" },
    """
    use diana_music::{Key, Mode, Time, beam_groups, split_by_bar};
    use std::sync::{Arc, Mutex};

    fn split(time: Time, part: &[Event]) -> String {
        written(&split_by_bar(part, time)).join(" ")
    }

    /// [ starts a beam and ] ends it
    fn beams(time: Time, part: &[Event]) -> String {
        let mut notes = written(part);
        for group in beam_groups(part, time) {
            notes[group.start].push('[');
            notes[group.end - 1].push(']');
        }
        notes.join(" ")
    }

    /// The events in Luna, each with its length
    fn written(events: &[Event]) -> Vec<String> {
        events.iter().map(|event| match *event {
            Event::Note(pitch, length) => format!("{}{}", note(pitch), number(length)),
            Event::TiedNote(pitch, length) => format!("{}{}~", note(pitch), number(length)),
            Event::Rest(length) => format!("r{}", number(length)),
        }).collect()
    }

    fn note(pitch: Pitch) -> String {
        let letter = format!("{:?}", pitch.letter).to_lowercase();
        let sharp = if pitch.sharp { "is" } else { "" };
        let up = "'".repeat((pitch.octave - 3).max(0) as usize);
        let down = ",".repeat((3 - pitch.octave).max(0) as usize);
        format!("{letter}{sharp}{up}{down}")
    }

    fn number(length: Length) -> String {
        format!("{}{}", 16 / length.duration.sixteenths(), ".".repeat(length.dots as usize))
    }

    /// Keeps what is sent on MIDI channel 1
    #[derive(Clone, Default)]
    struct Recorder(Arc<Mutex<Vec<String>>>);

    impl diana_midi_spi::MidiSink for Recorder {
        fn send(&mut self, message: &[u8]) -> Result<(), String> {
            match message[0] {
                0x90 => self.0.lock().unwrap().push(format!("on {}", message[1])),
                0x80 => self.0.lock().unwrap().push(format!("off {}", message[1])),
                other if other & 0x0F == 0 => {
                    self.0.lock().unwrap().push(format!("message {other:X}"))
                }
                _ => {}
            }
            Ok(())
        }
    }

    /// Never sleeps, and keeps every moment it should wait for
    struct Clock {
        moments: Vec<String>,
        goes_on: bool,
    }

    impl diana_clock_spi::Waiter for Clock {
        fn wait_until(&mut self, since_start: std::time::Duration) -> bool {
            self.moments.push(quarters(since_start));
            self.goes_on
        }
    }

    /// At 72 quarters a minute, to about 4 millionths of a second
    fn quarters(time: std::time::Duration) -> String {
        ((time.as_secs_f64() * 72.0 / 60.0 * 100_000.0).round() / 100_000.0).to_string()
    }

    fn plays(part: &[Event], goes_on: bool) -> String {
        let recorder = Recorder::default();
        let player = diana_audio::MidiPlayer::new(Some(Box::new(recorder.clone())));
        let time = Time { beats: 4, beat: Duration::Quarter };
        let musician = diana_audio::Musician::new("test", part.to_vec(), time, player);
        let lasts = quarters(musician.duration());
        let mut clock = Clock { moments: Vec::new(), goes_on };
        musician.play(&mut clock);
        let sent = recorder.0.lock().unwrap().join(", ");
        format!("{lasts} quarters: {sent}; waits for {}", clock.moments.join(", "))
    }
    """,
    questions.Select(question => question.Question).ToArray());
foreach (var (question, answer) in questions.Zip(answers))
    Check.Equal(question.Name, question.Expected, answer);

return Check.Result();

void Fifths(params string[] pairs) =>
    Each(pairs, "fifths of ", key => $"{LunaMusic.Key(key)}.fifths()");

void Alteration(string key, params string[] pairs) =>
    Each(pairs, key + " does to ",
        letter => $"{LunaMusic.Key(key)}.alteration({LunaMusic.Letter(letter)})");

void Lasts(params string[] pairs) =>
    Each(pairs, "length of ", length => $"{LunaMusic.Length(length)}.sixty_fourths()");

void BarLasts(params string[] pairs) =>
    Each(pairs, "a bar of ", time => $"{LunaMusic.Time(time)}.bar_sixty_fourths()");

void Split(string time, string notes, string expected) =>
    questions.Add(($"{time} split {notes}",
        $"split({LunaMusic.Time(time)}, {LunaMusic.Part(notes)})", expected));

void Beams(string time, string notes, string expected) =>
    questions.Add(($"{time} beams {notes}",
        $"beams({LunaMusic.Time(time)}, {LunaMusic.Part(notes)})", expected));

void Plays(string notes, bool goesOn, string expected) =>
    questions.Add(($"plays {notes}",
        $"plays({LunaMusic.Part(notes)}, {(goesOn ? "true" : "false")})", expected));

void Each(string[] pairs, string name, Func<string, string> question)
{
    foreach (var pair in pairs.Chunk(2))
        questions.Add((name + pair[0], question(pair[0]), pair[1]));
}
