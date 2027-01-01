package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import luna.Marking.TextPart;
import luna.Sheet.InstrumentName;
import luna.Sheet.NameChange;
import luna.Sheet.PianoStaff;
import luna.Sheet.Staff;
import luna.Sheet.StaffGroup;
import org.antlr.v4.runtime.Token;

/**
 * Reads the names in front of staves: those in a \with, and \set Staff.shortInstrumentName =
 * "Picc." in the middle of the music
 */
final class NameReader {
  /** A \set of a name, and whose name it is */
  private static final class Change {
    final LunaParser.NameChangeContext ctx;
    final InstrumentName name;

    /** In ticks after the start of the music */
    final int at;

    /** Whether nothing is played after it in its voice */
    final boolean isAtEnd;

    Change(LunaParser.NameChangeContext ctx, InstrumentName name, int at, boolean isAtEnd) {
      this.ctx = ctx;
      this.name = name;
      this.at = at;
      this.isAtEnd = isAtEnd;
    }

    boolean isShort() {
      return ctx.SET_NAME().getText().endsWith("shortInstrumentName");
    }

    /** No words between the quotes take the name away */
    List<TextPart> words() {
      if (Tree.has(ctx.markup())) {
        return MarkupReader.parts(ctx.markup(), new TextStyle());
      }
      Token string = ctx.STRING().getSymbol();
      if (string.getText().replace("\"", "").trim().isEmpty()) {
        return new ArrayList<TextPart>();
      }
      return MarkupReader.plain(string, new TextStyle());
    }
  }

  private final List<Staff> staves;
  private final StaffReader parts;

  /** In the order of their time */
  private final List<Change> changes = new ArrayList<Change>();

  private NameReader(List<Staff> staves, StaffReader parts) {
    this.staves = staves;
    this.parts = parts;
  }

  /** \set PianoStaff.instrumentName = "Piano" right in its << >>, before its staves */
  static void addAtStart(InstrumentName name, LunaParser.NameChangeContext ctx) {
    Change change = new Change(ctx, name, 0, false);
    if (change.isShort()) {
      name.shortened = change.words();
    } else {
      name.full = change.words();
    }
  }

  /** instrumentName = "Violin", or = \markup { ... }, in a \with */
  static List<TextPart> words(LunaParser.FieldContext field, String example) {
    if (Tree.has(field.markup())) {
      return MarkupReader.parts(field.markup(), new TextStyle());
    }
    // This refuses a field without any
    HeaderReader.words(field, example);
    return MarkupReader.plain(field.value, new TextStyle());
  }

  /**
   * Gives each \set of a name in this music to its staff, piano or group
   *
   * @param music what is in each staff
   */
  static void addChanges(List<List<Item>> music, List<Staff> staves, StaffReader parts) {
    NameReader reader = new NameReader(staves, parts);
    for (int i = 0; i < music.size(); i++) {
      reader.find(music.get(i), i, 0);
    }
    for (Change change : reader.changes) {
      List<TextPart> words = change.words();
      if (change.at > 0 && change.isShort()) {
        change.name.later.add(new NameChange(change.at, words));
      } else if (change.isShort()) {
        change.name.shortened = words;
      } else if (change.at == 0) {
        change.name.full = words;
      }
      // Only the first line has a full name, so a later one is never seen
    }
  }

  /** The first voice comes before the others at the same time, as it is written first */
  private void find(List<Item> items, int staff, int start) {
    int end = start + Item.ticks(items);
    int position = start;
    for (Item item : items) {
      if (item.nameChange.isPresent()) {
        InstrumentName name = nameOf(item.nameChange.get(), staff);
        add(new Change(item.nameChange.get(), name, position, position == end));
      }
      position += item.ticks();
    }
    position = start;
    for (Item item : items) {
      for (List<Item> voice : item.otherVoices) {
        find(voice, staff, position);
      }
      position += item.ticks();
    }
  }

  /** The last one counts of those at the same time */
  private void add(Change change) {
    for (Change other : new ArrayList<Change>(changes)) {
      boolean isSame = other.name == change.name && other.isShort() == change.isShort();
      if (!isSame || other.at != change.at) {
        continue;
      }
      boolean isLater = change.ctx.start.getTokenIndex() > other.ctx.start.getTokenIndex();
      // Voices may be in another order than they are written in, and one may end where others go on
      boolean isClear = isLater && !change.isAtEnd && !other.isAtEnd;
      if (!isClear && !hasSameWords(other, change)) {
        Token later = isLater ? change.ctx.start : other.ctx.start;
        Token first = isLater ? other.ctx.start : change.ctx.start;
        throw CompileError.at(
            later,
            "another "
                + later.getText()
                + " is at the same time, on line "
                + first.getLine()
                + ", and it is not clear which one counts: leave one out");
      }
      changes.remove(other);
    }
    int place = changes.size();
    while (place > 0 && changes.get(place - 1).at > change.at) {
      place--;
    }
    changes.add(place, change);
  }

  private static boolean hasSameWords(Change one, Change other) {
    String words = one.ctx.getText().substring(one.ctx.start.getText().length());
    return words.equals(other.ctx.getText().substring(other.ctx.start.getText().length()));
  }

  /** \set PianoStaff.instrumentName -> the name of the piano that the staff at this place is in */
  private InstrumentName nameOf(LunaParser.NameChangeContext ctx, int staff) {
    String text = ctx.SET_NAME().getText();
    String owner = text.substring("\\set".length(), text.indexOf('.')).trim();
    LunaParser.StaffContext written = parts.staves.get(staff);
    boolean isOwn =
        owner.equals("Staff") && !StaffReader.isDynamics(written)
            || owner.equals("DrumStaff") && StaffReader.isForDrums(written)
            || owner.equals("RhythmicStaff") && StaffReader.isRhythmic(written)
            || owner.equals("TabStaff") && StaffReader.isTab(written);
    if (isOwn) {
      return staves.get(staff).name;
    }
    for (PianoStaff piano : parts.pianos) {
      // A piano is also a grand staff, but not the other way around
      boolean isKind =
          owner.equals("GrandStaff") || owner.equals("PianoStaff") && piano.staysTogether;
      if (isKind && piano.first <= staff && staff <= piano.last) {
        return piano.name;
      }
    }
    Optional<InstrumentName> innermost = Optional.empty();
    for (StaffGroup group : parts.groups) {
      boolean isKind = owner.equals(group.joinsBarlines ? "StaffGroup" : "ChoirStaff");
      if (isKind && group.first <= staff && staff <= group.last) {
        // One inside of another one comes after it
        innermost = Optional.of(group.name);
      }
    }
    if (!innermost.isPresent()) {
      throw CompileError.at(
          ctx,
          "this music is not in a \\new " + owner + ", so there is no name to change with this");
    }
    return innermost.get();
  }
}
