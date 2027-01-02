//! Where the staves of a system are, from the top down, and the rows of signs between them

use super::empty_staff::StaffRole;
use super::event_box::ChangeBox;
use super::line::LineGroup;
use super::part::Part;
use super::system::System;

/// All in staff spaces: from the middle of one staff to that of the next one
pub(super) const STAFF_DISTANCE: f32 = 9.0;
/// Between staves that nothing joins, after a piano or group and before one inside a group
const GROUP_DISTANCE: f32 = 10.5;
const SYSTEM_DISTANCE: f32 = 11.0;
/// At least this much between what is under one staff and what is over the next
const STAFF_CLEARANCE: f32 = 0.8;
/// The same between a row of signs and what is around it
const ROW_CLEARANCE: f32 = 0.5;
/// A clearance that is asked for does not count the thickness of the staff lines
const LINE_THICKNESS: f32 = 0.1;
/// From the outer line of a staff to a row of dynamics that has no staff on its other side
const ROW_DISTANCE: f32 = 3.0;

#[derive(Clone, Copy)]
pub(super) struct LastStaff {
    pub(super) y: f32,
    pub(super) under: f32,
    /// From its bottom line to its top one
    pub(super) height: f32,
}

impl LastStaff {
    /// How far down the next staff is, which has these lines and reaches so far `over` them:
    /// `distance` staff spaces from the middle of one to that of the other, or more when the two
    /// would touch
    fn to_next(self, over: f32, distance: f32, lines: LineGroup) -> f32 {
        let needed = self.under + over + lines.height() + STAFF_CLEARANCE * lines.space;
        needed.max(distance * lines.space + (lines.height() - self.height) / 2.0)
    }
}

/// A staff that lyrics over it may be moved to
#[derive(Clone, Copy)]
pub(super) struct LowerStaff {
    pub(super) middle: f32,
    /// How high it reaches, with all that is around it
    pub(super) top: f32,
}

/// A staff or row, and how far over another one it is
#[derive(Clone, Copy)]
struct PlacedRow {
    staff: usize,
    y: f32,
}

impl System {
    /// Puts its staves under the last one that is drawn, or at the top without one, with enough
    /// room for what is around each of them in `parts`; returns its own last one
    pub(super) fn place_staves(&mut self, parts: &[Part], above: Option<&LastStaff>) -> LastStaff {
        let top = self.top();
        let bottom = self.bottom();
        let lines = self.lines_of(top);
        let rows = rows_between(parts, 0, top);
        let (over_top, over) = self.rows_over(parts, top, &rows);
        self.lower_staves.fill(None);
        let mut last = LastStaff {
            y: match above {
                Some(above) => above.y - above.to_next(over, SYSTEM_DISTANCE, lines),
                None => 0.0,
            },
            under: parts[top].under,
            height: lines.height(),
        };
        self.staves[top] = last.y;
        self.set_rows(last.y, &over_top);
        let mut upper = top;
        for staff in top + 1..=bottom {
            if self.lines_of(staff).is_row() {
                continue;
            }
            last = self.place_next(parts, upper, staff, last);
            upper = staff;
        }
        let rows = rows_between(parts, bottom + 1, parts.len());
        let (under_bottom, under) = self.rows_under(parts, bottom, &rows);
        self.set_rows(last.y, &under_bottom);
        last.under = under;
        last
    }

    fn set_rows(&mut self, y: f32, rows: &[PlacedRow]) {
        for row in rows {
            self.staves[row.staff] = y + row.y;
        }
    }

    /// Where these rows over the top staff are, counted from its bottom line, and how far all of it
    /// reaches over its top line
    fn rows_over(&self, parts: &[Part], top: usize, rows: &[usize]) -> (Vec<PlacedRow>, f32) {
        let lines = self.lines_of(top);
        let mut over = parts[top].over;
        let mut placed = vec![PlacedRow { staff: top, y: 0.0 }];
        for &row in rows.iter().rev() {
            let mut y = lines.height() + self.distance_to_staff(row);
            for under in &placed {
                y = y.max(under.y + self.apart(&parts[row], &parts[under.staff]));
            }
            over = over.max(y + parts[row].over - lines.height());
            placed.push(PlacedRow { staff: row, y });
        }
        (placed, over)
    }

    /// The same for the rows under the bottom staff, with how far down all of it reaches
    fn rows_under(&self, parts: &[Part], bottom: usize, rows: &[usize]) -> (Vec<PlacedRow>, f32) {
        let mut under = parts[bottom].under;
        let mut placed = vec![PlacedRow {
            staff: bottom,
            y: 0.0,
        }];
        for &row in rows {
            let mut y = -self.distance_to_staff(row);
            for over in &placed {
                y = y.min(over.y - self.apart(&parts[over.staff], &parts[row]));
            }
            under = under.max(parts[row].under - y);
            placed.push(PlacedRow { staff: row, y });
        }
        (placed, under)
    }

    /// The words of a staff that is left out are where they would be for the staff next to it
    fn distance_to_staff(&self, row: usize) -> f32 {
        match self.roles[row] {
            StaffRole::LeftOut => 0.0,
            _ => ROW_DISTANCE * self.lines.space,
        }
    }

    /// Places a staff under the one at `upper`, which is `last`, and the rows between the two
    fn place_next(
        &mut self,
        parts: &[Part],
        upper: usize,
        staff: usize,
        last: LastStaff,
    ) -> LastStaff {
        let lines = self.lines_of(staff);
        let rows = rows_between(parts, upper + 1, staff);
        // How far each of them is over the staff when all of them are as near to it as they can be
        let mut rises = vec![PlacedRow { staff, y: 0.0 }];
        for &row in rows.iter().rev() {
            let y = self.rise(parts, row, &rises);
            rises.push(PlacedRow { staff: row, y });
        }
        let mut down = self.distance_down(parts, upper, staff, last);
        if !rows.is_empty() {
            down = down.max(self.rise(parts, upper, &rises));
        }
        let y = last.y - down;
        self.staves[staff] = y;

        let top_line = y + lines.height();
        if rows.is_empty() {
            self.lower_staves[upper] = Some(LowerStaff {
                middle: y + lines.height() / 2.0,
                top: top_line + parts[staff].over,
            });
        }
        let mut centered = 0;
        for &row in &rows {
            if self.roles[row] == StaffRole::Signs {
                centered += 1;
            }
        }
        let mut center = 0;
        let mut placed = vec![PlacedRow {
            staff: upper,
            y: last.y,
        }];
        for (index, &row) in rows.iter().enumerate() {
            let part = &parts[row];
            let wanted = if self.roles[row] == StaffRole::Signs {
                center += 1;
                let step = (last.y - top_line) / (centered + 1) as f32;
                last.y - center as f32 * step - (part.over - part.under) / 2.0
            } else if part.under > 0.0 {
                last.y
            } else {
                top_line
            };
            let mut highest = f32::INFINITY;
            for over in &placed {
                highest = highest.min(over.y - self.apart(&parts[over.staff], part));
            }
            let lowest = y + rises[rows.len() - index].y;
            let row_y = wanted.max(lowest).min(highest);
            self.staves[row] = row_y;
            placed.push(PlacedRow {
                staff: row,
                y: row_y,
            });
        }
        LastStaff {
            y,
            under: parts[staff].under,
            height: lines.height(),
        }
    }

    /// How far down from `last`, the staff at `upper`, the next one is when no row is between them
    fn distance_down(&self, parts: &[Part], upper: usize, staff: usize, last: LastStaff) -> f32 {
        let lines = self.lines_of(staff);
        let (above, below) = (&parts[upper], &parts[staff]);
        let Some(asked) = self.groups.distance(upper, staff) else {
            let distance = if self.groups.are_apart(upper, staff) {
                GROUP_DISTANCE
            } else {
                STAFF_DISTANCE
            };
            return last.to_next(below.over, distance, lines);
        };
        // The clearance is between the staves, not between them and the lyrics there; the staff
        // lines count too when nothing reaches over them
        let bare = LastStaff {
            under: above.staff_under.max(0.0),
            ..last
        };
        let clearance = asked.clearance as f32 / 100.0 + LINE_THICKNESS;
        let more = (clearance - STAFF_CLEARANCE) * lines.space;
        let distance = asked.middles as f32 / 100.0;
        let down = bare.to_next(below.staff_over.max(0.0) + more, distance, lines);
        if above.under > above.staff_under || below.over > below.staff_over {
            return down.max(last.to_next(below.over, 0.0, lines));
        }
        down
    }

    /// How far a staff or row must be over the bottom one of these, which are all under it
    fn rise(&self, parts: &[Part], staff: usize, under: &[PlacedRow]) -> f32 {
        let mut rise = f32::NEG_INFINITY;
        for each in under {
            rise = rise.max(each.y + self.apart(&parts[staff], &parts[each.staff]));
        }
        rise
    }

    /// How far a staff or row must be over another one so that nothing on them touches; negative
    /// infinity when nothing of one is over something of the other
    fn apart(&self, upper: &Part, lower: &Part) -> f32 {
        let gap = ROW_CLEARANCE * self.lines.space;
        let mut apart = f32::NEG_INFINITY;
        for over in &upper.outline {
            for under in &lower.outline {
                if over.left < under.right + gap && under.left < over.right + gap {
                    apart = apart.max(under.high - over.low + gap);
                }
            }
        }
        apart
    }
}

/// The rows of signs among these staves; those with nothing in them take no room
fn rows_between(parts: &[Part], first: usize, end: usize) -> Vec<usize> {
    let mut rows: Vec<usize> = Vec::new();
    for (row, part) in parts.iter().enumerate().take(end).skip(first) {
        if !part.outline.is_empty() {
            rows.push(row);
        }
    }
    rows
}

/// The same boxes, counted from the bottom line of their staff at `y`; those without a height, as
/// skips have on a row, are left out
pub(super) fn outline(room: &[ChangeBox], y: f32) -> Vec<ChangeBox> {
    let mut outline: Vec<ChangeBox> = Vec::new();
    for each in room {
        if each.high > each.low {
            outline.push(ChangeBox {
                low: each.low - y,
                high: each.high - y,
                ..*each
            });
        }
    }
    outline
}
