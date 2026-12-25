/// Where MIDI messages go, such as a synthesizer
pub trait MidiSink: Send {
    /// One whole message, such as [0x90, 50, 90] for note 50 on, on channel 1
    fn send(&mut self, message: &[u8]) -> Result<(), String>;
}
