use std::time::Instant;

use diana_audio::{Channels, Ensemble, MidiPlayer, Musician, StaffChanges, channels, page_times};
use diana_midir::MidirOut;
use diana_music::{Score, StaffKind, voices};
use diana_std_clock::ThreadScheduler;
use diana_ui_spi::{Screen, Sheet, SheetMusic, TimedTurn, Ui};

use crate::{engraver, rastral, ui, window_paper};

/// Shows the score in a window and plays it with a musician for each voice on each staff that it
/// goes to, and one for each line of chord names; returns when the window is closed, which also
/// stops the music
///
/// `parts` has a name for each staff, from the top down, which the log calls its musicians by
pub fn show_and_play(score: &Score, parts: &[&str]) -> Result<(), String> {
    if score.staves.len() != parts.len() {
        return Err(format!(
            "the score has {} staves, and there are names for {}",
            score.staves.len(),
            parts.len()
        ));
    }
    let drawings = engraver()?
        .window_pages(&rastral(), score, window_paper())
        .ok_or("Rastral II and Leland cannot draw this score")?;
    let mut pages: Vec<Sheet> = Vec::new();
    let mut page_starts: Vec<u32> = Vec::new();
    for drawing in drawings {
        page_starts.push(drawing.start);
        pages.push(Sheet {
            svg: drawing.svg,
            width_px: drawing.width_px,
            height_px: drawing.height_px,
        });
    }
    let musicians = musicians(score, parts)?;

    // The musicians start now, and the pages turn with them
    let started = Instant::now();
    let mut turns: Vec<TimedTurn> = Vec::new();
    for time in page_times(score, &page_starts) {
        turns.push(TimedTurn {
            at: started + time.after,
            page: time.page,
        });
    }
    // Playing stops when the window is closed
    let mut ensemble = Ensemble::perform(musicians, &ThreadScheduler);
    let shown = ui().show(Screen::SheetMusic(SheetMusic {
        pages,
        turns,
        close_at: None,
    }));
    ensemble.stop();
    for channels in channels(score) {
        if channels.has_raised() {
            player(channels).straighten();
        }
    }
    shown
}

/// With a MIDI connection of its own
fn player(channels: Channels) -> MidiPlayer {
    MidiPlayer::new(MidirOut::connect("diana"), channels)
}

/// They play the events of their voice, dots and ties included, each with a MIDI connection of
/// their own
fn musicians(score: &Score, parts: &[&str]) -> Result<Vec<Musician>, String> {
    let played = score.unfolded();
    let meter = played
        .meter()
        .ok_or("the staves of the score must have the same bars")?;
    let channels = channels(score);
    let mut musicians: Vec<Musician> = Vec::new();
    for (index, part) in parts.iter().enumerate() {
        // The dynamics of such a row are only for the eyes
        if played.staves[index].kind == StaffKind::Dynamics {
            continue;
        }
        for voice in voices(&played.staves[index].events, index) {
            let name = format!("Musician {} ({part})", musicians.len() + 1);
            musicians.push(Musician::new(
                &name,
                voice.events,
                meter.clone(),
                played.tempo_changes(),
                StaffChanges::of(&played.staves[voice.staff]),
                player(channels[voice.staff]),
            ));
        }
    }
    for (index, line) in played.chord_lines.iter().enumerate() {
        let name = format!(
            "Musician {} (chords over {})",
            musicians.len() + 1,
            parts[line.staff]
        );
        musicians.push(Musician::new(
            &name,
            line.events.clone(),
            meter.clone(),
            played.tempo_changes(),
            StaffChanges::of_chords(&played.staves[line.staff]),
            player(channels[parts.len() + index]),
        ));
    }
    Ok(musicians)
}
