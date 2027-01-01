package luna;

import compiler.CompileError;
import compiler.Tree;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import luna.Music.Event;
import luna.Music.Grace;
import org.antlr.v4.runtime.ParserRuleContext;
import org.antlr.v4.runtime.Token;

/**
 * Finds where \set Staff.connectArpeggios = ##t makes one long line of the arpeggios that several
 * voices of a staff have at the same time. It may be in any of the voices, and counts for all of
 * them from that time on
 */
final class ArpeggioReader {
  static final String NAME = "connectArpeggios";
  private static final String PLUGIN = "Span_arpeggio_engraver";

  /** One \set or the end of one, and when it comes */
  private static final class Change {
    private final SwitchDirection written;
    private final int staff;
    private final int at;

    /** Whether it comes before the small notes there, and so counts for them too */
    private boolean isBeforeGrace = false;

    private Change(SwitchDirection written, int staff, int at) {
      this.written = written;
      this.staff = staff;
      this.at = at;
    }

    private boolean comesAfter(Change other) {
      return at > other.at || at == other.at && !isBeforeGrace && other.isBeforeGrace;
    }
  }

  private final List<StaffSetup> settings;

  /** In the order of their time */
  private final List<Change> changes = new ArrayList<Change>();

  private ArpeggioReader(List<StaffSetup> settings) {
    this.settings = settings;
  }

  /** Whether a \with can have it, as in \with { \consists Span_arpeggio_engraver } */
  static boolean isName(String name) {
    return name.equals(NAME) || name.startsWith("\\consists");
  }

  /** What the \with of a staff says about the arpeggios of all of its voices */
  static void addTo(StaffSetup settings, Optional<LunaParser.WithContext> with) {
    if (!with.isPresent()) {
      return;
    }
    Optional<Token> on = Optional.empty();
    for (LunaParser.FieldContext field : with.get().field()) {
      String name = field.name.getText();
      if (name.equals(NAME)) {
        settings.joinsArpeggios = SwitchDirection.ofWith(field);
        on = settings.joinsArpeggios ? Optional.of(field.start) : Optional.<Token>empty();
      } else if (name.startsWith("\\consists")) {
        checkPlugin(field);
        settings.canJoinArpeggios = true;
      }
    }
    if (on.isPresent() && !settings.canJoinArpeggios) {
      throw withoutPlugin(on.get());
    }
  }

  private static void checkPlugin(LunaParser.FieldContext field) {
    String name = field.name.getText().replaceFirst("^\\\\consists\\s*", "").replace("\"", "");
    if (!name.equals(PLUGIN)) {
      throw CompileError.at(
          field,
          "only \\consists "
              + PLUGIN
              + " is supported, for \\set Staff."
              + NAME
              + ", not "
              + (name.isEmpty() ? "one without a name" : name));
    }
  }

  private static CompileError withoutPlugin(Token token) {
    return CompileError.at(
        token,
        "this does nothing without the part that joins arpeggios: write \\new Staff \\with {"
            + " \\consists "
            + PLUGIN
            + " }");
  }

  static Item item(LunaParser.ArpeggioChangeContext ctx) {
    SwitchDirection parts = new SwitchDirection(ctx.start);
    if (!parts.isForStaff()) {
      boolean isVoice = parts.owner.equals("Voice");
      throw CompileError.at(
          ctx,
          "arpeggios are joined "
              + (isVoice ? "between voices" : "only between the voices of one staff so far")
              + ": write "
              + parts.with("Staff."));
    }
    return Item.arpeggioChange(ctx);
  }

  /** Marks the arpeggios of all staves that are joined with others at the same time */
  static void join(List<List<Item>> music, List<StaffSetup> settings, List<List<Event>> events) {
    ArpeggioReader reader = new ArpeggioReader(settings);
    for (int i = 0; i < music.size(); i++) {
      reader.find(music.get(i), i, 0);
    }
    for (int i = 0; i < events.size(); i++) {
      reader.addTo(events.get(i), i, 0);
    }
  }

  private void find(List<Item> items, int staff, int position) {
    int staffAround = staff;
    // Those since the last note or rest
    List<Change> last = new ArrayList<Change>();
    // The first voice comes before the others where two of them say something at the same time
    List<List<Item>> others = new ArrayList<List<Item>>();
    int start = position;
    for (Item item : items) {
      if (item.arpeggioChange.isPresent()) {
        Change change =
            new Change(new SwitchDirection(item.arpeggioChange.get().start), staff, position);
        if (change.written.value.orElse(false) && !settings.get(staff).canJoinArpeggios) {
          throw withoutPlugin(change.written.token);
        }
        if (!isWithVoices(item.arpeggioChange.get())) {
          last.add(change);
        }
        add(change);
      } else if (item.grace.isPresent()) {
        for (Change change : last) {
          if (change.written.isOnce) {
            throw DirectionRule.onceBeforeGrace(change.written.token);
          }
          changes.remove(change);
          change.isBeforeGrace = true;
          add(change);
        }
        last.clear();
      } else if (item.staffChange.isPresent()) {
        staff = StaffCheck.place(item.staffChange.get(), settings.get(staff));
      } else if (!item.otherVoices.isEmpty()) {
        staffAround = staff;
        others = item.otherVoices;
        start = position;
      } else if (item.isVoicesEdge) {
        staff = item.isSameVoice ? staff : staffAround;
        findAll(others, staffAround, start);
        others = new ArrayList<List<Item>>();
      } else if (item.event.isPresent()) {
        last.clear();
      }
      position += item.ticks();
    }
    findAll(others, staffAround, start);
  }

  private void findAll(List<List<Item>> voices, int staff, int position) {
    for (List<Item> voice : voices) {
      find(voice, staff, position);
    }
  }

  /** One in the << >> of a staff is at the same time as its voices, so after their small notes */
  private static boolean isWithVoices(LunaParser.ArpeggioChangeContext ctx) {
    ParserRuleContext around = ctx.getParent();
    if (!(around instanceof LunaParser.StaffStartContext)
        || !(around.getParent() instanceof LunaParser.StaffContext)) {
      return false;
    }
    return Tree.has(((LunaParser.StaffContext) around.getParent()).SIM_START());
  }

  private void add(Change change) {
    int place = changes.size();
    while (place > 0 && changes.get(place - 1).comesAfter(change)) {
      place--;
    }
    changes.add(place, change);
  }

  private void addTo(List<Event> events, int staff, int position) {
    for (Event event : events) {
      staff = event.changes.staff.orElse(staff);
      for (List<Event> voice : event.changes.otherVoices) {
        addTo(voice, staff, position);
      }
      event.joinsArpeggio = event.changes.arpeggio.isPresent() && isOn(staff, position, false);
      addTo(event.changes.grace, isOn(staff, position, true));
      position += event.ticks();
      addTo(event.changes.afterGrace, isOn(staff, position, true));
    }
  }

  private static void addTo(Optional<Grace> grace, boolean isOn) {
    if (!grace.isPresent()) {
      return;
    }
    for (Event note : grace.get().notes) {
      note.joinsArpeggio = note.changes.arpeggio.isPresent() && isOn;
    }
  }

  private boolean isOn(int staff, int position, boolean isAtGrace) {
    boolean isOn = settings.get(staff).joinsArpeggios;
    Optional<Boolean> once = Optional.empty();
    for (Change change : changes) {
      boolean isThere = change.at == position && (!isAtGrace || change.isBeforeGrace);
      if (change.staff != staff || change.at >= position && !isThere) {
        continue;
      }
      if (!change.written.isOnce) {
        isOn = change.written.value.orElse(false);
      } else if (isThere) {
        once = change.written.value;
      }
    }
    return once.orElse(isOn);
  }
}
