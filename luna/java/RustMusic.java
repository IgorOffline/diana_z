package luna;

import compiler.RustName;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.Locale;
import java.util.Set;
import luna.Music.Again;
import luna.Music.BarRest;
import luna.Music.Block;
import luna.Music.ChangeGroup;
import luna.Music.ChordLine;
import luna.Music.ChordName;
import luna.Music.Clef;
import luna.Music.Ending;
import luna.Music.Event;
import luna.Music.Grace;
import luna.Music.Header;
import luna.Music.InstrumentName;
import luna.Music.Key;
import luna.Music.LaterMark;
import luna.Music.Length;
import luna.Music.MarkGroup;
import luna.Music.Note;
import luna.Music.NoteArticulation;
import luna.Music.NoteFinger;
import luna.Music.NotePluck;
import luna.Music.NoteString;
import luna.Music.NoteTechnique;
import luna.Music.PianoStaff;
import luna.Music.Pitch;
import luna.Music.RehearsalMark;
import luna.Music.Rest;
import luna.Music.Score;
import luna.Music.ShownAccidental;
import luna.Music.SignSide;
import luna.Music.SignStyle;
import luna.Music.Skip;
import luna.Music.SlurPoint;
import luna.Music.Staff;
import luna.Music.StaffGroup;
import luna.Music.Syllable;
import luna.Music.Tempo;
import luna.Music.TextPart;
import luna.Music.Time;
import luna.Music.TrillNote;
import luna.Music.Tuplet;
import luna.Music.VerseNumber;

/**
 * Writes checked music as Rust functions, without any checks of its own: music d_major_scale { d4 e
 * fis } -> pub fn d_major_scale() -> Vec<Event> { vec![...] }, and score minuet << ... >> -> pub fn
 * minuet() -> Score
 */
public class RustMusic {

  /** diana_music names the emitted code uses, for the `use diana_music::{...}` line */
  private final Set<String> imports;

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
      lines.add("        pianos: vec![");
      for (PianoStaff piano : score.pianos) {
        lines.add(
            "            PianoStaff { first: "
                + piano.first
                + ", last: "
                + piano.last
                + ", name: "
                + instrumentName(piano.name)
                + " },");
      }
      lines.add("        ],");
    }
    if (score.groups.isEmpty()) {
      lines.add("        groups: Vec::new(),");
    } else {
      imports.add("StaffGroup");
      lines.add("        groups: vec![");
      for (StaffGroup group : score.groups) {
        lines.add(
            "            StaffGroup { first: "
                + group.first
                + ", last: "
                + group.last
                + ", name: "
                + instrumentName(group.name)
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
        lines.addAll(eventVec("                ", "events: ", line.events));
        lines.set(lines.size() - 1, lines.get(lines.size() - 1) + ",");
        lines.add("            },");
      }
      lines.add("        ],");
    }
    lines.add("    }");
    lines.add("}");
    return lines;
  }

  /** ChordName::of(Letter::D, Accidental::Natural).with_quality("m").with_raised_words("7") */
  private String chordName(ChordName name) {
    imports.add("ChordName");
    if (name.letter == null) {
      return "ChordName::no_chord()";
    }
    imports.addAll(Arrays.asList("Letter", "Accidental"));
    String rust = "ChordName::of(Letter::" + name.letter + ", Accidental::" + name.accidental + ")";
    if (!name.quality.isEmpty()) {
      rust += ".with_quality(\"" + name.quality + "\")";
    }
    for (String raised : name.raised) {
      if (raised.equals("Diminished")
          || raised.equals("HalfDiminished")
          || raised.equals("MajorSeventh")) {
        imports.add("ChordSign");
        rust += ".with_raised(ChordSign::" + raised + ")";
      } else {
        rust += ".with_raised_words(\"" + raised + "\")";
      }
    }
    if (name.bass != null) {
      rust += ".over(Letter::" + name.bass.letter + ", Accidental::" + name.bass.accidental + ")";
    }
    return rust;
  }

  /** InstrumentName { full: Some("Violin".to_string()), short: None } */
  private String instrumentName(InstrumentName name) {
    imports.add("InstrumentName");
    if (name.full == null && name.shortened == null) {
      return "InstrumentName::default()";
    }
    return "InstrumentName { full: "
        + optional(name.full)
        + ", short: "
        + optional(name.shortened)
        + " }";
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
        lines.add("            " + field + ": " + optional(header.words.get(field)) + ",");
      }
    }
    if (header.words.size() < Header.FIELDS.size()) {
      lines.add("            ..Heading::default()");
    }
    lines.add("        },");
    return lines;
  }

  /** SymbolReader refuses the characters that would need a backslash */
  private static String optional(String words) {
    return words == null ? "None" : "Some(\"" + words + "\".to_string())";
  }

  /** Staff { name, clef, key, time, pickup, events } */
  private List<String> staff(Staff staff, String indent) {
    imports.addAll(
        Arrays.asList("Accidental", "Staff", "Clef", "Key", "Letter", "Mode", "Time", "Duration"));
    List<String> lines = new ArrayList<String>();
    lines.add(indent + "Staff {");
    lines.add(indent + "    name: " + instrumentName(staff.name) + ",");
    lines.add(indent + "    clef: " + clef(staff.clef) + ",");
    lines.add(indent + "    key: " + key(staff.key) + ",");
    lines.add(indent + "    time: " + time(staff.time) + ",");
    String pickup = staff.pickup == null ? "None" : "Some(" + length(staff.pickup) + ")";
    lines.add(indent + "    pickup: " + pickup + ",");
    lines.addAll(eventVec(indent + "    ", "events: ", staff.events));
    lines.set(lines.size() - 1, lines.get(lines.size() - 1) + ",");
    lines.add(indent + "},");
    return lines;
  }

  /** vec![...] of the events */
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
   * pitch; Event::drum(Drum::Snare, ...) or Event::drums(vec![...], ...) for drums;
   * .at_pitch(Pitch::new(...)) for a rest that is as high as a note; Event::bar_rest(Time { ... })
   * for a whole bar; Event::again(Again { ... }) for the sign of a \repeat percent; then its
   * changes and marks
   */
  private String event(Event event) {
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
          + changes(event.changes);
    }
    if (event instanceof BarRest) {
      BarRest rest = (BarRest) event;
      imports.addAll(Arrays.asList("Duration", "Time"));
      return "Event::bar_rest("
          + time(rest.time)
          + ")"
          + changes(event.changes)
          + marks(event)
          + sides(event.changes.sides)
          + styles(event.changes.styles)
          + (rest.goesOn ? ".going_on(" + rest.isCompressed + ")" : "");
    }
    if (!(event instanceof Note)) {
      Pitch height = event instanceof Rest ? ((Rest) event).pitch : null;
      return (event instanceof Skip ? "Event::skip(" : "Event::rest(")
          + length(event.length)
          + ")"
          + changes(event.changes)
          + marks(event)
          + sides(event.changes.sides)
          + styles(event.changes.styles)
          + (height == null ? "" : ".at_pitch(" + pitch(height) + ")");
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
    return (isChord ? several + all + "]" : one + all)
        + ", "
        + length(note.length)
        + ")"
        + changes(event.changes)
        + marks(event)
        + sides(event.changes.sides)
        + styles(event.changes.styles);
  }

  /**
   * .with_tempo(Tempo::new(Length::new(Duration::Quarter, 0), 90)), .with_tempo_words("Allegro"),
   * .with_mark(1), .with_mark_words("Solo"), .with_key(Key { ... }), .with_clef(Clef::BASS),
   * .with_time(Time { ... }), .with_grace(Grace { ... }), .with_second_voice(vec![ ... ]),
   * .repeat_start(), .repeat_end(2), .ending_start(Ending { ... }) and .ending_end(), or nothing
   * without them
   */
  private String changes(ChangeGroup changes) {
    String rust = "";
    if (changes.tempo != null) {
      Tempo tempo = changes.tempo;
      if (tempo.beat != null) {
        imports.add("Tempo");
        rust += ".with_tempo(Tempo::new(" + length(tempo.beat) + ", " + tempo.perMinute + ")";
        rust += tempo.fastest > tempo.perMinute ? ".up_to(" + tempo.fastest + ")" : "";
        rust += ")";
      }
      // SymbolReader refuses the characters that would need a backslash
      rust += tempo.words == null ? "" : ".with_tempo_words(\"" + tempo.words + "\")";
    }
    if (changes.key != null) {
      imports.addAll(Arrays.asList("Accidental", "Key", "Letter", "Mode"));
      rust += ".with_key(" + key(changes.key) + ")";
    }
    if (changes.clef != null) {
      imports.add("Clef");
      rust += ".with_clef(" + clef(changes.clef) + ")";
    }
    if (changes.time != null) {
      imports.addAll(Arrays.asList("Time", "Duration"));
      rust += ".with_time(" + time(changes.time) + ")";
    }
    rust += changes.startWords == null ? "" : ".with_words_before(\"" + changes.startWords + "\")";
    if (changes.mark != null) {
      RehearsalMark mark = changes.mark;
      rust +=
          mark.words == null
              ? ".with_mark(" + mark.number + ")"
              : ".with_mark_words(\"" + mark.words + "\")";
    }
    rust += changes.numericTimes == null ? "" : ".with_numeric_times(" + changes.numericTimes + ")";
    if (changes.accidentalStyle != null) {
      imports.add("AccidentalStyle");
      rust += ".with_accidental_style(AccidentalStyle::" + changes.accidentalStyle + ")";
    }
    if (changes.partial != null) {
      imports.addAll(Arrays.asList("Length", "Duration"));
      rust += ".with_partial(" + length(changes.partial) + ")";
    }
    rust += changes.startsCadenza ? ".cadenza_start()" : "";
    rust += changes.endsCadenza ? ".cadenza_end()" : "";
    rust += changes.staff == null ? "" : ".with_staff(" + changes.staff + ")";
    rust += changes.ottava == null ? "" : ".with_ottava(" + changes.ottava + ")";
    rust += changes.grace == null ? "" : ".with_grace(" + grace(changes.grace) + ")";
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
    if (changes.ending != null) {
      Ending ending = changes.ending;
      imports.add("Ending");
      rust +=
          ".ending_start(Ending { first: "
              + ending.first
              + ", last: "
              + ending.last
              + ", passes: "
              + ending.passes
              + " })";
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
    if (changes.sign != null) {
      imports.add("JumpSign");
      rust += ".with_sign_after(JumpSign::" + changes.sign.kind + "(" + changes.sign.number + "))";
    }
    rust += changes.endWords == null ? "" : ".with_words_after(\"" + changes.endWords + "\")";
    rust += changes.jumpWords == null ? "" : ".with_jump_after(\"" + changes.jumpWords + "\")";
    rust +=
        changes.afterGrace == null ? "" : ".with_after_grace(" + grace(changes.afterGrace) + ")";
    if (changes.breath != null) {
      imports.add("BreathMark");
      rust += ".with_breath_after(BreathMark::" + changes.breath + ")";
    }
    if (changes.barline != null) {
      imports.add("Barline");
      rust += ".with_barline_after(Barline::" + changes.barline + ")";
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

  /** .with_text_over("pizz."), or .with_styled_text_over(vec![TextPart::new("dolce").italic()]) */
  private String text(String side, List<TextPart> parts) {
    if (parts.size() == 1 && parts.get(0).isPlain()) {
      return ".with_text_" + side + "(\"" + parts.get(0).words + "\")";
    }
    imports.add("TextPart");
    List<String> all = new ArrayList<String>();
    for (TextPart part : parts) {
      String rust = "TextPart::new(\"" + part.words + "\")";
      rust += part.isBold ? ".bold()" : "";
      rust += part.isItalic ? ".italic()" : "";
      rust += part.isDynamic ? ".dynamic()" : "";
      rust += part.size == 0 ? "" : ".with_size(" + part.size + ")";
      all.add(rust);
    }
    return ".with_styled_text_" + side + "(vec![" + String.join(", ", all) + "])";
  }

  /** .slur_start(), .slur_start_at(0) for one at the first note of its chord, and so on */
  private String slur(SlurPoint point) {
    String end = point.isStart ? "start" : "end";
    boolean isAtNote = point.note >= 0;
    if (point.label < 0) {
      String name = (point.isPhrase ? "phrase_" : "slur_") + end;
      return "." + name + (isAtNote ? "_at(" + point.note + ")" : "()");
    }
    imports.add("Sign");
    String note = isAtNote ? "Some(" + point.note + ")" : "None";
    return ".with_slur_" + end + "(Sign::" + point.sign() + ", " + note + ")";
  }

  /** .tied().with_dynamic(Dynamic::P) for ~\p, .with_tied_note(0) for <c~ e>, and so on */
  private String marks(Event event) {
    MarkGroup marks = event.marks;
    String rust = marks.isTied ? ".tied()" : "";
    for (int note : marks.tiedNotes) {
      rust += ".with_tied_note(" + note + ")";
    }
    rust += marks.bend != 0 ? ".with_bend_after(" + marks.bend + ")" : "";
    rust += marks.hasOpenTieAfter ? ".with_open_tie_after()" : "";
    rust += marks.hasOpenTieBefore ? ".with_open_tie_before()" : "";
    for (int note : marks.openNotesAfter) {
      rust += ".with_open_tie_after_note(" + note + ")";
    }
    for (int note : marks.openNotesBefore) {
      rust += ".with_open_tie_before_note(" + note + ")";
    }
    if (event.headShape != null) {
      imports.add("HeadShape");
      rust += ".with_heads(HeadShape::" + event.headShape + ")";
    }
    rust += event.isHidden ? ".hidden()" : "";
    for (int note : marks.hiddenHeads) {
      rust += ".with_hidden_head(" + note + ")";
    }
    rust += marks.hidesRest ? ".with_hidden_rest()" : "";
    rust += event.size != 0 ? ".with_size(" + event.size + ")" : "";
    for (String omission : event.omissions) {
      imports.add("Omission");
      rust += ".without(Omission::" + omission + ")";
    }
    for (int note : marks.harmonics) {
      rust += ".with_harmonic(" + note + ")";
    }
    for (int note : marks.crosses) {
      rust += ".with_cross(" + note + ")";
    }
    if (event.changes.arpeggio != null) {
      imports.add("Arpeggio");
      rust += ".with_arpeggio(Arpeggio::" + event.changes.arpeggio + ")";
    }
    rust += marks.slides ? ".with_slide()" : "";
    for (SlurPoint point : marks.slurs) {
      rust += slur(point);
    }
    rust += marks.endsTrillLine ? ".trill_line_end()" : "";
    rust += marks.startsTrillLine ? ".trill_line_start()" : "";
    if (marks.trillNote != null) {
      TrillNote second = marks.trillNote;
      rust += ".with_trill_note(" + pitch(second.pitch) + ", " + second.showsAccidental + ")";
    }
    rust += marks.endsWordsLine ? ".words_line_end()" : "";
    rust += marks.wordsWithLine == null ? "" : ".words_line_start(\"" + marks.wordsWithLine + "\")";
    rust += marks.startsBeam ? ".beam_start()" : "";
    rust += marks.endsBeam ? ".beam_end()" : "";
    rust += marks.hasNoBeam || event.hasOwnFlag ? ".without_beam()" : "";
    rust += marks.endsHairpin ? ".hairpin_end()" : "";
    for (LaterMark later : marks.laters) {
      rust += ".with_later(" + later(event, later) + ")";
    }
    for (String pedal : marks.liftedPedals) {
      imports.add("Pedal");
      rust += ".pedal_up(Pedal::" + pedal + ")";
    }
    for (String pedal : marks.pressedPedals) {
      imports.add("Pedal");
      rust += ".pedal_down(Pedal::" + pedal + ")";
    }
    if (marks.dynamic != null) {
      imports.add("Dynamic");
      rust += ".with_dynamic(Dynamic::" + marks.dynamic + ")";
    }
    if (marks.hairpinWord != null) {
      imports.add("HairpinWord");
      rust += ".hairpin_word_start(HairpinWord::" + marks.hairpinWord + ")";
    }
    if (marks.hairpin != null) {
      imports.add("Hairpin");
      rust += ".hairpin_start(Hairpin::" + marks.hairpin + ")";
    }
    if (marks.fermata != null) {
      imports.add("Fermata");
      rust += ".with_fermata(Fermata::" + marks.fermata + ")";
    }
    if (marks.bow != null) {
      imports.add("Bow");
      rust += ".bowed(Bow::" + marks.bow + ")";
    }
    for (int finger : marks.fingers) {
      rust += ".with_finger(" + finger(finger) + ")";
    }
    for (NoteFinger one : marks.noteFingers) {
      rust += ".with_note_finger(" + one.note + ", " + finger(one.finger) + ")";
    }
    for (NoteString one : marks.noteStrings) {
      rust += ".with_note_string(" + one.note + ", " + one.string + ")";
    }
    for (NotePluck one : marks.notePlucks) {
      rust += ".with_note_pluck(" + one.note + ", " + one.finger + ")";
    }
    rust += marks.isInParentheses ? ".in_parentheses()" : "";
    for (int note : marks.notesInParentheses) {
      rust += ".with_note_in_parentheses(" + note + ")";
    }
    for (ShownAccidental one : marks.shownAccidentals) {
      rust += ".with_shown_accidental(" + one.note + ", " + one.hasParentheses + ")";
    }
    for (List<TextPart> parts : marks.textsOver) {
      rust += text("over", parts);
    }
    for (List<TextPart> parts : marks.textsUnder) {
      rust += text("under", parts);
    }
    for (VerseNumber number : event.verseNumbers) {
      rust += ".with_verse_number(" + number.verse + ", \"" + number.text + "\")";
    }
    for (Syllable syllable : event.syllables) {
      imports.add("SyllableEnd");
      rust +=
          ".with_syllable("
              + syllable.verse
              + ", \""
              + syllable.text
              + "\", SyllableEnd::"
              + syllable.end
              + ")";
    }
    if (marks.chordName != null) {
      rust += ".with_chord_name(" + chordName(marks.chordName) + ")";
    }
    for (int verse : event.heldVerses) {
      rust += ".held_in_verse(" + verse + ")";
    }
    for (String technique : marks.techniques) {
      imports.add("Technique");
      rust += ".with_technique(Technique::" + technique + ")";
    }
    for (NoteTechnique one : marks.noteTechniques) {
      imports.add("Technique");
      rust += ".with_note_technique(" + one.note + ", Technique::" + one.technique + ")";
    }
    if (marks.tremolo != null) {
      imports.add("Duration");
      String place = marks.tremoloPlace;
      String method = place == null ? "with_tremolo" : "tremolo_" + place.toLowerCase(Locale.ROOT);
      rust += "." + method + "(Duration::" + marks.tremolo + ")";
    }
    for (String articulation : marks.articulations) {
      imports.add("Articulation");
      rust += ".articulated(Articulation::" + articulation + ")";
    }
    for (NoteArticulation one : marks.noteArticulations) {
      imports.add("Articulation");
      rust += ".with_note_articulation(" + one.note + ", Articulation::" + one.articulation + ")";
    }
    List<SignSide> sides = new ArrayList<SignSide>(marks.sides);
    for (SlurPoint point : marks.slurs) {
      if (point.isAbove != null) {
        sides.add(new SignSide(point.sign(), point.isAbove));
      }
    }
    return rust + sides(sides);
  }

  /** The \f of \after 8 \f c4 -> Event::skip(Length::new(Duration::Eighth, 0)).with_dynamic(...) */
  private String later(Event event, LaterMark later) {
    Skip skip = new Skip(later.wait, later.marks);
    skip.size = event.laterSize;
    if (event.isLaterAbove != null) {
      if (later.marks.dynamic != null) {
        skip.changes.sides.add(new SignSide("Dynamic", event.isLaterAbove));
      }
      if (later.marks.hairpin != null || later.marks.hairpinWord != null) {
        skip.changes.sides.add(new SignSide("Hairpin", event.isLaterAbove));
      }
    }
    return event(skip);
  }

  private String styles(List<SignStyle> styles) {
    String rust = "";
    for (SignStyle style : styles) {
      imports.addAll(Arrays.asList("Sign", "CurveStyle"));
      rust += ".with_curve_style(Sign::" + style.sign + ", CurveStyle::" + style.style + ")";
    }
    return rust;
  }

  private String sides(List<SignSide> sides) {
    String rust = "";
    for (SignSide side : sides) {
      imports.addAll(Arrays.asList("Sign", "Side"));
      rust += ".on_side(Sign::" + side.sign + ", Side::" + (side.isAbove ? "Above" : "Below") + ")";
    }
    return rust;
  }

  /** Pitch::new(Letter::F, Accidental::Sharp, 4), or Drum::Snare */
  private String pitch(Pitch pitch) {
    if (pitch.drum != null) {
      imports.add("Drum");
      return "Drum::" + pitch.drum;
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
   * in another one inside it
   */
  private String length(Length length) {
    imports.addAll(Arrays.asList("Length", "Duration"));
    String multiplied = "";
    if (length.isMultiplied()) {
      multiplied = ".multiplied(" + length.times + ", " + length.parts + ")";
    }
    return "Length::new(Duration::"
        + length.duration
        + ", "
        + length.dots
        + ")"
        + multiplied
        + tuplet(length.tuplet, "tuplet")
        + tuplet(length.innerTuplet, "inner_tuplet");
  }

  private static String tuplet(Tuplet tuplet, String name) {
    if (tuplet == null) {
      return "";
    }
    String call = ".in_" + name;
    if (tuplet.isLast) {
      call = (tuplet.isPart ? ".ends_part_of_" : ".ends_") + name;
    }
    return call + "(" + tuplet.notes + ", " + tuplet.normal + ")";
  }

  private String finger(int finger) {
    if (finger != MarkReader.THUMB) {
      return finger + "";
    }
    imports.add("THUMB");
    return "THUMB";
  }

  /** Clef::BASS, or Clef::TREBLE.with_octaves(-1) with an 8 under it */
  private static String clef(Clef clef) {
    String rust = "Clef::" + clef.name;
    return clef.octaves == 0 ? rust : rust + ".with_octaves(" + clef.octaves + ")";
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
