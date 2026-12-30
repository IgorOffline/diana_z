use diana_midi_spi::MidiSink;
use diana_music::{Instrument, MidiNote, Pedal, Pitch};
use log::error;

use crate::Channels;

/// Turns notes on and off on the MIDI channels of one staff, which may have an instrument of its
/// own
pub struct MidiPlayer {
    sink: Option<Box<dyn MidiSink>>,
    channels: Channels,
    /// What its channels were last told to sound like
    instrument: Option<Instrument>,
    /// How many quarter tones higher than they are written its notes sound
    transposition: i32,
    /// The notes that sound now, each as it is written and as it was struck
    sounding: Vec<(MidiNote, MidiNote)>,
}

impl MidiPlayer {
    const STATUS_NOTE_ON: u8 = 0x90;
    const STATUS_NOTE_OFF: u8 = 0x80;
    const STATUS_CONTROL: u8 = 0xB0;
    const STATUS_PROGRAM: u8 = 0xC0;
    const STATUS_BEND: u8 = 0xE0;
    /// The larger half of a bend, whose other half is 0: this one bends nothing
    const NO_BEND: u8 = 64;
    /// A quarter of the way up, which a synthesizer has at two semitones unless it is told otherwise
    const QUARTER_TONE_UP: u8 = 80;
    /// The controls that are the pedals of a piano: 127 is down, and 0 up
    const SUSTAIN: u8 = 64;
    const SOSTENUTO: u8 = 66;
    const SOFT: u8 = 67;
    /// How fast a key is let go, which hardly any synthesizer listens to: 64 is the usual one
    const RELEASE_VELOCITY: u8 = 64;

    /// Without a sink it is silent; the channels are those of its staff, as [`channels`] gives them
    ///
    /// [`channels`]: crate::channels
    pub fn new(sink: Option<Box<dyn MidiSink>>, channels: Channels) -> MidiPlayer {
        MidiPlayer {
            sink,
            channels,
            instrument: None,
            transposition: 0,
            sounding: Vec::new(),
        }
    }

    /// The same, but the note numbers from here on are those of drums
    pub(crate) fn for_drums(mut self) -> MidiPlayer {
        self.channels = Channels::DRUMS;
        self
    }

    /// The notes from here on sound like this instrument; drums have sounds of their own
    pub(crate) fn play_as(&mut self, instrument: Instrument) {
        if self.instrument == Some(instrument) {
            return;
        }
        self.instrument = Some(instrument);
        if self.channels != Channels::DRUMS {
            self.send(MidiPlayer::STATUS_PROGRAM, &[instrument.program()]);
        }
    }

    /// The notes from here on sound higher or lower than they are written: a middle C sounds like
    /// this one. Those that sound already do not change, and neither do drums
    pub(crate) fn transpose(&mut self, middle_c: Pitch) {
        self.transposition =
            middle_c.midi_note().quarter_tones() - Pitch::MIDDLE_C.midi_note().quarter_tones();
    }

    pub(crate) fn instrument(&self) -> Instrument {
        self.instrument.unwrap_or_default()
    }

    /// `note` is as it is written; `velocity` is how hard the key is struck, up to 127: the harder,
    /// the louder
    pub fn note_on(&mut self, note: MidiNote, velocity: u8) {
        let mut struck = note;
        if self.transposition != 0 && self.channels != Channels::DRUMS {
            struck = MidiNote::from_quarter_tones(note.quarter_tones() + self.transposition);
        }
        self.sounding.push((note, struck));
        self.send_note(MidiPlayer::STATUS_NOTE_ON, struck, velocity);
    }

    /// Ends this written note as it was struck, whatever the transposition is by now
    pub fn note_off(&mut self, note: MidiNote) {
        let mut struck = note;
        if let Some(index) = self.sounding.iter().position(|each| each.0 == note) {
            struck = self.sounding.remove(index).1;
        }
        self.send_note(
            MidiPlayer::STATUS_NOTE_OFF,
            struck,
            MidiPlayer::RELEASE_VELOCITY,
        );
    }

    /// Before the first note: bends the channel for raised notes, if there is one, which stays bent
    /// until [`MidiPlayer::straighten`]
    pub(crate) fn tune(&mut self) {
        self.bend(MidiPlayer::QUARTER_TONE_UP);
    }

    /// Bends the channel back, for whatever is played next; only when all of the players have
    /// ended, as those of one staff share it
    pub fn straighten(&mut self) {
        self.bend(MidiPlayer::NO_BEND);
    }

    fn bend(&mut self, bend: u8) {
        if let Some(channel) = self.channels.raised {
            self.send_on(channel, MidiPlayer::STATUS_BEND, &[0, bend]);
        }
    }

    /// What a pedal does is up to the synthesizer: some have only the sustain pedal
    pub fn pedal(&mut self, pedal: Pedal, is_down: bool) {
        let control = match pedal {
            Pedal::Sustain => MidiPlayer::SUSTAIN,
            Pedal::Sostenuto => MidiPlayer::SOSTENUTO,
            Pedal::Soft => MidiPlayer::SOFT,
        };
        let value = if is_down { 127 } else { 0 };
        self.send(MidiPlayer::STATUS_CONTROL, &[control, value]);
    }

    /// To all of its channels
    fn send(&mut self, status: u8, data: &[u8]) {
        self.send_on(self.channels.usual, status, data);
        if let Some(channel) = self.channels.raised {
            self.send_on(channel, status, data);
        }
    }

    fn send_note(&mut self, status: u8, note: MidiNote, velocity: u8) {
        let channel = match self.channels.raised {
            Some(raised) if note.is_raised => raised,
            _ => self.channels.usual,
        };
        self.send_on(channel, status, &[note.number, velocity]);
    }

    fn send_on(&mut self, channel: u8, status: u8, data: &[u8]) {
        let sink: &mut Box<dyn MidiSink> = match &mut self.sink {
            Some(sink) => sink,
            None => return,
        };
        let mut message: Vec<u8> = vec![status | channel];
        message.extend(data);
        if let Err(error) = sink.send(&message) {
            error!("Could not send MIDI to channel {}: {error}", channel + 1);
        }
    }
}
