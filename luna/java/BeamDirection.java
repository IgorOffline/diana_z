package luna;

import compiler.CompileError;
import java.util.Optional;
import luna.Music.Event;
import luna.Music.Note;
import org.antlr.v4.runtime.Token;

/** Whether short notes get their beams by themselves, by the last \autoBeamOff in the voice */
final class BeamDirection {
  /** Whether \autoBeamOff leaves all beams to [ and ], and whether one of those is open */
  private boolean isOff = false;

  private boolean isInBeam = false;

  /** The side of the open beam, as in c8^[ d]; empty when nothing says so */
  private Optional<Boolean> isAbove = Optional.empty();

  /** What \set Staff.autoBeaming = ##f says for all voices that do not say it themselves */
  private boolean isStaffOff = false;

  private boolean isFromVoice = false;

  /** For a new voice in the staff of this one */
  BeamDirection newVoice() {
    BeamDirection voice = new BeamDirection();
    voice.isStaffOff = isStaffOff;
    voice.isOff = isStaffOff;
    return voice;
  }

  /** For the same voice, where no beam is open */
  BeamDirection goOn() {
    BeamDirection next = new BeamDirection();
    next.isOff = isOff;
    next.isStaffOff = isStaffOff;
    next.isFromVoice = isFromVoice;
    return next;
  }

  /**
   * @param direction \autoBeamOff, \set autoBeaming = ##f or \set Staff.autoBeaming = ##f
   * @param last the last note or rest before it, if any
   */
  void change(Token direction, Optional<Event> last, boolean isInVoices) {
    String name = direction.getText();
    boolean isNowOff = name.endsWith("Off") || name.endsWith("##f");
    boolean isForStaff = name.contains("Staff.");
    if (isForStaff && isInVoices) {
      throw CompileError.at(
          direction,
          "this is for all voices of the staff: write it before they start, or \\autoBeamOff in"
              + " each of them");
    }
    if (name.startsWith("\\set") && isNowOff && !isOff && canGoOn(last)) {
      throw CompileError.at(
          direction,
          "a beam from the note before this could go on after it: write \\autoBeamOff, which ends"
              + " it here");
    }
    if (isForStaff) {
      isStaffOff = isNowOff;
    } else {
      isFromVoice = true;
    }
    if (!isForStaff || !isFromVoice) {
      isOff = isNowOff;
    }
  }

  private static boolean canGoOn(Optional<Event> last) {
    return last.isPresent()
        && last.get() instanceof Note
        && SpanCheck.isShort(last.get())
        && !last.get().marks.endsBeam;
  }

  /**
   * The side that a ^[ or _[ has for all notes up to its ], whatever a \stemUp says; each event
   * comes here once, in order
   */
  Optional<Boolean> side(Event event) {
    if (event.marks.startsBeam) {
      isAbove = event.marks.isBeamAbove;
    }
    Optional<Boolean> side = isAbove;
    if (event.marks.endsBeam) {
      isAbove = Optional.empty();
    }
    return side;
  }

  void addTo(Event event) {
    boolean startsBeam = event.marks.startsBeam;
    if (isOff && event instanceof Note) {
      event.isHeldByBeam = isInBeam;
      event.hasOwnFlag = !isInBeam && !startsBeam && SpanCheck.isShort(event);
    }
    isInBeam = (isInBeam || startsBeam) && !event.marks.endsBeam;
  }
}
