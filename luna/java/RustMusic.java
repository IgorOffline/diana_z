package luna;

import compiler.RustName;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.Optional;
import java.util.Set;
import luna.Marking.StaffSignChange;
import luna.Marking.TextPart;
import luna.Music.Again;
import luna.Music.BarRest;
import luna.Music.Event;
import luna.Music.Grace;
import luna.Music.Note;
import luna.Music.Pitch;
import luna.Music.RehearsalMark;
import luna.Music.Rest;
import luna.Music.Skip;
import luna.Sheet.Block;
import luna.Sheet.ChangeGroup;
import luna.Sheet.ChordLine;
import luna.Sheet.ChordName;
import luna.Sheet.Clef;
import luna.Sheet.Ending;
import luna.Sheet.Header;
import luna.Sheet.InstrumentName;
import luna.Sheet.Key;
import luna.Sheet.LyricsPlace;
import luna.Sheet.NameChange;
import luna.Sheet.PianoStaff;
import luna.Sheet.RaisedStep;
import luna.Sheet.Score;
import luna.Sheet.Staff;
import luna.Sheet.StaffDistance;
import luna.Sheet.StaffGroup;
import luna.Sheet.Time;
import luna.Timing.BeamRule;
import luna.Timing.Length;
import luna.Timing.Tempo;
import luna.Timing.Tuplet;

/**
 * Writes checked music as Rust functions, without any checks of its own: music d_major_scale { d4 e
 * fis } -> pub fn d_major_scale() -> Vec<Event> { vec![...] }, and score minuet << ... >> -> pub fn
 * minuet() -> Score
 */
public class RustMusic {

  /** diana_music names the emitted code uses, for the `use diana_music::{...}` line */
  final Set<String> imports;

  final RustMark rustMark = new RustMark(this);

  public RustMusic(Set<String> imports) {
    this.imports = imports;
  }

  public List<String> function(Block block) {
    List<String> lines = new ArrayList<String>();
    lines.add("pub fn " + RustName.of(block.name) + "() -> Vec<Event> {");
    lines.addAll(eventVec("    ", "", block.events));
    lines.add("}");
    return lines;
  }

  public List<String> function(Score score) {
    imports.add("Score");
    List<String> lines = new ArrayList<String>();
    lines.add("pub fn " + RustName.of(score.name) + "() -> Score {");
    lines.add("    Score {");
    lines.addAll(heading(score.header));
    lines.add("        staves: vec![");
    for (Staff staff : score.staves) {
      lines.addAll(staff(staff, "            "));
    }
    lines.add("        ],");
    if (score.pianos.isEmpty()) {
      lines.add("        pianos: Vec::new(),");
    } else {
      imports.add("PianoStaff");
      imports.add("GroupSign");
      lines.add("        pianos: vec![");
      for (PianoStaff piano : score.pianos) {
        lines.add(
            "            PianoStaff { first: "
                + piano.first
                + ", last: "
                + piano.last
                + ", name: "
                + instrumentName(piano.name)
                + ", sign: GroupSign::"
                + piano.sign
                + ", stays_together: "
                + piano.staysTogether
                + " },");
      }
      lines.add("        ],");
    }
    if (score.groups.isEmpty()) {
      lines.add("        groups: Vec::new(),");
    } else {
      imports.add("StaffGroup");
      imports.add("GroupSign");
      lines.add("        groups: vec![");
      for (StaffGroup group : score.groups) {
        lines.add(
            "            StaffGroup { first: "
                + group.first
                + ", last: "
                + group.last
                + ", name: "
                + instrumentName(group.name)
                + ", sign: GroupSign::"
                + group.sign
                + ", joins_barlines: "
                + group.joinsBarlines
                + " },");
      }
      lines.add("        ],");
    }
    if (score.chordLines.isEmpty()) {
      lines.add("        chord_lines: Vec::new(),");
    } else {
      imports.add("ChordLine");
      lines.add("        chord_lines: vec![");
      for (ChordLine line : score.chordLines) {
        lines.add("            ChordLine {");
        lines.add("                staff: " + line.staff + ",");
        lines.add("                is_under: " + line.isUnder + ",");
        lines.addAll(eventVec("                ", "events: ", line.events));
        lines.set(lines.size() - 1, lines.get(lines.size() - 1) + ",");
        lines.add("            },");
      }
      lines.add("        ],");
    }
    lines.addAll(new RustFigure(imports, this).lines(score.figureLines));
    List<String> distances = new ArrayList<String>();
    for (StaffDistance distance : score.staffDistances) {
      imports.add("StaffDistance");
      distances.add(
          "StaffDistance { staff: "
              + distance.staff
              + ", is_after_group: "
              + distance.isAfterGroup
              + ", middles: "
              + distance.middles
              + ", clearance: "
              + distance.clearance
              + " }");
    }
    lines.addAll(field("staff_distances", distances));
    List<String> places = new ArrayList<String>();
    for (LyricsPlace place : score.lyricsPlaces) {
      imports.add("LyricsPlace");
      imports.add("LyricsSide");
      places.add(
          "LyricsPlace { staff: "
              + place.staff
              + ", verse: "
              + place.verse
              + ", side: LyricsSide::"
              + place.side
              + " }");
    }
    lines.addAll(field("lyrics_places", places));
    lines.add("        spacing: " + spacing(score.spacing) + ",");
    lines.add("    }");
    lines.add("}");
    return lines;
  }

  /** A field of a score with all of these, each on a line of its own */
  private static List<String> field(String name, List<String> all) {
    List<String> lines = new ArrayList<String>();
    if (all.isEmpty()) {
      lines.add("        " + name + ": Vec::new(),");
      return lines;
    }
    lines.add("        " + name + ": vec![");
    for (String one : all) {
      lines.add("            " + one + ",");
    }
    lines.add("        ],");
    return lines;
  }

  private String spacing(NoteSpacing spacing) {
    imports.add("NoteSpacing");
    NoteSpacing usual = new NoteSpacing();
    if (spacing.shortest == usual.shortest && spacing.step == usual.step) {
      return "NoteSpacing::USUAL";
    }
    return "NoteSpacing { shortest: " + spacing.shortest + ", step: " + spacing.step + " }";
  }

  /** ChordName::of("D", Accidental::Natural).with_quality("m").with_raised_words("7") */
  String chordName(ChordName name) {
    imports.add("ChordName");
    String size = name.size == 0 ? "" : ".with_size(" + name.size + ")";
    if (!name.root.isPresent()) {
      return "ChordName::no_chord()" + size;
    }
    imports.add("Accidental");
    String rust =
        "ChordName::of(\"" + name.root.get() + "\", Accidental::" + name.accidental.get() + ")";
    if (!name.quality.isEmpty()) {
      rust += ".with_quality(\"" + name.quality + "\")";
    }
    for (RaisedStep raised : name.raised) {
      if (raised.sign.isPresent()) {
        imports.add("ChordSign");
        rust += ".with_raised(ChordSign::" + raised.sign.get() + ")";
      } else if (!raised.accidental.isPresent()) {
        rust += ".with_raised_words(\"" + raised.before + "\")";
      } else {
        String accidental = "Accidental::" + raised.accidental.get();
        String step =
            "\"" + raised.before + "\", " + accidental + ", \"" + raised.number.get() + "\"";
        rust += ".with_raised_step(" + step + ")";
      }
    }
    if (name.bass.isPresent()) {
      rust += ".over(\"" + name.bass.get() + "\", Accidental::" + name.bassAccidental.get() + ")";
    }
    return rust + size;
  }

  /**
   * InstrumentName { full: vec![TextPart::new("Violin")], short: Vec::new(), later: Vec::new() }
   */
  private String instrumentName(InstrumentName name) {
    imports.add("InstrumentName");
    if (name.full.isEmpty() && name.shortened.isEmpty() && name.later.isEmpty()) {
      return "InstrumentName::default()";
    }
    List<String> later = new ArrayList<String>();
    for (NameChange change : name.later) {
      imports.add("NameChange");
      later.add("NameChange { at: " + change.at + ", short: " + nameParts(change.words) + " }");
    }
    return "InstrumentName { full: "
        + nameParts(name.full)
        + ", short: "
        + nameParts(name.shortened)
        + ", later: "
        + (later.isEmpty() ? "Vec::new()" : "vec![" + String.join(", ", later) + "]")
        + " }";
  }

  private String nameParts(List<TextPart> words) {
    return words.isEmpty() ? "Vec::new()" : rustMark.textParts(words);
  }

  private List<String> heading(Header header) {
    imports.add("Heading");
    List<String> lines = new ArrayList<String>();
    if (header.words.isEmpty()) {
      lines.add("        heading: Heading::default(),");
      return lines;
    }
    lines.add("        heading: Heading {");
    for (String field : Header.FIELDS) {
      if (header.words.containsKey(field)) {
        lines.add(
            "            "
                + field
                + ": "
                + optional(Optional.ofNullable(header.words.get(field)))
                + ",");
      }
    }
    if (header.words.size() < Header.FIELDS.size()) {
      lines.add("            ..Heading::default()");
    }
    lines.add("        },");
    return lines;
  }

  /** SymbolReader refuses the characters that would need a backslash */
  private static String optional(Optional<String> words) {
    return words.isPresent() ? "Some(\"" + words.get() + "\".to_string())" : "None";
  }

  /**
   * Staff { name, kind, when_empty, instrument, clef, key, time, pickup, verses_over, starts_at,
   * size, events }
   */
  private List<String> staff(Staff staff, String indent) {
    imports.addAll(
        Arrays.asList(
            "Accidental",
            "Staff",
            "StaffKind",
            "WhenEmpty",
            "Instrument",
            "Clef",
            "Key",
            "Letter",
            "Mode",
            "Time",
            "Duration"));
    List<String> lines = new ArrayList<String>();
    lines.add(indent + "Staff {");
    lines.add(indent + "    name: " + instrumentName(staff.name) + ",");
    lines.add(indent + "    kind: StaffKind::" + staff.kind + ",");
    lines.add(indent + "    when_empty: WhenEmpty::" + staff.whenEmpty + ",");
    lines.add(indent + "    instrument: Instrument::" + staff.instrument + ",");
    lines.add(indent + "    clef: " + clef(staff.clef) + ",");
    lines.add(indent + "    key: " + key(staff.key) + ",");
    lines.add(indent + "    time: " + time(staff.time) + ",");
    String pickup = !staff.pickup.isPresent() ? "None" : "Some(" + length(staff.pickup.get()) + ")";
    lines.add(indent + "    pickup: " + pickup + ",");
    lines.add(indent + "    verses_over: " + staff.versesOver + ",");
    String startsAt = staff.startsAt.isPresent() ? "Some(" + staff.startsAt.get() + ")" : "None";
    lines.add(indent + "    starts_at: " + startsAt + ",");
    lines.add(indent + "    size: " + staff.size + ",");
    lines.addAll(eventVec(indent + "    ", "events: ", staff.events));
    lines.set(lines.size() - 1, lines.get(lines.size() - 1) + ",");
    lines.add(indent + "},");
    return lines;
  }

  private List<String> eventVec(String indent, String field, List<Event> events) {
    imports.add("Event");
    List<String> lines = new ArrayList<String>();
    lines.add(indent + field + "vec![");
    for (Event event : events) {
      lines.add(indent + "    " + event(event) + ",");
    }
    lines.add(indent + "]");
    return lines;
  }

  /**
   * Event::note(Pitch::new(Letter::F, Accidental::Sharp, 4), Length::new(Duration::Quarter, 1)), or
   * a rest or skip; Event::chord(vec![Pitch::new(...), ...], Length::new(...)) for more than one
   * pitch; Event::drum(Drum::Snare, ...) or Event::drums(vec![...], ...) for drums, or
   * Event::drum_in(DrumStyle::Timbales, ...) for those that are not of a drum set;
   * .at_pitch(Pitch::new(...)) for a rest that is as high as a note; Event::bar_rest(Time { ... })
   * for a whole bar; Event::again(Again { ... }) for the sign of a \repeat percent; then its
   * changes and marks
   */
  String event(Event event) {
    if (event instanceof Again) {
      imports.addAll(Arrays.asList("Again", "AgainSign"));
      Again again = (Again) event;
      return "Event::again(Again { ticks: "
          + again.ticks()
          + ", pass_ticks: "
          + again.passTicks
          + ", sign: AgainSign::"
          + again.sign
          + " })"
          + changes(event.changes)
          + rustMark.lyrics(event);
    }
    if (event instanceof BarRest) {
      BarRest rest = (BarRest) event;
      imports.addAll(Arrays.asList("Duration", "Time"));
      return "Event::bar_rest("
          + time(rest.time.get())
          + ")"
          + changes(event.changes)
          + rustMark.marks(event)
          + rustMark.sides(event.changes.sides)
          + rustMark.styles(event.changes.styles)
          + (rest.goesOn ? ".going_on(" + rest.isCompressed + ")" : "");
    }
    if (!(event instanceof Note)) {
      Optional<Pitch> height =
          event instanceof Rest ? ((Rest) event).pitch : Optional.<Pitch>empty();
      return (event instanceof Skip ? "Event::skip(" : "Event::rest(")
          + length(event.length)
          + ")"
          + changes(event.changes)
          + rustMark.marks(event)
          + rustMark.sides(event.changes.sides)
          + rustMark.styles(event.changes.styles)
          + (height.isPresent() ? ".at_pitch(" + pitch(height.get()) + ")" : "");
    }
    Note note = (Note) event;
    List<String> pitches = new ArrayList<String>();
    for (Pitch pitch : note.pitches) {
      pitches.add(pitch(pitch));
    }
    String all = String.join(", ", pitches);
    boolean isChord = pitches.size() > 1;
    boolean areDrums = DrumReader.areDrums(note.pitches);
    String one = areDrums ? "Event::drum(" : "Event::note(";
    String several = areDrums ? "Event::drums(vec![" : "Event::chord(vec![";
    if (areDrums && !note.pitches.get(0).drumStyle.get().equals("Set")) {
      imports.add("DrumStyle");
      String style = "DrumStyle::" + note.pitches.get(0).drumStyle.get() + ", ";
      one = "Event::drum_in(" + style;
      several = "Event::drums_in(" + style + "vec![";
    }
    return (isChord ? several + all + "]" : one + all)
        + ", "
        + length(note.length)
        + ")"
        + changes(event.changes)
        + rustMark.marks(event)
        + rustMark.sides(event.changes.sides)
        + rustMark.styles(event.changes.styles);
  }

  /**
   * .with_tempo(Tempo::new(Length::new(Duration::Quarter, 0), 90)), .with_tempo_words("Allegro"),
   * .with_mark(1), .with_mark_words("Solo"), .with_key(Key { ... }), .with_clef(Clef::BASS),
   * .with_time(Time { ... }), .with_grace(Grace { ... }), .with_voice(vec![ ... ]),
   * .repeat_start(), .repeat_end(2), .ending_start(Ending::new(1, 1, 2)) and .ending_end(), or
   * nothing without them
   */
  private String changes(ChangeGroup changes) {
    String rust = "";
    if (changes.tempo.isPresent()) {
      Tempo tempo = changes.tempo.get();
      if (tempo.beat.isPresent()) {
        imports.add("Tempo");
        rust += ".with_tempo(Tempo::new(" + length(tempo.beat.get()) + ", " + tempo.perMinute + ")";
        rust += tempo.fastest > tempo.perMinute ? ".up_to(" + tempo.fastest + ")" : "";
        rust += ")";
      }
      // SymbolReader refuses the characters that would need a backslash
      if (tempo.words.isPresent()) {
        List<TextPart> words = tempo.words.get();
        TextPart first = words.get(0);
        boolean isUsual = first.isBold && !first.isItalic && first.size == 0;
        rust +=
            words.size() == 1 && isUsual
                ? ".with_tempo_words(\"" + first.words + "\")"
                : ".with_styled_tempo_words(" + rustMark.textParts(words) + ")";
      }
    }
    if (changes.key.isPresent()) {
      imports.addAll(Arrays.asList("Accidental", "Key", "Letter", "Mode"));
      rust += ".with_key(" + key(changes.key.get()) + ")";
    }
    if (changes.clef.isPresent()) {
      imports.add("Clef");
      rust += ".with_clef(" + clef(changes.clef.get()) + ")";
    }
    if (changes.time.isPresent()) {
      imports.addAll(Arrays.asList("Time", "Duration"));
      rust += ".with_time(" + time(changes.time.get()) + ")";
    }
    if (changes.startWords.isPresent()) {
      rust += rustMark.wordsAt("before", changes.startWords.get());
    }
    if (changes.mark.isPresent()) {
      RehearsalMark mark = changes.mark.get();
      if (!mark.words.isPresent()) {
        rust += rustMark.numberMark(mark);
      } else if (mark.words.get().size() == 1 && mark.words.get().get(0).isPlain()) {
        rust += ".with_mark_words(\"" + mark.words.get().get(0).words + "\")";
      } else {
        rust += ".with_styled_mark_words(" + rustMark.textParts(mark.words.get()) + ")";
      }
      rust += rustMark.markPlace(mark);
    }
    if (changes.numericTimes.isPresent()) {
      rust += ".with_numeric_times(" + changes.numericTimes.get() + ")";
    }
    if (changes.staffTimes.isPresent()) {
      if (!changes.staffTimes.get().equals("None")) {
        imports.add("TimeStyle");
      }
      rust += ".with_staff_time_style(" + changes.staffTimes.get() + ")";
    }
    if (changes.accidentalStyle.isPresent()) {
      imports.add("AccidentalStyle");
      rust += ".with_accidental_style(AccidentalStyle::" + changes.accidentalStyle.get() + ")";
    }
    for (StaffSignChange each : changes.staffSigns) {
      imports.addAll(Arrays.asList("StaffSign", "SignLook", "LookSpan"));
      rust += ".with_staff_sign(StaffSign::" + each.sign;
      rust += ", SignLook::" + each.look + ", LookSpan::" + each.span + ")";
    }
    for (HeadMerge merge : changes.merges) {
      imports.add("MergeKind");
      rust += merge.isOnce ? ".with_merge_once(" : ".with_merge(";
      rust += "MergeKind::" + merge.kind + ", " + merge.isOn + ")";
    }
    if (changes.instrument.isPresent()) {
      imports.add("Instrument");
      rust += ".with_instrument(Instrument::" + changes.instrument.get() + ")";
    }
    if (changes.transposition.isPresent()) {
      rust += ".with_transposition(" + pitch(changes.transposition.get()) + ")";
    }
    if (changes.partial.isPresent()) {
      imports.addAll(Arrays.asList("Length", "Duration"));
      rust += ".with_partial(" + length(changes.partial.get()) + ")";
    }
    rust += changes.startsCadenza ? ".cadenza_start()" : "";
    rust += changes.endsCadenza ? ".cadenza_end()" : "";
    rust += !changes.staff.isPresent() ? "" : ".with_staff(" + changes.staff.get() + ")";
    rust += !changes.ottava.isPresent() ? "" : ".with_ottava(" + changes.ottava.get() + ")";
    if (changes.ottavaPadding.isPresent() && changes.ottava.get() != 0) {
      rust += ".with_ottava_padding(" + changes.ottavaPadding.get() + ")";
    }
    rust += !changes.grace.isPresent() ? "" : ".with_grace(" + grace(changes.grace.get()) + ")";
    for (List<Event> voice : changes.otherVoices) {
      List<String> events = new ArrayList<String>();
      for (Event event : voice) {
        events.add(event(event));
      }
      rust += ".with_voice(vec![" + String.join(", ", events) + "])";
    }
    rust += ".repeat_start()".repeat(changes.repeatStarts);
    for (Integer passes : changes.passes) {
      rust += ".repeat_end(" + passes + ")";
    }
    if (changes.ending.isPresent()) {
      Ending ending = changes.ending.get();
      imports.add("Ending");
      int[] first = ending.ranges.get(0);
      rust +=
          ".ending_start(Ending::new(" + first[0] + ", " + first[1] + ", " + ending.passes + ")";
      for (int[] range : ending.ranges.subList(1, ending.ranges.size())) {
        rust += ".and(" + range[0] + ", " + range[1] + ")";
      }
      rust += ")";
    }
    rust += ".ending_end()".repeat(changes.endingEnds);
    if (changes.bySegno) {
      rust += ".by_segno()";
    }
    if (changes.isFine) {
      rust += ".fine()";
    }
    if (changes.hasPageBreak) {
      rust += ".with_page_break_after()";
    } else if (changes.hasLineBreak) {
      rust += ".with_line_break_after()";
    }
    if (changes.hasNoBreak) {
      rust += ".with_no_break_after()";
    }
    if (changes.hasNoPageBreak) {
      rust += ".with_no_page_break_after()";
    }
    if (changes.sign.isPresent()) {
      imports.add("JumpSign");
      rust +=
          ".with_sign_after(JumpSign::"
              + changes.sign.get().kind
              + "("
              + changes.sign.get().number
              + "))";
    }
    if (changes.endMark.isPresent()) {
      rust += rustMark.endMark(changes.endMark.get());
    }
    if (changes.endWords.isPresent()) {
      rust += rustMark.wordsAt("after", changes.endWords.get());
    }
    if (changes.jumpWords.isPresent()) {
      rust += ".with_jump_after(\"" + changes.jumpWords.get() + "\")";
    }
    if (changes.afterGrace.isPresent()) {
      rust += ".with_after_grace(" + grace(changes.afterGrace.get()) + ")";
    }
    if (changes.breath.isPresent()) {
      imports.add("BreathMark");
      rust += ".with_breath_after(BreathMark::" + changes.breath.get() + ")";
    }
    if (changes.barline.isPresent()) {
      imports.add("Barline");
      rust += ".with_barline_after(Barline::" + changes.barline.get() + ")";
    }
    return rust;
  }

  private String grace(Grace grace) {
    imports.add("Grace");
    List<String> notes = new ArrayList<String>();
    for (Event note : grace.notes) {
      notes.add(event(note));
    }
    return "Grace { notes: vec!["
        + String.join(", ", notes)
        + "], is_slashed: "
        + grace.isSlashed
        + ", is_slurred: "
        + grace.isSlurred
        + " }";
  }

  /** Pitch::new(Letter::F, Accidental::Sharp, 4), or Drum::Snare */
  String pitch(Pitch pitch) {
    if (pitch.drum.isPresent()) {
      imports.add("Drum");
      return "Drum::" + pitch.drum.get();
    }
    imports.addAll(Arrays.asList("Accidental", "Letter", "Pitch"));
    return "Pitch::new(Letter::"
        + pitch.letter
        + ", Accidental::"
        + pitch.accidental
        + ", "
        + pitch.octave
        + ")";
  }

  /**
   * Length::new(Duration::Eighth, 0), with .multiplied(2, 3) after it for a *2/3, .in_tuplet(3, 2)
   * or .ends_tuplet(3, 2) in a triplet, and then .in_inner_tuplet(5, 4) or .ends_inner_tuplet(5, 4)
   * in another one inside it, and .lasting(775) where that does not say it exactly
   */
  String length(Length length) {
    imports.addAll(Arrays.asList("Length", "Duration"));
    String multiplied = "";
    if (length.times != length.parts) {
      multiplied = ".multiplied(" + length.times + ", " + length.parts + ")";
    }
    return "Length::new(Duration::"
        + length.duration
        + ", "
        + length.dots
        + ")"
        + multiplied
        + tuplet(length.tuplet, "tuplet")
        + tuplet(length.innerTuplet, "inner_tuplet")
        + (length.exactTicks == 0 ? "" : ".lasting(" + length.exactTicks + ")");
  }

  /**
   * .beamed_by(&[3, 2, 2]), .with_beat(Duration::Eighth), .beamed_by_beat() and
   * .with_divided_beam()
   */
  static String beamRule(BeamRule rule) {
    String rust = "";
    if (rule.beats.isPresent()) {
      rust += ".beamed_by(&" + rule.beats.get() + ")";
    }
    if (rule.beatBase.isPresent()) {
      rust += ".with_beat(Duration::" + BeamReader.base(rule.beatBase.get()) + ")";
    }
    if (rule.isOnlyByBeat.isPresent()) {
      rust += ".beamed_by_beat()";
    }
    if (rule.isDivided.isPresent() && rule.isDivided.get()) {
      rust += ".with_divided_beam()";
    }
    return rust;
  }

  private static String tuplet(Optional<Tuplet> optional, String name) {
    if (!optional.isPresent()) {
      return "";
    }
    Tuplet tuplet = optional.get();
    String call = (tuplet.isLast ? ".ends_" : ".in_") + (tuplet.isPart ? "part_of_" : "");
    return call + name + "(" + tuplet.notes + ", " + tuplet.normal + ")";
  }

  /** Clef::BASS, or Clef::TREBLE.with_octaves(-1) with an 8 under it */
  private String clef(Clef clef) {
    String rust = "Clef::" + clef.name;
    rust += clef.octaves == 0 ? "" : ".with_octaves(" + clef.octaves + ")";
    if (!clef.number.equals("Plain")) {
      imports.add("ClefNumber");
      rust += ".with_number(ClefNumber::" + clef.number + ")";
    }
    return rust;
  }

  private static String key(Key key) {
    return "Key { letter: Letter::"
        + key.letter
        + ", accidental: Accidental::"
        + key.accidental
        + ", mode: Mode::"
        + key.mode
        + " }";
  }

  private static String time(Time time) {
    String groups = "";
    for (int group : time.groups) {
      groups += (groups.isEmpty() ? "" : ", ") + group;
    }
    return "Time { beats: "
        + time.beats
        + ", beat: Duration::"
        + time.beatDuration()
        + ", groups: &["
        + groups
        + "] }";
  }
}
