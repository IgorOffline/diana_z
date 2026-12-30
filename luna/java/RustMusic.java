package luna;

import compiler.RustName;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.Set;
import luna.Music.Again;
import luna.Music.BarRest;
import luna.Music.BeamRule;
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
import luna.Music.NameChange;
import luna.Music.Note;
import luna.Music.NoteArticulation;
import luna.Music.NoteFinger;
import luna.Music.NotePluck;
import luna.Music.NoteString;
import luna.Music.NoteTechnique;
import luna.Music.PianoStaff;
import luna.Music.Pitch;
import luna.Music.RaisedStep;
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
import luna.Music.StaffSignChange;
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
        lines.add("                is_under: " + line.isUnder + ",");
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

  /** ChordName::of("D", Accidental::Natural).with_quality("m").with_raised_words("7") */
  private String chordName(ChordName name) {
    imports.add("ChordName");
    if (name.root == null) {
      return "ChordName::no_chord()";
    }
    imports.add("Accidental");
    String rust = "ChordName::of(\"" + name.root + "\", Accidental::" + name.accidental + ")";
    if (!name.quality.isEmpty()) {
      rust += ".with_quality(\"" + name.quality + "\")";
    }
    for (RaisedStep raised : name.raised) {
      if (raised.sign != null) {
        imports.add("ChordSign");
        rust += ".with_raised(ChordSign::" + raised.sign + ")";
      } else if (raised.accidental == null) {
        rust += ".with_raised_words(\"" + raised.before + "\")";
      } else {
        String accidental = "Accidental::" + raised.accidental;
        String step = "\"" + raised.before + "\", " + accidental + ", \"" + raised.number + "\"";
        rust += ".with_raised_step(" + step + ")";
      }
    }
    if (name.bass != null) {
      rust += ".over(\"" + name.bass + "\", Accidental::" + name.bassAccidental + ")";
    }
    return rust;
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
    return words.isEmpty() ? "Vec::new()" : textParts(words);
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

  /** Staff { name, kind, when_empty, instrument, clef, key, time, pickup, verses_over, events } */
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
    String pickup = staff.pickup == null ? "None" : "Some(" + length(staff.pickup) + ")";
    lines.add(indent + "    pickup: " + pickup + ",");
    lines.add(indent + "    verses_over: " + staff.versesOver + ",");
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
   * pitch; Event::drum(Drum::Snare, ...) or Event::drums(vec![...], ...) for drums, or
   * Event::drum_in(DrumStyle::Timbales, ...) for those that are not of a drum set;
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
          + changes(event.changes)
          + lyrics(event);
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
    if (areDrums && !note.pitches.get(0).drumStyle.equals("Set")) {
      imports.add("DrumStyle");
      String style = "DrumStyle::" + note.pitches.get(0).drumStyle + ", ";
      one = "Event::drum_in(" + style;
      several = "Event::drums_in(" + style + "vec![";
    }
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
   * .repeat_start(), .repeat_end(2), .ending_start(Ending::new(1, 1, 2)) and .ending_end(), or
   * nothing without them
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
      if (tempo.words != null) {
        TextPart first = tempo.words.get(0);
        boolean isUsual = first.isBold && !first.isItalic && first.size == 0;
        rust +=
            tempo.words.size() == 1 && isUsual
                ? ".with_tempo_words(\"" + first.words + "\")"
                : ".with_styled_tempo_words(" + textParts(tempo.words) + ")";
      }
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
    rust += changes.startWords == null ? "" : wordsAt("before", changes.startWords);
    if (changes.mark != null) {
      RehearsalMark mark = changes.mark;
      if (mark.words == null) {
        rust += ".with_mark(" + mark.number + ")";
      } else if (mark.words.size() == 1 && mark.words.get(0).isPlain()) {
        rust += ".with_mark_words(\"" + mark.words.get(0).words + "\")";
      } else {
        rust += ".with_styled_mark_words(" + textParts(mark.words) + ")";
      }
    }
    rust += changes.numericTimes == null ? "" : ".with_numeric_times(" + changes.numericTimes + ")";
    if (changes.accidentalStyle != null) {
      imports.add("AccidentalStyle");
      rust += ".with_accidental_style(AccidentalStyle::" + changes.accidentalStyle + ")";
    }
    for (StaffSignChange each : changes.staffSigns) {
      imports.addAll(Arrays.asList("StaffSign", "SignLook", "LookSpan"));
      rust += ".with_staff_sign(StaffSign::" + each.sign;
      rust += ", SignLook::" + each.look + ", LookSpan::" + each.span + ")";
    }
    if (changes.instrument != null) {
      imports.add("Instrument");
      rust += ".with_instrument(Instrument::" + changes.instrument + ")";
    }
    if (changes.transposition != null) {
      rust += ".with_transposition(" + pitch(changes.transposition) + ")";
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
    if (changes.sign != null) {
      imports.add("JumpSign");
      rust += ".with_sign_after(JumpSign::" + changes.sign.kind + "(" + changes.sign.number + "))";
    }
    rust += changes.endWords == null ? "" : wordsAt("after", changes.endWords);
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
    return ".with_styled_text_" + side + "(" + textParts(parts) + ")";
  }

  /** .with_words_before("Trio"), or .with_styled_words_after(vec![...]) */
  private String wordsAt(String side, List<TextPart> parts) {
    if (parts.size() == 1 && parts.get(0).isPlain()) {
      return ".with_words_" + side + "(\"" + parts.get(0).words + "\")";
    }
    return ".with_styled_words_" + side + "(" + textParts(parts) + ")";
  }

  /** vec![TextPart::new("a").bold(), TextPart::group(TextKind::Box, vec![TextPart::new("b")])] */
  private String textParts(List<TextPart> parts) {
    imports.add("TextPart");
    List<String> all = new ArrayList<String>();
    for (TextPart part : parts) {
      String rust = "TextPart::new(\"" + part.words + "\")";
      if (!part.parts.isEmpty()) {
        imports.add("TextKind");
        rust = "TextPart::group(TextKind::" + part.kind + ", " + textParts(part.parts) + ")";
      }
      if (part.sign != null) {
        rust = "TextPart::sign(" + textSign(part.sign) + ")";
      } else if (part.note != null) {
        imports.add("Duration");
        String note = "Duration::" + part.note.duration + ", " + part.note.dots;
        rust = "TextPart::note(" + note + ", " + part.isStemUp + ")";
      }
      rust += part.isBold ? ".bold()" : "";
      rust += part.isItalic ? ".italic()" : "";
      rust += part.isDynamic ? ".dynamic()" : "";
      rust += part.size == 0 ? "" : ".with_size(" + part.size + ")";
      all.add(rust);
    }
    return "vec![" + String.join(", ", all) + "]";
  }

  /** Technique(Technique::Segno) -> TextSign::Technique(Technique::Segno) */
  private String textSign(String sign) {
    imports.add("TextSign");
    if (sign.contains("(")) {
      imports.add(sign.substring(0, sign.indexOf('(')));
    }
    return "TextSign::" + sign;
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

  /** .with_syllable(0, "la", SyllableEnd::Plain) for each verse, and so on */
  private String lyrics(Event event) {
    String rust = "";
    for (VerseNumber number : event.verseNumbers) {
      rust += ".with_verse_number(" + number.verse + ", \"" + number.text + "\")";
    }
    for (Syllable syllable : event.syllables) {
      imports.add("SyllableEnd");
      boolean isPlain = syllable.parts.size() == 1 && syllable.parts.get(0).isPlain();
      rust += isPlain ? ".with_syllable(" : ".with_styled_syllable(";
      rust += syllable.verse + ", ";
      rust += isPlain ? "\"" + syllable.parts.get(0).words + "\"" : textParts(syllable.parts);
      rust += ", SyllableEnd::" + syllable.end + ")";
    }
    for (Map.Entry<Integer, Skip> later : event.sungLater.entrySet()) {
      rust += ".with_syllables_later(" + later.getKey() + ", " + event(later.getValue()) + ")";
    }
    for (int verse : event.heldVerses) {
      rust += ".held_in_verse(" + verse + ")";
    }
    return rust;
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
    if (event.changes.breath == null) {
      event.omissions.remove("BreathingSign");
      event.hiddenSigns.remove("BreathingSign");
    }
    for (String omission : event.omissions) {
      imports.add("Omission");
      rust += ".without(Omission::" + omission + ")";
    }
    for (String sign : event.hiddenSigns) {
      imports.add("Omission");
      rust += ".with_hidden_sign(Omission::" + sign + ")";
    }
    for (int note : marks.harmonics) {
      rust += ".with_harmonic(" + note + ")";
    }
    for (int note : marks.crosses) {
      rust += ".with_cross(" + note + ")";
    }
    ChangeGroup changes = event.changes;
    if (changes.isUpperVoice != null) {
      imports.add("Side");
      rust += ".with_voice_side(Side::" + (changes.isUpperVoice ? "Above" : "Below") + ")";
    }
    rust += changes.shift == null ? "" : ".with_shift(" + changes.shift + ")";
    rust += changes.hasRoomForWords ? ".with_room_for_words()" : "";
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
    rust += marks.hasNoBeam || event.hasOwnFlag ? ".without_beam()" : beamRule(event.beamRule);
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
    String hairpinWord = hairpinWord(event);
    if (hairpinWord != null) {
      imports.add("HairpinWord");
      rust += ".hairpin_word_start(HairpinWord::" + hairpinWord + ")";
    } else if (marks.hairpin != null) {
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
    rust += lyrics(event);
    if (marks.chordName != null) {
      rust += ".with_chord_name(" + chordName(marks.chordName) + ")";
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

  /** The word of a \dim, or of a \> after a \dimTextDim; null for a wedge or without a hairpin */
  private static String hairpinWord(Event event) {
    if (event.marks.hairpin == null) {
      return event.marks.hairpinWord;
    }
    return event.marks.hairpin.equals("Crescendo") ? event.louderWord : event.softerWord;
  }

  /** The \f of \after 8 \f c4 -> Event::skip(Length::new(Duration::Eighth, 0)).with_dynamic(...) */
  private String later(Event event, LaterMark later) {
    Skip skip = new Skip(later.wait, later.marks);
    skip.size = event.laterSize;
    skip.louderWord = event.louderWord;
    skip.softerWord = event.softerWord;
    HandDirection.addOmissions(skip, event.laterOmitted, skip.omissions);
    HandDirection.addOmissions(skip, event.laterHidden, skip.hiddenSigns);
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
   * in another one inside it, and .lasting(775) where that does not say it exactly
   */
  private String length(Length length) {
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

  /** .beamed_by(&[3, 2, 2]), .beamed_by_beat() and .with_divided_beam() */
  private static String beamRule(BeamRule rule) {
    String rust = "";
    if (rule.beats != null) {
      rust += ".beamed_by(&" + rule.beats + ")";
    }
    if (rule.isOnlyByBeat != null) {
      rust += ".beamed_by_beat()";
    }
    if (rule.isDivided != null && rule.isDivided) {
      rust += ".with_divided_beam()";
    }
    return rust;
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
