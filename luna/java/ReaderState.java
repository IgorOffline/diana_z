package luna;

import java.util.List;
import java.util.Optional;
import luna.Marking.MarkGroup;
import luna.Music.Pitch;
import org.antlr.v4.runtime.Token;

/** What an {@link ItemReader} knows from the music so far, to read a part of it once more */
final class ReaderState {
  private final Optional<String> duration;
  private final int dots;
  private final int times;
  private final int parts;
  private final boolean isMultiplied;
  private final Optional<List<Pitch>> lastChord;
  private final Optional<List<Pitch>> lastNotes;
  private final Optional<Token> lastTempoWords;
  private final Optional<Integer> previous;
  private final Optional<Integer> lastInChord;
  private final Optional<LunaParser.LengthContext> tupletSpan;
  private final boolean isCompressed;
  private final MarkGroup lastChordMarks;
  private final MarkGroup lastNotesMarks;
  private final boolean hasTexts;

  ReaderState(ItemReader reader) {
    duration = reader.duration;
    dots = reader.dots;
    times = reader.times;
    parts = reader.parts;
    isMultiplied = reader.isMultiplied;
    lastChord = reader.lastChord;
    lastNotes = reader.lastNotes;
    lastTempoWords = reader.lastTempoWords;
    previous = reader.previous;
    lastInChord = reader.lastInChord;
    tupletSpan = reader.tupletSpan;
    isCompressed = reader.isCompressed;
    lastChordMarks = reader.lastChordMarks;
    lastNotesMarks = reader.lastNotesMarks;
    hasTexts = reader.partCombineReader.hasTexts;
  }

  void restore(ItemReader reader) {
    reader.duration = duration;
    reader.dots = dots;
    reader.times = times;
    reader.parts = parts;
    reader.isMultiplied = isMultiplied;
    reader.lastChord = lastChord;
    reader.lastNotes = lastNotes;
    reader.lastTempoWords = lastTempoWords;
    reader.previous = previous;
    reader.lastInChord = lastInChord;
    reader.tupletSpan = tupletSpan;
    reader.isCompressed = isCompressed;
    reader.lastChordMarks = lastChordMarks;
    reader.lastNotesMarks = lastNotesMarks;
    reader.partCombineReader.hasTexts = hasTexts;
  }
}
