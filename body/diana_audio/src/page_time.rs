//! When the pages of the music are turned while it is played

use std::time::Duration;

use diana_music::Score;

use crate::timeline::Timeline;

/// How long before its first note a page is there already, as the eyes are ahead of the music
const EARLY: Duration = Duration::from_millis(500);

/// A page to show from this moment on
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub struct PageTime {
    /// Counted from 0
    pub page: usize,
    /// How long after the music starts
    pub after: Duration,
}

/// Every turn of a page while `score` is played, in order: also back to an earlier one, where a
/// repeat starts there; the first page is there from the start, so it is no turn
///
/// `score` is as it is written, with its repeats; `page_starts` says for each page in how many
/// ticks after the start of the written music it begins, and so the first one is 0
pub fn page_times(score: &Score, page_starts: &[u32]) -> Vec<PageTime> {
    let timeline = Timeline::new(score.unfolded().tempo_changes());
    let mut times: Vec<PageTime> = Vec::new();
    let mut shown = 0;
    let mut played = 0;
    for passage in score.passages() {
        let end = passage.start + passage.ticks;
        for (page, &page_start) in page_starts.iter().enumerate() {
            let page_end = match page_starts.get(page + 1) {
                Some(&next) => next,
                None => u32::MAX,
            };
            let is_played = page_start < end && page_end > passage.start;
            if is_played && page != shown {
                // The passage may start in the middle of the page
                let from = page_start.max(passage.start) - passage.start;
                let moment = timeline.at(f64::from(played + from));
                times.push(PageTime {
                    page,
                    after: moment.saturating_sub(EARLY),
                });
                shown = page;
            }
        }
        played += passage.ticks;
    }
    times
}
