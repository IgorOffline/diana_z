use diana_midi_spi::MidiSink;
use diana_music::Pedal;
use log::error;

/// Turns notes on and off, on all MIDI channels at once but the one for drums, so whichever channel
/// a synthesizer listens to hears them; drums are only on theirs
pub struct MidiPlayer {
    sink: Option<Box<dyn MidiSink>>,
    is_for_drums: bool,
}

impl MidiPlayer {
    const CHANNEL_COUNT: u8 = 16;
    /// Channel 10, where General MIDI has a drum or cymbal for each number, and no pitches
    const DRUM_CHANNEL: u8 = 9;
    const STATUS_NOTE_ON: u8 = 0x90;
    const STATUS_NOTE_OFF: u8 = 0x80;
    const STATUS_CONTROL: u8 = 0xB0;
    /// The controls that are the pedals of a piano: 127 is down, and 0 up
    const SUSTAIN: u8 = 64;
    const SOSTENUTO: u8 = 66;
    const SOFT: u8 = 67;
    /// How fast a key is let go, which hardly any synthesizer listens to: 64 is the usual one
    const RELEASE_VELOCITY: u8 = 64;

    /// Without a sink it is silent
    pub fn new(sink: Option<Box<dyn MidiSink>>) -> MidiPlayer {
        MidiPlayer {
            sink,
            is_for_drums: false,
        }
    }

    /// The same, but the note numbers from here on are those of drums
    pub(crate) fn for_drums(mut self) -> MidiPlayer {
        self.is_for_drums = true;
        self
    }

    /// `velocity` is how hard the key is struck, up to 127: the harder, the louder
    pub fn note_on(&mut self, note_number: u8, velocity: u8) {
        self.send(MidiPlayer::STATUS_NOTE_ON, note_number, velocity);
    }

    pub fn note_off(&mut self, note_number: u8) {
        let velocity = MidiPlayer::RELEASE_VELOCITY;
        self.send(MidiPlayer::STATUS_NOTE_OFF, note_number, velocity);
    }

    /// What a pedal does is up to the synthesizer: some have only the sustain pedal
    pub fn pedal(&mut self, pedal: Pedal, is_down: bool) {
        let control = match pedal {
            Pedal::Sustain => MidiPlayer::SUSTAIN,
            Pedal::Sostenuto => MidiPlayer::SOSTENUTO,
            Pedal::Soft => MidiPlayer::SOFT,
        };
        let value = if is_down { 127 } else { 0 };
        self.send(MidiPlayer::STATUS_CONTROL, control, value);
    }

    fn send(&mut self, status: u8, first: u8, second: u8) {
        let sink: &mut Box<dyn MidiSink> = match &mut self.sink {
            Some(sink) => sink,
            None => return,
        };
        for channel in 0..MidiPlayer::CHANNEL_COUNT {
            if (channel == MidiPlayer::DRUM_CHANNEL) != self.is_for_drums {
                continue;
            }
            let status_on_channel: u8 = status | channel;
            let message: [u8; 3] = [status_on_channel, first, second];
            if let Err(error) = sink.send(&message) {
                error!("Could not send MIDI to channel {}: {error}", channel + 1);
            }
        }
    }
}
