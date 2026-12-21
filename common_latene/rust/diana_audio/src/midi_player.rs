use diana_log_spi::error;
use diana_midi_spi::MidiSink;

pub struct MidiPlayer {
    sink: Option<Box<dyn MidiSink>>,
}

impl MidiPlayer {
    const CHANNEL_COUNT: u8 = 16;
    const STATUS_NOTE_ON: u8 = 0x90;
    const STATUS_NOTE_OFF: u8 = 0x80;
    const MAX_VELOCITY: u8 = 127;
    const VELOCITY_PERCENT: u32 = 70;
    const NOTE_VELOCITY: u8 =
        rounded_percent_of(MidiPlayer::MAX_VELOCITY, MidiPlayer::VELOCITY_PERCENT);

    pub fn new<S: MidiSink + 'static>(sink: Option<S>) -> MidiPlayer {
        match sink {
            Some(sink) => MidiPlayer {
                sink: Some(Box::new(sink)),
            },
            None => MidiPlayer::silent(),
        }
    }

    pub fn silent() -> MidiPlayer {
        MidiPlayer { sink: None }
    }

    pub fn note_on(&mut self, note_number: u8) {
        self.send_to_all_channels(MidiPlayer::STATUS_NOTE_ON, note_number);
    }

    pub fn note_off(&mut self, note_number: u8) {
        self.send_to_all_channels(MidiPlayer::STATUS_NOTE_OFF, note_number);
    }

    fn send_to_all_channels(&mut self, status: u8, note_number: u8) {
        let sink: &mut Box<dyn MidiSink> = match &mut self.sink {
            Some(sink) => sink,
            None => return,
        };
        for channel in 0..MidiPlayer::CHANNEL_COUNT {
            let status_on_channel: u8 = status | channel;
            let message: [u8; 3] = [status_on_channel, note_number, MidiPlayer::NOTE_VELOCITY];
            if let Err(error) = sink.send(&message) {
                error!("Could not send MIDI to channel {}: {error}", channel + 1);
            }
        }
    }
}

const fn rounded_percent_of(value: u8, percent: u32) -> u8 {
    let half_of_one_hundred: u32 = 50;
    ((value as u32 * percent + half_of_one_hundred) / 100) as u8
}
