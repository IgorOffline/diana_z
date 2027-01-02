package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;

/** Finds the voice that a \lyricsto names, in the staves that are before the lyrics */
final class SingerFinder {
  private final List<LunaParser.StaffContext> staves;

  private final StaffPartReader partReader;

  SingerFinder(List<LunaParser.StaffContext> staves, StaffPartReader partReader) {
    this.staves = staves;
    this.partReader = partReader;
  }

  /** \lyricsto "alto" { -> the voice of that name, which must be in one of the staves before it */
  void find(LyricsLine line) {
    LunaParser.LyricsLineContext written = line.written.get();
    Token lyricsTo = written.LYRICS_TO().getSymbol();
    String name = ContextName.ofLyrics(lyricsTo);
    boolean isInPlace = written == line.place;
    if (isInPlace && (staves.isEmpty() || line.isAfterChords)) {
      throw CompileError.at(line.place, LyricsReader.AFTER_STAFF);
    }
    for (int i = 0; i < staves.size(); i++) {
      int voice = voicePlace(staves.get(i), name);
      if (voice >= 0) {
        line.staffOfSinger = i;
        line.voice = voice;
        LyricsLine.checkIsAfter(written, partReader.voices(staves.get(i)).get(voice));
      }
    }
    if (line.voice < 0) {
      findNullVoice(line, name);
    }
    if (!line.hasSinger()) {
      findInside(line, name);
    }
    int found = line.staffOfSinger;
    line.isOver = !isInPlace && (found == line.stavesBefore || line.stavesBefore == 0);
    line.staff = line.isOver ? line.stavesBefore : line.stavesBefore - 1;
  }

  /** The same for a \new NullVoice in the << >> of a staff */
  private void findNullVoice(LyricsLine line, String name) {
    for (int i = 0; i < staves.size(); i++) {
      for (LunaParser.NullVoiceContext voice : staves.get(i).nullVoice()) {
        if (!voice.name.getText().equals(name)) {
          continue;
        }
        if (line.nullVoice.isPresent()) {
          throw CompileError.at(
              voice.name,
              "the \\new NullVoice on line "
                  + line.nullVoice.get().start.getLine()
                  + " is "
                  + name
                  + " already: each needs a name of its own");
        }
        line.nullVoice = Optional.of(voice);
        line.staffOfSinger = i;
        LyricsLine.checkIsAfter(line.written.get(), voice);
      }
    }
  }

  /** The same for a voice in << { } \new Voice = "alto" { } >> inside the music of a staff */
  private void findInside(LyricsLine line, String name) {
    List<ParserRuleContext> found = new ArrayList<ParserRuleContext>();
    for (int i = 0; i < staves.size(); i++) {
      int before = found.size();
      partReader.addInside(staves.get(i), name, found);
      if (found.size() > before) {
        line.staffOfSinger = i;
      }
    }
    Token lyricsTo = line.written.get().LYRICS_TO().getSymbol();
    if (found.isEmpty()) {
      throw CompileError.at(
          lyricsTo, "there is no \\new Voice = " + name + " in the staves before this");
    }
    if (found.size() > 1) {
      throw CompileError.at(
          lyricsTo,
          "the \\new Voice = "
              + name
              + " is played more than once: give one a name that no other has, outside of a"
              + " \\repeat unfold");
    }
    line.nameInside = Optional.of(name);
    LyricsLine.checkIsAfter(line.written.get(), found.get(0));
  }

  /** The place of the voice with this name in the staff, from 0; below 0 without one */
  private int voicePlace(LunaParser.StaffContext staff, String name) {
    List<ParserRuleContext> voices = partReader.voices(staff);
    for (int i = 0; i < voices.size(); i++) {
      if (voices.get(i) instanceof LunaParser.VoiceContext) {
        Token voice = ((LunaParser.VoiceContext) voices.get(i)).name;
        if (Tree.has(voice) && voice.getText().equals(name)) {
          return i;
        }
      }
    }
    return -1;
  }
}
