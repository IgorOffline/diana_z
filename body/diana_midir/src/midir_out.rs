use diana_midi_spi::MidiSink;
use log::{error, info, warn};
use midir::{MidiOutput, MidiOutputConnection, MidiOutputPort};

/// Sends MIDI through midir to the first output that is not Midi Through,
/// or to Midi Through when there is no other
pub struct MidirOut {
    connection: MidiOutputConnection,
}

impl MidirOut {
    const PASS_THROUGH_PORT_NAME: &'static str = "Midi Through";

    /// The factory of a sink; None when there is nothing to send MIDI to
    pub fn connect(client_name: &str) -> Option<Box<dyn MidiSink>> {
        let output: MidiOutput = match MidiOutput::new(client_name) {
            Ok(output) => output,
            Err(error) => {
                error!("MIDI is unavailable: {error}");
                return None;
            }
        };

        let ports: Vec<MidiOutputPort> = output.ports();
        if ports.is_empty() {
            warn!("No MIDI output found, running without MIDI");
            return None;
        }

        let chosen_port: MidiOutputPort =
            MidirOut::choose_port_preferring_real_device(&output, &ports);
        info!(
            "MIDI output: {}",
            MidirOut::port_name(&output, &chosen_port)
        );

        match output.connect(&chosen_port, "sequencer") {
            Ok(connection) => Some(Box::new(MidirOut { connection })),
            Err(error) => {
                error!("Could not connect to the MIDI output: {error}");
                None
            }
        }
    }

    /// Midi Through only passes messages on, so a synthesizer or a device is better
    fn choose_port_preferring_real_device(
        output: &MidiOutput,
        ports: &[MidiOutputPort],
    ) -> MidiOutputPort {
        for port in ports {
            let name: String = MidirOut::port_name(output, port);
            if !name.contains(MidirOut::PASS_THROUGH_PORT_NAME) {
                return port.clone();
            }
        }
        ports[0].clone()
    }

    fn port_name(output: &MidiOutput, port: &MidiOutputPort) -> String {
        match output.port_name(port) {
            Ok(name) => name,
            Err(_) => String::new(),
        }
    }
}

impl MidiSink for MidirOut {
    fn send(&mut self, message: &[u8]) -> Result<(), String> {
        match self.connection.send(message) {
            Ok(()) => Ok(()),
            Err(error) => Err(error.to_string()),
        }
    }
}
