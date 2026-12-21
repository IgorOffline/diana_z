use diana_music::{Duration, Length, Time};

#[test]
fn dots_add_half_then_a_quarter_more() {
    assert_eq!(Length::new(Duration::Quarter, 0).sixty_fourths(), 16);
    assert_eq!(Length::new(Duration::Quarter, 1).sixty_fourths(), 24);
    assert_eq!(Length::new(Duration::Quarter, 2).sixty_fourths(), 28);
    assert_eq!(Length::new(Duration::Sixteenth, 2).sixty_fourths(), 7);
}

#[test]
fn a_bar_lasts_its_beats_times_the_beat() {
    let seven_four = Time {
        beats: 7,
        beat: Duration::Quarter,
    };
    let six_eight = Time {
        beats: 6,
        beat: Duration::Eighth,
    };
    assert_eq!(seven_four.bar_sixty_fourths(), 7 * 16);
    assert_eq!(six_eight.bar_sixty_fourths(), 6 * 8);
}
