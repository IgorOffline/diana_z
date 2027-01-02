package luna;

import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.Optional;
import luna.Marking.LaterMark;
import luna.Marking.MarkGroup;
import luna.Marking.NoteArticulation;
import luna.Marking.NoteFinger;
import luna.Marking.NoteFret;
import luna.Marking.NotePluck;
import luna.Marking.NoteString;
import luna.Marking.NoteTechnique;
import luna.Marking.ShownAccidental;
import luna.Marking.SignSide;
import luna.Marking.SignStyle;
import luna.Marking.SlurPoint;
import luna.Marking.Syllable;
import luna.Marking.TextPart;
import luna.Marking.TrillNote;
import luna.Marking.VerseNumber;
import luna.Music.Event;
import luna.Music.RehearsalMark;
import luna.Music.Skip;
import luna.Sheet.ChangeGroup;

/**
 * Writes the marks of an event as Rust, for RustMusic: its signs, words, slurs and syllables, as
 * the builder methods of a diana_music Event
 */
final class RustMark {

  private final RustMusic writer;

  RustMark(RustMusic writer) {
    this.writer = writer;
  }

  /** .tied().with_dynamic(Dynamic::P) for ~\p, .with_tied_note(0) for <c~ e>, and so on */
  String marks(Event event) {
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
    if (event.headShape.isPresent()) {
      writer.imports.add("HeadShape");
      rust += ".with_heads(HeadShape::" + event.headShape.get() + ")";
    }
    if (event.tupletBracket.isPresent() && event.length.tuplet.isPresent()) {
      writer.imports.add("TupletBracket");
      rust += ".with_tuplet_bracket(TupletBracket::" + event.tupletBracket.get() + ")";
    }
    rust += sides(event.fingerSides);
    for (Map.Entry<String, String> one : event.headSides.entrySet()) {
      writer.imports.addAll(Arrays.asList("Sign", "HeadSide"));
      rust += ".beside_head(Sign::" + one.getKey() + ", HeadSide::" + one.getValue() + ")";
    }
    if (event.shapeNotes.isPresent()) {
      writer.imports.add("ShapeNotes");
      rust += ".with_shape_notes(ShapeNotes::" + event.shapeNotes.get() + ")";
    }
    rust += event.isHidden ? ".hidden()" : "";
    for (int note : marks.hiddenHeads) {
      rust += ".with_hidden_head(" + note + ")";
    }
    rust += marks.hidesRest ? ".with_hidden_rest()" : "";
    for (Map.Entry<Integer, String> head : marks.headColors.entrySet()) {
      writer.imports.add("Color");
      rust += ".with_head_color(" + head.getKey() + ", " + head.getValue() + ")";
    }
    if (marks.restColor.isPresent()) {
      event.colors.put("Rest", marks.restColor.get());
    }
    rust += event.size != 0 ? ".with_size(" + event.size + ")" : "";
    if (!event.changes.breath.isPresent()) {
      event.omissions.remove("BreathingSign");
      event.hiddenSigns.remove("BreathingSign");
      event.colors.remove("BreathingSign");
    }
    for (String omission : event.omissions) {
      writer.imports.add("Omission");
      rust += ".without(Omission::" + omission + ")";
    }
    for (String sign : event.hiddenSigns) {
      writer.imports.add("Omission");
      rust += ".with_hidden_sign(Omission::" + sign + ")";
    }
    for (Map.Entry<String, String> one : event.colors.entrySet()) {
      writer.imports.add("Omission");
      writer.imports.add("Color");
      rust += ".with_color(Omission::" + one.getKey() + ", " + one.getValue() + ")";
    }
    for (Map.Entry<String, String> one : event.offsets.entrySet()) {
      imports("Omission", "SignOffset");
      rust += ".with_offset(Omission::" + one.getKey() + ", " + one.getValue() + ")";
    }
    for (Map.Entry<String, String> one : event.curveShapes.entrySet()) {
      imports("Omission", "CurveShape");
      rust += ".with_curve_shape(Omission::" + one.getKey() + ", " + one.getValue() + ")";
    }
    for (Map.Entry<String, Long> one : event.curveLimits.entrySet()) {
      imports("Omission");
      rust += ".with_curve_limit(Omission::" + one.getKey() + ", " + one.getValue() + ")";
    }
    for (Map.Entry<String, String> one : event.curvePlaces.entrySet()) {
      imports("Omission");
      rust += ".with_curve_ends(Omission::" + one.getKey() + ", " + one.getValue() + ")";
    }
    if (event.beamPlace.isPresent()) {
      rust += ".with_beam_ends(" + event.beamPlace.get() + ")";
    }
    if (event.beamGap.isPresent()) {
      rust += ".with_beam_gap(" + event.beamGap.get() + ")";
    }
    if (event.beamGapCount > 0) {
      rust += ".with_beam_gap_count(" + event.beamGapCount + ")";
    }
    if (event.tupletNumberPlace.isPresent()) {
      rust += ".with_tuplet_number_place(" + event.tupletNumberPlace.get() + ")";
    }
    if (event.trillPadding != 0) {
      rust += ".with_trill_padding(" + event.trillPadding + ")";
    }
    if (event.wordsPadding > 0) {
      rust += ".with_words_padding(" + event.wordsPadding + ")";
    }
    if (event.dynamicPadding.isPresent()) {
      rust += ".with_dynamic_padding(" + event.dynamicPadding.get() + ")";
    }
    if (event.stemLength != Music.Event.USUAL_STEM) {
      rust += ".with_stem_length(" + event.stemLength + ")";
    }
    if (!event.beamStems.isEmpty()) {
      rust += ".with_beam_stems(&" + event.beamStems + ")";
    }
    if (event.forcedShift.isPresent()) {
      rust += ".with_forced_shift(" + event.forcedShift.get() + ")";
    }
    if (event.restPlace.isPresent()) {
      rust += ".with_rest_place(" + event.restPlace.get() + ")";
    }
    if (event.scriptPadding.isPresent()) {
      rust += ".with_script_padding(" + event.scriptPadding.get() + ")";
    }
    if (event.pedalStyle.isPresent()) {
      imports("PedalStyle");
      rust += ".with_pedal_style(PedalStyle::" + event.pedalStyle.get() + ")";
    }
    if (event.fingerPadding.isPresent()) {
      rust += ".with_finger_padding(" + event.fingerPadding.get() + ")";
    }
    if (event.fingerSize.isPresent()) {
      rust += ".with_finger_size(" + event.fingerSize.get() + ")";
    }
    rust += event.hasScriptsFirst ? ".with_scripts_first()" : "";
    rust += event.hasScriptsOutsideSlurs ? ".with_scripts_outside_slurs()" : "";
    if (event.hairpinLength > 0) {
      rust += ".with_hairpin_length(" + event.hairpinLength + ")";
    }
    for (int note : marks.harmonics) {
      rust += ".with_harmonic(" + note + ")";
    }
    for (int note : marks.crosses) {
      rust += ".with_cross(" + note + ")";
    }
    ChangeGroup changes = event.changes;
    if (changes.isUpperVoice.isPresent()) {
      writer.imports.add("Side");
      rust += ".with_voice_side(Side::" + (changes.isUpperVoice.get() ? "Above" : "Below") + ")";
    }
    rust += changes.startsPart ? ".with_voice_start()" : "";
    rust += changes.goesOnInVoices ? ".going_on_in_voices()" : "";
    rust += changes.endsVoice ? ".with_voice_end()" : "";
    rust += changes.isAlone && !changes.isUpperVoice.isPresent() ? ".alone()" : "";
    rust += changes.hasFreeStem ? ".with_free_stem()" : "";
    rust += changes.hasFreeTies ? ".with_free_ties()" : "";
    rust += !changes.shift.isPresent() ? "" : ".with_shift(" + changes.shift.get() + ")";
    rust += changes.hasRoomForWords ? ".with_room_for_words()" : "";
    if (event.changes.arpeggio.isPresent()) {
      writer.imports.add("Arpeggio");
      rust += ".with_arpeggio(Arpeggio::" + event.changes.arpeggio.get() + ")";
      rust += event.joinsArpeggio ? ".with_joined_arpeggio()" : "";
    }
    rust += marks.slides ? ".with_slide()" : "";
    for (SlurPoint point : marks.slurs) {
      rust += slur(point);
    }
    rust += event.hasDoubleSlurs ? ".with_double_slurs()" : "";
    rust += event.hasAccidentalsOutside ? ".with_accidentals_outside()" : "";
    rust += marks.endsTrillLine ? ".trill_line_end()" : "";
    rust += marks.startsTrillLine ? ".trill_line_start()" : "";
    if (marks.trillNote.isPresent()) {
      TrillNote second = marks.trillNote.get();
      rust +=
          ".with_trill_note(" + writer.pitch(second.pitch) + ", " + second.showsAccidental + ")";
    }
    rust += marks.endsWordsLine ? ".words_line_end()" : "";
    rust +=
        !marks.wordsWithLine.isPresent()
            ? ""
            : ".words_line_start(\""
                + event.textLine.words.orElse(marks.wordsWithLine.get())
                + "\")";
    if (marks.wordsWithLine.isPresent()) {
      rust += lineLook(event.textLine);
      rust += lineStyle("words", event.wordsLineStyle);
    }
    rust += marks.startsBeam ? ".beam_start()" : "";
    rust += marks.endsBeam ? ".beam_end()" : "";
    rust +=
        marks.hasNoBeam || event.hasOwnFlag
            ? ".without_beam()"
            : RustMusic.beamRule(event.beamRule);
    rust += marks.endsHairpin ? ".hairpin_end()" : "";
    for (LaterMark later : marks.laters) {
      rust += ".with_later(" + later(event, later) + ")";
    }
    for (String pedal : marks.liftedPedals) {
      writer.imports.add("Pedal");
      rust += ".pedal_up(Pedal::" + pedal + ")";
    }
    for (String pedal : marks.pressedPedals) {
      writer.imports.add("Pedal");
      rust += ".pedal_down(Pedal::" + pedal + ")";
    }
    rust += pedalAlignment("Sustain", event.sustainAlignment);
    rust += pedalAlignment("Soft", event.softAlignment);
    if (marks.dynamic.isPresent()) {
      Loudness loudness = marks.dynamic.get();
      if (loudness.level.isPresent()) {
        writer.imports.add("Dynamic");
        rust += ".with_dynamic(Dynamic::" + loudness.level.get() + ")";
      }
      if (!loudness.words.isEmpty()) {
        rust += ".with_dynamic_text(" + textParts(loudness.words) + ")";
      }
      Optional<Long> start =
          marks.dynamicStart.isPresent() ? marks.dynamicStart : event.dynamicStart;
      if (start.isPresent()) {
        rust += ".with_dynamic_start(" + start.get() + ")";
      } else if (event.dynamicAlignment != 0) {
        rust += ".with_dynamic_alignment(" + event.dynamicAlignment + ")";
      }
    }
    Optional<String> hairpinWord = hairpinWord(event);
    if (hairpinWord.isPresent()) {
      writer.imports.add("HairpinWord");
      rust += ".hairpin_word_start(HairpinWord::" + hairpinWord.get() + ")";
      // A \cresc always has its own word
      if (marks.hairpin.isPresent() && !hairpinText(event).words().isEmpty()) {
        rust += ".with_hairpin_text(" + textParts(hairpinText(event).words()) + ")";
      }
      rust += lineStyle("hairpin", event.hairpinLineStyle);
    } else if (marks.hairpin.isPresent()) {
      writer.imports.add("Hairpin");
      rust += ".hairpin_start(Hairpin::" + marks.hairpin.get() + ")";
      rust += event.hasHairpinOverBarline ? ".with_hairpin_over_barline()" : "";
    }
    if (marks.fermata.isPresent()) {
      writer.imports.add("Fermata");
      rust += ".with_fermata(Fermata::" + marks.fermata.get() + ")";
    }
    if (marks.bow.isPresent()) {
      writer.imports.add("Bow");
      rust += ".bowed(Bow::" + marks.bow.get() + ")";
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
    for (NoteFret one : marks.noteFrets) {
      rust += ".with_note_fret(" + one.note + ", " + one.string + ", " + one.fret + ")";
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
    if (changes.partWords.isPresent()) {
      rust += text("over", Arrays.asList(TextStyle.ofTempo().part(changes.partWords.get())));
    }
    for (List<TextPart> parts : marks.textsUnder) {
      rust += text("under", parts);
    }
    rust += lyrics(event);
    if (marks.chordName.isPresent()) {
      rust += ".with_chord_name(" + writer.chordName(marks.chordName.get()) + ")";
    }
    if (marks.diagram.isPresent()) {
      rust += ".with_fret_diagram(" + diagram(marks.diagram.get()) + ")";
    }
    for (String technique : marks.techniques) {
      writer.imports.add("Technique");
      rust += ".with_technique(Technique::" + technique + ")";
    }
    for (NoteTechnique one : marks.noteTechniques) {
      writer.imports.add("Technique");
      rust += ".with_note_technique(" + one.note + ", Technique::" + one.technique + ")";
    }
    if (marks.tremolo.isPresent()) {
      writer.imports.add("Duration");
      Optional<String> place = marks.tremoloPlace;
      String method =
          place.isPresent() ? "tremolo_" + place.get().toLowerCase(Locale.ROOT) : "with_tremolo";
      rust += "." + method + "(Duration::" + marks.tremolo.get() + ")";
    }
    for (String articulation : marks.articulations) {
      writer.imports.add("Articulation");
      rust += ".articulated(Articulation::" + articulation + ")";
    }
    for (NoteArticulation one : marks.noteArticulations) {
      writer.imports.add("Articulation");
      rust += ".with_note_articulation(" + one.note + ", Articulation::" + one.articulation + ")";
    }
    List<SignSide> sides = new ArrayList<SignSide>(marks.sides);
    for (SlurPoint point : marks.slurs) {
      if (point.isAbove.isPresent()) {
        sides.add(new SignSide(point.sign(), point.isAbove.get()));
      }
    }
    return rust + sides(sides);
  }

  /** The \f of \after 8 \f c4 -> Event::skip(Length::new(Duration::Eighth, 0)).with_dynamic(...) */
  private String later(Event event, LaterMark later) {
    Skip skip = new Skip(later.wait, later.marks);
    skip.size = event.laterSize;
    skip.louder = event.louder;
    skip.softer = event.softer;
    DirectionRule.addOmissions(skip, event.laterOmitted, skip.omissions);
    DirectionRule.addOmissions(skip, event.laterHidden, skip.hiddenSigns);
    SignColor.addTo(skip, event.laterColors);
    SignLook.addTo(skip, event.laterLook);
    if (event.isLaterAbove.isPresent()) {
      if (later.marks.dynamic.isPresent()) {
        skip.changes.sides.add(new SignSide("Dynamic", event.isLaterAbove.get()));
      }
      if (later.marks.hairpin.isPresent() || later.marks.hairpinWord.isPresent()) {
        skip.changes.sides.add(new SignSide("Hairpin", event.isLaterAbove.get()));
      }
    }
    return writer.event(skip);
  }

  /** The word of a \dim, or of a \> after a \dimTextDim; empty for a wedge or without a hairpin */
  static Optional<String> hairpinWord(Event event) {
    if (!event.marks.hairpin.isPresent()) {
      return event.marks.hairpinWord;
    }
    return hairpinText(event).word();
  }

  private static HairpinText hairpinText(Event event) {
    return event.marks.hairpin.get().equals("Crescendo") ? event.louder : event.softer;
  }

  /** Where a rehearsal mark is, when that is not over the middle of its barline */
  String markPlace(RehearsalMark mark) {
    String rust = "";
    if (mark.side.isPresent()) {
      imports("MarkSide");
      rust += ".with_mark_side(MarkSide::" + mark.side.get() + ")";
    }
    if (mark.line.isPresent()) {
      imports("MarkLine");
      rust += ".with_mark_line(MarkLine::" + mark.line.get() + ")";
    }
    if (mark.atTime.isPresent()) {
      imports("TimeMark");
      rust += ".with_mark_at_time_signature(TimeMark::" + mark.atTime.get() + ")";
    }
    rust += mark.isUnder ? ".with_mark_under()" : "";
    if (mark.offset.isPresent()) {
      imports("SignOffset");
      rust += ".with_mark_offset(" + mark.offset.get() + ")";
    }
    return rust;
  }

  /** .with_mark(2), or .with_formatted_mark(MarkFormat::new(..), 2) */
  String numberMark(RehearsalMark mark) {
    return mark.format.isPresent()
        ? ".with_formatted_mark(" + format(mark) + ")"
        : ".with_mark(" + mark.number + ")";
  }

  private String format(RehearsalMark mark) {
    imports("MarkFormat", "MarkFigure", "MarkFrame");
    return MarkFormat.rust(mark.format.get()) + ", " + mark.shownNumber();
  }

  /** .with_end_mark(EndMark::new(Mark::Number(2)).at_side(MarkSide::Left)) */
  String endMark(RehearsalMark mark) {
    imports("EndMark", "Mark");
    String rust = ".with_end_mark(EndMark::new(Mark::";
    if (mark.words.isPresent()) {
      rust += "Words(" + textParts(mark.words.get()) + "))";
    } else if (mark.format.isPresent()) {
      rust += "Formatted(" + format(mark) + "))";
    } else {
      rust += "Number(" + mark.number + "))";
    }
    if (mark.side.isPresent()) {
      imports("MarkSide");
      rust += ".at_side(MarkSide::" + mark.side.get() + ")";
    }
    rust += mark.isUnder ? ".under()" : "";
    if (mark.offset.isPresent()) {
      imports("SignOffset");
      rust += ".with_offset(" + mark.offset.get() + ")";
    }
    return rust + ")";
  }

  /** .with_words_line_look(LineLook { period: 100, ..LineLook::default() }), or nothing */
  private String lineLook(TextLine line) {
    String rust = line.text.isEmpty() ? "" : ".with_words_line_text(" + textParts(line.text) + ")";
    if (line.fields.isEmpty()) {
      return rust;
    }
    imports("LineLook");
    return rust
        + ".with_words_line_look(LineLook { "
        + String.join(", ", line.fields)
        + ", ..LineLook::default() })";
  }

  /** .with_words_line_style(LineStyle::Solid), or nothing for the usual dashed one */
  private String lineStyle(String line, String style) {
    if (style.equals("Dashed")) {
      return "";
    }
    imports("LineStyle");
    return ".with_" + line + "_line_style(LineStyle::" + style + ")";
  }

  private void imports(String... names) {
    writer.imports.addAll(Arrays.asList(names));
  }

  String styles(List<SignStyle> styles) {
    String rust = "";
    for (SignStyle style : styles) {
      writer.imports.addAll(Arrays.asList("Sign", "CurveStyle"));
      rust += ".with_curve_style(Sign::" + style.sign + ", CurveStyle::" + style.style + ")";
    }
    return rust;
  }

  String sides(List<SignSide> sides) {
    String rust = "";
    for (SignSide side : sides) {
      writer.imports.addAll(Arrays.asList("Sign", "Side"));
      rust += ".on_side(Sign::" + side.sign + ", Side::" + (side.isAbove ? "Above" : "Below") + ")";
    }
    return rust;
  }

  /** .slur_start(), .slur_start_at(0) for one at the first note of its chord, and so on */
  private String slur(SlurPoint point) {
    String end = point.isStart ? "start" : "end";
    boolean isAtNote = point.note >= 0;
    if (point.label < 0) {
      String name = (point.isPhrase ? "phrase_" : "slur_") + end;
      return "." + name + (isAtNote ? "_at(" + point.note + ")" : "()");
    }
    writer.imports.add("Sign");
    String note = isAtNote ? "Some(" + point.note + ")" : "None";
    return ".with_slur_" + end + "(Sign::" + point.sign() + ", " + note + ")";
  }

  private String finger(int finger) {
    if (finger != MarkReader.THUMB) {
      return finger + "";
    }
    writer.imports.add("THUMB");
    return "THUMB";
  }

  private String diagram(FretDiagram diagram) {
    writer.imports.add("FretDiagram");
    if (!diagram.fingers.equals("Hidden")) {
      writer.imports.add("DiagramFingers");
    }
    return diagram.rust();
  }

  /** .with_text_over("pizz."), or .with_styled_text_over(vec![TextPart::new("dolce").italic()]) */
  private String text(String side, List<TextPart> parts) {
    if (parts.size() == 1 && parts.get(0).isPlain()) {
      return ".with_text_" + side + "(\"" + parts.get(0).words + "\")";
    }
    return ".with_styled_text_" + side + "(" + textParts(parts) + ")";
  }

  /** .with_words_before("Trio"), or .with_styled_words_after(vec![...]) */
  String wordsAt(String side, List<TextPart> parts) {
    if (parts.size() == 1 && parts.get(0).isPlain()) {
      return ".with_words_" + side + "(\"" + parts.get(0).words + "\")";
    }
    return ".with_styled_words_" + side + "(" + textParts(parts) + ")";
  }

  /** vec![TextPart::new("a").bold(), TextPart::group(TextKind::Box, vec![TextPart::new("b")])] */
  String textParts(List<TextPart> parts) {
    writer.imports.add("TextPart");
    List<String> all = new ArrayList<String>();
    for (TextPart part : parts) {
      String rust = "TextPart::new(\"" + part.words + "\")";
      if (!part.parts.isEmpty() || part.isSpace()) {
        writer.imports.add("TextKind");
        rust = "TextPart::group(TextKind::" + part.kind + ", " + textParts(part.parts) + ")";
      }
      if (part.sign.isPresent()) {
        rust = "TextPart::sign(" + textSign(part.sign.get()) + ")";
      } else if (part.note.isPresent()) {
        writer.imports.add("Duration");
        String note = "Duration::" + part.note.get().duration + ", " + part.note.get().dots;
        rust = "TextPart::note(" + note + ", " + part.isStemUp + ")";
      }
      if (part.diagram.isPresent()) {
        rust = "TextPart::diagram(" + diagram(part.diagram.get()) + ")";
      }
      rust += part.isBold ? ".bold()" : "";
      rust += part.isItalic ? ".italic()" : "";
      rust += part.isDynamic ? ".dynamic()" : "";
      rust += part.isFinger ? ".finger()" : "";
      rust += part.size == 0 ? "" : ".with_size(" + part.size + ")";
      if (part.color.isPresent()) {
        writer.imports.add("Color");
        rust += ".with_color(" + part.color.get() + ")";
      }
      all.add(rust);
    }
    return "vec![" + String.join(", ", all) + "]";
  }

  /** Technique(Technique::Segno) -> TextSign::Technique(Technique::Segno) */
  private String textSign(String sign) {
    writer.imports.add("TextSign");
    if (sign.contains("(")) {
      writer.imports.add(sign.substring(0, sign.indexOf('(')));
    }
    return "TextSign::" + sign;
  }

  /** .with_syllable(0, "la", SyllableEnd::Plain) for each verse, and so on */
  String lyrics(Event event) {
    String rust = "";
    for (VerseNumber number : event.verseNumbers) {
      rust += ".with_verse_number(" + number.verse + ", \"" + number.text + "\")";
    }
    for (Syllable syllable : event.syllables) {
      writer.imports.add("SyllableEnd");
      boolean isPlain = syllable.parts.size() == 1 && syllable.parts.get(0).isPlain();
      rust += isPlain ? ".with_syllable(" : ".with_styled_syllable(";
      rust += syllable.verse + ", ";
      rust += isPlain ? "\"" + syllable.parts.get(0).words + "\"" : textParts(syllable.parts);
      rust += ", SyllableEnd::" + syllable.end + ")";
      rust += syllable.place == 0 ? "" : ".with_syllable_at(" + syllable.place + ")";
    }
    for (Map.Entry<Integer, Skip> later : event.sungLater.entrySet()) {
      rust +=
          ".with_syllables_later(" + later.getKey() + ", " + writer.event(later.getValue()) + ")";
    }
    for (int verse : event.heldVerses) {
      rust += ".held_in_verse(" + verse + ")";
    }
    return rust;
  }

  private static String pedalAlignment(String pedal, Optional<Long> alignment) {
    return alignment.isPresent()
        ? ".with_pedal_alignment(Pedal::" + pedal + ", " + alignment.get() + ")"
        : "";
  }
}
