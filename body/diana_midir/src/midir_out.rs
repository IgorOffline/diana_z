use diana_midi_spi::MidiSink;
use log::{error, info, warn};
use midir::{MidiOutput, MidiOutputConnection, MidiOutputPort};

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

        let chosen_port: &MidiOutputPort =
            MidirOut::choose_port_preferring_real_device(&output, &ports);
        info!("MIDI output: {}", MidirOut::port_name(&output, chosen_port));

        match output.connect(chosen_port, "sequencer") {
            Ok(connection) => Some(Box::new(MidirOut { connection })),
            Err(error) => {
                error!("Could not connect to the MIDI output: {error}");
                None
            }
        }
    }

    fn choose_port_preferring_real_device<'a>(
        output: &MidiOutput,
        ports: &'a [MidiOutputPort],
    ) -> &'a MidiOutputPort {
        for port in ports {
            let name: String = MidirOut::port_name(output, port);
            if !name.contains(MidirOut::PASS_THROUGH_PORT_NAME) {
                return port;
            }
        }
        &ports[0]
    }

    fn port_name(output: &MidiOutput, port: &MidiOutputPort) -> String {
        output.port_name(port).unwrap_or_else(|_| String::new())
    }
}

impl MidiSink for MidirOut {
    fn send(&mut self, message: &[u8]) -> Result<(), String> {
        self.connection
            .send(message)
            .map_err(|error| error.to_string())
    }
}
