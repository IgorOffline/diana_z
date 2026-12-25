use diana_midi_spi::MidiSink;
use log::error;

/// Turns notes on and off, on all 16 MIDI channels at once,
/// so whichever channel a synthesizer listens to hears them
pub struct MidiPlayer {
    sink: Option<Box<dyn MidiSink>>,
}

impl MidiPlayer {
    const CHANNEL_COUNT: u8 = 16;
    const STATUS_NOTE_ON: u8 = 0x90;
    const STATUS_NOTE_OFF: u8 = 0x80;
    /// How fast a key is let go, which hardly any synthesizer listens to: 64 is the usual one
    const RELEASE_VELOCITY: u8 = 64;

    /// Without a sink it is silent
    pub fn new(sink: Option<Box<dyn MidiSink>>) -> MidiPlayer {
        MidiPlayer { sink }
    }

    /// `velocity` is how hard the key is struck, up to 127: the harder, the louder
    pub fn note_on(&mut self, note_number: u8, velocity: u8) {
        self.send_to_all_channels(MidiPlayer::STATUS_NOTE_ON, note_number, velocity);
    }

    pub fn note_off(&mut self, note_number: u8) {
        let velocity = MidiPlayer::RELEASE_VELOCITY;
        self.send_to_all_channels(MidiPlayer::STATUS_NOTE_OFF, note_number, velocity);
    }

    fn send_to_all_channels(&mut self, status: u8, note_number: u8, velocity: u8) {
        let sink: &mut Box<dyn MidiSink> = match &mut self.sink {
            Some(sink) => sink,
            None => return,
        };
        for channel in 0..MidiPlayer::CHANNEL_COUNT {
            let status_on_channel: u8 = status | channel;
            let message: [u8; 3] = [status_on_channel, note_number, velocity];
            if let Err(error) = sink.send(&message) {
                error!("Could not send MIDI to channel {}: {error}", channel + 1);
            }
        }
    }
}
