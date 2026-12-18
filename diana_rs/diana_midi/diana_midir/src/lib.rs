use diana_log_spi::{error, info, warn};
use diana_midi_spi::MidiSink;
use midir::{MidiOutput, MidiOutputConnection, MidiOutputPort};

pub struct MidirOut {
    connection: MidiOutputConnection,
}

impl MidirOut {
    const PASS_THROUGH_PORT_NAME: &'static str = "Midi Through";

    pub fn connect(client_name: &str) -> Option<MidirOut> {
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
            Ok(connection) => Some(MidirOut { connection }),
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
        match output.port_name(port) {
            Ok(name) => name,
            Err(_) => String::new(),
        }
    }
}

impl MidiSink for MidirOut {
    fn send(&mut self, message: &[u8]) -> Result<(), String> {
        self.connection
            .send(message)
            .map_err(|error| error.to_string())
    }
}
