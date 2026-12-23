pub trait MidiSink: Send {
    fn send(&mut self, message: &[u8]) -> Result<(), String>;
}
